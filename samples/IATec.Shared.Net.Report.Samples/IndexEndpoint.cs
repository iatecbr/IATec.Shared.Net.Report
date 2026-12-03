namespace IATec.Shared.Net.Report.Samples;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
/// <summary>Plain-text index of every sample endpoint.</summary>
internal static class IndexEndpoint
{
    public static IEndpointRouteBuilder MapIndex(this IEndpointRouteBuilder app)
    {
        // Index of everything above.
        app.MapGet("/", () => string.Join('\n',
            "IATec.Shared.Net.Report samples:",
            "  GET /reports/invoice/bytes       - Byte_Output (pt-BR, fallback title)",
            "  GET /reports/invoice/stream      - Stream_Output (en-US)",
            "  GET /reports/invoice/themed      - explicit layout + 'contrast' theme",
            "  GET /reports/invoice/landscape   - Letter + landscape + PDF metadata",
            "  GET /reports/invoice/localized   - localization with fallback culture",
            "  GET /reports/catalog/bytes       - all block types + local image asset",
            "  GET /reports/catalog/svg         - SVG vector asset + explicit size",
            "  GET /reports/financial/bytes     - complex 7-column table (landscape)",
            "  GET /reports/financial/multipage - repeated grouped/column headers",
            "  GET /reports/schedule/bytes      - cell spanning (RowSpan + ColumnSpan)",
            "  GET /reports/corporate-financial/bytes - branded corporate financial report",
            "  GET /reports/contract/bytes      - service contract with a signature page (A4 portrait, pt-BR, legal theme)",
            "  GET /reports/operations/bytes    - the most complete report (every feature, A4 landscape, pt-BR with fallback)",
            "  POST /tools/image-to-pdf         - multipart images (field \"files\") to PDF, one page each; query: sizing=fixed|fit, margin, dpi",
            "  GET /reports/fail/validation     - 400",
            "  GET /reports/fail/notfound       - 404",
            "  GET /reports/fail/asset          - 422",
            "  GET /reports/fail/rendering      - 500 (sanitized render failure)",
            "  GET /reports/fail/cancelled      - cancellation (499)"));

        return app;
    }
}
