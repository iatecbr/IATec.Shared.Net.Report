# IATec.Shared.Net.Report

Renderer-neutral report generation library for .NET. A report is described as a
logical document (text, table, image, stack and page-break blocks), then
validated, localized, enriched with controlled assets and rendered to PDF.

Handleable failures are returned as `FluentResults.Result` with typed errors
(stage, stable code, safe metadata). Exceptions are reserved for unexpected
conditions.

The QuestPDF package also converts images (PNG, JPEG, BMP, WebP and SVG) straight
into a PDF, one page per image, with `ImageToPdfConverter` (no report definition needed).

## Packages

| Package | Purpose | Depends on |
| --- | --- | --- |
| `IATec.Shared.Net.Report.Abstractions` | Public contracts and the logical document model. No project references. | FluentResults |
| `IATec.Shared.Net.Report.Core` | Generation pipeline, registry, validation, localization and asset providers. | Abstractions |
| `IATec.Shared.Net.Report.QuestPdf` | QuestPDF renderer adapter, themes, license configuration and image-to-PDF conversion. | Abstractions, Core, QuestPDF |
| `IATec.Shared.Net.Report.AspNetCore` | Dependency injection, startup validation and HTTP result mapping. | Abstractions, Core, ASP.NET Core shared framework |

Each package has its own `README.md` and `CHANGELOG.md` under `src/IATec.Shared.Net.Report.<Package>/`.
Versions are independent per package and live in `eng/versions.json`.

`Abstractions`, `Core` and `QuestPdf` target `net10.0` and `net481` (.NET Framework 4.8.1).
`AspNetCore` targets `net10.0` only. net481-specific code is isolated in `src/Compat`
(see `src/Compat/README.md`); there is no separate Framework package.

## Pipeline

```
Validation -> Definition -> Localization -> Assets -> Rendering
```

The pipeline stops at the first failed stage and honors cooperative
cancellation.

## Requirements

- .NET 10 SDK (pinned in `global.json`).
- A QuestPDF license chosen explicitly by the consuming application. See
  `THIRD-PARTY-NOTICES.md` and `src/IATec.Shared.Net.Report.QuestPdf/README.md`.

## Build and test

```bash
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

Warnings are errors, and XML documentation is required in Release builds. Unused usings are build errors (`IDE0005`).
CI (`azure-pipelines.yml`) restores in locked mode, publishes coverage (`dotnet tool restore` installs ReportGenerator),
checks `eng/dependency-inventory.json` and licenses (`dotnet run eng/scripts/dependency-inventory.cs -- --check`)
compiles the net481 targets, and pushes the packages to the `IATec.Community` feed. It starts automatically on `main` and can be run manually
from any branch. The agent pool
(`IATec-Builds-Agents`) is Linux, so the net481 tests and the net481 package smoke test are not executed in CI: run them
on Windows before a release (see the header of `azure-pipelines.yml`).
Package versions are managed centrally in `Directory.Packages.props` and locked
with `packages.lock.json`.

## Samples

`samples/IATec.Shared.Net.Report.Samples` is a runnable ASP.NET Core app with one endpoint
per feature (bytes and stream output, themes, localization, tables, images,
failure cases).

```bash
dotnet run --project samples/IATec.Shared.Net.Report.Samples
```

See `samples/IATec.Shared.Net.Report.Samples/README.md`.

## Repository layout

```
src/        Library packages and src/Compat (net481 polyfills and shims)
tests/      Tests.NetCore (net10.0: unit, architecture, packaging, end-to-end), Tests.NetFramework (net481) and PackageSmoke (net481 consumer of the packages)
samples/    Runnable sample application
docs/       Compatibility matrix, QuestPDF feature matrix, improvement plan
eng/        Versions, package paths, license allowlist, dependency inventory and scripts
.kiro/      Requirements, design and task list of the library
```

## Architecture rules

Project references are restricted and checked at build time
(`Directory.Build.targets`) and by tests (`tests/IATec.Shared.Net.Report.Tests.NetCore/Architecture`):

- `Abstractions` references no other project.
- `Core` references only `Abstractions`.
- `QuestPdf` and `AspNetCore` reference only `Abstractions` and `Core`.
- Only `QuestPdf`, `Samples` and `Tests` may reference QuestPDF.

## License

MIT. See `LICENSE`.
