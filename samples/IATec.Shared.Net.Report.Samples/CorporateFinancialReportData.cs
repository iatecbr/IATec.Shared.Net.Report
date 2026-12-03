namespace IATec.Shared.Net.Report.Samples;

/// <summary>Input data for the corporate financial report sample.</summary>
/// <param name="CompanyName">Company displayed in the report.</param>
/// <param name="ReportTitle">Financial report title.</param>
/// <param name="Period">Reporting period label.</param>
/// <param name="PreparedBy">Department or person responsible for the report.</param>
/// <param name="LogoAsset">Authorized local logo asset.</param>
/// <param name="PerformanceChartAsset">Authorized local SVG chart asset.</param>
/// <param name="Lines">Financial statement lines in display order.</param>
public sealed record CorporateFinancialReportData(
    string CompanyName,
    string ReportTitle,
    string Period,
    string PreparedBy,
    string LogoAsset,
    string PerformanceChartAsset,
    IReadOnlyList<CorporateFinancialLine> Lines);
