namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
/// <summary>The most complete report of the samples (see <see cref="OperationsReportDefinition"/>).</summary>
internal static class OperationsEndpoints
{
    public static IEndpointRouteBuilder MapOperationsEndpoints(this IEndpointRouteBuilder app)
    {
        // pt-BR translates most headings; the ones it does not translate fall back to en-US.
        // A4 landscape with the "corporate" theme and request-level PDF metadata.
        app.MapGet("/reports/operations/bytes", async (Abstractions.Interfaces.IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<OperationsReportData>(
                ReportIdentifier.Create("operations"),
                OperationsReportData.Sample(),
                SampleCultures.PtBr,
                new ReportOutputBytes(),
                new ReportRenderOptions(
                    LayoutIdentifier.Create(ReportDefaults.StandardLayoutId),
                    ThemeIdentifier.Create("corporate"),
                    PageSize.A4,
                    PageOrientation.Landscape,
                    new DocumentMetadataOptions(Title: "Operations report 2026", Author: "IATec.Shared.Net.Report Samples")));
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });
        return app;
    }
}
