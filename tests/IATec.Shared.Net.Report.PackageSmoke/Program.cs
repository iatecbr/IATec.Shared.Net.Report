using System.Globalization;
using System.Text;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Core.Localization;
using IATec.Shared.Net.Report.Core.Registry;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Renderers;

// Generates a PDF through the public API of the packages, as a .NET Framework 4.8.1 consumer would.
// Exit code 0 = success, 1 = failure (details on stderr).
var enUs = CultureInfo.GetCultureInfo("en-US");
var assets = Path.Combine(Path.GetTempPath(), "iatec-smoke-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(assets);
try
{
    var registry = new ReportRegistry();
    var id = ReportIdentifier.Create("smoke");
    var registration = registry.Register(id, new SmokeDefinition());
    if (registration.IsFailed)
    {
        return Fail("registry", registration.Errors);
    }

    var pipeline = new ReportGenerationPipeline(
        registry,
        new DictionaryLocalizationService(
            [enUs],
            enUs,
            enUs,
            new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>
            {
                [enUs.Name] = new Dictionary<LocalizationKey, string> { [LocalizationKey.Create("smoke.title")] = "Package smoke test" },
            }),
        new FileSystemAssetProvider(new AssetPolicyOptions
        {
            LocalRoots = [new LocalAssetRoot(assets)],
            AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSetCompat(),
        }),
        new QuestPdfReportRenderer(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));

    var result = await pipeline.GenerateAsync(new ReportRequest<string>(id, "smoke", enUs, new ReportOutputBytes(), ReportRenderOptions.Standard));
    if (result.IsFailed)
    {
        return Fail("generation", result.Errors);
    }

    var content = (ReportContentBytes)result.Value;
    var header = Encoding.ASCII.GetString(content.Value.ToArray(), 0, 4);
    if (header != "%PDF" || content.Value.Length < 500)
    {
        await Console.Error.WriteLineAsync($"Unexpected output: header '{header}', {content.Value.Length} bytes.");
        return 1;
    }

    await Console.Out.WriteLineAsync($"OK: {content.FileName}, {content.Value.Length} bytes, runtime {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}, {IntPtr.Size * 8}-bit.");
    return 0;
}
finally
{
    Directory.Delete(assets, recursive: true);
}

static int Fail(string stage, IEnumerable<FluentResults.IError> errors)
{
    Console.Error.WriteLine($"{stage} failed: " + string.Join("; ", errors.Select(e => e.Message)));
    return 1;
}

internal sealed class SmokeDefinition : IReportDefinition<string>
{
    public Type DataType => typeof(string);

    public ReportDocument Create(object data) => Create((string)data);

    public ReportDocument Create(string data) => new(
        new DocumentMetadata("Smoke"),
        [
            new TextBlock(LocalizedText.FromKey(LocalizationKey.Create("smoke.title")), TextRole.Title),
            new TextBlock(LocalizedText.FromString(data), TextRole.Body),
        ]);
}

internal static class SetExtensions
{
    public static System.Collections.Immutable.ImmutableHashSet<T> ToImmutableHashSetCompat<T>(this IEnumerable<T> source) =>
        System.Collections.Immutable.ImmutableHashSet.CreateRange(source);
}
