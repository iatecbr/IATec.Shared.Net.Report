namespace IATec.Shared.Net.Report.Samples;
/// <summary>Quarterly revenue of one country, in millions.</summary>
/// <param name="Region">Region the country belongs to.</param>
/// <param name="Country">Country name.</param>
/// <param name="Quarters">Revenue for Q1..Q4.</param>
/// <param name="Plan">Planned yearly revenue.</param>
public sealed record RegionalRevenue(string Region, string Country, IReadOnlyList<decimal> Quarters, decimal Plan)
{
    /// <summary>Yearly revenue.</summary>
    public decimal Total => Quarters.Sum();
}
/// <summary>One indicator of the executive summary.</summary>
/// <param name="Name">Indicator name.</param>
/// <param name="Current">Value this year.</param>
/// <param name="Previous">Value last year.</param>
/// <param name="Target">Yearly target.</param>
/// <param name="Unit">Display unit.</param>
public sealed record OperationsKpi(string Name, decimal Current, decimal Previous, decimal Target, string Unit);
/// <summary>One posting of the ledger appendix.</summary>
/// <param name="Date">Posting date.</param>
/// <param name="Reference">Document reference.</param>
/// <param name="Description">Free-text description.</param>
/// <param name="Debit">Debit amount.</param>
/// <param name="Credit">Credit amount.</param>
public sealed record LedgerEntry(DateOnly Date, string Reference, string Description, decimal Debit, decimal Credit);
/// <summary>Input of the operations report: everything the definition renders.</summary>
/// <param name="Company">Company name.</param>
/// <param name="Year">Reporting year.</param>
/// <param name="Kpis">Executive summary indicators.</param>
/// <param name="Revenue">Revenue per country, grouped by region.</param>
/// <param name="Ledger">Ledger postings of the appendix.</param>
public sealed record OperationsReportData(
    string Company,
    int Year,
    IReadOnlyList<OperationsKpi> Kpis,
    IReadOnlyList<RegionalRevenue> Revenue,
    IReadOnlyList<LedgerEntry> Ledger)
{
    /// <summary>Deterministic sample data (no randomness, so the PDF is reproducible).</summary>
    /// <returns>A fully populated report input.</returns>
    public static OperationsReportData Sample()
    {
        OperationsKpi[] kpis =
        [
            new("Net revenue", 412.6m, 371.2m, 400.0m, "M USD"),
            new("Gross margin", 38.4m, 36.9m, 38.0m, "%"),
            new("Operating income", 71.3m, 58.7m, 65.0m, "M USD"),
            new("Active customers", 18_420m, 16_980m, 19_000m, "units"),
            new("Net promoter score", 47m, 51m, 55m, "pts"),
            new("On-time delivery", 94.2m, 91.8m, 96.0m, "%"),
            new("Headcount", 1_284m, 1_190m, 1_300m, "people"),
            new("Carbon intensity", 12.7m, 14.1m, 12.0m, "t / M USD"),
        ];
        RegionalRevenue[] revenue =
        [
            new("Americas", "Brazil", [21.4m, 23.1m, 24.8m, 28.9m], 95.0m),
            new("Americas", "United States", [38.2m, 40.7m, 42.5m, 47.1m], 160.0m),
            new("Americas", "Mexico", [9.8m, 10.4m, 11.9m, 12.6m], 42.0m),
            new("Europe", "Germany", [17.6m, 18.2m, 17.9m, 21.3m], 72.0m),
            new("Europe", "France", [12.1m, 12.8m, 13.4m, 15.2m], 52.0m),
            new("Europe", "Portugal", [4.9m, 5.3m, 6.1m, 6.8m], 21.0m),
            new("Asia-Pacific", "Japan", [14.4m, 15.0m, 15.9m, 17.8m], 61.0m),
            new("Asia-Pacific", "Australia", [7.7m, 8.1m, 8.6m, 9.9m], 33.0m),
            new("Asia-Pacific", "India", [6.2m, 7.4m, 8.8m, 10.5m], 30.0m),
            new("Africa", "South Africa", [3.1m, 3.3m, 3.8m, 4.4m], 15.0m),
            new("Africa", "Kenya", [1.2m, 1.5m, 1.9m, 2.4m], 6.0m),
            new("Africa", "Egypt", [2.0m, 2.2m, 2.6m, 3.1m], 9.0m),
        ];
        var ledger = new List<LedgerEntry>();
        var start = new DateOnly(2026, 1, 2);
        for (var i = 0; i < 78; i++)
        {
            var amount = 120m + (((i * 37) % 91) * 13.5m);
            var isDebit = i % 3 != 0;
            ledger.Add(new LedgerEntry(
                start.AddDays(i * 4),
                $"DOC-{2026}-{1000 + i:0000}",
                (i % 5) switch
                {
                    0 => "Customer payment received",
                    1 => "Supplier invoice settled",
                    2 => "Freight and logistics",
                    3 => "Cloud infrastructure",
                    _ => "Professional services",
                },
                isDebit ? amount : 0m,
                isDebit ? 0m : amount * 1.6m));
        }
        return new OperationsReportData("Northstar Holdings", 2026, kpis, revenue, ledger);
    }
}
