namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Resolved table column with localized header text.</summary>
/// <param name="Header">Resolved header text.</param>
/// <param name="Alignment">Column horizontal alignment.</param>
/// <param name="Width">Optional typed column width; when <c>null</c>, defaults to relative weight 1.</param>
public sealed record ResolvedTableColumn(
    string Header,
    TableColumnAlignment Alignment,
    TableColumnWidth? Width) : ResolvedBlock;
