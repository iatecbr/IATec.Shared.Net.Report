namespace IATec.Shared.Net.Report.QuestPdf.Themes;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Typed report theme: typography per text role, color palette and spacing
/// scale. Does not expose any QuestPDF type.
/// </summary>
public sealed record ReportTheme
{
    /// <summary>Default font family used across the whole document.</summary>
    public required string FontFamily { get; init; }

    /// <summary>Default text color, in hexadecimal ARGB or RGB (e.g. "#1A1A1A").</summary>
    public required string PrimaryTextColor { get; init; }

    /// <summary>Highlight/accent color used in titles and borders.</summary>
    public required string AccentColor { get; init; }

    /// <summary>Color of table lines and borders.</summary>
    public required string BorderColor { get; init; }

    /// <summary>
    /// Background color used to highlight emphasized table rows (e.g. subtotals
    /// and totals). Optional; defaults to a light neutral gray so existing
    /// themes keep working without changes.
    /// </summary>
    public string EmphasisBackgroundColor { get; init; } = "#EEF2F7";

    /// <summary>
    /// Background color used for zebra striping. Optional; defaults to a very
    /// light gray so existing themes keep working without changes.
    /// </summary>
    public string StripeBackgroundColor { get; init; } = "#F2F2F2";

    /// <summary>Page margin on every side, in points.</summary>
    public float PageMargin { get; init; } = 36f;
    /// <summary>Space between the header text and its bottom border, in points.</summary>
    public float HeaderBottomPadding { get; init; } = 8f;
    /// <summary>Vertical padding around the page content, in points.</summary>
    public float ContentVerticalPadding { get; init; } = 12f;
    /// <summary>Vertical spacing between top-level blocks, in points.</summary>
    public float BlockSpacing { get; init; } = 8f;
    /// <summary>Space between the footer top border and the footer text, in points.</summary>
    public float FooterTopPadding { get; init; } = 8f;
    /// <summary>Width reserved for the "page / total" numbering in the footer, in points.</summary>
    public float PageNumberWidth { get; init; } = 120f;
    /// <summary>Vertical padding of table header cells, in points.</summary>
    public float TableHeaderCellVerticalPadding { get; init; } = 4f;
    /// <summary>Vertical padding of table body cells, in points.</summary>
    public float TableBodyCellVerticalPadding { get; init; } = 3f;
    /// <summary>Horizontal padding of every table cell, in points.</summary>
    public float TableCellHorizontalPadding { get; init; } = 6f;
    /// <summary>Font sizes (in points) per text role.</summary>
    public required IReadOnlyDictionary<TextRole, float> FontSizes { get; init; }

    /// <summary>Resolves the font size for a role, falling back to the body size.</summary>
    /// <param name="role">Text role.</param>
    /// <returns>Font size in points.</returns>
    public float FontSizeFor(TextRole role)
    {
        if (FontSizes.TryGetValue(role, out var size))
        {
            return size;
        }

        return FontSizes.TryGetValue(TextRole.Body, out var body) ? body : 11f;
    }
}
