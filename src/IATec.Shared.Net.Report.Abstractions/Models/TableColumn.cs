namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Defines a column within a <see cref="TableBlock"/>.
/// </summary>
/// <param name="Header">Header text displayed for the column.</param>
/// <param name="Alignment">Default horizontal alignment for the column header and cells.</param>
/// <param name="Width">Optional typed width; when <c>null</c>, defaults to relative weight 1.</param>
public sealed record TableColumn(
    LocalizedText Header,
    TableColumnAlignment Alignment = TableColumnAlignment.Left,
    TableColumnWidth? Width = null)
{
    /// <summary>Creates a left-aligned table column with default relative width.</summary>
    /// <param name="header">Header text displayed for the column.</param>
    public TableColumn(LocalizedText header)
        : this(header, TableColumnAlignment.Left, null)
    {
    }
}
