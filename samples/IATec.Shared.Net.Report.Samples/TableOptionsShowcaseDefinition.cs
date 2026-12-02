namespace IATec.Shared.Net.Report.Samples;

using System.Collections.Immutable;
using System.Globalization;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Table options showcase: the same small data set rendered three ways —
/// <see cref="TableColumnWidth.Relative"/> weights,
/// <see cref="TableStripeMode.None"/> and
/// <see cref="TableStripeMode.PerRow"/> — plus a multi-page ledger proving
/// <see cref="TableHeaderRepeat.None"/> (headers intentionally absent after
/// the first page).
/// </summary>
public sealed class TableOptionsShowcaseDefinition : IReportDefinition<TableOptionsShowcaseData>
{
    private static readonly CultureInfo Money = CultureInfo.GetCultureInfo("en-US");

    /// <inheritdoc />
    public Type DataType => typeof(TableOptionsShowcaseData);

    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((TableOptionsShowcaseData)data);

    /// <inheritdoc />
    public ReportDocument Create(TableOptionsShowcaseData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        // Relative weights (1 : 3 : 2) instead of fixed points: the Account
        // column gets half of the available width, whatever the page size.
        var columns = new List<TableColumn>
        {
            new(LocalizedText.FromString("Code"), TableColumnAlignment.Left, TableColumnWidth.Relative(1)),
            new(LocalizedText.FromString("Account"), TableColumnAlignment.Left, TableColumnWidth.Relative(3)),
            new(LocalizedText.FromString("Amount"), TableColumnAlignment.Right, TableColumnWidth.Relative(2)),
        };

        var summaryRows = data.SummaryLines.Select(ToRow).ToList();
        var ledgerRows = data.LedgerLines.Select(ToRow).ToList();

        var body = new List<ReportBlock>
        {
            new TextBlock(LocalizedText.FromString(data.Title), TextRole.Title),

            new TextBlock(
                LocalizedText.FromString("Relative widths — TableColumnWidth.Relative(1 / 3 / 2)"),
                TextRole.Heading),
            new TableBlock(columns, summaryRows, new TableOptions()),

            new TextBlock(
                LocalizedText.FromString("StripeMode.None — striping explicitly disabled"),
                TextRole.Heading),
            new TableBlock(columns, summaryRows, new TableOptions(StripeMode: TableStripeMode.None)),

            new TextBlock(
                LocalizedText.FromString("StripeMode.PerRow — alternating physical rows"),
                TextRole.Heading),
            new TableBlock(columns, summaryRows, new TableOptions(StripeMode: TableStripeMode.PerRow)),

            new TextBlock(
                LocalizedText.FromString("HeaderRepeat.None — multi-page table, headers only on page 1"),
                TextRole.Heading),
            new TableBlock(
                columns,
                ledgerRows,
                new TableOptions(HasHeader: true, Bordered: true, HeaderRepeat: TableHeaderRepeat.None)),
            new TextBlock(
                LocalizedText.FromString(
                    "Only the first page shows the column header; later pages continue with data rows."),
                TextRole.Caption),
        };

        return new ReportDocument(
            new DocumentMetadata(data.Title, Author: "IATec.Shared.Net.Report Samples"),
            body,
            ImmutableHashSet<LocalizationKey>.Empty,
            ImmutableHashSet<AssetIdentifier>.Empty);
    }

    private static TableRow ToRow((string Code, string Account, decimal Amount) line) =>
        new(
        [
            TableCell.FromString(line.Code),
            TableCell.FromString(line.Account),
            TableCell.FromString(line.Amount.ToString("N2", Money)),
        ]);
}
