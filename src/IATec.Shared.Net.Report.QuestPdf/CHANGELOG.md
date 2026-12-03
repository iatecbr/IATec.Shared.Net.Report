# Changelog — IATec.Shared.Net.Report.QuestPdf
All notable changes to `IATec.Shared.Net.Report.QuestPdf` are documented in this file.
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and independent [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
## [Unreleased]
## [1.0.0-rc.1] - 2026-12-02
Release candidate of 1.0.0, published to validate the release pipeline.
### Added
- `QuestPdfReportRenderer` encapsulating QuestPDF `2025.1.1` entirely inside the adapter assembly with zero QuestPDF types exposed in the public API. Targets `net10.0` and `net481` (QuestPDF native binaries: Windows x64/x86 only on net481).
- `QuestPdfLicenseKind`, `QuestPdfRendererOptions`, `QuestPdfConfigurationError` and `QuestPdfLicenseValidator` requiring explicit license selection (`Community`, `Professional` or `Enterprise`), idempotent re-configuration and conflict detection (`questpdf.license.conflict`). `QuestPdfReportRenderer(QuestPdfRendererOptions, ThemeRegistry?, ILogger?)` configures the license when the renderer is created.
- `SharedLayoutDocument` supporting all standard page sizes (A0–A6, B0–B6, Letter, Legal, Executive), `PageSize.Custom` with `CustomPageSize`, portrait/landscape orientation, request-level PDF metadata overrides and repeated header/footer with `current / total` page numbering. The PDF is written straight into a seekable, empty destination; other destinations use a buffer.
- Typed `ReportTheme` (page margin and header, footer, content and table paddings) and `ThemeRegistry` with strict layout (`standard`) and theme validation (`rendering.layout_not_found`, `rendering.theme_not_found`).
- Block renderers for text, rich tables (typed `TableColumnWidth`, `ColumnSpan`, `RowSpan`, grouped/repeated headers, striping, emphasis), raster/SVG images (exact native `ImageFit` modes), stacks and page breaks.
- `ImageToPdfConverter`: converts PNG, JPEG, BMP, WebP and SVG images into a PDF with one page per image (`Convert` to bytes, `ConvertAsync` to a stream). `ImageToPdfOptions` selects fixed pages (preset or custom size, automatic or explicit orientation, margin, `Contain`/`Fill`) or `ImagePageSizing.FitToImage` (page = pixel size at a given DPI, raster only). Input is validated (10 MiB limit, format by signature, decodability) and failures are returned as `image_to_pdf.*` errors.
- Sanitized error mapping for QuestPDF rendering failures (`rendering.failed`) and destination stream write failures (`stream.write_failed`); details are logged.
- Complete XML documentation enforced as errors in Release builds (`CS1591`).
