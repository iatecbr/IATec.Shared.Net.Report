namespace IATec.Shared.Net.Report.Samples;

/// <summary>Input data of the sample invoice report.</summary>
/// <param name="Number">Invoice number.</param>
/// <param name="Customer">Customer name.</param>
/// <param name="Lines">Invoice lines (description, amount).</param>
public sealed record InvoiceData(string Number, string Customer, IReadOnlyList<(string Description, decimal Amount)> Lines);
