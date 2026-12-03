# IATec.Shared.Net.Report.AspNetCore

ASP.NET Core integration for `IATec.Shared.Net.Report`: dependency-injection registration,
startup validation and mapping byte-output results to HTTP responses.

## Install

```bash
dotnet add package IATec.Shared.Net.Report.AspNetCore
```

Add `IATec.Shared.Net.Report.QuestPdf` separately when using the QuestPDF renderer.

## Dependency injection

```csharp
var enUs = CultureInfo.GetCultureInfo("en-US");

builder.Services
    .AddIATecReports(options =>
    {
        options.SupportedCultures = [enUs];
        options.DefaultCulture = enUs;
        options.FallbackCulture = enUs;
        options.Catalogs = new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>();
        options.AssetPolicy = new AssetPolicyOptions
        {
            LocalRoots = [new LocalAssetRoot(Path.Combine(AppContext.BaseDirectory, "assets"))],
            AllowedFormats = new[] { AssetFormat.Png, AssetFormat.Jpeg }.ToImmutableHashSet(),
        };
    })
    .AddDefinition<MyReportDefinition>(ReportIdentifier.Create("my-report"))
    // The QuestPDF license is mandatory, so create the renderer with a factory (see the QuestPdf package README).
    .UseRenderer(_ => new QuestPdfReportRenderer(
        new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));

var app = builder.Build();

// Startup validation runs automatically when the host starts; calling
// ValidateIATecReports() explicitly is also supported and idempotent.
var startup = app.Services.ValidateIATecReports();
if (startup.IsFailed)
    throw new InvalidOperationException(string.Join("; ", startup.Errors.Select(x => x.Message)));
```

The registry, localization and asset provider(s) (local, remote or composite
depending on `AssetPolicy`) and the generation pipeline are singletons. Options use the options pattern
(`IOptions<ReportLibraryOptions>`), so they can also be bound from configuration. Remote asset connections to
loopback, private and other non-public addresses are refused unless
`RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses` is enabled. Pass an `ILogger` provider to get
diagnostics for failures that are returned to callers as sanitized errors.
Startup validation checks renderer cardinality, supported/default/fallback
cultures and the asset policy, then registers report definitions.

## Byte output

```csharp
app.MapGet("/reports/invoice", async (
    IReportGenerator generator,
    CancellationToken cancellationToken) =>
{
    var request = new ReportRequest<InvoiceData>(
        ReportIdentifier.Create("invoice"),
        data,
        CultureInfo.GetCultureInfo("en-US"),
        new ReportOutputBytes(),
        new ReportRenderOptions(
            LayoutIdentifier.Create("standard"),
            ThemeIdentifier.Create("standard")));

    var result = await generator.GenerateAsync(request, cancellationToken);
    return ReportResultHttpMapper.ToHttpResult(result);
});
```

`ReportResultHttpMapper` maps byte success to `200 application/pdf` with a safe
`Content-Disposition` filename. Failures map to Problem Details (`code`, `stage` and `errors` extensions) by stage
and error code:
| Failure | Status |
| --- | --- |
| Validation stage | 400 |
| `definition.not_found` | 404 |
| `definition.data_type_mismatch`, document structure errors (`table.*`, `image.*`) | 400 |
| `definition.failed` and other definition errors | 500 |
| Localization stage | 422 |
| Asset rejected (format, size, outside root, ...) | 422 |
| `asset.timeout` | 504 |
| Remote download failed (`asset.remote.download_failed`, `asset.remote.http_error`) | 502 |
| `asset.read_failed` | 500 |
| `rendering.layout_not_found`, `rendering.theme_not_found` | 400 |
| Other rendering errors | 500 |
## Stream output
`ReportResultHttpMapper.StreamAsync` writes the PDF straight to `HttpResponse.Body`, propagates
`HttpContext.RequestAborted`, returns Problem Details when the failure happens before the response starts and
aborts the connection when it happens after.
```csharp
app.MapGet("/reports/invoice/stream", (
    HttpContext http,
    IReportGenerator generator) =>
    ReportResultHttpMapper.StreamAsync(
        generator,
        http,
        ReportIdentifier.Create("invoice"),
        data,
        CultureInfo.GetCultureInfo("en-US"),
        new ReportRenderOptions(
            LayoutIdentifier.Create("standard"),
            ThemeIdentifier.Create("standard"))));
```
`ToHttpResult` is for byte output only: it returns `report.no_bytes` (500) if it receives a stream-success value.
The QuestPDF adapter writes the PDF directly into a seekable, empty destination and uses a temporary
`MemoryStream` for any other stream (such as `HttpResponse.Body`), so the whole document is still held in
memory before it is copied to the response.
See `samples/IATec.Shared.Net.Report.Samples` for runnable byte, stream, theme, page,
localization, image/SVG, complex-table, span, multipage, image-to-PDF and failure examples.
