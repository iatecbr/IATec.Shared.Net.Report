namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using IATec.Shared.Net.Report.Abstractions.Rendering;

using System.Collections.Immutable;
using System.Text;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Core.Localization;
using IATec.Shared.Net.Report.Core.Registry;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Renderers;

public sealed class QuestPdfAdapterTests
{
    private const string SimpleSvg = "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\"><rect width=\"24\" height=\"24\" fill=\"#0B5FFF\"/></svg>";

    static QuestPdfAdapterTests()
    {
        QuestPdfLicenseValidator.Configure(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community });
    }

    [Fact]
    public void LicenseValidatorShouldRejectMissingUnsupportedAndConflictingLicenseAndAllowSameLicense()
    {
        var missing = QuestPdfLicenseValidator.Validate(new QuestPdfRendererOptions());
        Assert.NotNull(missing);
        Assert.Equal(QuestPdfLicenseValidator.LicenseMissingCode, missing.Code);

        var unsupported = QuestPdfLicenseValidator.Validate(new QuestPdfRendererOptions { License = (QuestPdfLicenseKind)999 });
        Assert.NotNull(unsupported);
        Assert.Equal(QuestPdfLicenseValidator.LicenseUnsupportedCode, unsupported.Code);

        // Same license as process configuration is idempotent.
        var same = QuestPdfLicenseValidator.Configure(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community });
        Assert.Null(same);

        // Conflicting license after process configuration is rejected (P0 #8).
        var conflict = QuestPdfLicenseValidator.Configure(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Enterprise });
        Assert.NotNull(conflict);
        Assert.Equal(QuestPdfLicenseValidator.LicenseConflictCode, conflict.Code);
    }

    [Fact]
    public async Task RendererShouldRejectUnknownLayoutAndUnknownThemeInsteadOfSilentFallback()
    {
        var renderer = new QuestPdfReportRenderer();

        var badLayoutDoc = BuildDocument(
            layout: LayoutIdentifier.Create("non-existent-layout"),
            theme: ThemeIdentifier.Create("standard"));
        using var ms1 = new MemoryStream();
        var layoutResult = await renderer.RenderAsync(badLayoutDoc, ms1);
        Assert.True(layoutResult.IsFailed);
        Assert.Equal("rendering.layout_not_found", layoutResult.Errors.OfType<ReportError>().Single().Code);

        var badThemeDoc = BuildDocument(
            layout: LayoutIdentifier.Create("standard"),
            theme: ThemeIdentifier.Create("non-existent-theme"));
        using var ms2 = new MemoryStream();
        var themeResult = await renderer.RenderAsync(badThemeDoc, ms2);
        Assert.True(themeResult.IsFailed);
        Assert.Equal("rendering.theme_not_found", themeResult.Errors.OfType<ReportError>().Single().Code);
    }

    [Fact]
    public async Task RendererShouldRenderCustomPageSizeWithPhysicalDimensions()
    {
        var renderer = new QuestPdfReportRenderer();
        var doc = BuildDocument(
            layout: LayoutIdentifier.Create("standard"),
            theme: ThemeIdentifier.Create("standard"),
            pageSize: PageSize.Custom,
            customPageSize: CustomPageSize.Millimeters(140, 200));

        using var output = new MemoryStream();
        var result = await renderer.RenderAsync(doc, output);

        Assert.True(result.IsSuccess);
        AssertValidPdfBytes(output.ToArray());
    }

    [Theory]
    [InlineData(ImageFit.Contain)]
    [InlineData(ImageFit.FitWidth)]
    [InlineData(ImageFit.FitHeight)]
    [InlineData(ImageFit.None)]
    public async Task RendererShouldRenderAllExactNativeSvgFitModes(ImageFit fit)
    {
        var renderer = new QuestPdfReportRenderer();
        var id = AssetIdentifier.Create("icon.svg");
        var asset = new AssetContent(id, AssetFormat.Svg, "image/svg+xml", Encoding.UTF8.GetBytes(SimpleSvg));
        var doc = new ResolvedReportDocument(
            new ResolvedMetadata("SVG Fit Test"),
            [new ResolvedImageBlock(id, fit, OptionalSize.Points(60, 60), asset)],
            new Dictionary<AssetIdentifier, AssetContent> { [id] = asset },
            new ResolvedRenderOptions(LayoutIdentifier.Create("standard"), ThemeIdentifier.Create("standard"), PageSize.A4, PageOrientation.Portrait, null));

        using var output = new MemoryStream();
        var result = await renderer.RenderAsync(doc, output);

        Assert.True(result.IsSuccess);
        AssertValidPdfBytes(output.ToArray());
    }

    // Feature: iatec-report-library, Property 10: Sanitização do adapter
    [Fact]
    public async Task CorruptImageRenderFailureShouldBeSanitizedWithoutQuestPdfInternals()
    {
        var renderer = new QuestPdfReportRenderer();
        var id = AssetIdentifier.Create("corrupt.png");
        // Valid PNG magic header followed by corrupt garbage bytes triggers QuestPDF decode failure.
        var corruptPng = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0xFF, 0xFF, 0x00, 0x01 };
        var asset = new AssetContent(id, AssetFormat.Png, "image/png", corruptPng);
        var doc = new ResolvedReportDocument(
            new ResolvedMetadata("Corrupt Image"),
            [new ResolvedImageBlock(id, ImageFit.Contain, OptionalSize.Points(50, 50), asset)],
            new Dictionary<AssetIdentifier, AssetContent> { [id] = asset },
            new ResolvedRenderOptions(LayoutIdentifier.Create("standard"), ThemeIdentifier.Create("standard"), PageSize.A4, PageOrientation.Portrait, null));

        using var output = new MemoryStream();
        var result = await renderer.RenderAsync(doc, output);

        Assert.True(result.IsFailed);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(PipelineStage.Rendering, error.Stage);
        Assert.Equal("rendering.failed", error.Code);
        Assert.DoesNotContain("QuestPDF", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Skia", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DestinationStreamWriteFailureShouldReturnSanitizedStreamWriteFailedError()
    {
        var renderer = new QuestPdfReportRenderer();
        var doc = BuildDocument(LayoutIdentifier.Create("standard"), ThemeIdentifier.Create("standard"));
        using var failingStream = new FailingWriteStream();

        var result = await renderer.RenderAsync(doc, failingStream);

        Assert.True(result.IsFailed);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(PipelineStage.Rendering, error.Stage);
        Assert.Equal("stream.write_failed", error.Code);
        Assert.DoesNotContain("QuestPDF", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    // Feature: iatec-report-library, Property 11: Completude e equivalência dos transportes
    [Fact]
    public async Task BytesAndStreamOutputsShouldProduceEquivalentValidPdfDocuments()
    {
        var registry = new ReportRegistry();
        var reportId = ReportIdentifier.Create("equivalence");
        registry.Register(reportId, new MultiPageDefinition());

        var enUs = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        var localization = new DictionaryLocalizationService(
            [enUs],
            enUs,
            enUs,
            new Dictionary<string, IReadOnlyDictionary<LocalizationKey, string>>(StringComparer.Ordinal));
        var assetProvider = new IATec.Shared.Net.Report.Core.Assets.FileSystemAssetProvider(new IATec.Shared.Net.Report.Core.Assets.AssetPolicyOptions
        {
            LocalRoots = [new IATec.Shared.Net.Report.Core.Assets.LocalAssetRoot(Path.GetTempPath())],
            AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
        });
        var pipeline = new ReportGenerationPipeline(registry, localization, assetProvider, new QuestPdfReportRenderer());

        var fixedCreationDate = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        var options = new ReportRenderOptions(LayoutIdentifier.Create("standard"), ThemeIdentifier.Create("standard"));

        var bytesResult = await pipeline.GenerateAsync(new ReportRequest<DateTimeOffset>(reportId, fixedCreationDate, enUs, new ReportOutputBytes(), options));
        Assert.True(bytesResult.IsSuccess);
        var bytesContent = Assert.IsType<ReportContentBytes>(bytesResult.Value);
        var pdfFromBytes = bytesContent.Value.ToArray();

        using var ms = new MemoryStream();
        var streamResult = await pipeline.GenerateAsync(new ReportRequest<DateTimeOffset>(reportId, fixedCreationDate, enUs, new ReportOutputStreamWriter(ms), options));
        Assert.True(streamResult.IsSuccess);
        var streamContent = Assert.IsType<ReportContentStreamWriter>(streamResult.Value);
        var pdfFromStream = ms.ToArray();

        AssertValidPdfBytes(pdfFromBytes);
        AssertValidPdfBytes(pdfFromStream);
        Assert.Equal(pdfFromStream.Length, streamContent.BytesWritten);
        Assert.Equal(pdfFromBytes.Length, pdfFromStream.Length);
    }

    private static ResolvedReportDocument BuildDocument(
        LayoutIdentifier layout,
        ThemeIdentifier theme,
        PageSize pageSize = PageSize.A4,
        CustomPageSize? customPageSize = null) =>
        new(
            new ResolvedMetadata("Test Document", Author: "IATec"),
            [new ResolvedTextBlock("Hello World", TextRole.Body)],
            new Dictionary<AssetIdentifier, AssetContent>(),
            new ResolvedRenderOptions(layout, theme, pageSize, PageOrientation.Portrait, null, customPageSize));

    private static void AssertValidPdfBytes(byte[] bytes)
    {
        Assert.True(bytes.Length > 100, "Generated PDF is unexpectedly small.");
        var header = Encoding.ASCII.GetString(bytes, 0, 5);
        Assert.Equal("%PDF-", header);
        var tail = Encoding.ASCII.GetString(bytes, Math.Max(0, bytes.Length - 64), Math.Min(64, bytes.Length));
        Assert.Contains("%%EOF", tail, StringComparison.Ordinal);
    }

    private sealed class MultiPageDefinition : IReportDefinition<DateTimeOffset>
    {
        public Type DataType => typeof(DateTimeOffset);
        public ReportDocument Create(object data) => Create((DateTimeOffset)data);
        public ReportDocument Create(DateTimeOffset data) => new(
            new DocumentMetadata("Equivalence Report", Author: "IATec", CreationDate: data, ModificationDate: data),
            [
                new TextBlock(LocalizedText.FromString("Page 1 content"), TextRole.Body),
                new PageBreakBlock(),
                new TextBlock(LocalizedText.FromString("Page 2 content"), TextRole.Body),
            ],
            ImmutableHashSet<LocalizationKey>.Empty,
            ImmutableHashSet<AssetIdentifier>.Empty);
    }

    private sealed class FailingWriteStream : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => 0;
        public override long Position { get => 0; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new IOException("Simulated disk full");
        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            Task.FromException(new IOException("Simulated broken pipe"));
#if NET
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromException(new IOException("Simulated broken pipe"));
#endif
    }
}
