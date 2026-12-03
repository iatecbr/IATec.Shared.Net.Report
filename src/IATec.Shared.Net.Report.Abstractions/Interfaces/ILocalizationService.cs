namespace IATec.Shared.Net.Report.Abstractions.Interfaces;

using System.Collections.Immutable;
using System.Globalization;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Resolves localization keys in batch for a culture, with fallback.
/// Handleable errors are reported via <see cref="Result{TValue}"/>.
/// </summary>
public interface ILocalizationService
{
    /// <summary>
    /// Resolves the set of keys in the requested culture (or default), with
    /// fallback. Returns success with the value map or failure with
    /// localization errors.
    /// </summary>
    /// <param name="keys">Keys to resolve.</param>
    /// <param name="requestedCulture">Requested culture; if null or unsupported, uses the default.</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>Success with the resolved values, or failure with the errors.</returns>
    ValueTask<Result<ImmutableDictionary<LocalizationKey, string>>> ResolveAsync(
        ImmutableHashSet<LocalizationKey> keys,
        CultureInfo? requestedCulture,
        CancellationToken cancellationToken = default);
}
