namespace IATec.Shared.Net.Report.Core.Validation;

using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Validates the logical table grid right after the definition produced it, before any
/// localization or asset work.
/// The algorithm mirrors explicit 1-based cell placement and rejects invalid
/// widths, groups, spans or grid collisions as a typed <see cref="ReportError"/>.
/// </summary>
internal static class TableLayoutValidator
{
    /// <summary>Validates columns, typed widths, grouped headers and every body-cell span.</summary>
    public static ReportError? Validate(TableBlock table)
    {
        var columnCount = table.Columns.Count;
        if (columnCount == 0)
        {
            return Error(ReportErrorCodes.TableNoColumns, "A table must define at least one column.");
        }

        for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            var width = table.Columns[columnIndex].Width;
            if (width is { } w)
            {
                if (!Enum.IsDefined(w.Mode) || !float.IsFinite(w.Value) || w.Value <= 0f)
                {
                    return Error(
                        ReportErrorCodes.TableColumnWidthInvalid,
                        $"Table column {columnIndex + 1} width must use a valid mode and a finite value greater than zero.");
                }
            }
        }

        if (table.ColumnGroups is { Count: > 0 })
        {
            // Sum as long so pathological spans (e.g. int.MaxValue) cannot throw OverflowException
            // outside the pipeline's error handling; the typed error below is returned instead.
            var groupSpan = table.ColumnGroups.Sum(group => (long)group.ColumnSpan);
            if (table.ColumnGroups.Any(group => group.ColumnSpan < 1) || groupSpan != columnCount)
            {
                return Error(
                    ReportErrorCodes.TableColumnGroupsInvalid,
                    $"Table column groups must cover exactly {columnCount} columns (got {groupSpan}).");
            }
        }

        var occupancy = new RowSpanTracker(columnCount);
        for (var rowIndex = 0; rowIndex < table.Rows.Count; rowIndex++)
        {
            var column = 1;
            foreach (var cell in table.Rows[rowIndex].Cells)
            {
                if (cell.ColumnSpan < 1 || cell.RowSpan < 1)
                {
                    return Error(
                        ReportErrorCodes.TableCellSpanInvalid,
                        "Table cell ColumnSpan and RowSpan must be greater than or equal to 1.");
                }
                // Compare against the remaining rows instead of rowIndex + cell.RowSpan, which
                // overflows for spans such as int.MaxValue and would let the cell reach rendering.
                if (cell.RowSpan > table.Rows.Count - rowIndex)
                {
                    return Error(
                        ReportErrorCodes.TableRowSpanOverflow,
                        $"A table cell at row {rowIndex + 1} spans beyond the final body row.");
                }
                column = occupancy.NextFreeColumn(column);
                if (!occupancy.IsRangeFree(column, cell.ColumnSpan))
                {
                    return Error(
                        ReportErrorCodes.TableCellSpanCollision,
                        $"A table cell at row {rowIndex + 1}, column {column} overlaps another cell or exceeds the {columnCount}-column grid.");
                }
                if (cell.RowSpan > 1)
                {
                    occupancy.Reserve(column, cell.ColumnSpan, cell.RowSpan);
                }
                column += cell.ColumnSpan;
            }
            occupancy.AdvanceRow();
        }
        return null;
    }
    private static ReportError Error(string code, string message) =>
        new(PipelineStage.Definition, code, message);
}
