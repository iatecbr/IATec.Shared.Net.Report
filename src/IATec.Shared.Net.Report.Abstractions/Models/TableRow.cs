namespace IATec.Shared.Net.Report.Abstractions.Models;


/// <summary>
/// A table row of rich <see cref="TableCell"/>s. Convenience constructors accept
/// plain <see cref="LocalizedText"/> cells for the common case.
/// </summary>
/// <param name="Cells">The row cells, in column order.</param>
/// <param name="Emphasize">When true, the renderer emphasizes the whole row (e.g. totals).</param>
public sealed record TableRow(IReadOnlyList<TableCell> Cells, bool Emphasize = false)
{
    /// <summary>Creates a row from plain localized-text cells.</summary>
    /// <param name="cells">The cells, in column order.</param>
    public TableRow(params LocalizedText[] cells)
        : this(cells.Select(c => new TableCell(c)).ToArray())
    {
    }

    /// <summary>Creates a row from a sequence of localized-text cells.</summary>
    /// <param name="cells">The cells, in column order.</param>
    public TableRow(IEnumerable<LocalizedText> cells)
        : this(cells.Select(c => new TableCell(c)).ToArray())
    {
    }
}
