namespace IATec.Shared.Net.Report.Samples;

/// <summary>Input data for the financial (complex table) sample report.</summary>
/// <param name="Title">Report title.</param>
/// <param name="FiscalYear">Fiscal year shown in the subtitle.</param>
/// <param name="Lines">Report lines, including subtotal/total lines.</param>
public sealed record FinancialReportData(
    string Title,
    int FiscalYear,
    IReadOnlyList<FinancialLine> Lines);
