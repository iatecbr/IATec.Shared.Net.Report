namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>A resolved grouped-header cell spanning several columns.</summary>
/// <param name="Header">Resolved group header text.</param>
/// <param name="ColumnSpan">Number of columns the group covers (>= 1).</param>
/// <param name="Alignment">Alignment of the group header.</param>
public sealed record ResolvedTableColumnGroup(
    string Header,
    int ColumnSpan,
    TableColumnAlignment Alignment);
