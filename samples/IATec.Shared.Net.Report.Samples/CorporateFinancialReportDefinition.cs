namespace IATec.Shared.Net.Report.Samples;

using System.Collections.Immutable;
using System.Globalization;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Corporate financial report combining a branded SVG logo, executive summary,
/// an 11-column statement with grouped/repeated headers, business-area RowSpan,
/// note ColumnSpan, subtotals, budget variance, a vector performance chart and
/// a KPI table.
/// </summary>
public sealed class CorporateFinancialReportDefinition : IReportDefinition<CorporateFinancialReportData>
{
    private static readonly CultureInfo NumberCulture = CultureInfo.GetCultureInfo("en-US");

    /// <inheritdoc />
    public Type DataType => typeof(CorporateFinancialReportData);

    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((CorporateFinancialReportData)data);

    /// <inheritdoc />
    public ReportDocument Create(CorporateFinancialReportData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var logo = AssetIdentifier.Create(data.LogoAsset);
        var chart = AssetIdentifier.Create(data.PerformanceChartAsset);

        var body = new List<ReportBlock>
        {
            new StackBlock(
            [
                new TextBlock(LocalizedText.FromString(data.ReportTitle), TextRole.Title),
                new TextBlock(LocalizedText.FromString($"{data.CompanyName} · {data.Period}"), TextRole.Subtitle),
                new TextBlock(LocalizedText.FromString("CONFIDENTIAL — Internal management use only"), TextRole.Caption),
            ], SpacingToken.Small),

            new ImageBlock(logo, ImageFit.Contain, OptionalSize.Points(width: 220, height: 60)),
            new TextBlock(LocalizedText.FromString("Executive summary"), TextRole.Heading),
            new TextBlock(
                LocalizedText.FromString(
                    "Revenue closed above plan, with margin expansion driven by services mix and disciplined operating expenses. " +
                    "The statement below compares the prior year, budget and quarterly actuals; amounts are shown in USD millions."),
                TextRole.Body),

            BuildFinancialStatement(data.Lines),

            new PageBreakBlock(),
            new TextBlock(LocalizedText.FromString("Performance overview"), TextRole.Heading),
            new ImageBlock(chart, ImageFit.Contain, OptionalSize.Points(width: 780, height: 340)),
            BuildKpiTable(data.Lines),
            new TextBlock(LocalizedText.FromString("Management notes"), TextRole.Heading),
            new TextBlock(
                LocalizedText.FromString(
                    "Figures are unaudited management estimates. Budget variance is calculated as FY 2026 actual less FY 2026 budget. " +
                    "Parentheses denote negative values. Detailed assumptions and source-system reconciliations are retained by Finance."),
                TextRole.Body),
        };

        return new ReportDocument(
            new DocumentMetadata(
                data.ReportTitle,
                Author: data.PreparedBy,
                Subject: $"Corporate financial performance — {data.Period}",
                Keywords: "financial report, budget, actual, variance, corporate",
                Producer: "IATec.Shared.Net.Report",
                Creator: "IATec.Shared.Net.Report.Samples",
                CreationDate: new DateTimeOffset(2026, 12, 31, 18, 0, 0, TimeSpan.Zero),
                ModificationDate: new DateTimeOffset(2027, 1, 10, 12, 0, 0, TimeSpan.Zero)),
            body,
            ImmutableHashSet<LocalizationKey>.Empty,
            [logo, chart]);
    }

