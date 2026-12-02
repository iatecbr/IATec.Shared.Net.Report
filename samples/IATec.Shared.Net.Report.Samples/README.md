# IATec.Shared.Net.Report.Samples

A runnable, copy-friendly ASP.NET Core 10 app that shows how to use the
`IATec.Shared.Net.Report` library. It uses only the public API — no library internals — so
you can lift any piece straight into your own project.

## Prerequisites

- .NET 10 SDK (pinned by `global.json` at the repo root).

## Run it

```
dotnet run --project samples/IATec.Shared.Net.Report.Samples
```

Open `GET /` for the list of endpoints, or call any endpoint directly (for
example `http://localhost:5096/reports/invoice/bytes`).

## Build your own report in 3 steps

1. **Define your data** — a plain record. See `InvoiceData.cs`.
2. **Write a definition** — a class implementing `IReportDefinition<TData>` that
   turns your data into a `ReportDocument` (a tree of blocks: text, table,
   image, stack, page break). See `InvoiceReportDefinition.cs` (simplest) and
   `CatalogReportDefinition.cs` (uses every block type).
3. **Register and generate** — in `Program.cs`:
   ```csharp
   builder.Services
       .AddIATecReports(options => { /* cultures, catalogs, asset policy */ })
       .AddDefinition<InvoiceReportDefinition>(ReportIdentifier.Create("invoice"))
       .UseRenderer(_ => new QuestPdfReportRenderer(
           new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));

   var startup = app.Services.ValidateIATecReports(); // once, at startup
   if (startup.IsFailed)
       throw new InvalidOperationException(string.Join("; ", startup.Errors.Select(x => x.Message)));

   var result = await generator.GenerateAsync(request, ct);
   return ReportResultHttpMapper.ToHttpResult(result); // 200 PDF or a Problem
   ```

The library returns a `FluentResults.Result` — success carries the PDF content,
failure carries typed errors. Exceptions are only used for truly unexpected
conditions, never for normal error handling.

## Runnable examples for supported capabilities

| Endpoint | Shows | Result |
| --- | --- | --- |
| `GET /reports/invoice/bytes` | Byte output (PDF in memory) | 200 `application/pdf` |
| `GET /reports/invoice/stream` | Stream output (written to the response body) | 200 `application/pdf` |
| `GET /reports/invoice/themed` | Extra `contrast` theme | 200 `application/pdf` |
| `GET /reports/invoice/landscape` | Letter page, landscape, PDF metadata | 200 `application/pdf` |
| `GET /reports/invoice/localized` | Localization with fallback culture | 200 `application/pdf` |
| `GET /reports/catalog/bytes` | All block types + a local raster image asset | 200 `application/pdf` |
| `GET /reports/catalog/svg` | SVG vector asset + explicit physical size | 200 `application/pdf` |
| `GET /reports/financial/bytes` | Dense table: grouped header, striping, emphasized totals, empty cells | 200 `application/pdf` |
| `GET /reports/financial/multipage` | Four-page table with grouped/column headers repeated on every page | 200 `application/pdf` |
| `GET /reports/schedule/bytes` | Cell spanning: `RowSpan` (merged team) + `ColumnSpan` (notes row) | 200 `application/pdf` |
| `GET /reports/corporate-financial/bytes` | Branded A3 corporate report: logo, 11-column statement, spans, chart and KPIs | 200 `application/pdf` |
| `GET /reports/operations/bytes` | The most complete report: every block, text role, spacing token, table feature and image fit (A4 landscape, pt-BR with fallback to en-US) | 200 `application/pdf` |
| `GET /reports/contract/bytes` | Service contract with clauses, a schedule table and a signature page (A4 portrait, `legal` theme, pt-BR) | 200 `application/pdf` |
| `POST /tools/image-to-pdf` | `ImageToPdfConverter`: multipart images (field `files`) become one PDF page each. Query: `sizing=fixed\|fit`, `margin` (points), `dpi` | 200 `application/pdf`, 400 on invalid input |
| `GET /reports/fail/validation` | Invalid request | 400 |
| `GET /reports/fail/notfound` | Unknown report id | 404 |
| `GET /reports/fail/asset` | Asset outside the authorized root | 422 |
| `GET /reports/fail/rendering` | Corrupt image → sanitized render failure | 500 |
| `GET /reports/fail/cancelled` | Cancelled before the response starts | 499 |

## Things worth knowing

- **Themes**: pick a theme by `ThemeIdentifier`. `standard` is built in; the app
  registers three more (`contrast`, `corporate` and `legal`). Register a `ThemeRegistry` in DI to add
  your own.
- **Page options**: `ReportRenderOptions` takes every mapped standard `PageSize`,
  `PageOrientation` and optional `DocumentMetadataOptions`; the landscape sample
  proves request metadata overrides the definition metadata in the PDF.
- **Local assets**: files under the configured root (`assets/`) that match an
  allowed format and the size limit. `assets/logo.svg` is the vector example with an explicit point size,
  `assets/logo.jpg` is a visible raster image, `assets/logo.png` is a 1x1 transparent pixel used by the catalog
  sample, `assets/corporate-logo.svg` and `assets/financial-performance.svg` feed the corporate and operations
  reports, and `assets/broken.png` is intentionally corrupt to demonstrate the 500 case.
- **Remote assets**: disabled by default for safety. `Program.cs` has a
  commented block showing how to enable HTTPS downloads from an allowlisted host.
- **Multiple reports**: register as many definitions as you like; each has its
  own id and is selected per request by `ReportIdentifier`.

## Tables (complex data)

Tables support the features you need for dense, real-world layouts. See
`FinancialReportDefinition.cs` and `TeamScheduleDefinition.cs`.

- **Per-column** width (`TableColumnWidth.Constant(points)` or `TableColumnWidth.Relative(weight)`) and alignment (left/center/right).
- **Grouped headers** via `TableBlock.ColumnGroups` — an extra header row whose
  group spans must sum to the column count (e.g. "Quarters" over Q1..Q4).
- **Header behavior** through `TableOptions`: `HasHeader`, `Bordered` and
  `HeaderRepeat` (`AllPages`, `FirstPage`, `None`). The multipage endpoint proves
  `AllPages` repeats both grouped and column headers.
- **Zebra striping** via `TableOptions { StripeMode = TableStripeMode.PerRow }` (also `PerRowSpanGroup`).
- **Row/cell emphasis** via `TableRow.Emphasize` or `TableCell.Emphasize`
  (bold + accent color) — handy for subtotal/total lines.
- **Empty cells** via `TableCell.Empty` / `LocalizedText.Empty` (no exception).
- **Cell spanning** via `TableCell.ColumnSpan` / `TableCell.RowSpan`:

  ```csharp
  // Merge a cell down three rows (omit that column in the next two rows):
  new TableCell(LocalizedText.FromString("Backend"), RowSpan: 3);

  // Span a cell across all columns (e.g. a notes/footer row):
  new TableCell(LocalizedText.FromString("Note: ..."), ColumnSpan: 4);
  ```

  Invalid spans are reported as a `Result` failure with a stable code
  (`table.cell_span_invalid`, `table.row_span_overflow`,
  `table.cell_span_collision`, `table.column_groups_invalid`,
  `table.no_columns`), never an exception.


## Full QuestPDF coverage

This sample demonstrates the features currently exposed by `IATec.Shared.Net.Report`. It
is **not** a claim that the adapter mirrors the entire QuestPDF fluent API.
See [`docs/questpdf-feature-matrix.md`](../../docs/questpdf-feature-matrix.md)
for every official feature family, pinned-version availability, exact support
status, known approximations and roadmap priorities.
