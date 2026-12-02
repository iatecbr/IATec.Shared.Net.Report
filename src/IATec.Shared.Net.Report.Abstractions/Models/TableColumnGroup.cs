namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// A grouped header that spans several columns, rendered as an extra header row
/// above the column headers (e.g. "Quarters" over Q1..Q4).
/// </summary>
/// <param name="Header">The group header text.</param>
/// <param name="ColumnSpan">How many consecutive columns the group covers (>= 1).</param>
/// <param name="Alignment">Alignment of the group header.</param>
public sealed record TableColumnGroup(
    LocalizedText Header,
    int ColumnSpan,
    TableColumnAlignment Alignment = TableColumnAlignment.Center);
