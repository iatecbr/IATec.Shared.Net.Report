namespace IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.Core.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using System.Collections.Immutable;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Fail-closed HTTP/HTTPS asset provider that combines logical asset identifiers
/// with configured trusted bases, validates scheme/host/user-info on every hop,
/// enforces a maximum of 5 redirects, applies an independent request timeout and
/// bounds downloads to <c>min(MaxDownloadBytes, 10 MiB)</c>.
/// </summary>
public sealed class RemoteAssetProvider : IAssetProvider, IDisposable
{
    private const int MaxRedirects = 5;

    private readonly AssetPolicyOptions _policy;
    private readonly ILogger _logger;
    private readonly ImmutableDictionary<string, RemoteAssetBase> _bases;
    private readonly HttpClient _httpClient;
    private readonly bool _disposeHttpClient;
    private readonly bool _networkAddressPolicyEnforced;
    
    private bool _disposed;

    /// <summary>
    /// Initializes a remote asset provider with the built-in guarded transport
    /// (<see cref="RemoteAssetHttpClientFactory"/>): automatic redirects and proxies are disabled and the
    /// address actually connected to is checked against <see cref="RemoteNetworkPolicy"/>.
    /// </summary>
    /// <param name="policy">Asset policy governing remote allowlists, timeout and size caps.</param>
    /// <param name="logger">Optional logger for diagnostics that are not exposed in returned errors.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="policy"/> is <c>null</c>.</exception>
    /// <exception cref="PlatformNotSupportedException">Thrown on .NET Framework when private addresses are disallowed, because that runtime cannot verify the connected address.</exception>
    public RemoteAssetProvider(AssetPolicyOptions policy, ILogger<RemoteAssetProvider>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(policy);
        _logger = (ILogger?)logger ?? NullLogger.Instance;
        _policy = policy;
        _bases = CreateBases(policy);
        _httpClient = RemoteAssetTransport.Create(policy.Remote);
        _disposeHttpClient = true;
        _networkAddressPolicyEnforced = true;
    }

    /// <summary>Initializes a new remote asset provider using an existing <see cref="HttpClient"/>.</summary>
    /// <remarks>
    /// The provider cannot verify which addresses a caller-supplied client connects to. When
    /// <see cref="RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses"/> is <c>false</c> every request fails with
    /// <see cref="ReportErrorCodes.AssetRemoteNetworkProtectionUnavailable"/>; use the other constructor instead.
    /// </remarks>
    /// <param name="policy">Asset policy governing remote allowlists, timeout and size caps.</param>
    /// <param name="httpClient">HTTP client configured with automatic redirects disabled.</param>
    /// <param name="disposeHttpClient">Whether disposing this provider also disposes <paramref name="httpClient"/>.</param>
    /// <param name="logger">Optional logger for diagnostics that are not exposed in returned errors.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="policy"/> or <paramref name="httpClient"/> is <c>null</c>.</exception>
    public RemoteAssetProvider(
        AssetPolicyOptions policy,
        HttpClient httpClient,
        bool disposeHttpClient = true,
        ILogger<RemoteAssetProvider>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(policy);
        _logger = (ILogger?)logger ?? NullLogger.Instance;
        ArgumentNullException.ThrowIfNull(httpClient);

        _policy = policy;
        _httpClient = httpClient;
        _disposeHttpClient = disposeHttpClient;
        _networkAddressPolicyEnforced = false;
        _bases = CreateBases(policy);
    }

    private static ImmutableDictionary<string, RemoteAssetBase> CreateBases(AssetPolicyOptions policy) =>
        policy.Remote.Bases
            .Where(b => b.BaseUrl is { IsAbsoluteUri: true })
            .ToImmutableDictionary(b => b.BaseUrl.OriginalString, b => b, StringComparer.Ordinal);