    private static TableBlock BuildFinancialStatement(IReadOnlyList<CorporateFinancialLine> lines)
    {
        var columns = new List<TableColumn>
        {
            new(LocalizedText.FromString("Business area"), TableColumnAlignment.Left, TableColumnWidth.Constant(110)),
            new(LocalizedText.FromString("Account"), TableColumnAlignment.Left),
            new(LocalizedText.FromString("FY 2025"), TableColumnAlignment.Right, TableColumnWidth.Constant(72)),
            new(LocalizedText.FromString("Budget"), TableColumnAlignment.Right, TableColumnWidth.Constant(72)),
            new(LocalizedText.FromString("Q1"), TableColumnAlignment.Right, TableColumnWidth.Constant(60)),
            new(LocalizedText.FromString("Q2"), TableColumnAlignment.Right, TableColumnWidth.Constant(60)),
            new(LocalizedText.FromString("Q3"), TableColumnAlignment.Right, TableColumnWidth.Constant(60)),
            new(LocalizedText.FromString("Q4"), TableColumnAlignment.Right, TableColumnWidth.Constant(60)),
            new(LocalizedText.FromString("FY 2026"), TableColumnAlignment.Right, TableColumnWidth.Constant(72)),
            new(LocalizedText.FromString("vs Budget"), TableColumnAlignment.Right, TableColumnWidth.Constant(76)),
            new(LocalizedText.FromString("Var %"), TableColumnAlignment.Right, TableColumnWidth.Constant(55)),
        };

        var groups = new List<TableColumnGroup>
        {
            new(LocalizedText.Empty, 2),
            new(LocalizedText.FromString("Prior / Plan"), 2),
            new(LocalizedText.FromString("2026 Quarterly Performance"), 4),
            new(LocalizedText.FromString("Full-Year Performance"), 3),
        };

        var rows = new List<TableRow>();
        var index = 0;

        while (index < lines.Count)
        {
            var businessArea = lines[index].BusinessArea;
            var groupSize = 0;
            while (index + groupSize < lines.Count && lines[index + groupSize].BusinessArea == businessArea)
            {
                groupSize++;
            }

            for (var offset = 0; offset < groupSize; offset++)
            {
                var line = lines[index + offset];
                var cells = new List<TableCell>();

                if (offset == 0)
                {
                    cells.Add(new TableCell(
                        LocalizedText.FromString(businessArea),
                        Alignment: TableColumnAlignment.Center,
                        Emphasize: true,
                        RowSpan: groupSize));
                }

                cells.Add(TableCell.FromString(line.Account));
                cells.Add(TableCell.FromString(Amount(line.PriorYearActual)));
                cells.Add(TableCell.FromString(Amount(line.CurrentYearBudget)));
                cells.Add(TableCell.FromString(Amount(line.Q1)));
                cells.Add(TableCell.FromString(Amount(line.Q2)));
                cells.Add(TableCell.FromString(Amount(line.Q3)));
                cells.Add(TableCell.FromString(Amount(line.Q4)));
                cells.Add(TableCell.FromString(Amount(line.CurrentYearActual)));
                cells.Add(new TableCell(
                    LocalizedText.FromString(Amount(line.BudgetVariance)),
                    Emphasize: line.IsSubtotal));
                cells.Add(new TableCell(
                    LocalizedText.FromString(Percent(line.BudgetVarianceRatio)),
                    Emphasize: line.IsSubtotal));

                rows.Add(new TableRow(cells, Emphasize: line.IsSubtotal));
            }

            index += groupSize;
        }

        // Grand total row: makes the full-year identity explicit for the final
        // result — FY 2026 net income equals the sum of its four quarters.
        // Columns that are not part of this identity (prior year, budget,
        // variance) are left blank so the row never implies a column total that
        // would be meaningless in an income statement.
        var netIncome = FindSubtotal(lines, "Net income");
        rows.Add(new TableRow(
        [
            new TableCell(
                LocalizedText.FromString("Full-year total (net income) = Q1 + Q2 + Q3 + Q4"),
                Alignment: TableColumnAlignment.Right,
                Emphasize: true,
                ColumnSpan: 4),
            TableCell.FromString(Amount(netIncome.Q1)),
            TableCell.FromString(Amount(netIncome.Q2)),
            TableCell.FromString(Amount(netIncome.Q3)),
            TableCell.FromString(Amount(netIncome.Q4)),
            new TableCell(LocalizedText.FromString(Amount(netIncome.CurrentYearActual)), Emphasize: true),
            new TableCell(LocalizedText.Empty),
            new TableCell(LocalizedText.Empty),
        ],
        Emphasize: true));

        rows.Add(new TableRow(
        [
            new TableCell(
                LocalizedText.FromString("Note: FY 2026 actual comprises Q1–Q4; variance equals actual less budget."),
                Emphasize: true,
                ColumnSpan: 11),
        ]));

        return new TableBlock(
            columns,
            rows,
            new TableOptions(
                HasHeader: true,
                Bordered: true,
                HeaderRepeat: TableHeaderRepeat.AllPages,
                // Per-group striping: each business area (the RowSpan column)
                // shades as one block, so there is no gap next to the spanning
                // cell. Subtotal rows get their own highlight on top of this.
                StripeMode: TableStripeMode.PerRowSpanGroup),
            groups);
    }

