namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
/// <summary>Catalog examples: every block type and local image assets.</summary>
internal static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        // =============================================================================
        // ALL BLOCK TYPES + a real local image asset
        // The catalog definition uses text (several roles), an image, a table, a stack
        // and a page break. See CatalogReportDefinition.cs.
        // =============================================================================
        app.MapGet("/reports/catalog/bytes", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<CatalogData>(
                ReportIdentifier.Create("catalog"),
                new CatalogData("Spring Collection", "logo.png", [("Widget", 9.90m), ("Gadget", 24.50m)]),
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                ReportRenderOptions.Standard);
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // SVG asset: the same public ImageBlock model dispatches by AssetFormat. The
        // adapter uses QuestPDF's SVG renderer and applies the requested 120x120 size.
        app.MapGet("/reports/catalog/svg", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<CatalogData>(
                ReportIdentifier.Create("catalog"),
                new CatalogData("Vector Asset", "logo.svg", [("Scalable widget", 19.90m)]),
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                ReportRenderOptions.Standard);
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        return app;
    }
}
