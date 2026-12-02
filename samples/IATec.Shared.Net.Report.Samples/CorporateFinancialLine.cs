namespace IATec.Shared.Net.Report.Samples;

/// <summary>One detailed or subtotal line in the corporate financial statement.</summary>
/// <param name="BusinessArea">Row-span group label.</param>
/// <param name="Account">Financial account or subtotal label.</param>
/// <param name="PriorYearActual">Prior-year actual amount.</param>
/// <param name="CurrentYearBudget">Current-year budget amount.</param>
/// <param name="Q1">Current-year Q1 actual.</param>
/// <param name="Q2">Current-year Q2 actual.</param>
/// <param name="Q3">Current-year Q3 actual.</param>
/// <param name="Q4">Current-year Q4 actual.</param>
/// <param name="IsSubtotal">Whether the row should be emphasized.</param>
public sealed record CorporateFinancialLine(
    string BusinessArea,
    string Account,
    decimal PriorYearActual,
    decimal CurrentYearBudget,
    decimal Q1,
    decimal Q2,
    decimal Q3,
    decimal Q4,
    bool IsSubtotal = false)
{
    /// <summary>Current-year full-year actual.</summary>
    public decimal CurrentYearActual => Q1 + Q2 + Q3 + Q4;

    /// <summary>Current-year actual minus budget.</summary>
    public decimal BudgetVariance => CurrentYearActual - CurrentYearBudget;

    /// <summary>Budget variance as a ratio; zero when budget is zero.</summary>
    public decimal BudgetVarianceRatio =>
        CurrentYearBudget == 0 ? 0 : BudgetVariance / Math.Abs(CurrentYearBudget);

    /// <summary>
    /// Builds a subtotal line by summing the given detail lines column by
    /// column (prior year, budget and each quarter). The full-year actual and
    /// variance are derived from those sums, so the subtotal is always
    /// consistent with the rows above it instead of being typed by hand.
    /// </summary>
    /// <param name="businessArea">Row-span group this subtotal belongs to.</param>
    /// <param name="account">Subtotal label.</param>
    /// <param name="components">Detail lines to add up.</param>
    public static CorporateFinancialLine Subtotal(
        string businessArea,
        string account,
        IReadOnlyList<CorporateFinancialLine> components)
    {
        ArgumentNullException.ThrowIfNull(components);

        return new CorporateFinancialLine(
            businessArea,
            account,
            PriorYearActual: components.Sum(line => line.PriorYearActual),
            CurrentYearBudget: components.Sum(line => line.CurrentYearBudget),
            Q1: components.Sum(line => line.Q1),
            Q2: components.Sum(line => line.Q2),
            Q3: components.Sum(line => line.Q3),
            Q4: components.Sum(line => line.Q4),
            IsSubtotal: true);
    }

    /// <summary>
    /// Builds a subtotal line by combining already-computed subtotals with a
    /// sign for each one. Useful for lines such as "gross profit" (revenue
    /// minus cost) or "net income" (operating income plus other items).
    /// </summary>
    /// <param name="businessArea">Row-span group this subtotal belongs to.</param>
    /// <param name="account">Subtotal label.</param>
    /// <param name="terms">Each subtotal paired with +1 to add or -1 to subtract.</param>
    public static CorporateFinancialLine Combine(
        string businessArea,
        string account,
        IReadOnlyList<(CorporateFinancialLine Line, int Sign)> terms)
    {
        ArgumentNullException.ThrowIfNull(terms);

        return new CorporateFinancialLine(
            businessArea,
            account,
            PriorYearActual: terms.Sum(term => term.Sign * term.Line.PriorYearActual),
            CurrentYearBudget: terms.Sum(term => term.Sign * term.Line.CurrentYearBudget),
            Q1: terms.Sum(term => term.Sign * term.Line.Q1),
            Q2: terms.Sum(term => term.Sign * term.Line.Q2),
            Q3: terms.Sum(term => term.Sign * term.Line.Q3),
            Q4: terms.Sum(term => term.Sign * term.Line.Q4),
            IsSubtotal: true);
    }
}
