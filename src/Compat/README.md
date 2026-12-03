# Compat: .NET Framework 4.8.1 (net481) support

`IATec.Shared.Net.Report.Abstractions`, `IATec.Shared.Net.Report.Core` and `IATec.Shared.Net.Report.QuestPdf` target
`net10.0;net481`. `IATec.Shared.Net.Report.AspNetCore` targets `net10.0` only.

There is no separate "Framework" package. Everything that exists only because of
net481 lives in this folder or in sibling `*.NetFramework.cs` files, so it can be
found and removed in one pass.

## Layout

```
src/Compat/
  Compat.props   imported by the three multi-targeted csproj files; every item is
                 conditioned on TargetFramework == net481
  Polyfills/     types the compiler needs (IsExternalInit, RequiredMember, ...)
  Shims/         substitutes for BCL members missing from net481
```

All types here are `internal`. They are compiled into each assembly through
`Compat.props` (`Link="Compat\..."`), so no assembly exposes them and nothing can
conflict across packages.

## Rules

1. **No `#if NETFRAMEWORK` / `NET481` / `NETSTANDARD` outside `src/Compat`.** An
   architecture test (`NetFrameworkCompatibilityTests`) fails the build otherwise.
2. When behavior must differ per platform, put it behind a small `internal static`
   helper and give each platform its own complete file with the same type name:
   - `Foo.NetFramework.cs` is compiled only for net481.
   - `Foo.Modern.cs` is compiled only for net10.0.
   - Callers use `Foo.Method(...)` and contain no `#if`. Both targets are built on every
     build, so a signature that drifts between the two files fails the build.
   - Only when a platform member must be an `override` inside an existing class (for
     example `NonDisposingWriteStream`), make that internal class `partial` and put the
     override in `*.Modern.cs`. Never make a public class `partial` for this.
   - Selecting the file at compile time has no runtime cost: there is no branching,
     interface or DI lookup, and the JIT can inline the helper.
3. Prefer a shim over editing call sites. Shims use C# 14 extension members, so
   `ArgumentNullException.ThrowIfNull(x)` or `double.IsFinite(x)` compile unchanged.
   Edit call sites only when no shim is possible (for example `ValueTask.FromResult`,
   because the static `ValueTask` class does not exist on net481).
4. The public API is identical on both targets. Do not expose types that exist on
   only one of them (this is why `FrozenSet` is not used in public options).
5. `ImplicitUsings` does not include `System.Net.Http` on net481. Keep an explicit
   `using System.Net.Http;` in files compiled for net481 that use `HttpClient` types.
6. NuGet packages needed only on net481 are declared in `Compat.props`, with
   versions in `Directory.Packages.props`.

## What is shimmed or split

| Modern API | net481 treatment | Where |
| --- | --- | --- |
| `IsExternalInit`, `required`, `CompilerFeatureRequired`, `CallerArgumentExpression`, `NotNullWhen` and related attributes | Polyfills | `Polyfills/` |
| `ArgumentNullException.ThrowIfNull` | Shim | `Shims/ArgumentShims.cs` |
| `double.IsFinite`, `float.IsFinite` | Shim | `Shims/NumericShims.cs` |
| `Enum.IsDefined<T>` | Shim | `Shims/EnumShims.cs` |
| `OperatingSystem.IsWindows` | Shim (always `true`) | `Shims/OperatingSystemShims.cs` |
| `string.StartsWith(char)`, `EndsWith(char)`, `Contains(char)` | Shim | `Shims/StringShims.cs` |
| `Stream.ReadAsync(Memory<byte>, ct)`, `Stream.WriteAsync(ReadOnlyMemory<byte>, ct)`, `Stream.CopyToAsync(Stream, ct)` | Shim | `Shims/StreamShims.cs` |
| `HttpContent.ReadAsStreamAsync(ct)` | Shim | `Shims/HttpContentShims.cs` |
| `Encoding.GetString(ReadOnlySpan<byte>)` | Shim | `Shims/EncodingShims.cs` |
| `FileInfo.LinkTarget` / `ResolveLinkTarget` | Split. net481 treats any reparse point as unverifiable and the provider fails closed (`asset.outside_root`). | `SymbolicLinks.NetFramework.cs` / `.Modern.cs` (helper used by `FileSystemAssetProvider`) |
| `HttpRequestMessage.Version20` / `VersionPolicy` | Split. net481 does not request HTTP/2. | `Http2Preference.NetFramework.cs` / `.Modern.cs` (helper used by `RemoteAssetProvider`) |
| `Stream.WriteAsync(ReadOnlyMemory<byte>, ct)` override | Split. net481 has no such virtual member. | `NonDisposingWriteStream.Modern.cs` |
| `FrozenSet`, `FrozenDictionary`, `Lock`, `ValueTask.FromResult`, range indexers on spans | Not used anywhere. Replaced by `Immutable*` collections, `object` locks, `new ValueTask<T>(...)` and `Slice`. | call sites |

