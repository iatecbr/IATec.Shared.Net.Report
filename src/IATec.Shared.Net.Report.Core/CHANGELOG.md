# Changelog — IATec.Shared.Net.Report.Core
All notable changes to `IATec.Shared.Net.Report.Core` are documented in this file.
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and independent [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
## [Unreleased]
## [1.0.0-rc.1] - 2026-12-02
Release candidate of 1.0.0, published to validate the release pipeline.
### Added
- Targets `net10.0` and `net481`. On net481 the local file provider rejects reparse points (link targets cannot be verified) and HTTP/2 is not requested.
- `ReportGenerationPipeline` executing the five-stage linear flow (Validation → Definition → Localization → Assets → Rendering) with strict short-circuiting, cooperative cancellation and caller-owned stream preservation. It accepts an optional `TimeProvider` and `ILogger`; failures returned as sanitized errors are logged with the underlying exception. Table and image-layout validation runs right after the definition, before localization and assets.
- Automatic discovery of pure `LocalizationKey` references and `ImageBlock` asset identifiers from `ReportDocument.Body`.
- `ReportRegistry` with atomic ordinal-keyed `Register`, `Resolve`, `Replace` and `Remove` operations and immutable snapshot inspection.
- Deterministic `RequestValidator`, `TableLayoutValidator` (typed `TableColumnWidth`, grouped headers, spans, collisions), public `RowSpanTracker` (so custom renderers place cells exactly like the validator) and `ImageBlockValidator` (supported formats, exact `ImageFit`, physical dimensions).
- `DictionaryLocalizationService` with supported culture enforcement, default culture selection and fallback culture resolution independent of thread culture.
- Controlled asset subsystem: `AssetPolicyOptions` (`ImmutableHashSet` collections, identical API on every target), `AssetPolicyValidator`, `FileSystemAssetProvider` (root containment, every path component resolved so symbolic links cannot leave the root, bounded reads, content-signature detection), `RemoteAssetProvider` (`Uri` base URL, fail-closed scheme/host allowlists, user-info rejection, max 5 redirects, independent timeout, bounded downloads, refusal of loopback/private/non-public addresses by default via `RemoteNetworkPolicy.IsPublicAddress` and `RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses`) and `CompositeAssetProvider`.
- Complete XML documentation enforced as errors in Release builds (`CS1591`).
