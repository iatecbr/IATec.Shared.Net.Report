# Changelog — IATec.Shared.Net.Report.AspNetCore
All notable changes to `IATec.Shared.Net.Report.AspNetCore` are documented in this file.
Format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and independent [Semantic Versioning](https://semver.org/spec/v2.0.0.html).
## [Unreleased]
## [1.0.0] - 2026-12-03
Initial stable release.
### Added
- ASP.NET Core 10 integration via a single `FrameworkReference` (`Microsoft.AspNetCore.App`) targeting `net10.0` with zero runtime ASP.NET Core package dependencies.
- `ReportLibraryServiceCollectionExtensions.AddIATecReports` and `IReportLibraryBuilder` (`AddDefinition`, `UseRenderer`, `UseRenderer<T>(Func<IServiceProvider, T>)`) wiring local, remote (when explicitly enabled) or composite asset providers. Options use the options pattern (`IOptions<ReportLibraryOptions>`), loggers are injected, `IReportGenerator` is a singleton and remote connections to non-public addresses are refused by default through the guarded transport of Core (`RemoteAssetProvider(policy, logger)`, with the registered `ILogger<RemoteAssetProvider>`).
- `ReportStartupValidator` and automatic `IHostedService` startup validation enforcing single renderer cardinality, supported/default/fallback cultures, `AssetPolicy` validity and definition registration (in the registered `IReportRegistry`), paired with idempotent `IServiceProvider.ValidateIATecReports()`. Errors are `ReportError` values with `startup.*` codes.
- `ReportResultHttpMapper.ToHttpResult` mapping byte outputs to `200 application/pdf` with header-injection-safe `Content-Disposition` filenames and failures to Problem Details by error code (`400` validation and unknown layout/theme, `404`, `422`, `500` including `definition.failed` and `registry.conflict`, `502` remote download failures, `504` asset timeout).
- `ReportResultHttpMapper.StreamAsync` streaming directly to `HttpResponse.Body` with `HttpContext.RequestAborted` propagation, pre-start Problem Details and mid-stream response abort.
- Complete XML documentation enforced as errors in Release builds (`CS1591`).
