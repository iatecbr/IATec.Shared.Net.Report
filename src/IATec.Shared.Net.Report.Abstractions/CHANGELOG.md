# Changelog — IATec.Shared.Net.Report.Abstractions
All notable changes to `IATec.Shared.Net.Report.Abstractions` are documented in this file.
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and independent [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
## [Unreleased]
## [1.0.0-rc.1] - 2026-12-02
Release candidate of 1.0.0, published to validate the release pipeline.
### Added
- Renderer-neutral public contracts targeting `net10.0` and `net481` (.NET Framework 4.8.1), with `FluentResults` (`Result<ReportContent>`). net481-only code is isolated in `src/Compat`.
- Single error model `ReportError` (stage, stable code, safe metadata, `FieldPath`, `ForField`, `Validation`) and `ReportErrorCodes` with every stable error code, including the `image_to_pdf.*` codes of the image converter.
- Validated ordinal value objects: `ReportIdentifier` (1–128 chars), `AssetIdentifier` (1–256 chars, relative path grammar), `LocalizationKey`, `ThemeIdentifier`, `LayoutIdentifier`, `SpacingToken`, `OptionalSize`, `CustomPageSize` and `TableColumnWidth`.
- Typed logical document model: `ReportDocument`, `DocumentMetadata`, `TextBlock`, `TableBlock` (with `TableColumnGroup`, `TableCell` spans, emphasis and `TableOptions.StripeMode`: `None`, `PerRow`, `PerRowSpanGroup`), `ImageBlock` (exact `ImageFit` modes), `StackBlock` and `PageBreakBlock`.
- Immutable request/output contracts: `ReportRequest<TData>`, `ReportOutputBytes`, `ReportOutputStreamWriter`, `ReportRenderOptions` (with `ReportRenderOptions.Standard`), `DocumentMetadataOptions`, `ReportContentBytes` and `ReportContentStreamWriter`, plus `ReportDefaults`.
- Replaceable service ports: `IReportDefinition<TData>`, `IReportRegistry` (including `Register(ReportIdentifier, IReportDefinition)` for data types known only at run time), `ILocalizationService`, `IAssetProvider`, `IReportRenderer` and `IReportGenerator`.
- Types organised by namespace: `Models`, `Requests`, `Results`, `Rendering` (`Resolved*`) and `Interfaces`.
- Complete XML documentation enforced as errors in Release builds (`CS1591`).