    private static TableBlock BuildKpiTable(IReadOnlyList<CorporateFinancialLine> lines)
    {
        var revenue = FindSubtotal(lines, "Total revenue");
        var grossProfit = FindSubtotal(lines, "Gross profit");
        var operatingIncome = FindSubtotal(lines, "Operating income");
        var netIncome = FindSubtotal(lines, "Net income");
        var ebitda = operatingIncome.CurrentYearActual + 11.6m;
        var priorEbitda = operatingIncome.PriorYearActual + 12.0m;

        var columns = new List<TableColumn>
        {
            new(LocalizedText.FromString("KPI"), TableColumnAlignment.Left),
            new(LocalizedText.FromString("FY 2025"), TableColumnAlignment.Right, TableColumnWidth.Constant(110)),
            new(LocalizedText.FromString("FY 2026"), TableColumnAlignment.Right, TableColumnWidth.Constant(110)),
            new(LocalizedText.FromString("Change"), TableColumnAlignment.Right, TableColumnWidth.Constant(100)),
        };

        var rows = new List<TableRow>
        {
            KpiRow("Revenue", revenue.PriorYearActual, revenue.CurrentYearActual),
            KpiRow("Gross profit", grossProfit.PriorYearActual, grossProfit.CurrentYearActual),
            KpiRow("EBITDA", priorEbitda, ebitda, emphasize: true),
            KpiPercentRow("EBITDA margin", priorEbitda / revenue.PriorYearActual, ebitda / revenue.CurrentYearActual),
            KpiRow("Net income", netIncome.PriorYearActual, netIncome.CurrentYearActual, emphasize: true),
        };

        return new TableBlock(
            columns,
            rows,
            new TableOptions(HasHeader: true, Bordered: true, HeaderRepeat: TableHeaderRepeat.FirstPage));
    }

    private static TableRow KpiRow(string label, decimal prior, decimal current, bool emphasize = false) =>
        new(
        [
            TableCell.FromString(label),
            TableCell.FromString(Amount(prior)),
            TableCell.FromString(Amount(current)),
            TableCell.FromString(Percent(prior == 0 ? 0 : (current - prior) / Math.Abs(prior))),
        ],
        Emphasize: emphasize);

    private static TableRow KpiPercentRow(string label, decimal prior, decimal current) =>
        new(
        [
            TableCell.FromString(label),
            TableCell.FromString(Percent(prior)),
            TableCell.FromString(Percent(current)),
            TableCell.FromString(Percent(current - prior)),
        ]);

    private static CorporateFinancialLine FindSubtotal(
        IEnumerable<CorporateFinancialLine> lines,
        string account) =>
        lines.Single(line => string.Equals(line.Account, account, StringComparison.Ordinal));

    private static string Amount(decimal value) => value < 0
        ? $"({Math.Abs(value).ToString("N1", NumberCulture)})"
        : value.ToString("N1", NumberCulture);

    private static string Percent(decimal value) => value.ToString("P1", NumberCulture);
}
