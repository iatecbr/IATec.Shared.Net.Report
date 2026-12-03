# Compatibility Matrix

## QuestPDF Documentation Baseline

- Repository build pin: **QuestPDF 2025.1.1** (`Directory.Packages.props`).
- Latest stable available at the 2026-10-26 audit: **2026.9.1**
  ([official NuGet version index](https://api.nuget.org/v3-flatcontainer/questpdf/index.json)).
- The public website tracks the current release, so a documented feature is not
  assumed to exist in the pinned package. See the
  [version-aware QuestPDF feature matrix](questpdf-feature-matrix.md).
- The initial published dependency range below is historical design metadata,
  not evidence that the adapter is compatible with every version in the range;
  release validation must verify the exact candidate package.

## Dependency update evaluation

- **QuestPDF**: latest stable on NuGet is 2026.9.2 (checked during the improvement plan). The repository stays on 2025.1.1 until a dedicated change validates the feature matrix, licensing terms and the declared range `[2025.1.1, 2026.0.0)` against the exact candidate package.
- **xunit**: latest is the `xunit.v3` 4.0.x line. The test project stays on xunit 2.9.3 because v3 turns test projects into executables and requires migrating FsCheck.Xunit and the runner configuration. That migration is independent of the library.

## IATec.Shared.Net.Report.Abstractions

| Package Version | Minimum .NET Version | Target Framework |
|-----------------|---------------------|------------------|
| 1.0.0      | .NET 10 / .NET Framework 4.8.1 | net10.0, net481 |

## IATec.Shared.Net.Report.Core

| Package Version | Minimum .NET Version | Target Framework | Abstractions Range |
|-----------------|---------------------|------------------|--------------------|
| 1.0.0      | .NET 10 / .NET Framework 4.8.1 | net10.0, net481 | [1.0.0, 2.0.0)     |

## IATec.Shared.Net.Report.QuestPdf

| Package Version | Minimum .NET Version | Target Framework | Abstractions Range | Core Range | QuestPDF Range |
|-----------------|---------------------|------------------|--------------------|------------|----------------|
| 1.0.0      | .NET 10 / .NET Framework 4.8.1 | net10.0, net481 | [1.0.0, 2.0.0)     | [1.0.0, 2.0.0) | [2025.1.1, 2026.0.0) |

## IATec.Shared.Net.Report.AspNetCore

| Package Version | Minimum .NET Version | Target Framework | Abstractions Range | Core Range | ASP.NET Core Range |
|-----------------|---------------------|------------------|--------------------|------------|--------------------|
| 1.0.0      | .NET 10             | net10.0          | [1.0.0, 2.0.0)     | [1.0.0, 2.0.0) | [10.0.0, 11.0.0)   |

## .NET Framework 4.8.1 (net481)

- `Abstractions`, `Core` and `QuestPdf` also ship a `net481` build. `AspNetCore` does not.
- There is no separate Framework package. net481-specific code is isolated in `src/Compat`
  (see `src/Compat/README.md`).
- QuestPDF native binaries exist for Windows x64/x86 only. net481 consumers must not run AnyCPU
  with "Prefer 32-bit".
- On net481 remote assets cannot block private network addresses: the guarded transport
  (`RemoteAssetHttpClientFactory`, `new RemoteAssetProvider(policy, logger)`) throws `PlatformNotSupportedException`
  unless `RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses` is `true`. Enable it only for trusted hosts.
- On net481 the file asset provider rejects any reparse point (symlink or junction) because link
  targets cannot be resolved without P/Invoke. HTTP/2 is not requested for remote assets.
- net481 builds are compiled on every build. The net481 tests (`IATec.Shared.Net.Report.Tests.NetFramework`) and
  the package smoke test run only on Windows. The CI pool (`IATec-Builds-Agents`) is Linux, so the pipeline compiles
  the net481 targets and packs them but does not execute the net481 tests; run them on a Windows machine before a
  release. On macOS and Linux the net481 test project is compiled but not executed.

## Support Policy

- Each package follows independent Semantic Versioning (MAJOR.MINOR.PATCH)
- MAJOR version increments indicate breaking changes
- MINOR version increments indicate backward-compatible features
- PATCH version increments indicate backward-compatible bug fixes
- When a .NET or ASP.NET Core version loses support, the affected package's changelog will document the planned removal before the breaking release
