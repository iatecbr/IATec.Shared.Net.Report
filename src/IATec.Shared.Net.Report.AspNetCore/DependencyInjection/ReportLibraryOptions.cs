namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using System.Globalization;
using IATec.Shared.Net.Report.Core.Assets;

/// <summary>
/// Configuration options for the report library for ASP.NET Core. Validated at
/// startup before accepting requests.
/// </summary>
public sealed class ReportLibraryOptions
{
    /// <summary>Cultures supported by localization.</summary>
    public IReadOnlyList<CultureInfo> SupportedCultures { get; set; } = [];

    /// <summary>Default culture applied when the request does not provide a supported culture.</summary>
    public CultureInfo? DefaultCulture { get; set; }

    /// <summary>Fallback culture used when a key does not exist in the selected culture.</summary>
    public CultureInfo? FallbackCulture { get; set; }

    /// <summary>Localization catalogs per culture (culture name -> key -> text).</summary>
    public IReadOnlyDictionary<string, IReadOnlyDictionary<Abstractions.Models.LocalizationKey, string>> Catalogs { get; set; }
        = new Dictionary<string, IReadOnlyDictionary<Abstractions.Models.LocalizationKey, string>>(StringComparer.Ordinal);

    /// <summary>Asset policy (local roots, formats, limits and remote policy).</summary>
    public AssetPolicyOptions AssetPolicy { get; set; } = new();
}
