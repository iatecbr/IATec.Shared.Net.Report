namespace IATec.Shared.Net.Report.Samples;

/// <summary>Input data for the table options showcase sample report.</summary>
/// <param name="Title">Report title.</param>
/// <param name="SummaryLines">
/// Small line set reused by the comparison tables (relative widths and stripe
/// modes), so every option change is visible on identical data.
/// </param>
/// <param name="LedgerLines">
/// Large line set spanning several pages, used to prove header repeat behavior.
/// </param>
public sealed record TableOptionsShowcaseData(
    string Title,
    IReadOnlyList<(string Code, string Account, decimal Amount)> SummaryLines,
    IReadOnlyList<(string Code, string Account, decimal Amount)> LedgerLines);
