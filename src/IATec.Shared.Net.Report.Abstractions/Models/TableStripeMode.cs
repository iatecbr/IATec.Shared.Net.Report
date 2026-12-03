namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Controls how zebra striping (alternating row background) is applied to a
/// table body.
/// </summary>
public enum TableStripeMode
{
    /// <summary>No striping; every body row keeps the default background.</summary>
    None = 0,

    /// <summary>
    /// Shade alternate physical rows. Cells that span several rows
    /// (<c>RowSpan &gt; 1</c>) are left unshaded so they never show a
    /// half-gray band.
    /// </summary>
    PerRow = 1,

    /// <summary>
    /// Shade alternate row-span groups instead of single rows. A group is a
    /// row that starts a new span plus every continuation row still covered by
    /// a span started above it, so the whole group — including the spanning
    /// cell — gets one consistent background and there are no gaps. Ideal for
    /// grouped statements (e.g. a financial report whose first column spans the
    /// accounts of each business area).
    /// </summary>
    PerRowSpanGroup = 2,
}
