namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
/// <summary>A service contract with a signature page (see <see cref="ServiceContractDefinition"/>).</summary>
internal static class ContractEndpoints
{
    public static IEndpointRouteBuilder MapContractEndpoints(this IEndpointRouteBuilder app)
    {
        // A4 portrait with the formal "legal" theme (serif font, dark navy accent, wider margins).
        app.MapGet("/reports/contract/bytes", async (Abstractions.Interfaces.IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<ServiceContractData>(
                ReportIdentifier.Create("contract"),
                ServiceContractData.Sample(),
                SampleCultures.PtBr,
                new ReportOutputBytes(),
                new ReportRenderOptions(
                    LayoutIdentifier.Create(ReportDefaults.StandardLayoutId),
                    ThemeIdentifier.Create("legal"),
                    PageSize.A4,
                    PageOrientation.Portrait));
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });
        return app;
    }
}
