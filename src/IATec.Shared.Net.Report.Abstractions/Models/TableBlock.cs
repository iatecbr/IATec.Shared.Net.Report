namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Table block with columns, rows, options and optional grouped headers.</summary>
/// <param name="Columns">Table columns.</param>
/// <param name="Rows">Table rows.</param>
/// <param name="Options">Table options.</param>
/// <param name="ColumnGroups">
/// Optional grouped-header row drawn above the column headers. When present, the
/// sum of the group spans must equal the number of columns.
/// </param>
public sealed record TableBlock(
    IReadOnlyList<TableColumn> Columns,
    IReadOnlyList<TableRow> Rows,
    TableOptions Options,
    IReadOnlyList<TableColumnGroup>? ColumnGroups = null) : ReportBlock;
