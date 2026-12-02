namespace IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Rendering;
using IATec.Shared.Net.Report.Abstractions.Results;

using FluentResults;

/// <summary>
/// Renders a resolved document to the given stream. Handleable rendering
/// failures are reported via a sanitized <see cref="Result{TValue}"/>,
/// without throwing control-flow exceptions.
/// </summary>
public interface IReportRenderer
{
    /// <summary>Renders the document to the destination stream.</summary>
    /// <param name="document">Resolved document to render.</param>
    /// <param name="destination">Destination stream (not closed by the renderer).</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>Success with the receipt, or a sanitized rendering failure.</returns>
    ValueTask<Result<RenderReceipt>> RenderAsync(
        ResolvedReportDocument document,
        Stream destination,
        CancellationToken cancellationToken = default);
}
