# IATec.Shared.Net.Report.Core

Renderer-neutral orchestration, registration, validation, localization and
controlled asset access for `IATec.Shared.Net.Report`.

## Supported frameworks
`net10.0` and `net481`. See `src/Compat/README.md` for net481 behavior differences.
## Install

```bash
dotnet add package IATec.Shared.Net.Report.Core
```

## Generation pipeline

The pipeline is linear and short-circuits on the first failed stage:

1. Validation
2. Definition resolution
3. Localization
4. Asset resolution
5. Rendering

Every expected failure is returned through FluentResults with a typed
`ReportError`. The same cooperative `CancellationToken` is passed to
localization, asset I/O and rendering, with checks between stages.

## Basic example

```csharp
using System.Collections.Immutable;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Core.Registry;

// 1. Define your data
public sealed record InvoiceData(string Number, decimal Total);

// 2. Create a report definition
public sealed class InvoiceDefinition : IReportDefinition<InvoiceData>
{
    public Type DataType => typeof(InvoiceData);
    public ReportDocument Create(object data) => Create((InvoiceData)data);
    
    public ReportDocument Create(InvoiceData data) => new(
        new DocumentMetadata($"Invoice {data.Number}"),
        [
            new TextBlock(LocalizedText.FromString($"Invoice {data.Number}"), TextRole.Title),
            new TextBlock(LocalizedText.FromString($"Total: {data.Total:N2}"), TextRole.Body),
        ],
        ImmutableHashSet<LocalizationKey>.Empty,
        ImmutableHashSet<AssetIdentifier>.Empty);
}

// 3. Register definition
var registry = new ReportRegistry();
registry.Register(ReportIdentifier.Create("invoice"), new InvoiceDefinition());

// 4. Generate report (with proper dependencies injected)
// var generator = new ReportGenerationPipeline(registry, localization, assetProvider, renderer);
// var request = new ReportRequest<InvoiceData>(
//     ReportIdentifier.Create("invoice"),
//     new InvoiceData("INV-001", 1250.00m),
//     new ReportOutputBytes());
// 
// Result<ReportContent> result = await generator.GenerateAsync(request);
// 
// if (result.IsSuccess)
// {
//     var content = result.Value;
//     if (content is ReportContentBytes bytes)
//     {
//         File.WriteAllBytes($"{content.FileName}", bytes.Value.ToArray());
//     }
// }
```

## Registry

`ReportRegistry` uses ordinal ids and concurrent operations:

- `Register<TData>` and `Register(ReportIdentifier, IReportDefinition)` — fail with `registry.conflict` when already registered.
- `Resolve` — returns the definition or typed not-found/type-mismatch errors.
- `Replace<TData>` and `Remove` — return `Result` instead of using exceptions for
  expected outcomes.

## Validation

`RequestValidator` aggregates and orders request errors by field/code/message.
It validates output streams, layout/theme presence, page enum values and explicit
`CustomPageSize` dimensions whenever `PageSize.Custom` is selected.

Resolved document validation includes:

- table columns, typed `TableColumnWidth` values, groups, positive spans, grid collisions and row overflow;
- exact `ImageFit` modes and positive physical image dimensions.
Once assets are loaded (`Assets` stage):
- image format support and SVG fit compatibility.

## Localization

`DictionaryLocalizationService` uses immutable catalog snapshots, normalized
culture names, a default culture and a fallback culture. It does not rely on the
current thread culture and honors cancellation before processing.

## Assets

### Local

`FileSystemAssetProvider` confines reads to configured roots, applies a byte
limit and detects content by signature before the renderer receives it.

### Remote & Composite

`RemoteAssetProvider` is fail-closed and applies allowlisted schemes/hosts,
user-info rejection, redirect limits (max 5), an independent timeout token and
bounded body reads. Connections to loopback, private and other non-public addresses are refused unless
`RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses` is enabled.

Create it with `new RemoteAssetProvider(policy, logger)` to use the built-in guarded transport
(`RemoteAssetHttpClientFactory`): no automatic redirects, no system proxy, and the address actually connected to is
checked after DNS resolution. A provider built with your own `HttpClient` cannot verify that address, so while
private addresses are disallowed every request fails with `asset.remote.network_protection_unavailable`. On net481
the guarded transport throws `PlatformNotSupportedException` unless `AllowPrivateNetworkAddresses` is `true`
(that runtime cannot check the connected address). `CompositeAssetProvider` combines local and remote providers
automatically when both are enabled in `AddIATecReports` (failing closed on any
security, format, size, redirect or timeout error).

## Known boundaries

- Pure `LocalizationKey` references (`LocalizedText.FromKey`) and `ImageBlock`
  assets are discovered automatically from `ReportDocument.Body` (explicit sets
  remain supported for keys with literal defaults).
- Public errors are sanitized. Details (exceptions, stage and code) go to the optional `ILogger`
  accepted by `ReportGenerationPipeline` and the asset providers; log messages use the logical asset id, never
  a path or URL.
- Assets are resolved sequentially in deterministic ordinal order.
