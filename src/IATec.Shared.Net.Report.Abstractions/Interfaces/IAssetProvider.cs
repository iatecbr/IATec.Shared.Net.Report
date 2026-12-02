namespace IATec.Shared.Net.Report.Abstractions.Interfaces;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Resolves the content of an asset by identifier. Handleable errors are
/// reported via <see cref="Result{TValue}"/> (without control-flow exceptions).
/// </summary>
public interface IAssetProvider
{
    /// <summary>Resolves the content of the given asset.</summary>
    /// <param name="identifier">Asset identifier.</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>Success with the content, or failure with the asset error.</returns>
    ValueTask<Result<AssetContent>> GetAsync(
        AssetIdentifier identifier,
        CancellationToken cancellationToken = default);
}
