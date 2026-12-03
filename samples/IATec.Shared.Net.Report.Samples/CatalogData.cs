namespace IATec.Shared.Net.Report.Samples;

/// <summary>Input data for the catalog sample report.</summary>
/// <param name="Title">Catalog title.</param>
/// <param name="LogoAsset">Relative identifier of the logo asset to embed.</param>
/// <param name="Items">Catalog items (name, price).</param>
public sealed record CatalogData(
    string Title,
    string LogoAsset,
    IReadOnlyList<(string Name, decimal Price)> Items);
