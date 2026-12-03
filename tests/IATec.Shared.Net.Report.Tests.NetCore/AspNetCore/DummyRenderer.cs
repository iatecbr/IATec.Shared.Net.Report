namespace IATec.Shared.Net.Report.Tests.NetCore.AspNetCore;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Rendering;
using IATec.Shared.Net.Report.Abstractions.Results;
/// <summary>Renderer test double activated through the DI container.</summary>
public sealed class DummyRenderer : IReportRenderer
{
    /// <inheritdoc />
    public ValueTask<Result<RenderReceipt>> RenderAsync(
        ResolvedReportDocument document,
        Stream destination,
        CancellationToken cancellationToken = default) =>
        new(Result.Ok(new RenderReceipt(0)));
}
