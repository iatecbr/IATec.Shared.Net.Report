namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
/// <summary>Branded corporate financial report.</summary>
internal static class CorporateFinancialEndpoints
{
    public static IEndpointRouteBuilder MapCorporateFinancialEndpoints(this IEndpointRouteBuilder app)
    {
        // =============================================================================
        // CORPORATE FINANCIAL REPORT — branded A3 landscape report with a logo and
        // chart (SVG), executive summary, 11-column financial statement, grouped and
        // repeated headers, business-area RowSpan, note ColumnSpan, subtotals, budget
        // variance, KPI table and management notes.
        // =============================================================================
        app.MapGet("/reports/corporate-financial/bytes", async (
            IReportGenerator generator,
            CancellationToken ct) =>
        {
            var data = SampleData.CorporateFinancialReport();
            var request = new ReportRequest<CorporateFinancialReportData>(
                ReportIdentifier.Create("corporate-financial"),
                data,
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                new ReportRenderOptions(
                    LayoutIdentifier.Create("standard"),
                    ThemeIdentifier.Create("corporate"),
                    PageSize.A3,
                    PageOrientation.Landscape,
                    new DocumentMetadataOptions(
                        Title: $"{data.CompanyName} — {data.ReportTitle}",
                        Author: data.PreparedBy,
                        Subject: data.Period,
                        Keywords: "financial report, budget, actual, variance, management")));

            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        return app;
    }
}
