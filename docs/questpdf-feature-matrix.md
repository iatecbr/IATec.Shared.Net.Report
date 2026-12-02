# QuestPDF Feature Coverage Matrix

_Last audited: 2026-10-26_

## Why this document exists

`IATec.Shared.Net.Report.QuestPdf` is intentionally an adapter, not a mirror of the entire
QuestPDF fluent API. This matrix makes that boundary explicit so a feature is
never assumed, silently ignored, or inaccurately documented.

Two baselines are kept separate:

1. **Project baseline:** QuestPDF `2025.1.1`, pinned in
   `Directory.Packages.props` and verified against the package's own
   `QuestPDF.xml` API documentation.
2. **Current official documentation:** the QuestPDF website and the latest
   stable NuGet version, `2026.9.1`, at the audit date. Current documentation may
   describe APIs that do not exist in `2025.1.1`.

Official inventories: [QuestPDF sitemap](https://www.questpdf.com/sitemap.xml),
[features overview](https://www.questpdf.com/features-overview.html), and
[official NuGet version index](https://api.nuget.org/v3-flatcontainer/questpdf/index.json).

### Status

| Status | Meaning |
| --- | --- |
| **Supported** | Exposed by `IATec.Shared.Net.Report`, implemented, and demonstrated. |
| **Partial** | A subset is exposed, semantics are approximated, or configuration is fixed. |
| **Not exposed** | QuestPDF supports it, but the `IATec.Shared.Net.Report` public model does not. |
| **Version gap** | Present in current official docs but not found in the pinned `2025.1.1` API. |
| **External/tooling** | Integration pattern or development tool, not a core document-model feature. |

## Audit corrections already applied

The audit did not only document gaps; it fixed options that had been publicly
exposed without working:

- `TableCell.ColumnSpan` and `RowSpan` now use explicit QuestPDF 1-based
  `.Row()`/`.Column()` positioning. An off-by-one bug in row-span occupancy was
  found by rendering the PDF, fixed, and covered by a regression test.
- `TableOptions.HasHeader`, `HeaderRepeat` (`AllPages`, `FirstPage`, `None`) and
  `Bordered` are now applied. A 4-page sample visually confirms grouped and
  column headers repeat on pages 2–4.
- All declared standard sizes (`A0`–`A6`, `B0`–`B6`, Letter, Legal, Executive)
  are mapped instead of silently becoming A4. `PageSize.Custom` uses the
  physical dimensions of `CustomPageSize` and is rejected without them.
- `DocumentMetadataOptions` now overrides request-level title/author/subject/
  keywords/producer/creator; document creation/modification dates are copied to
  QuestPDF metadata. The generated PDF was inspected with PDFKit.
- `ImageBlock.Size` now applies point, centimetre, millimetre and inch
  constraints. Percentage dimensions return a typed `Result` failure rather
  than being ignored.
- `AssetFormat.Svg` now dispatches to QuestPDF `.Svg(...)`; raster formats use
  `.Image(...)`. Unsupported image formats are rejected before rendering.
- Table validation now catches no columns, invalid/overflowing spans, row spans
  beyond the final row and span collisions.

Each correction is covered by automated tests in `tests/IATec.Shared.Net.Report.Tests.NetCore`.

## 1. Page and document model

Official sources: [Page basics](https://www.questpdf.com/api-reference/page/basics.html),
[page settings](https://www.questpdf.com/api-reference/page/settings.html),
[page slots](https://www.questpdf.com/api-reference/page/slots.html),
[document metadata](https://www.questpdf.com/concepts/document-metadata.html), and
[document settings](https://www.questpdf.com/concepts/document-settings.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| PDF document and natural multipage flow | Yes | **Supported** | `SharedLayoutDocument`; all successful samples. |
| Page header/content/footer slots | Yes | **Partial** | Fixed title header and author + `current / total` footer; no public slot composition. |
| Current and total page numbers | Yes | **Supported** | Footer in every generated sample. |
| Standard page sizes | Yes | **Supported** | A0–A6, B0–B6, Letter, Legal, Executive mapped; landscape sample uses Letter. |
| Custom/flexible/continuous page size | Yes | **Partial** | `PageSize.Custom` with `CustomPageSize` (width, height, physical unit) is supported. No min/max/continuous mode. |
| Portrait/landscape | Yes | **Supported** | `PageOrientation`; `/reports/invoice/landscape`. |
| Page margins by side/unit | Yes | **Partial** | One margin for all sides, in points, from `ReportTheme.PageMargin` (36 by default); not a per-request or per-side option. |
| Page color/background/foreground/watermark | Yes | **Not exposed** | No page-level model. |
| Multiple page sets with different settings | Yes | **Not exposed** | One `container.Page(...)` configuration per document. |
| Default text style | Yes | **Partial** | Font family and text color come from `ReportTheme`; remaining style is fixed. |
| LTR/RTL content direction | Yes | **Not exposed** | Culture affects catalog selection only. |
| Metadata: title/author/subject/keywords/creator/producer | Yes | **Supported** | Definition metadata + request overrides are mapped. |
| Metadata: creation/modification date | Yes | **Supported** | Mapped from `DocumentMetadata`. |
| Metadata language | Current docs | **Version gap / not exposed** | Not found on `DocumentMetadata` in pinned package; no public language property. |
| PDF/A settings | Yes (`DocumentSettings.PdfA`) | **Not exposed** | Adapter always returns `DocumentSettings.Default`. |
| Compression, image quality and raster DPI | Yes | **Not exposed** | Available in pinned `DocumentSettings`, not in adapter options. |
| PDF/UA setting and semantic tagging | No | **Version gap** | Current docs expose it; no PDF/UA/semantic members in `2025.1.1` XML. |

## 2. Core layout elements

Official API pages covered here: [Alignment](https://www.questpdf.com/api-reference/alignment.html),
[Aspect Ratio](https://www.questpdf.com/api-reference/aspect-ratio.html),
[Background](https://www.questpdf.com/api-reference/background.html),
[Border](https://www.questpdf.com/api-reference/border.html),
[Column](https://www.questpdf.com/api-reference/column.html),
[Row](https://www.questpdf.com/api-reference/row.html),
[Decoration](https://www.questpdf.com/api-reference/decoration.html),
[Width](https://www.questpdf.com/api-reference/width.html),
[Height](https://www.questpdf.com/api-reference/height.html),
[Padding](https://www.questpdf.com/api-reference/padding.html),
[Extend](https://www.questpdf.com/api-reference/extend.html),
[Shrink](https://www.questpdf.com/api-reference/shrink.html),
[Unconstrained](https://www.questpdf.com/api-reference/unconstrained.html),
[Scale](https://www.questpdf.com/api-reference/scale.html),
[Scale to fit](https://www.questpdf.com/api-reference/scale-to-fit.html),
[Rotate](https://www.questpdf.com/api-reference/rotate.html),
[Flip](https://www.questpdf.com/api-reference/flip.html),
[Offset](https://www.questpdf.com/api-reference/offset.html),
[Layers](https://www.questpdf.com/api-reference/layers.html),
[Inlined](https://www.questpdf.com/api-reference/inlined.html),
[Multi-column](https://www.questpdf.com/api-reference/multi-column.html),
[Line](https://www.questpdf.com/api-reference/line.html), and
[Placeholder](https://www.questpdf.com/api-reference/placeholder.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Vertical column | Yes | **Supported (narrow)** | `StackBlock` maps to QuestPDF `Column` with a gap. |
| Horizontal row | Yes | **Not exposed** | Used internally in footer only; no `RowBlock`. |
| Width/height constraints | Yes | **Partial** | Exposed only for images through `OptionalSize`. |
| Alignment | Yes | **Partial** | Table column/cell alignment; fixed header/footer alignment. No generic block alignment. |
| Padding, border, background | Yes | **Partial** | Adapter-defined table/layout styles; no generic public decorator. |
| Aspect ratio | Yes | **Not exposed** | No logical block option. |
| Decoration (before/content/after) | Yes | **Not exposed** | Header/footer are fixed page slots, not generic decoration. |
| Extend/shrink/unconstrained | Yes | **Not exposed** | No public layout constraints. |
| Scale/scale-to-fit/rotate/flip | Yes | **Not exposed** | No transform model. |
| Offset | TranslateX/Y in pinned API | **Not exposed** | Current docs renamed/evolved this area; adapter has no transform. |
| Layers/background/foreground overlays | Yes | **Not exposed** | No `LayersBlock` or watermark model. |
| Inlined wrapping layout | Yes | **Not exposed** | No horizontal wrapping block. |
| Multi-column newspaper layout | Yes | **Not exposed** | No public multi-column model. |
| Line separators | Yes | **Not exposed** | Borders are used internally only. |
| Placeholder/prototyping | Yes | **Not exposed** | Development-oriented. |
| Rounded corners | Not found | **Version gap** | Current docs only relative to pinned API. |
| Shadow | Not found | **Version gap** | Current docs only relative to pinned API. |
| Z-index | Not found | **Version gap** | Current docs only relative to pinned API. |

## 3. Paging and conditional flow

Official sources: [Page break](https://www.questpdf.com/api-reference/page-break.html),
[EnsureSpace](https://www.questpdf.com/api-reference/ensure-space.html),
[ShowEntire](https://www.questpdf.com/api-reference/show-entire.html),
[Repeat](https://www.questpdf.com/api-reference/repeat.html),
[ShowOnce](https://www.questpdf.com/api-reference/show-once.html),
[SkipOnce](https://www.questpdf.com/api-reference/skip-once.html),
[StopPaging](https://www.questpdf.com/api-reference/stop-paging.html),
[ShowIf](https://www.questpdf.com/api-reference/show-if.html), and
[PreventPageBreak](https://www.questpdf.com/api-reference/prevent-page-break.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Explicit page break | Yes | **Supported** | `PageBreakBlock`; catalog sample is two pages. |
| Repeated table header | Yes | **Supported** | `HeaderRepeat.AllPages` uses `table.Header`; multipage sample. |
| First-page-only/no table header | Yes | **Supported** | `HeaderRepeat.FirstPage`/`None` + `HasHeader`. |
| Generic repeat/show-once/skip-once | Yes | **Not exposed** | No generic flow wrapper. |
| Ensure minimum first-page space | Yes | **Not exposed** | No `EnsureSpace` option. |
| Keep entire block on one page | Yes | **Not exposed** | No `ShowEntire` option. |
| Stop paging / conditional show | Yes | **Not exposed** | No public flow controls. |
| PreventPageBreak | Not found | **Version gap** | Current docs feature, absent from pinned XML. |
| Lazy/LazyWithCache | Yes | **Not exposed** | No lazy block or producer delegate in public API. |

## 4. Tables

Official sources: [Table basics](https://www.questpdf.com/api-reference/table/basics.html),
[cell style pattern](https://www.questpdf.com/api-reference/table/cell-style-pattern.html),
[headers and footers](https://www.questpdf.com/api-reference/table/header-and-footer.html),
[overlapping cells](https://www.questpdf.com/api-reference/table/overlapping-cells.html), and
[configurable tables](https://www.questpdf.com/concepts/dynamic-composition/configurable-tables.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Runtime-configured columns/rows | Yes | **Supported** | `TableBlock`, `TableColumn`, `TableRow`; financial sample. |
| Constant and relative columns | Yes | **Supported** | `TableColumnWidth.Constant(points)` and `TableColumnWidth.Relative(weight)`, validated as positive and finite. |
| Per-column/per-cell alignment | Yes | **Supported** | `TableColumn.Alignment`, `TableCell.Alignment`. |
| Empty cells | Yes | **Supported** | `TableCell.Empty` / `LocalizedText.Empty`. |
| Cell/row emphasis | Styling pattern | **Supported (curated)** | Bold + theme accent via `Emphasize`. |
| Zebra striping | Styling pattern | **Supported** | `TableOptions.StripeMode` (`None`, `PerRow`, `PerRowSpanGroup`). |
| Border toggle | Styling pattern | **Supported** | `TableOptions.Bordered`. |
| Grouped multi-row header | Yes | **Supported** | `TableColumnGroup`; financial sample (`Quarters`). |
| Header on all/first/no pages | Yes | **Supported** | `HasHeader` + `HeaderRepeat`; 4-page sample visually verified. |
| Table footer repeated on pages | Yes | **Not exposed** | No table-footer model. |
| Manual row/column placement | Yes | **Internal** | Adapter places every resolved cell explicitly, 1-based. |
| `ColumnSpan` | Yes | **Supported** | Schedule notes row; visually verified. |
| `RowSpan` | Yes | **Supported** | Schedule team cells; visually verified and regression-tested. |
| Arbitrary overlapping cells | Yes | **Not exposed intentionally** | Model prevents collisions; current validator returns `table.cell_span_collision`. |
| Arbitrary content inside cells | Yes | **Not exposed** | Cell content is text only; no nested blocks/images. |
| Full per-cell visual style | Yes | **Partial** | Alignment + emphasis only; padding/colors/borders are theme-fixed. |

## 5. Text and typography

Official sources: [Text basics](https://www.questpdf.com/api-reference/text/basics.html),
[text style](https://www.questpdf.com/api-reference/text/text-style.html),
[paragraph style](https://www.questpdf.com/api-reference/text/paragraph-style.html),
[style inheritance](https://www.questpdf.com/api-reference/text/style-inheritance.html),
[custom content](https://www.questpdf.com/api-reference/text/injecting-custom-content.html),
[page numbers](https://www.questpdf.com/api-reference/text/page-numbers.html),
[hyperlinks](https://www.questpdf.com/api-reference/hyperlink.html), and
[font management](https://www.questpdf.com/api-reference/text/font-management.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Plain text | Yes | **Supported** | `TextBlock` / `LocalizedText`. |
| Role-based typography | Pattern | **Supported (curated)** | Seven `TextRole`s; theme selects font size/color, headings bold. |
| Rich spans in one paragraph | Yes | **Not exposed** | One string per `TextBlock`; no span collection. |
| Font family | Yes | **Supported (name only)** | `ReportTheme.FontFamily`. |
| Font fallback chain | Yes | **Not exposed** | Pinned API accepts `string[]`; theme stores one family. |
| Font weight, italic, underline, strike, overline | Yes | **Partial/not exposed** | Adapter hard-codes bold for selected roles; no public options. |
| Background color per text span | Yes | **Not exposed** | Cell emphasis changes font color only. |
| Subscript/superscript | Yes | **Not exposed** | No rich-span model. |
| Line/letter/word spacing | Yes | **Not exposed** | No typography options. |
| Font features/ligatures | Yes | **Not exposed** | No OpenType feature model. |
| Paragraph alignment/justify | Yes | **Not exposed** | Table alignment is not paragraph alignment. |
| Paragraph spacing/indent/clamp | Yes | **Not exposed** | No paragraph model. |
| BreakAnywhere | Not found | **Version gap** | Present in current docs, absent from pinned XML. |
| External hyperlinks | Yes | **Not exposed** | No link target in logical text. |
| Sections/internal links | Yes | **Not exposed** | No section id/link model. |
| Current/total page numbers | Yes | **Supported (fixed footer)** | Not injectable in arbitrary text. |
| Section-relative page numbers | Yes | **Not exposed** | No sections. |
| Font discovery/registration/system fonts | Yes | **Not exposed** | Consumer can only name a family; adapter has no startup font options. |

## 6. Images, SVG and graphics

Official sources: [Image basics](https://www.questpdf.com/api-reference/image/basics.html),
[SVG](https://www.questpdf.com/api-reference/image/svg.html),
[dynamic images](https://www.questpdf.com/api-reference/image/dynamic.html),
[optimization](https://www.questpdf.com/api-reference/image/optimization.html),
[shared images](https://www.questpdf.com/api-reference/image/shared.html),
[complex graphics](https://www.questpdf.com/api-reference/complex-graphics.html), and
[SkiaSharp integration](https://www.questpdf.com/api-reference/skiasharp-integration.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| PNG/JPEG/BMP/WEBP raster image | Yes | **Supported** | Validated by format and rendered from bytes. |
| SVG | Yes | **Supported** | Dispatches to `.Svg(...)`; `/reports/catalog/svg`. |
| GIF/TIFF/PDF as an `ImageBlock` | Not documented as raster input | **Rejected** | Asset formats may exist for other uses, but image validator rejects them. |
| Physical width/height | Yes | **Supported** | Points/cm/mm/inch via `OptionalSize`; catalog sample uses points. |
| Percentage width/height | No direct unit | **Not supported** | Returns `image.percent_size_unsupported`; contract needs a relative-layout design. |
| FitWidth / FitHeight | Yes | **Supported** | `ImageFit.FitWidth`, `ImageFit.FitHeight`. `ImageFit.None` leaves the QuestPDF default. |
| FitArea/contain | Yes | **Supported** | `ImageFit.Contain`. |
| Unproportional fill | Raster only | **Supported** | `ImageFit.Fill`; SVG rejects it. |
| Cover/crop | No direct pinned descriptor | **Not exposed** | No `ImageFit` value approximates it; the enum only has exact modes. |
| Scale-down without upscaling | No direct pinned descriptor | **Not exposed** | No `ImageFit` value approximates it. |
| Per-image compression/DPI/original image | Yes | **Not exposed** | Pinned descriptors support these settings. |
| Shared/preloaded image object | Yes | **Not exposed** | Pinned `Image.FromFile/BinaryData/Stream`; adapter passes bytes each occurrence. Automatic path caching begins in 2025.4, after pinned version. |
| Dynamic image callback | Yes | **Not exposed intentionally** | Public API avoids renderer callbacks. |
| Dynamic SVG/canvas | Yes | **Not exposed intentionally** | Public API avoids executable drawing callbacks. |
| Charts | External integration | **External/not exposed** | Official pattern uses ScottPlot → SVG. Pre-generated SVG can be supplied as an asset. |
| Barcodes/QR codes | External integration | **External/not exposed** | Official pattern uses ZXing.Net → SVG. Pre-generated SVG can be supplied as an asset. |
| Maps | External service/pattern | **External/not exposed** | Fetch asynchronously before generation, then supply raster bytes as an asset. |
| Direct SkiaSharp canvas | External integration | **External/not exposed** | Deliberately not part of the renderer-neutral public API. |
| Image files as whole PDF pages | Yes (`Image` per page) | **Supported** | `ImageToPdfConverter` (PNG, JPEG, BMP, WebP, SVG; fixed or image-sized pages; `Contain`/`Fill`); `POST /tools/image-to-pdf`. No per-image compression or DPI setting. |

## 7. Navigation, lists and semantic structure

Official sources: [Lists](https://www.questpdf.com/api-reference/lists.html),
[Sections](https://www.questpdf.com/api-reference/section.html), and
[Accessibility](https://www.questpdf.com/concepts/accessibility.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Ordered/unordered/nested lists | Layout pattern | **Not exposed** | No `ListBlock`; can be modeled only as plain text/stack today. |
| Named sections | Yes | **Not exposed** | No section id on blocks. |
| Section links and TOC | Yes | **Not exposed** | No navigation model. |
| PDF outline/bookmarks | Current semantics | **Version gap / not exposed** | Current semantic headings can create outline; semantics absent in pinned API. |
| PDF/UA semantic tags | No | **Version gap** | Requires package upgrade and new semantic model. |
| Image alternative text | No semantic API | **Version gap / not exposed** | `ImageBlock` has no alt text. |
| Document/content language | No metadata language property found | **Version gap / not exposed** | Culture currently only localizes values. |

## 8. Output formats and PDF operations

Official sources: [Generating output](https://www.questpdf.com/concepts/generating-output.html),
[document operations](https://www.questpdf.com/concepts/document-operations.html), and
[merging generated documents](https://www.questpdf.com/concepts/merging-documents.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| PDF to byte array | Yes | **Supported** | `ReportOutputBytes`. |
| PDF to stream/file stream | Yes | **Supported** | `ReportOutputStreamWriter`; caller may pass a `FileStream`. |
| True non-buffered streaming | QuestPDF needs seekable generation target | **Not supported** | The PDF is written directly into a seekable, empty destination (byte output). Any other stream, such as `HttpResponse.Body`, receives a copy of a `MemoryStream`; ownership is preserved but the full PDF is buffered. |
| SVG output (one per page) | Yes | **Not exposed** | Adapter output contract is PDF only. |
| Raster image output per page | Yes | **Not exposed** | `GenerateImages` not wrapped. |
| XPS output | Present in pinned API | **Not exposed** | Not in adapter output contract. |
| Merge generated documents | Yes | **Not exposed** | No multi-document request/output. |
| Load/select/reorder existing PDF pages | Yes | **Not exposed** | Document Operations starts in QuestPDF 2024.12. |
| Merge existing PDFs | Yes | **Not exposed** | `DocumentOperation.MergeFile` exists in pinned API. |
| Overlay/underlay PDFs | Yes | **Not exposed** | Exists in pinned API. |
| Encryption and permissions | Yes | **Not exposed** | Exists in pinned API; secrets require careful configuration/redaction. |
| Attachments and XMP extension | Yes | **Not exposed** | Exists in pinned API. |
| Linearization | Yes | **Not exposed** | `DocumentOperation.Linearize` exists in pinned API. |
| Decrypt/remove restrictions | Not found | **Version gap** | Present in current docs, absent from pinned XML. |

## 9. Reuse, dynamic composition and performance

Official sources: [Components](https://www.questpdf.com/concepts/code-patterns/components.html),
[dynamic components](https://www.questpdf.com/concepts/code-patterns/dynamic-components.html),
[Lazy](https://www.questpdf.com/api-reference/lazy.html), and
[mixed content blocks](https://www.questpdf.com/concepts/dynamic-composition/mixed-content-blocks.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Reusable components | Yes | **Supported internally** | Renderer and shared layout are reusable; consumers use logical blocks rather than QuestPDF `IComponent`. |
| Runtime mixed block hierarchy | Pattern | **Supported (curated)** | Closed set: text/table/image/stack/page-break. |
| Arbitrary custom block/component | Yes | **Not exposed intentionally** | Would leak callbacks/QuestPDF types and break renderer independence. |
| Dynamic component with page context/state | Yes | **Not exposed** | No page-context component model. |
| Per-page table subtotals | Dynamic component pattern | **Not exposed** | Current totals are ordinary rows, not page-aware. |
| Lazy/LazyWithCache | Yes | **Not exposed** | Large reports materialize logical rows/blocks before render. |
| Asset resolution batching | N/A | **Partial** | Assets are fetched sequentially; declarations are separate from body discovery. |

## 10. Development and diagnostics tools

Official sources: [Companion usage](https://www.questpdf.com/companion/usage.html),
[Companion features](https://www.questpdf.com/companion/features.html),
[legacy previewer](https://www.questpdf.com/document-previewer.html),
[DebugArea](https://www.questpdf.com/api-reference/debug-area.html), and
[DebugPointer](https://www.questpdf.com/api-reference/debug-pointer.html).

| Capability | 2025.1.1 | This library | Evidence / exact boundary |
| --- | --- | --- | --- |
| Companion App / `ShowInCompanion` | Yes (2024.10+) | **Tooling, not integrated** | Useful for adapter/sample development; should never run in production. |
| Legacy Previewer | Legacy | **Out of scope** | Officially replaced by Companion. |
| DebugArea / DebugPointer | Yes | **Not exposed** | Adapter has no diagnostic layout mode. |
| Layout exception diagnostics | Yes | **Sanitized only** | Public result hides QuestPDF internals; the exception is logged through the optional `ILogger` of the renderer. |

## Samples and evidence

| Endpoint / artifact | Features demonstrated |
| --- | --- |
| `/reports/invoice/bytes` | PDF bytes, localization/fallback, simple table. |
| `/reports/invoice/stream` | Stream ownership and `RequestAborted` propagation (with full buffering documented). |
| `/reports/invoice/themed` | Custom theme selection. |
| `/reports/invoice/landscape` | Letter landscape + request metadata overrides. |
| `/reports/catalog/bytes` | All logical block types + raster asset + explicit image size. |
| `/reports/catalog/svg` | SVG asset rendered through QuestPDF SVG API. |
| `/reports/financial/bytes` | Grouped headers, striping, alignment, empty cells and emphasized totals. |
| `/reports/financial/multipage` | 4-page table with grouped/column header repeated on every page. |
| `/reports/schedule/bytes` | Body-cell `RowSpan` and `ColumnSpan`, visually verified. |
| `/reports/corporate-financial/bytes` | Branded A3 landscape report with SVG logo/chart, 11-column grouped statement, business-area RowSpan, note ColumnSpan, subtotals, variance and KPIs. |
| `/reports/operations/bytes` | The most complete report: every block, text role, spacing token, table feature and image fit. |
| `/reports/contract/bytes` | Service contract: `legal` theme, clauses, schedule table and signature page. |
| `POST /tools/image-to-pdf` | Image files converted to PDF pages with `ImageToPdfConverter`. |
| `/reports/fail/*` | Typed 400/404/422/500 and cancellation examples. |

Generated PDFs live under `samples/_generated-pdfs/`.

## Remaining gaps, ordered by risk/value

### P0 — correctness of existing contracts (Resolved)

All eight P0 items have been resolved and covered by automated unit, integration and property-based tests:

1. **Resolved:** `ImageFit` was redesigned around QuestPDF's exact native modes (`Contain`, `FitWidth`, `FitHeight`, `Fill`, `None`), eliminating silent approximations.
2. **Resolved:** `CustomPageSize` (Width, Height, physical `SizeUnit`) was added to `ReportRenderOptions`, validated in `RequestValidator`, and rendered in `SharedLayoutDocument`.
3. **Resolved:** `TableColumn.Width` was replaced with the typed `TableColumnWidth` (`Relative` / `Constant`) value object and validated for positive finite values in `TableLayoutValidator`.
4. **Resolved:** `ReportGenerationPipeline` automatically discovers pure `LocalizationKey` references (`LocalizedText.FromKey`) and `ImageBlock` `AssetIdentifier`s by traversing `ReportDocument.Body`.
5. **Resolved:** `QuestPdfReportRenderer` validates both `Layout` (`standard`) and registered `Theme` identifiers via `ThemeRegistry.TryResolve`, returning typed `rendering.layout_not_found` / `rendering.theme_not_found` errors instead of silently falling back.
6. **Resolved:** Destination stream write failures around `CopyToAsync` are captured and mapped to a sanitized `stream.write_failed` error; cancellation behavior around synchronous `GeneratePdf` is documented in XML docs.
7. **Resolved:** `AddIATecReports` wires `FileSystemAssetProvider`, `RemoteAssetProvider` (with automatic redirects disabled) or `CompositeAssetProvider` according to `AssetPolicyOptions`, without initializing HTTP transport when remote assets are disabled.
8. **Resolved:** `QuestPdfLicenseValidator.Configure` detects conflicting license selections after process initialization and returns `questpdf.license.conflict`, while keeping repeated calls with the same license idempotent.

### P1 — high-value report features

- Configurable page margins/color and configurable header/footer slots.
- Rich text spans, paragraph styles, hyperlinks, lists, named sections and TOC.
- Generic row/inlined/multi-column/layer blocks and page-flow controls
  (`EnsureSpace`, `ShowEntire`, repeat/show-once/skip-once).
- Font registration/fallback and RTL content direction.
- Table footer and arbitrary block content inside cells.
- SVG/raster page output if non-PDF delivery is a product requirement.

### P2 — compliance, security and PDF post-processing

- Expose safe, typed `DocumentSettings` options (compression, image quality,
  DPI, PDF/A).
- Plan a controlled QuestPDF upgrade before adding PDF/UA semantic tagging,
  alternative text and language metadata.
- Add an optional, isolated PDF-operations package for merge/page selection,
  overlay/underlay, encryption, attachments and linearization. Do not mix
  secrets or file-system operations into renderer-neutral abstractions.

### P3 — advanced/external capabilities

- Companion/debug workflow for maintainers.
- Dynamic components/lazy composition for very large reports.
- Charts, barcodes, maps and custom graphics as optional adapters that produce
  approved SVG/raster assets; avoid forcing ScottPlot, ZXing, Mapbox or
  SkiaSharp dependencies on every consumer.

## Verification policy

A successful `GeneratePdf` call is not sufficient for visual features. Every
layout feature must have:

1. a focused model/validation test;
2. a runnable sample;
3. a generated semantic or visual regression artifact;
4. visual inspection for placement-sensitive behavior (spans, repeated headers,
   clipping, page flow, RTL and accessibility).

Content in this document was rephrased from the linked official QuestPDF documentation for compliance with licensing restrictions.
