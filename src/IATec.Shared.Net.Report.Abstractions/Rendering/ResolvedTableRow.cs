namespace IATec.Shared.Net.Report.Abstractions.Rendering;

/// <summary>Resolved table row.</summary>
/// <param name="Cells">Resolved cells, in column order.</param>
/// <param name="Emphasize">Whether the whole row should be emphasized.</param>
public sealed record ResolvedTableRow(IReadOnlyList<ResolvedTableCell> Cells, bool Emphasize) : ResolvedBlock;
