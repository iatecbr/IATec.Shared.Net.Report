namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Renderers;
public sealed class ImageToPdfConverterTests
{
    private static readonly ImageToPdfConverter Converter =
        new(new QuestPdfRendererOptions { License = QuestPdfLicenseKind.Community });
    [Fact]
    public void ConstructorRequiresAnExplicitLicense() =>
        Assert.Throws<InvalidOperationException>(() => new ImageToPdfConverter(new QuestPdfRendererOptions()));
    [Fact]
    public void EachImageBecomesOnePage()
    {
        var result = Converter.Convert([TestImages.Png(40, 20), TestImages.Bmp(20, 40), TestImages.SvgBytes()]);
        Assert.True(result.IsSuccess, Describe(result));
        Assert.Equal("%PDF", Encoding.ASCII.GetString(result.Value, 0, 4));
        Assert.Equal(3, MediaBoxes(result.Value).Count);
    }
    [Fact]
    public void FixedPagesUseTheRequestedSizeAndPickOrientationFromTheImage()
    {
        var result = Converter.Convert([TestImages.Png(40, 20), TestImages.Png(20, 40)]);
        var boxes = MediaBoxes(result.Value);
        Assert.Equal((842, 595), Round(boxes[0]));
        Assert.Equal((595, 842), Round(boxes[1]));
    }
    [Fact]
    public void ExplicitOrientationOverridesTheImageShape()
    {
        var result = Converter.Convert([TestImages.Png(40, 20)], new ImageToPdfOptions(Orientation: PageOrientation.Portrait));
        Assert.Equal((595, 842), Round(Assert.Single(MediaBoxes(result.Value))));
    }
    [Fact]
    public void CustomPageSizeIsHonored()
    {
        var options = new ImageToPdfOptions(PageSize: PageSize.Custom, CustomPageSize: CustomPageSize.Points(300, 200), Orientation: PageOrientation.Portrait);
        var result = Converter.Convert([TestImages.Png(10, 10)], options);
        Assert.Equal((200, 300), Round(Assert.Single(MediaBoxes(result.Value))));
    }
    [Fact]
    public void FitToImageUsesThePixelSizeAtTheGivenDpiPlusMargins()
    {
        // 144 x 72 px at 72 dpi is 144 x 72 pt, plus 10 pt on each side.
        var options = new ImageToPdfOptions(ImagePageSizing.FitToImage, Margin: 10, Dpi: 72);
        var result = Converter.Convert([TestImages.Png(144, 72)], options);
        Assert.True(result.IsSuccess, Describe(result));
        Assert.Equal((164, 92), Round(Assert.Single(MediaBoxes(result.Value))));
    }
    [Theory]
    [InlineData(ImageFit.Contain)]
    [InlineData(ImageFit.Fill)]
    public void SupportedFitsRenderRaster(ImageFit fit)
    {
        var result = Converter.Convert([TestImages.Png(40, 40)], new ImageToPdfOptions(Fit: fit, PageSize: PageSize.A3));
        Assert.True(result.IsSuccess, Describe(result));
    }
    [Fact]
    public void MetadataIsWrittenToThePdf()
    {
        var result = Converter.Convert([TestImages.Png(4, 4)], new ImageToPdfOptions(Metadata: new DocumentMetadataOptions(Title: "Scanned contract")));
        Assert.Contains("Scanned contract", Encoding.GetEncoding("ISO-8859-1").GetString(result.Value), StringComparison.Ordinal);
    }
    [Fact]
    public async Task ConvertAsyncWritesToTheStreamAndReportsTheLength()
    {
        using var stream = new MemoryStream();
        var result = await Converter.ConvertAsync([TestImages.Png(8, 8)], stream);
        Assert.True(result.IsSuccess, Describe(result));
        Assert.Equal(stream.Length, result.Value.BytesWritten);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(stream.ToArray(), 0, 4));
    }
    [Fact]
    public async Task ConvertAsyncReturnsTheValidationErrorAndWritesNothing()
    {
        using var stream = new MemoryStream();
        var result = await Converter.ConvertAsync([], stream);
        Assert.Equal(ReportErrorCodes.ImageToPdfNoImages, CodeOf(result));
        Assert.Equal(0, stream.Length);
    }
    [Fact]
    public async Task ConvertAsyncHonorsCancellation()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await Converter.ConvertAsync([TestImages.Png(4, 4)], new MemoryStream(), cancellationToken: cts.Token));
    }
    [Fact]
    public void NoImagesIsRejected() =>
        Assert.Equal(ReportErrorCodes.ImageToPdfNoImages, CodeOf(Converter.Convert([])));
    [Fact]
    public void NullImagesThrow() =>
        Assert.Throws<ArgumentNullException>(() => Converter.Convert(null!));
    [Fact]
    public void EmptyImageIsRejectedWithItsIndex()
    {
        var result = Converter.Convert([TestImages.Png(4, 4), ReadOnlyMemory<byte>.Empty]);
        var error = Assert.IsType<ReportError>(Assert.Single(result.Errors));
        Assert.Equal(ReportErrorCodes.ImageToPdfImageEmpty, error.Code);
        Assert.Equal("Images[1]", error.FieldPath);
    }
    [Fact]
    public void UnknownAndUnsupportedFormatsAreRejected()
    {
        Assert.Equal(ReportErrorCodes.ImageToPdfFormatUnsupported, CodeOf(Converter.Convert([new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }])));
        Assert.Equal(ReportErrorCodes.ImageToPdfFormatUnsupported, CodeOf(Converter.Convert([Encoding.ASCII.GetBytes("GIF89a....")])));
        Assert.Equal(ReportErrorCodes.ImageToPdfFormatUnsupported, CodeOf(Converter.Convert([Encoding.ASCII.GetBytes("%PDF-1.7 ....")])));
    }
    [Fact]
    public void ImageOverTenMebibytesIsRejected()
    {
        var huge = new byte[(10 * 1024 * 1024) + 1];
        TestImages.Png(1, 1).CopyTo(huge, 0);
        Assert.Equal(ReportErrorCodes.ImageToPdfImageTooLarge, CodeOf(Converter.Convert([huge])));
    }
    [Fact]
    public void CorruptRasterIsRejectedOrFailsToRenderWithoutThrowing()
    {
        var corrupt = TestImages.Png(4, 4);
        corrupt.AsSpan(40).Fill(0xAA);
        var result = Converter.Convert([corrupt]);
        Assert.True(result.IsFailed);
        var code = CodeOf(result);
        Assert.True(code is ReportErrorCodes.ImageToPdfImageUnreadable or ReportErrorCodes.RenderingFailed, code);
    }
    [Fact]
    public void SvgCannotBeUsedWithFitToImageOrFill()
    {
        Assert.Equal(
            ReportErrorCodes.ImageToPdfSvgPageSizingUnsupported,
            CodeOf(Converter.Convert([TestImages.SvgBytes()], new ImageToPdfOptions(ImagePageSizing.FitToImage))));
        Assert.Equal(
            ReportErrorCodes.ImageSvgUnproportionalFitUnsupported,
            CodeOf(Converter.Convert([TestImages.SvgBytes()], new ImageToPdfOptions(Fit: ImageFit.Fill))));
    }
    [Fact]
    public void FitToImageRejectsAnImageWhoseSizeCannotBeRead()
    {
        // A valid PNG signature without an IHDR chunk.
        var broken = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 0, 0, 0, 0 };
        Assert.Equal(
            ReportErrorCodes.ImageToPdfImageUnreadable,
            CodeOf(Converter.Convert([broken], new ImageToPdfOptions(ImagePageSizing.FitToImage))));
    }
    [Fact]
    public void MarginThatLeavesNoRoomIsRejected() =>
        Assert.Equal(
            ReportErrorCodes.ImageToPdfMarginInvalid,
            CodeOf(Converter.Convert([TestImages.Png(4, 4)], new ImageToPdfOptions(Margin: 300))));
    public static TheoryData<ImageToPdfOptions, string> InvalidOptions => new()
    {
        { new ImageToPdfOptions(PageSizing: (ImagePageSizing)99), ReportErrorCodes.ImageToPdfPageSizingInvalid },
        { new ImageToPdfOptions(Fit: (ImageFit)99), ReportErrorCodes.ImageToPdfFitInvalid },
        { new ImageToPdfOptions(Fit: ImageFit.FitWidth), ReportErrorCodes.ImageToPdfFitInvalid },
        { new ImageToPdfOptions(Fit: ImageFit.FitHeight), ReportErrorCodes.ImageToPdfFitInvalid },
        { new ImageToPdfOptions(Fit: ImageFit.None), ReportErrorCodes.ImageToPdfFitInvalid },
        { new ImageToPdfOptions(Margin: -1), ReportErrorCodes.ImageToPdfMarginInvalid },
        { new ImageToPdfOptions(Margin: double.NaN), ReportErrorCodes.ImageToPdfMarginInvalid },
        { new ImageToPdfOptions(Dpi: 0), ReportErrorCodes.ImageToPdfDpiInvalid },
        { new ImageToPdfOptions(Dpi: 2401), ReportErrorCodes.ImageToPdfDpiInvalid },
        { new ImageToPdfOptions(Dpi: double.PositiveInfinity), ReportErrorCodes.ImageToPdfDpiInvalid },
        { new ImageToPdfOptions(PageSize: (PageSize)99), ReportErrorCodes.ImageToPdfPageSizeInvalid },
        { new ImageToPdfOptions(Orientation: (PageOrientation)99), ReportErrorCodes.ImageToPdfPageSizeInvalid },
        { new ImageToPdfOptions(PageSize: PageSize.Custom), ReportErrorCodes.ImageToPdfPageSizeInvalid },
        { new ImageToPdfOptions(PageSize: PageSize.Custom, CustomPageSize: CustomPageSize.Points(0, 10)), ReportErrorCodes.ImageToPdfPageSizeInvalid },
        { new ImageToPdfOptions(PageSize: PageSize.Custom, CustomPageSize: new CustomPageSize(10, 10, SizeUnit.Percent)), ReportErrorCodes.ImageToPdfPageSizeInvalid },
    };
    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void InvalidOptionsAreRejectedBeforeAnyImageIsRead(ImageToPdfOptions options, string expectedCode) =>
        Assert.Equal(expectedCode, CodeOf(Converter.Convert([TestImages.Png(4, 4)], options)));
    private static string CodeOf<T>(FluentResults.Result<T> result)
    {
        Assert.True(result.IsFailed);
        return Assert.IsType<ReportError>(result.Errors[0]).Code;
    }
    private static string Describe<T>(FluentResults.Result<T> result) =>
        string.Join("; ", result.Errors.Select(error => error.Message));
    private static (int Width, int Height) Round((double Width, double Height) box) =>
        ((int)Math.Round(box.Width), (int)Math.Round(box.Height));
    private static List<(double Width, double Height)> MediaBoxes(byte[] pdf) =>
        [.. MediaBoxPattern.Matches(Encoding.GetEncoding("ISO-8859-1").GetString(pdf)).Cast<Match>()
            .Select(match => (
                double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
                double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture)))];
    private static readonly Regex MediaBoxPattern = new(@"/MediaBox\s*\[\s*0\s+0\s+([\d.]+)\s+([\d.]+)\s*\]", RegexOptions.Compiled, TimeSpan.FromSeconds(5));
}
