namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>A resolved table cell: final text plus rendering hints.</summary>
/// <param name="Text">Resolved cell text (may be empty).</param>
/// <param name="Alignment">Per-cell alignment override, if any.</param>
/// <param name="Emphasize">Whether the cell should be emphasized.</param>
/// <param name="ColumnSpan">Number of columns spanned (>= 1).</param>
/// <param name="RowSpan">Number of rows spanned (>= 1).</param>
public sealed record ResolvedTableCell(
    string Text,
    TableColumnAlignment? Alignment,
    bool Emphasize,
    int ColumnSpan,
    int RowSpan);