    /// <inheritdoc />
    public async ValueTask<Result<AssetContent>> GetAsync(
        AssetIdentifier identifier,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!AssetIdentifier.TryCreate(identifier.Value, out _, out var idError))
        {
            return Fail(
                idError?.Code ?? ReportErrorCodes.AssetIdentifierInvalid,
                idError?.Message ?? "Asset identifier is invalid.");
        }

        if (!_policy.Remote.Enabled)
        {
            return Fail(ReportErrorCodes.AssetRemoteDisabled, "Remote assets are disabled.");
        }

        if (!_policy.Remote.AllowPrivateNetworkAddresses && !_networkAddressPolicyEnforced)
        {
            return Fail(
                ReportErrorCodes.AssetRemoteNetworkProtectionUnavailable,
                "Remote asset transport cannot verify the connected network address.");
        }

        if (_bases.Count == 0)
        {
            return Fail(ReportErrorCodes.AssetRemoteNoBases, "No remote asset bases configured.");
        }

        foreach (var baseEntry in _bases)
        {
            var baseUrl = baseEntry.Value.BaseUrl.OriginalString.TrimEnd('/');
            var relativePath = identifier.Value.TrimStart('/');
            var requestUrl = $"{baseUrl}/{relativePath}";

            if (!Uri.TryCreate(requestUrl, UriKind.Absolute, out var uri)
                || !string.IsNullOrEmpty(uri.UserInfo)
                || !IsAllowedScheme(uri.Scheme)
                || !IsAllowedHost(uri.Host))
            {
                continue;
            }

            try
            {
                var result = await DownloadWithRedirectsAsync(identifier, uri, cancellationToken).ConfigureAwait(false);
                if (result.IsSuccess)
                {
                    return result;
                }

                // Only a clean 404 falls through to the next configured base; security,
                // redirect, timeout, size and format failures fail closed immediately.
                var errorCode = result.Errors.OfType<ReportError>().FirstOrDefault()?.Code;
                if (!string.Equals(errorCode, ReportErrorCodes.AssetRemoteNotFound, StringComparison.Ordinal))
                {
                    return result;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                CoreLog.RemoteTimeout(_logger, identifier.Value, uri.Host);
                return Fail(
                    ReportErrorCodes.AssetTimeout,
                    "Remote asset request timed out.",
                    new Dictionary<string, string> { ["assetId"] = identifier.Value, ["host"] = uri.Host });
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                CoreLog.RemoteDownloadFailed(_logger, ex, identifier.Value, uri.Host);
                return Fail(
                    ReportErrorCodes.AssetRemoteDownloadFailed,
                    "Failed to download remote asset.",
                    new Dictionary<string, string> { ["assetId"] = identifier.Value, ["host"] = uri.Host });
            }
        }

        return Fail(
            ReportErrorCodes.AssetRemoteNotFound,
            "Asset not found in any remote base.",
            new Dictionary<string, string> { ["assetId"] = identifier.Value });
    }

    private async Task<Result<AssetContent>> DownloadWithRedirectsAsync(
        AssetIdentifier identifier,
        Uri initialUri,
        CancellationToken cancellationToken)
    {
        var redirectCount = 0;
        var currentUri = initialUri;

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_policy.Remote.Timeout);