## Consumer notes

- QuestPDF 2025.1.1 ships `netstandard2.0` and copies its native binaries for
  Windows x64/x86 on .NET Framework. Consumers must build for x64 or x86, not
  AnyCPU with "Prefer 32-bit".
- `IATec.Shared.Net.Report.AspNetCore` is not available on net481.
- On net481 the file provider cannot read link targets. Any reparse point inside an
  authorized root is rejected rather than followed.

## Testing

- `tests/IATec.Shared.Net.Report.Tests.NetCore` (net10.0) runs everywhere.
- `tests/IATec.Shared.Net.Report.Tests.NetFramework` (net481, x64) links the shared tests (Abstractions, Core and QuestPdf)
  and adds net481-only tests under `NetFramework/`: public API surface and polyfills, junction rejection,
  `Http2Preference` and a full pipeline with QuestPDF. Core and QuestPdf list its assembly name in
  `InternalsVisibleTo`. Its `TestShims.cs` provides the few BCL
  members the tests need, in the namespace `IATec.Shared.Net.Report.Tests` (parent of both test projects), so they
  do not clash with the internal shims of Core and QuestPdf. On macOS and Linux the project is compiled but not executed (`IsTestProject` is false); the
  tests must be run on Windows; the CI pool is Linux and does not execute them.
- `tests/IATec.Shared.Net.Report.PackageSmoke` is a net481 console app that consumes the packed `.nupkg` files.
  Run `pwsh eng/scripts/run-package-smoke.ps1` on Windows. On any OS the project can be restored and built
  against the local feed, which validates the dependency graph and the generated binding redirects.

## Removing net481 support

1. Delete `src/Compat/`.
2. In `Abstractions`, `Core` and `QuestPdf` csproj files: replace
   `<TargetFrameworks>net10.0;net481</TargetFrameworks>` with
   `<TargetFramework>net10.0</TargetFramework>` and delete the `Compat.props` import.
3. Delete every `*.NetFramework.cs`. Rename each `*.Modern.cs` to its plain name
   (for example `SymbolicLinks.cs`). For `NonDisposingWriteStream`, fold the `.Modern.cs`
   override into the main file and drop `partial` and the `Inner` property.
4. Remove `System.Collections.Immutable`, `System.Memory` and
   `System.Threading.Tasks.Extensions` from `Directory.Packages.props`.
5. Delete `NetFrameworkCompatibilityTests`, the net481 asserts in
   `NuGetPackagingTests`, and the `MultiTargetedPackages` set in `PublicApiPurityTests`.
6. Delete `tests/IATec.Shared.Net.Report.Tests.NetFramework`, `tests/IATec.Shared.Net.Report.PackageSmoke`,
   `eng/scripts/run-package-smoke.ps1` and, if you add it to a Windows pipeline, the net481 test and smoke test steps, and remove the
   `...Tests.NetFramework` line from the `InternalsVisibleTo` of Core, QuestPdf and AspNetCore.
7. Update `docs/compatibility-matrix.md` and the package READMEs.
