namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// A rich table cell: localizable content plus optional per-cell alignment,
/// emphasis and spanning. Use the simple <see cref="TableRow"/> string/text
/// overloads when you do not need any of these.
/// </summary>
/// <param name="Content">The cell content (may be empty via <see cref="LocalizedText.Empty"/>).</param>
/// <param name="Alignment">Overrides the column alignment for this cell, if set.</param>
/// <param name="Emphasize">When true, the renderer emphasizes the cell (e.g. bold/accent).</param>
/// <param name="ColumnSpan">Number of columns the cell spans (>= 1).</param>
/// <param name="RowSpan">Number of rows the cell spans (>= 1).</param>
public sealed record TableCell(
    LocalizedText Content,
    TableColumnAlignment? Alignment = null,
    bool Emphasize = false,
    int ColumnSpan = 1,
    int RowSpan = 1)
{
    /// <summary>Creates a plain cell from text.</summary>
    /// <param name="text">The cell text (may be empty).</param>
    /// <returns>A cell with default alignment and no span.</returns>
    public static TableCell FromString(string text) => new(LocalizedText.FromString(text));

    /// <summary>An empty cell.</summary>
    public static TableCell Empty { get; } = new(LocalizedText.Empty);
}
