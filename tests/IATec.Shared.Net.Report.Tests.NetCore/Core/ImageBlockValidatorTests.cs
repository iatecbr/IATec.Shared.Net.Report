namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Validation;
public sealed class ImageBlockValidatorTests
{
    private static readonly AssetIdentifier Asset = AssetIdentifier.Create("asset.bin");
    [Fact]
    public void UnsupportedImageFormatShouldReturnTypedFailureInAssetsStage()
    {
        var image = Image(OptionalSize.Auto(), ImageFit.Contain);
        var error = ImageBlockValidator.ValidateAsset(image, Content(AssetFormat.Gif));
        Assert.NotNull(error);
        Assert.Equal(ReportErrorCodes.ImageFormatNotSupportedByRenderer, error.Code);
        Assert.Equal(PipelineStage.Assets, error.Stage);
    }
    [Fact]
    public void PercentageSizeShouldReturnTypedFailureInDefinitionStage()
    {
        var error = ImageBlockValidator.ValidateLayout(Image(OptionalSize.Percent(width: 50), ImageFit.Contain));
        Assert.NotNull(error);
        Assert.Equal(ReportErrorCodes.ImagePercentSizeUnsupported, error.Code);
        Assert.Equal(PipelineStage.Definition, error.Stage);
    }
    [Fact]
    public void UnproportionalSvgFillShouldReturnTypedFailure()
    {
        var image = Image(OptionalSize.Points(100, 50), ImageFit.Fill);
        Assert.Null(ImageBlockValidator.ValidateLayout(image));
        var error = ImageBlockValidator.ValidateAsset(image, Content(AssetFormat.Svg));
        Assert.NotNull(error);
        Assert.Equal(ReportErrorCodes.ImageSvgUnproportionalFitUnsupported, error.Code);
    }
    [Fact]
    public void UndefinedFitShouldFailLayoutValidation()
    {
        var error = ImageBlockValidator.ValidateLayout(Image(OptionalSize.Auto(), (ImageFit)99));
        Assert.NotNull(error);
        Assert.Equal(ReportErrorCodes.ImageFitInvalid, error.Code);
    }
    [Theory]
    [InlineData(AssetFormat.Png)]
    [InlineData(AssetFormat.Jpeg)]
    [InlineData(AssetFormat.Bmp)]
    [InlineData(AssetFormat.WebP)]
    [InlineData(AssetFormat.Svg)]
    public void SupportedImageFormatShouldPass(AssetFormat format)
    {
        var image = Image(OptionalSize.Points(100, 50), ImageFit.Contain);
        Assert.Null(ImageBlockValidator.ValidateLayout(image));
        Assert.Null(ImageBlockValidator.ValidateAsset(image, Content(format)));
    }
    private static ImageBlock Image(OptionalSize size, ImageFit fit) => new(Asset, fit, size);
    private static AssetContent Content(AssetFormat format) =>
        new(Asset, format, "application/octet-stream", ReadOnlyMemory<byte>.Empty);
}
