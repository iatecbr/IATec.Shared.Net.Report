namespace IATec.Shared.Net.Report.Core.Assets;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Composes multiple <see cref="IAssetProvider"/> instances in order, falling
/// through only on clean not-found outcomes while failing closed immediately on
/// any security, format, size, redirect or timeout error.
/// </summary>
public sealed class CompositeAssetProvider : IAssetProvider, IDisposable
{
    private readonly IReadOnlyList<IAssetProvider> _providers;
    private readonly bool _disposeProviders;
    private bool _disposed;

    /// <summary>Initializes a composite asset provider from an ordered list of providers.</summary>
    /// <param name="providers">Ordered asset providers to consult.</param>
    /// <param name="disposeProviders">Whether disposing this instance also disposes child <see cref="IDisposable"/> providers.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="providers"/> is <c>null</c>.</exception>
    public CompositeAssetProvider(IReadOnlyList<IAssetProvider> providers, bool disposeProviders = false)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = providers;
        _disposeProviders = disposeProviders;
    }

    /// <inheritdoc />
    public async ValueTask<Result<AssetContent>> GetAsync(
        AssetIdentifier identifier,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_providers.Count == 0)
        {
            return Result.Fail<AssetContent>(new ReportError(
                PipelineStage.Assets,
                ReportErrorCodes.AssetNoProviders,
                "No asset providers are configured."));
        }

        Result<AssetContent>? lastNotFound = null;

        foreach (var provider in _providers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await provider.GetAsync(identifier, cancellationToken).ConfigureAwait(false);
            if (result.IsSuccess)
            {
                return result;
            }

            // A provider may return more than one error. Falling through is safe only when every
            // typed error is a clean not-found result; otherwise a later provider could hide a
            // security, policy, size, format or timeout failure.
            if (result.Errors.All(error => error is ReportError reportError
                    && (string.Equals(reportError.Code, ReportErrorCodes.AssetNotFound, StringComparison.Ordinal)
                        || string.Equals(reportError.Code, ReportErrorCodes.AssetRemoteNotFound, StringComparison.Ordinal))))
            {
                lastNotFound = result;
                continue;
            }

            return result;
        }

        return lastNotFound ?? Result.Fail<AssetContent>(new ReportError(
            PipelineStage.Assets,
            ReportErrorCodes.AssetNotFound,
            "Asset not found in any configured provider.",
            new Dictionary<string, string> { ["assetId"] = identifier.Value }));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_disposed)
        {
            if (_disposeProviders)
            {
                foreach (var provider in _providers)
                {
                    if (provider is IDisposable disposable)
                    {
                        disposable.Dispose();
                    }
                }
            }

            _disposed = true;
        }
    }
}
