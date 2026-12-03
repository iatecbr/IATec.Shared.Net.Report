namespace IATec.Shared.Net.Report.Core.Validation;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
/// <summary>
/// Validates image constraints in two steps: the logical layout (fit and size) right after the
/// definition produced the document, and the compatibility between the loaded asset and the
/// requested fit once assets are available. Expected input/configuration failures are returned
/// as typed report errors.
/// </summary>
internal static class ImageBlockValidator
{
    private static readonly HashSet<AssetFormat> SupportedFormats =
    [
        AssetFormat.Png,
        AssetFormat.Jpeg,
        AssetFormat.Bmp,
        AssetFormat.WebP,
        AssetFormat.Svg,
    ];
    /// <summary>Validates fit, size and size unit. Needs no asset content.</summary>
    public static ReportError? ValidateLayout(ImageBlock image)
    {
        if (!Enum.IsDefined(image.Fit))
        {
            return Error(PipelineStage.Definition, ReportErrorCodes.ImageFitInvalid, "Image fit mode is not supported.");
        }
        if ((image.Size.Width is { } width && (!double.IsFinite(width) || width <= 0))
            || (image.Size.Height is { } height && (!double.IsFinite(height) || height <= 0)))
        {
            return Error(PipelineStage.Definition, ReportErrorCodes.ImageSizeInvalid, "Image width and height must be finite numbers greater than zero when specified.");
        }
        if (!Enum.IsDefined(image.Size.Unit))
        {
            return Error(PipelineStage.Definition, ReportErrorCodes.ImageSizeUnitInvalid, "Image size unit is not supported.");
        }
        if (image.Size.Unit == SizeUnit.Percent && (image.Size.Width.HasValue || image.Size.Height.HasValue))
        {
            return Error(
                PipelineStage.Definition,
                ReportErrorCodes.ImagePercentSizeUnsupported,
                "Percentage image dimensions are not supported by the renderer.");
        }
        return null;
    }
    /// <summary>Validates that the loaded asset can be rendered with the requested fit.</summary>
    public static ReportError? ValidateAsset(ImageBlock image, AssetContent content)
    {
        if (!SupportedFormats.Contains(content.Format))
        {
            return Error(
                PipelineStage.Assets,
                ReportErrorCodes.ImageFormatNotSupportedByRenderer,
                $"Asset format '{content.Format}' cannot be rendered as an image by the renderer.");
        }
        if (content.Format == AssetFormat.Svg && image.Fit == ImageFit.Fill)
        {
            return Error(
                PipelineStage.Assets,
                ReportErrorCodes.ImageSvgUnproportionalFitUnsupported,
                "SVG images cannot use unproportional fill; use Contain, FitWidth, FitHeight or None instead.");
        }
        return null;
    }
    private static ReportError Error(PipelineStage stage, string code, string message) =>
        new(stage, code, message);
}
