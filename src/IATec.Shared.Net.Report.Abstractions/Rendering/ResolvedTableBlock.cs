namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Resolved table block (headers and cells already localized).</summary>
/// <param name="Columns">Resolved columns.</param>
/// <param name="Rows">Resolved rows.</param>
/// <param name="Options">Table options (includes striping).</param>
/// <param name="ColumnGroups">Optional resolved grouped-header row.</param>
public sealed record ResolvedTableBlock(
    IReadOnlyList<ResolvedTableColumn> Columns,
    IReadOnlyList<ResolvedTableRow> Rows,
    TableOptions Options,
    IReadOnlyList<ResolvedTableColumnGroup>? ColumnGroups = null) : ResolvedBlock;
