namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using IATec.Shared.Net.Report.Abstractions.Rendering;

using System.Text;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Renderers;

public sealed class QuestPdfRendererSmokeTests
{
    public static IEnumerable<object[]> StandardPageSizes =>
        Enum.GetValues<PageSize>()
            .Where(size => size != PageSize.Custom)
            .Select(size => new object[] { size });

    [Theory]
    [MemberData(nameof(StandardPageSizes))]
    public async Task EveryDeclaredStandardPageSizeShouldRender(PageSize pageSize)
    {
        ConfigureLicense();
        var renderer = new QuestPdfReportRenderer();
        using var destination = new MemoryStream();

        var result = await renderer.RenderAsync(Document(
            [new ResolvedTextBlock($"Page size: {pageSize}", TextRole.Body)],
            pageSize), destination).ConfigureAwait(true);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => error.Message)));
        Assert.True(destination.Length > 4);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(destination.ToArray(), 0, 4));
    }

    [Fact]
    public async Task SvgAssetWithPhysicalSizeShouldRender()
    {
        ConfigureLicense();
        var renderer = new QuestPdfReportRenderer();
        using var destination = new MemoryStream();
        var identifier = AssetIdentifier.Create("logo.svg");
        var svg = "<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"80\" height=\"40\"><rect width=\"80\" height=\"40\" fill=\"#0B5FFF\"/></svg>";
        var asset = new AssetContent(identifier, AssetFormat.Svg, "image/svg+xml", Encoding.UTF8.GetBytes(svg));
        var document = Document(
            [new ResolvedImageBlock(identifier, ImageFit.Contain, OptionalSize.Centimeters(4, 2), asset)],
            PageSize.A4,
            new Dictionary<AssetIdentifier, AssetContent> { [identifier] = asset });

        var result = await renderer.RenderAsync(document, destination).ConfigureAwait(true);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => error.Message)));
        Assert.True(destination.Length > 4);
    }

    [Fact]
    public async Task SeekableEmptyDestinationReceivesThePdfDirectlyAndReceiptMatchesItsLength()
    {
        ConfigureLicense();
        using var destination = new MemoryStream();
        var result = await new QuestPdfReportRenderer().RenderAsync(
            Document([new ResolvedTextBlock("direct", TextRole.Body)], PageSize.A4), destination).ConfigureAwait(true);
        Assert.True(result.IsSuccess);
        Assert.Equal(destination.Length, result.Value.BytesWritten);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(destination.ToArray(), 0, 4));
    }
    [Fact]
    public async Task NonSeekableDestinationReceivesThePdfThroughTheBufferedPath()
    {
        ConfigureLicense();
        using var inner = new MemoryStream();
        using var destination = new WriteOnlyStream(inner);
        var result = await new QuestPdfReportRenderer().RenderAsync(
            Document([new ResolvedTextBlock("buffered", TextRole.Body)], PageSize.A4), destination).ConfigureAwait(true);
        Assert.True(result.IsSuccess);
        Assert.Equal(inner.Length, result.Value.BytesWritten);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(inner.ToArray(), 0, 4));
    }
    [Fact]
    public async Task NonEmptySeekableDestinationKeepsItsExistingContent()
    {
        ConfigureLicense();
        using var destination = new MemoryStream();
        destination.Write("PREFIX"u8);
        var result = await new QuestPdfReportRenderer().RenderAsync(
            Document([new ResolvedTextBlock("prefixed", TextRole.Body)], PageSize.A4), destination).ConfigureAwait(true);
        Assert.True(result.IsSuccess);
        var bytes = destination.ToArray();
        Assert.Equal("PREFIX", Encoding.ASCII.GetString(bytes, 0, 6));
        Assert.Equal("%PDF", Encoding.ASCII.GetString(bytes, 6, 4));
        Assert.Equal(bytes.Length - 6, result.Value.BytesWritten);
    }
    private sealed class WriteOnlyStream(Stream inner) : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
    }
    private static ResolvedReportDocument Document(
        IReadOnlyList<ResolvedBlock> body,
        PageSize pageSize,
        IReadOnlyDictionary<AssetIdentifier, AssetContent>? assets = null) =>
        new(
            new ResolvedMetadata("Smoke test"),
            body,
            assets ?? new Dictionary<AssetIdentifier, AssetContent>(),
            new ResolvedRenderOptions(
                LayoutIdentifier.Create("standard"),
                ThemeIdentifier.Create("standard"),
                pageSize,
                PageOrientation.Portrait,
                Metadata: null));

    private static void ConfigureLicense()
    {
        var error = QuestPdfLicenseValidator.Configure(new QuestPdfRendererOptions
        {
            License = QuestPdfLicenseKind.Community,
        });
        Assert.Null(error);
    }
}
