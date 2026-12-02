namespace IATec.Shared.Net.Report.Tests.NetFramework;
using System.Collections.Immutable;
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
/// <summary>The whole pipeline on net481: localization fallback, local assets (PNG and SVG), tables and QuestPDF.</summary>
public sealed class EndToEndTests : IDisposable
{
    private const string PngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==";
    private const string Svg = "<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"80\" height=\"40\"><rect width=\"80\" height=\"40\" fill=\"#0B5FFF\"/></svg>";
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private readonly string _assets = Path.Combine(Path.GetTempPath(), "iatec-net481-e2e-" + Guid.NewGuid().ToString("N"));
    private readonly ReportGenerationPipeline _pipeline;
    private readonly ReportIdentifier _reportId = ReportIdentifier.Create("e2e");
    public EndToEndTests()
    {
        Directory.CreateDirectory(_assets);
        File.WriteAllBytes(Path.Combine(_assets, "logo.png"), Convert.FromBase64String(PngBase64));
        File.WriteAllBytes(Path.Combine(_assets, "chart.svg"), Encoding.UTF8.GetBytes(Svg));
        var registry = new ReportRegistry();
        Assert.True(registry.Register(_reportId, new Definition()).IsSuccess);
        var catalogs = new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>(StringComparer.Ordinal)
        {
            [EnUs.Name] = new Dictionary<LocalizationKey, string>
            {
                [LocalizationKey.Create("e2e.title")] = "Report",
                [LocalizationKey.Create("e2e.column")] = "Amount",
            },
            [PtBr.Name] = new Dictionary<LocalizationKey, string> { [LocalizationKey.Create("e2e.column")] = "Valor" },
        };
        _pipeline = new ReportGenerationPipeline(
            registry,
            new DictionaryLocalizationService([EnUs, PtBr], EnUs, EnUs, catalogs),
            new FileSystemAssetProvider(new AssetPolicyOptions
            {
                LocalRoots = [new LocalAssetRoot(_assets)],
                AllowedFormats = new[] { AssetFormat.Png, AssetFormat.Svg }.ToImmutableHashSet(),
            }),
            new QuestPdfReportRenderer(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));
    }
    [Fact]
    public async Task BytesOutputProducesAPdfWithEveryBlockType()
    {
        var result = await _pipeline.GenerateAsync(new ReportRequest<string>(_reportId, "x", PtBr, new ReportOutputBytes(), ReportRenderOptions.Standard));
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        var content = Assert.IsType<ReportContentBytes>(result.Value);
        Assert.Equal("application/pdf", content.MediaType);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(content.Value.ToArray(), 0, 4));
        Assert.True(content.Value.Length > 1_000);
    }
    [Fact]
    public async Task StreamOutputWritesToTheCallersStreamAndKeepsItOpen()
    {
        using var destination = new MemoryStream();
        var result = await _pipeline.GenerateAsync(new ReportRequest<string>(_reportId, "x", EnUs, new ReportOutputStreamWriter(destination), ReportRenderOptions.Standard));
        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(e => e.Message)));
        var content = Assert.IsType<ReportContentStreamWriter>(result.Value);
        Assert.Equal(destination.Length, content.BytesWritten);
        Assert.True(destination.CanWrite);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(destination.ToArray(), 0, 4));
    }
    [Fact]
    public async Task UnsupportedCultureIsReportedInTheLocalizationStage()
    {
        var result = await _pipeline.GenerateAsync(new ReportRequest<string>(_reportId, "x", CultureInfo.GetCultureInfo("fr-FR"), new ReportOutputBytes(), ReportRenderOptions.Standard));
        Assert.True(result.IsFailed);
        Assert.Equal(ReportErrorCodes.LocalizationCultureNotSupported, result.Errors.OfType<ReportError>().Single().Code);
    }
    [Fact]
    public async Task MissingAssetIsReportedInTheAssetsStage()
    {
        var registry = new ReportRegistry();
        registry.Register(_reportId, new MissingAssetDefinition());
        var pipeline = new ReportGenerationPipeline(
            registry,
            new DictionaryLocalizationService([EnUs], EnUs, EnUs, new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>()),
            new FileSystemAssetProvider(new AssetPolicyOptions
            {
                LocalRoots = [new LocalAssetRoot(_assets)],
                AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
            }),
            new QuestPdfReportRenderer(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community }));
        var result = await pipeline.GenerateAsync(new ReportRequest<string>(_reportId, "x", new ReportOutputBytes()));
        Assert.Equal(ReportErrorCodes.AssetNotFound, result.Errors.OfType<ReportError>().Single().Code);
    }
    public void Dispose() => Directory.Delete(_assets, recursive: true);
    private sealed class Definition : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(
            new DocumentMetadata("net481 end to end"),
            [
                new TextBlock(LocalizedText.FromKey(LocalizationKey.Create("e2e.title")), TextRole.Title),
                new TextBlock(LocalizedText.FromString("Plain text"), TextRole.Body),
                new ImageBlock(AssetIdentifier.Create("logo.png"), ImageFit.Contain, OptionalSize.Points(40, 40)),
                new ImageBlock(AssetIdentifier.Create("chart.svg"), ImageFit.FitWidth, OptionalSize.Auto()),
                new TableBlock(
                    [
                        new TableColumn(LocalizedText.FromKey(LocalizationKey.Create("e2e.column")), TableColumnAlignment.Right, TableColumnWidth.Relative(2)),
                        new TableColumn(LocalizedText.FromString("Detail")),
                    ],
                    [
                        new TableRow([new TableCell(LocalizedText.FromString("Spanned"), RowSpan: 2), new TableCell(LocalizedText.FromString("A"))]),
                        new TableRow([new TableCell(LocalizedText.FromString("B"))]),
                        new TableRow([new TableCell(LocalizedText.FromString("Wide note"), ColumnSpan: 2)], Emphasize: true),
                    ],
                    new TableOptions(StripeMode: TableStripeMode.PerRowSpanGroup)),
                new StackBlock([new TextBlock(LocalizedText.FromString("Stacked"), TextRole.Caption)], SpacingToken.Small),
                new PageBreakBlock(),
                new TextBlock(LocalizedText.FromString("Second page"), TextRole.Heading),
            ]);
    }
    private sealed class MissingAssetDefinition : IReportDefinition<string>
    {
        public Type DataType => typeof(string);
        public ReportDocument Create(object data) => Create((string)data);
        public ReportDocument Create(string data) => new(
            new DocumentMetadata("Missing asset"),
            [new ImageBlock(AssetIdentifier.Create("absent.png"), ImageFit.Contain, OptionalSize.Auto())]);
    }
}
