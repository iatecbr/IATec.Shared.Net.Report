namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
/// <summary>Failure cases: every error maps to a stable HTTP status.</summary>
internal static class FailureEndpoints
{
    public static IEndpointRouteBuilder MapFailureEndpoints(this IEndpointRouteBuilder app)
    {
        // =============================================================================
        // FAILURE CASES — every error maps to a stable HTTP status. Handy to see how
        // the library reports problems so you can surface them in your own API.
        // =============================================================================

        // 400 Validation: the request is malformed (here, a blank layout/theme).
        app.MapGet("/reports/fail/validation", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<InvoiceData>(
                ReportIdentifier.Create("invoice"),
                SampleData.SampleInvoice(),
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                new ReportRenderOptions(default, default));
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // 404 Definition not found: the report id was never registered.
        app.MapGet("/reports/fail/notfound", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var request = SampleData.InvoiceRequest(new ReportOutputBytes(), SampleCultures.EnUs) with { ReportId = ReportIdentifier.Create("unknown") };
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // 422 Asset rejected: the referenced image is not under the authorized root.
        app.MapGet("/reports/fail/asset", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<CatalogData>(
                ReportIdentifier.Create("catalog"),
                new CatalogData("Broken", "missing-logo.png", [("Item", 1m)]),
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                ReportRenderOptions.Standard);
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // 500 Rendering failed: the asset passes the format check (valid PNG header)
        // but its contents are corrupt, so the renderer cannot decode it. The error is
        // sanitized (no QuestPDF internals leak to the response).
        app.MapGet("/reports/fail/rendering", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var request = new ReportRequest<CatalogData>(
                ReportIdentifier.Create("catalog"),
                new CatalogData("Corrupt image", "broken.png", [("Item", 1m)]),
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                ReportRenderOptions.Standard);
            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // Cancellation before the response starts: a pre-cancelled token stops the
        // pipeline without producing a success. We map it to 499 (client closed).
        app.MapGet("/reports/fail/cancelled", async (IReportGenerator generator) =>
        {
            using var cts = new CancellationTokenSource();
            await cts.CancelAsync();
            try
            {
                await generator.GenerateAsync(SampleData.InvoiceRequest(new ReportOutputBytes(), SampleCultures.EnUs), cts.Token);
                return Results.Problem(statusCode: 500, title: "Expected cancellation did not occur.");
            }
            catch (OperationCanceledException)
            {
                return Results.StatusCode(499);
            }
        });

        return app;
    }
}