        while (redirectCount <= MaxRedirects)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, currentUri);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
            Http2Preference.Apply(request);

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);

            if (response.IsSuccessStatusCode)
            {
                return await ProcessResponseAsync(identifier, response, cts.Token).ConfigureAwait(false);
            }

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return Fail(
                    ReportErrorCodes.AssetRemoteNotFound,
                    "Remote asset not found.",
                    new Dictionary<string, string> { ["assetId"] = identifier.Value, ["host"] = currentUri.Host });
            }

            if ((int)response.StatusCode >= 300 && (int)response.StatusCode < 400)
            {
                if (redirectCount >= MaxRedirects)
                {
                    return Fail(
                        ReportErrorCodes.AssetRedirectLimit,
                        "Too many redirects (maximum 5).",
                        new Dictionary<string, string> { ["assetId"] = identifier.Value, ["host"] = currentUri.Host });
                }

                var location = response.Headers.Location;
                if (location is null)
                {
                    return Fail(
                        ReportErrorCodes.AssetRedirectInvalid,
                        "Redirect response did not include a Location header.",
                        new Dictionary<string, string> { ["assetId"] = identifier.Value, ["host"] = currentUri.Host });
                }

                currentUri = location.IsAbsoluteUri ? location : new Uri(currentUri, location);

                if (!string.IsNullOrEmpty(currentUri.UserInfo)
                    || !IsAllowedScheme(currentUri.Scheme)
                    || !IsAllowedHost(currentUri.Host))
                {
                    return Fail(
                        ReportErrorCodes.AssetRedirectNotAllowed,
                        "Redirect to unauthorized scheme, host or URI containing credentials.",
                        new Dictionary<string, string>
                        {
                            ["assetId"] = identifier.Value,
                            ["host"] = currentUri.Host,
                            ["scheme"] = currentUri.Scheme,
                        });
                }

                redirectCount++;
                continue;
            }

            return Fail(
                ReportErrorCodes.AssetRemoteHttpError,
                $"Remote asset request failed with status {(int)response.StatusCode}.",
                new Dictionary<string, string>
                {
                    ["assetId"] = identifier.Value,
                    ["status"] = ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture),
                    ["host"] = currentUri.Host,
                });
        }

        return Fail(
            ReportErrorCodes.AssetRedirectLimit,
            "Too many redirects (maximum 5).",
            new Dictionary<string, string> { ["assetId"] = identifier.Value, ["host"] = initialUri.Host });
    }

    private async Task<Result<AssetContent>> ProcessResponseAsync(
        AssetIdentifier identifier,
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var maxBytes = Math.Min(_policy.Remote.MaxDownloadBytes, AssetPolicyValidator.AbsoluteMaxAssetBytes);
        var contentLength = response.Content.Headers.ContentLength;

        if (contentLength.HasValue && contentLength.Value > maxBytes)
        {
            return TooLarge(identifier, maxBytes);
        }

        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var content = await BoundedStreamReader.ReadAsync(stream, maxBytes, contentLength, cancellationToken).ConfigureAwait(false);
        if (content is null)
        {
            return TooLarge(identifier, maxBytes);
        }
        var bytes = content.Value;
        var format = FileSystemAssetProvider.DetectFormat(bytes.Span);
        var mediaType = FileSystemAssetProvider.GetMediaType(format);

        if (!_policy.AllowedFormats.Contains(format))
        {
            return Fail(
                ReportErrorCodes.AssetFormatNotAllowed,
                $"Asset format '{format}' is not allowed.",
                new Dictionary<string, string> { ["assetId"] = identifier.Value, ["format"] = format.ToString() });
        }

        return Result.Ok(new AssetContent(identifier, format, mediaType, bytes));
    }

    private static Result<AssetContent> TooLarge(AssetIdentifier identifier, long maxBytes) => Fail(
        ReportErrorCodes.AssetTooLarge,
        $"Asset exceeds maximum size of {maxBytes} bytes.",
        new Dictionary<string, string>
        {
            ["assetId"] = identifier.Value,
            ["limit"] = maxBytes.ToString(CultureInfo.InvariantCulture),
        });

    private static Result<AssetContent> Fail(string code, string message) =>
        Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, code, message));

    private static Result<AssetContent> Fail(string code, string message, IReadOnlyDictionary<string, string> details) =>
        Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, code, message, details));

    private bool IsAllowedScheme(string scheme) =>
        _policy.Remote.AllowedSchemes.Contains(scheme, StringComparer.OrdinalIgnoreCase);

    private bool IsAllowedHost(string host) =>
        _policy.Remote.AllowedHosts.Contains(host, StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public void Dispose()
    {
        if (!_disposed)
        {
            if (_disposeHttpClient)
            {
                _httpClient.Dispose();
            }

            _disposed = true;
        }
    }
}
