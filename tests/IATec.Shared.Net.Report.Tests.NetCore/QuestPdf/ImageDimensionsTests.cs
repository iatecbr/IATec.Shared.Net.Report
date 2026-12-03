namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.QuestPdf.Components;
public sealed class ImageDimensionsTests
{
    [Fact]
    public void ReadsPngSize()
    {
        Assert.True(ImageDimensions.TryRead(AssetFormat.Png, TestImages.Png(7, 3), out var width, out var height));
        Assert.Equal((7, 3), (width, height));
    }
    [Fact]
    public void ReadsBmpSizeIncludingTopDownBitmaps()
    {
        var bmp = TestImages.Bmp(5, 4);
        Assert.True(ImageDimensions.TryRead(AssetFormat.Bmp, bmp, out var width, out var height));
        Assert.Equal((5, 4), (width, height));
        BitConverter.GetBytes(-4).CopyTo(bmp, 22);
        Assert.True(ImageDimensions.TryRead(AssetFormat.Bmp, bmp, out width, out height));
        Assert.Equal((5, 4), (width, height));
    }
    [Fact]
    public void ReadsJpegSizeAfterOtherSegments()
    {
        Assert.True(ImageDimensions.TryRead(AssetFormat.Jpeg, TestImages.JpegHeader(640, 480), out var width, out var height));
        Assert.Equal((640, 480), (width, height));
    }
    [Fact]
    public void ReadsLossyLosslessAndExtendedWebP()
    {
        var lossy = WebP("VP8 ", [0, 0, 0, 0x9D, 0x01, 0x2A, 0x20, 0x01, 0x10, 0x00]);
        Assert.True(ImageDimensions.TryRead(AssetFormat.WebP, lossy, out var width, out var height));
        Assert.Equal((0x120 & 0x3FFF, 16), (width, height));
        // 14-bit fields: width-1 = 99, height-1 = 49.
        var lossless = WebP("VP8L", [0x2F, 99, 0x40, 12, 0, 0]);
        Assert.True(ImageDimensions.TryRead(AssetFormat.WebP, lossless, out width, out height));
        Assert.Equal((100, 50), (width, height));
        var extended = WebP("VP8X", [0, 0, 0, 0, 199, 0, 0, 99, 0, 0]);
        Assert.True(ImageDimensions.TryRead(AssetFormat.WebP, extended, out width, out height));
        Assert.Equal((200, 100), (width, height));
    }
    [Theory]
    [InlineData(AssetFormat.Png)]
    [InlineData(AssetFormat.Jpeg)]
    [InlineData(AssetFormat.Bmp)]
    [InlineData(AssetFormat.WebP)]
    public void TruncatedOrEmptyInputIsNotReadable(AssetFormat format)
    {
        Assert.False(ImageDimensions.TryRead(format, [], out _, out _));
        Assert.False(ImageDimensions.TryRead(format, [0x89, 0x50, 0xFF, 0xD8, 0x42, 0x4D], out _, out _));
    }
    [Fact]
    public void FormatsWithoutAPixelSizeAreNotReadable() =>
        Assert.False(ImageDimensions.TryRead(AssetFormat.Svg, TestImages.SvgBytes(), out _, out _));
    private static byte[] WebP(string chunk, byte[] data)
    {
        var bytes = new byte[20 + data.Length + 10];
        "RIFF"u8.CopyTo(bytes);
        "WEBP"u8.CopyTo(bytes.AsSpan(8));
        System.Text.Encoding.ASCII.GetBytes(chunk).CopyTo(bytes, 12);
        data.CopyTo(bytes, 20);
        return bytes;
    }
}
