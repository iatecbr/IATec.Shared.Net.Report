namespace IATec.Shared.Net.Report.Samples;

/// <summary>A single line of the financial report (one account / cost center).</summary>
/// <param name="Code">Account code.</param>
/// <param name="Account">Account name.</param>
/// <param name="Q1">Amount for Q1.</param>
/// <param name="Q2">Amount for Q2.</param>
/// <param name="Q3">Amount for Q3.</param>
/// <param name="Q4">Amount for Q4.</param>
/// <param name="IsSubtotal">True when the line is a subtotal/total line.</param>
public sealed record FinancialLine(
    string Code,
    string Account,
    decimal Q1,
    decimal Q2,
    decimal Q3,
    decimal Q4,
    bool IsSubtotal = false)
{
    /// <summary>Sum of the four quarters.</summary>
    public decimal Total => Q1 + Q2 + Q3 + Q4;
}
