namespace IATec.Shared.Net.Report.Samples;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
/// <summary>Table examples: complex financial table, multi-page header repeat and row/column spans.</summary>
internal static class FinancialEndpoints
{
    public static IEndpointRouteBuilder MapFinancialEndpoints(this IEndpointRouteBuilder app)
    {
        // =============================================================================
        // COMPLEX DATA TABLE — a dense, multi-column financial report (7 columns,
        // per-column alignment, fixed/relative widths, subtotals and a grand total,
        // header repeated across pages). Landscape fits the wide table comfortably.
        // See FinancialReportDefinition.cs.
        // =============================================================================
        app.MapGet("/reports/financial/bytes", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var data = new FinancialReportData("Quarterly P&L", 2026,
            [
                new FinancialLine("4000", "Product revenue", 120_000m, 135_500m, 142_000m, 158_250m),
                new FinancialLine("4010", "Services revenue", 42_300m, 45_100m, 48_900m, 51_000m),
                new FinancialLine("4020", "Other income", 3_200m, 2_800m, 4_100m, 3_950m),
                new FinancialLine("", "Subtotal — Revenue", 165_500m, 183_400m, 195_000m, 213_200m, IsSubtotal: true),
                new FinancialLine("5000", "Cost of goods sold", 61_000m, 66_200m, 70_100m, 74_800m),
                new FinancialLine("5010", "Salaries", 48_000m, 48_000m, 50_500m, 50_500m),
                new FinancialLine("5020", "Marketing", 12_400m, 15_900m, 11_200m, 18_600m),
                new FinancialLine("5030", "Infrastructure", 8_900m, 9_100m, 9_400m, 9_700m),
                new FinancialLine("", "Subtotal — Expenses", 130_300m, 139_200m, 141_200m, 153_600m, IsSubtotal: true),
                new FinancialLine("", "Net result", 35_200m, 44_200m, 53_800m, 59_600m, IsSubtotal: true),
            ]);

            var request = new ReportRequest<FinancialReportData>(
                ReportIdentifier.Create("financial"),
                data,
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                new ReportRenderOptions(
                    LayoutIdentifier.Create("standard"),
                    ThemeIdentifier.Create("standard"),
                    PageSize.A4,
                    PageOrientation.Landscape,
                    new DocumentMetadataOptions(Title: "Quarterly P&L 2026", Author: "Finance Department")));

            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // Multi-page table: uses enough rows to span several pages. Because
        // HeaderRepeat is AllPages, the grouped header and column headers repeat.
        app.MapGet("/reports/financial/multipage", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var lines = Enumerable.Range(1, 90)
                .Select(index => new FinancialLine(
                    $"{4000 + index}",
                    $"Account {index:D3}",
                    index * 101.25m,
                    index * 112.50m,
                    index * 123.75m,
                    index * 135.00m))
                .ToList();

            var request = new ReportRequest<FinancialReportData>(
                ReportIdentifier.Create("financial"),
                new FinancialReportData("Multi-page Quarterly P&L", 2026, lines),
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                new ReportRenderOptions(
                    LayoutIdentifier.Create("standard"),
                    ThemeIdentifier.Create("standard"),
                    PageSize.A4,
                    PageOrientation.Landscape));

            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        // =============================================================================
        // CELL SPANNING — a schedule table that merges cells with RowSpan (the "Team"
        // column groups consecutive members) and ColumnSpan (a notes row across all
        // columns). See TeamScheduleDefinition.cs.
        // =============================================================================
        app.MapGet("/reports/schedule/bytes", async (IReportGenerator generator, CancellationToken ct) =>
        {
            var data = new TeamScheduleData("Team schedule",
            [
                new ScheduleLine("Backend", "Alice", "API design", "Code review"),
                new ScheduleLine("Backend", "Bruno", "Pipeline", "Bug triage"),
                new ScheduleLine("Backend", "Carla", "DB migration", "On-call"),
                new ScheduleLine("Frontend", "Diego", "UI polish", "Accessibility"),
                new ScheduleLine("Frontend", "Elena", "Design system", "Testing"),
            ]);

            var request = new ReportRequest<TeamScheduleData>(
                ReportIdentifier.Create("schedule"),
                data,
                SampleCultures.EnUs,
                new ReportOutputBytes(),
                ReportRenderOptions.Standard);

            var result = await generator.GenerateAsync(request, ct);
            return ReportResultHttpMapper.ToHttpResult(result);
        });

        return app;
    }
}
