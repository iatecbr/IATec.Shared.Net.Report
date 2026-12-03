# IATec.Shared.Net.Report.QuestPdf

QuestPDF adapter for `IATec.Shared.Net.Report`. It translates the renderer-neutral logical
model from `IATec.Shared.Net.Report.Abstractions` into PDF without exposing QuestPDF types
through the shared report contracts.

> This adapter intentionally exposes a curated subset of QuestPDF. See the
> [complete, version-aware feature matrix](../../docs/questpdf-feature-matrix.md)
> before assuming that an official QuestPDF feature is available through the
> `IATec.Shared.Net.Report` model.

## Supported frameworks
`net10.0` and `net481` (Windows x64/x86 only on net481). See `src/Compat/README.md` for net481 behavior differences.
## Install

```bash
dotnet add package IATec.Shared.Net.Report.QuestPdf
```

The repository currently pins QuestPDF `2025.1.1`. The current official
QuestPDF documentation may describe newer APIs; the feature matrix separates
those baselines.

## License configuration (required)

QuestPDF requires the consumer to select a license explicitly. This library does
not choose one automatically. Review the
[official license guide](https://www.questpdf.com/license/guide.html) and select
the license that applies to your organization.

```csharp
var error = QuestPdfLicenseValidator.Configure(new QuestPdfRendererOptions
{
    License = QuestPdfLicenseKind.Community, // or Professional / Enterprise
});

if (error is not null)
    throw new InvalidOperationException($"{error.Code}: {error.Message}");
```

Call this once during startup, before generating documents. Alternatively, create the renderer
with the license so it can never exist without an explicit choice (an invalid license becomes a
`startup.renderer.failed` error in `ValidateIATecReports()`):
```csharp
builder.Services
    .AddIATecReports(options => { /* cultures, catalogs, asset policy */ })
    .UseRenderer(_ => new QuestPdfReportRenderer(
        new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));
```

## ASP.NET Core registration

```csharp
var standardCulture = CultureInfo.GetCultureInfo("en-US");

builder.Services
    .AddIATecReports(options =>
    {
        options.SupportedCultures = [standardCulture];
        options.DefaultCulture = standardCulture;
        options.FallbackCulture = standardCulture;
        options.AssetPolicy = new AssetPolicyOptions
        {
            LocalRoots = [new LocalAssetRoot(Path.Combine(AppContext.BaseDirectory, "assets"))],
            AllowedFormats = new[] { AssetFormat.Png, AssetFormat.Jpeg, AssetFormat.Svg }.ToImmutableHashSet(),
        };
    })
    .AddDefinition<MyReportDefinition>(ReportIdentifier.Create("my-report"))
    .UseRenderer(_ => new QuestPdfReportRenderer(
        new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));

var app = builder.Build();
var startup = app.Services.ValidateIATecReports();
if (startup.IsFailed)
    throw new InvalidOperationException(string.Join("; ", startup.Errors.Select(x => x.Message)));
```

Startup validation runs **automatically** on host startup via an internal
`IHostedService`, and `app.Services.ValidateIATecReports()` remains available
as an idempotent explicit check.

## Implemented document model

### Layout

- Fixed shared page layout: title header, content body, author + current/total
  page footer.
- Standard page sizes A0–A6, B0–B6, Letter, Legal and Executive.
- Portrait and landscape orientation.
- Custom page size through `CustomPageSize` (physical dimensions) with `PageSize.Custom`.
- Page margin comes from the theme (`ReportTheme.PageMargin`, 36 points by default); it is not a per-request option.

### Blocks

- `TextBlock` — plain/localizable text with a semantic role used by the theme.
- `TableBlock` — dynamic columns/rows, alignment, grouped headers, repeat modes,
  striping, borders, emphasis, empty cells, `ColumnSpan` and `RowSpan`.
- `ImageBlock` — PNG/JPEG/BMP/WEBP and SVG assets; point/cm/mm/inch dimensions.
- `StackBlock` — vertical composition with spacing.
- `PageBreakBlock` — explicit page break.

### Themes

`ReportTheme` controls one font family, primary/accent/border colors and font
sizes by `TextRole`. Register a `ThemeRegistry` in DI to add named themes.

### Outputs

`QuestPdfReportRenderer` implements `IReportRenderer` and produces PDF. QuestPDF needs a seekable target, so the
PDF is written directly into the destination when it is seekable and empty (the pipeline's byte output) and into
a temporary memory buffer otherwise (for example `HttpResponse.Body`), which is then copied to the caller's
stream. The stream remains open, but this is **not true zero-buffer streaming**.

## Table examples

```csharp
// RowSpan: one team cell covers three body rows.
new TableCell(LocalizedText.FromString("Backend"), RowSpan: 3);

// ColumnSpan: notes cell covers all four columns.
new TableCell(LocalizedText.FromString("Note: ..."), ColumnSpan: 4);

// Grouped header above Q1..Q4.
new TableColumnGroup(LocalizedText.FromString("Quarters"), ColumnSpan: 4);
```

See:

- `samples/IATec.Shared.Net.Report.Samples/FinancialReportDefinition.cs`
- `samples/IATec.Shared.Net.Report.Samples/TeamScheduleDefinition.cs`
- `samples/IATec.Shared.Net.Report.Samples/CorporateFinancialReportDefinition.cs` (full corporate example)
- `GET /reports/financial/multipage` (repeated headers)
- `GET /reports/schedule/bytes` (`RowSpan` + `ColumnSpan`)
- `GET /reports/corporate-financial/bytes` (logo + 11-column statement + chart + KPIs)
- `GET /reports/operations/bytes` (every block, text role, table feature and image fit in one report)
- `GET /reports/contract/bytes` (service contract with a signature page)

## Image and SVG examples

```csharp
new ImageBlock(
    AssetIdentifier.Create("logo.svg"),
    ImageFit.Contain,
    OptionalSize.Points(width: 120, height: 120));
```

The adapter dispatches SVG content to QuestPDF's SVG API and raster bytes to its
image API. Percentage image sizes are rejected because QuestPDF does not expose
a percentage length unit for this element.

## Image to PDF

`ImageToPdfConverter` turns images into a PDF, one page per image, without a report definition.
It accepts PNG, JPEG, BMP, WebP and SVG (10 MiB per image) and returns FluentResults `Result` values
with `image_to_pdf.*` error codes.

```csharp
var converter = new ImageToPdfConverter(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community });

// A4 pages, orientation chosen from each image, 36 pt margin.
var pdf = converter.Convert([File.ReadAllBytes("a.png"), File.ReadAllBytes("b.jpg")], new ImageToPdfOptions(Margin: 36));

// Page = image size at 150 dpi (raster only).
var sized = converter.Convert([File.ReadAllBytes("scan.jpg")], new ImageToPdfOptions(ImagePageSizing.FitToImage, Dpi: 150));

// Straight to a stream.
await converter.ConvertAsync(images, response.Body, cancellationToken: ct);
```

Try it with `POST /tools/image-to-pdf` in the samples app (multipart field `files`).
`Fit` accepts `Contain` (default) and `Fill` (raster only); `FitWidth`, `FitHeight` and `None` are rejected
because they can exceed the page. Page orientation is read from the image header (PNG, JPEG, BMP, WebP); SVG
has no pixel size, so it uses portrait unless `Orientation` is set and cannot use `FitToImage`.

## Known limitations

- Rich text spans, links, lists, sections/TOC, font registration/fallback, RTL,
  generic layers/rows/multi-column flow and arbitrary table-cell blocks are not
  exposed yet.
- PDF/A/settings, non-PDF outputs and PDF post-processing operations are not
  exposed.
- PDF/UA and current semantic accessibility APIs require a QuestPDF upgrade;
  they are absent from the pinned `2025.1.1` API.

For every supported, partial and unavailable official feature, see
[`docs/questpdf-feature-matrix.md`](../../docs/questpdf-feature-matrix.md).

Content was rephrased from the linked official QuestPDF documentation for compliance with licensing restrictions.
