namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Visual options for a table block.</summary>
/// <param name="HasHeader">Whether the first column/group row is rendered as a header.</param>
/// <param name="Bordered">Whether body cells draw a bottom border.</param>
/// <param name="HeaderRepeat">On which pages the header repeats.</param>
/// <param name="StripeMode">How zebra striping is applied (none by default).</param>
public sealed record TableOptions(
    bool HasHeader = true,
    bool Bordered = true,
    TableHeaderRepeat HeaderRepeat = TableHeaderRepeat.AllPages,
    TableStripeMode StripeMode = TableStripeMode.None);
