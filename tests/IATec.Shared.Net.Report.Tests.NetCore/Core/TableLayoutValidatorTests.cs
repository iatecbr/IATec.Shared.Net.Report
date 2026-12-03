namespace IATec.Shared.Net.Report.Tests.NetCore.Core;

using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Core.Validation;

public sealed class TableLayoutValidatorTests
{
    [Fact]
    public void ValidRowSpanAndColumnSpanShouldPass()
    {
        var table = Table(
            rows:
            [
                Row(Cell("Team", rowSpan: 2), Cell("A"), Cell("B")),
                Row(Cell("C"), Cell("D")),
                Row(Cell("Note", columnSpan: 3)),
            ],
            columnCount: 3);

        Assert.Null(TableLayoutValidator.Validate(table));
    }

    [Fact]
    public void RowSpanPastFinalRowShouldFail()
    {
        var table = Table([Row(Cell("Team", rowSpan: 2), Cell("A"))], columnCount: 2);

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.row_span_overflow", error.Code);
    }

    [Fact]
    public void ColumnSpanCrossingReservedColumnShouldFail()
    {
        var table = Table(
            rows:
            [
                Row(Cell("Reserved", rowSpan: 2), Cell("A"), Cell("B")),
                Row(Cell("Overlaps", columnSpan: 3)),
            ],
            columnCount: 3);

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.cell_span_collision", error.Code);
    }

    [Fact]
    public void GroupSpansMustCoverAllColumns()
    {
        var table = Table([Row(Cell("A"), Cell("B"), Cell("C"))], columnCount: 3) with
        {
            ColumnGroups = [new TableColumnGroup(LocalizedText.FromString("Only two"), 2, TableColumnAlignment.Center)],
        };

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.column_groups_invalid", error.Code);
    }

    [Fact]
    public void GroupSpansSummingBeyondIntRangeShouldReturnTypedError()
    {
        // Enumerable.Sum over int would throw OverflowException outside the pipeline's error
        // handling; the validator must return its typed error instead.
        var table = Table([Row(Cell("A"), Cell("B"))], columnCount: 2) with
        {
            ColumnGroups =
            [
                new TableColumnGroup(LocalizedText.FromString("Huge"), int.MaxValue, TableColumnAlignment.Center),
                new TableColumnGroup(LocalizedText.FromString("One"), 1, TableColumnAlignment.Center),
            ],
        };

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.column_groups_invalid", error.Code);
    }

    [Fact]
    public void RowSpanArithmeticBeyondIntRangeShouldReturnTypedError()
    {
        // rowIndex + RowSpan would overflow, pass the guard and reach rendering; the validator
        // must return the typed overflow error instead.
        var table = Table(
            [
                Row(Cell("A"), Cell("B")),
                Row(Cell("Huge", rowSpan: int.MaxValue)),
            ],
            columnCount: 2);

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.row_span_overflow", error.Code);
    }

    [Fact]
    public void TableMustContainAtLeastOneColumn()
    {
        var table = new TableBlock([], [], new TableOptions());

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.no_columns", error.Code);
    }

    [Theory]
    [InlineData(0f, TableColumnWidthMode.Constant)]
    [InlineData(-10f, TableColumnWidthMode.Constant)]
    [InlineData(0f, TableColumnWidthMode.Relative)]
    [InlineData(float.NaN, TableColumnWidthMode.Relative)]
    [InlineData(float.PositiveInfinity, TableColumnWidthMode.Constant)]
    public void InvalidTypedColumnWidthShouldFail(float value, TableColumnWidthMode mode)
    {
        var table = new TableBlock(
            [new TableColumn(LocalizedText.FromString("C1"), TableColumnAlignment.Left, new TableColumnWidth(value, mode))],
            [Row(Cell("A"))],
            new TableOptions());

        var error = TableLayoutValidator.Validate(table);

        Assert.NotNull(error);
        Assert.Equal("table.column_width_invalid", error.Code);
    }

    [Fact]
    public void ValidConstantAndRelativeTypedColumnWidthsShouldPass()
    {
        var table = new TableBlock(
            [
                new TableColumn(LocalizedText.FromString("C1"), TableColumnAlignment.Left, TableColumnWidth.Constant(80)),
                new TableColumn(LocalizedText.FromString("C2"), TableColumnAlignment.Right, TableColumnWidth.Relative(2)),
            ],
            [Row(Cell("A"), Cell("B"))],
            new TableOptions());

        Assert.Null(TableLayoutValidator.Validate(table));
    }

    private static TableBlock Table(IReadOnlyList<TableRow> rows, int columnCount) =>
        new(
            Enumerable.Range(1, columnCount)
                .Select(index => new TableColumn(LocalizedText.FromString($"C{index}"), TableColumnAlignment.Left, null))
                .ToArray(),
            rows,
            new TableOptions());

    private static TableRow Row(params TableCell[] cells) => new(cells, Emphasize: false);

    private static TableCell Cell(string text, int columnSpan = 1, int rowSpan = 1) =>
        new(LocalizedText.FromString(text), Alignment: null, Emphasize: false, columnSpan, rowSpan);
}
