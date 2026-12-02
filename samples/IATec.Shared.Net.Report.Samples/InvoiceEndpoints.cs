namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
/// <summary>Invoice examples: output targets, themes, page options and localization.</summary>
internal static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder app)
    {
        // =============================================================================
        // OUTPUT TARGETS — the two ways to get the PDF out.
        // =============================================================================

        // Byte_Output: the whole PDF is built in memory and returned. Easiest option;
        // good for small/medium reports and for returning a downloadable file.
        app.MapGet("/reports/invoice/bytes", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var result = await generator.GenerateAsync(SampleData.InvoiceRequest(new ReportOutputBytes(), SampleCultures.PtBr), ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // Stream_Output: the completed PDF is copied to the HTTP response body while
        // preserving stream ownership and cancellation. The current QuestPDF adapter
        // still uses a seekable in-memory buffer internally; this is not zero-buffer
        // streaming (see docs/questpdf-feature-matrix.md).
        app.MapGet("/reports/invoice/stream", async (HttpContext http, IReportGenerator generator) =>
        {
            http.Response.ContentType = ReportDefaults.PdfMediaType;
            var result = await generator.GenerateAsync(
                SampleData.InvoiceRequest(new ReportOutputStreamWriter(http.Response.Body), SampleCultures.EnUs), http.RequestAborted);

            // If it failed before anything was written, we can still return an error.
            if (result.IsFailed && !http.Response.HasStarted)
            {
                http.Response.Clear();
                return ReportResultHttpMapper.ToHttpResult(result);
            }

            return Results.Empty;
        });

        // =============================================================================
        // LAYOUT / THEME / PAGE OPTIONS / LOCALIZATION
        // =============================================================================

        // Use the extra "contrast" theme (and an explicit layout).
        app.MapGet("/reports/invoice/themed", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var options = new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("contrast"));
            var result = await generator.GenerateAsync(SampleData.InvoiceRequest(new ReportOutputBytes(), SampleCultures.EnUs, options), ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // Change the page size and orientation (Letter, landscape) and set PDF metadata.
        app.MapGet("/reports/invoice/landscape", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var options = new ReportRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                PageSize.Letter,
                PageOrientation.Landscape,
                new DocumentMetadataOptions(
                    Title: "Landscape Invoice — Request Metadata Override",
                    Author: "IATec.Shared.Net.Report Samples",
                    Subject: "Demonstrates request-level PDF metadata"));
            var result = await generator.GenerateAsync(SampleData.InvoiceRequest(new ReportOutputBytes(), SampleCultures.EnUs, options), ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // Localization with a fallback culture: pt-BR resolves the column headers, but
        // the title key only exists in en-US, so it falls back.
        app.MapGet("/reports/invoice/localized", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var result = await generator.GenerateAsync(SampleData.InvoiceRequest(new ReportOutputBytes(), SampleCultures.PtBr), ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        return app;
    }
}
