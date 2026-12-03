namespace IATec.Shared.Net.Report.Core.Localization;

using System.Collections.Immutable;
using System.Globalization;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// In-memory localization service backed by immutable read-only catalogs loaded
/// at startup. Supports explicit supported cultures, a default culture and a
/// fallback culture without depending on the current thread culture.
/// </summary>
public sealed class DictionaryLocalizationService : ILocalizationService
{
    private readonly ImmutableHashSet<string> _supportedCultures;
    private readonly CultureInfo _defaultCulture;
    private readonly CultureInfo _fallbackCulture;
    private readonly ImmutableDictionary<string, ImmutableDictionary<LocalizationKey, string>> _catalogs;

    /// <summary>Initializes a new localization service from immutable configuration snapshots.</summary>
    /// <param name="supportedCultures">Cultures accepted by this localization service.</param>
    /// <param name="defaultCulture">Culture selected when a request does not specify a culture.</param>
    /// <param name="fallbackCulture">Culture consulted when a key is missing in the selected culture.</param>
    /// <param name="catalogs">Translation catalogs keyed by normalized <see cref="CultureInfo.Name"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown when any argument is <c>null</c>.</exception>
    public DictionaryLocalizationService(
        IEnumerable<CultureInfo> supportedCultures,
        CultureInfo defaultCulture,
        CultureInfo fallbackCulture,
        IReadOnlyDictionary<string, IReadOnlyDictionary<LocalizationKey, string>> catalogs)
    {
        ArgumentNullException.ThrowIfNull(supportedCultures);
        ArgumentNullException.ThrowIfNull(defaultCulture);
        ArgumentNullException.ThrowIfNull(fallbackCulture);
        ArgumentNullException.ThrowIfNull(catalogs);

        _supportedCultures = supportedCultures.Select(c => c.Name).ToImmutableHashSet(StringComparer.Ordinal);
        _defaultCulture = defaultCulture;
        _fallbackCulture = fallbackCulture;
        _catalogs = catalogs.ToImmutableDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToImmutableDictionary(),
            StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public ValueTask<Result<ImmutableDictionary<LocalizationKey, string>>> ResolveAsync(
        ImmutableHashSet<LocalizationKey> keys,
        CultureInfo? requestedCulture,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(keys);

        // Resolution is CPU-bound in memory; honor cooperative cancellation up front.
        cancellationToken.ThrowIfCancellationRequested();

        if (requestedCulture is not null && !_supportedCultures.Contains(requestedCulture.Name))
        {
            var cultureError = new ReportError(
                PipelineStage.Localization,
                ReportErrorCodes.LocalizationCultureNotSupported,
                $"Culture '{requestedCulture.Name}' is not registered as a supported culture.",
                new Dictionary<string, string> { ["culture"] = requestedCulture.Name });

            return new ValueTask<Result<ImmutableDictionary<LocalizationKey, string>>>(Result.Fail<ImmutableDictionary<LocalizationKey, string>>(cultureError));
        }

        var cultureName = requestedCulture?.Name ?? _defaultCulture.Name;
        var catalog = GetCatalogOrEmpty(cultureName);
        var fallbackCatalog = GetCatalogOrEmpty(_fallbackCulture.Name);

        var results = ImmutableDictionary.CreateBuilder<LocalizationKey, string>();
        var errors = new List<IError>();

        foreach (var key in keys.OrderBy(k => k.Value, StringComparer.Ordinal))
        {
            if (catalog.TryGetValue(key, out var value))
            {
                results.Add(key, value);
                continue;
            }

            if (!string.Equals(cultureName, _fallbackCulture.Name, StringComparison.Ordinal)
                && fallbackCatalog.TryGetValue(key, out var fallbackValue))
            {
                results.Add(key, fallbackValue);
                continue;
            }

            errors.Add(new ReportError(
                PipelineStage.Localization,
                ReportErrorCodes.LocalizationKeyNotFound,
                $"Localization key '{key.Value}' not found in culture '{cultureName}' or fallback '{_fallbackCulture.Name}'.",
                new Dictionary<string, string>
                {
                    ["key"] = key.Value,
                    ["culture"] = cultureName,
                    ["fallback"] = _fallbackCulture.Name,
                }));
        }

        var result = errors.Count > 0
            ? Result.Fail<ImmutableDictionary<LocalizationKey, string>>(errors)
            : Result.Ok(results.ToImmutable());

        return new ValueTask<Result<ImmutableDictionary<LocalizationKey, string>>>(result);
    }

    private ImmutableDictionary<LocalizationKey, string> GetCatalogOrEmpty(string cultureName) =>
        _catalogs.TryGetValue(cultureName, out var catalog)
            ? catalog
            : ImmutableDictionary<LocalizationKey, string>.Empty;
}
