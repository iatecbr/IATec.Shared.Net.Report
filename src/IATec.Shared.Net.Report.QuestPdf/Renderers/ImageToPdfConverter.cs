namespace IATec.Shared.Net.Report.QuestPdf.Renderers;
using System.Text;
using FluentResults;
using global::QuestPDF.Fluent;
using global::QuestPDF.Infrastructure;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.QuestPdf.Components;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Documents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using QuestPageSize = global::QuestPDF.Helpers.PageSize;
/// <summary>
/// Converts images (PNG, JPEG, BMP, WebP and SVG) into a PDF with one page per image.
/// It does not use the report pipeline: the bytes are validated here (size limit, signature,
/// decoding) and drawn on a bare page without header or footer. Expected failures are returned
/// as <see cref="ReportError"/> values; details are logged, not returned.
/// </summary>
/// <remarks>The instance is stateless and safe to share between threads.</remarks>
public sealed class ImageToPdfConverter
{
    private const double MaxDpi = 2400;
    private const float PointsPerInch = 72f;
    private readonly ILogger _logger;
    /// <summary>
    /// Creates a converter and configures the QuestPDF license from <paramref name="options"/>, the same way
    /// <see cref="QuestPdfReportRenderer"/> does. Repeating the same license is allowed.
    /// </summary>
    /// <param name="options">Adapter options; the license kind is required.</param>
    /// <param name="logger">Optional logger for details that are not exposed in returned errors.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the license is missing, unsupported or conflicts with the license already configured.</exception>
    public ImageToPdfConverter(QuestPdfRendererOptions options, ILogger<ImageToPdfConverter>? logger = null)
    {
        var error = QuestPdfLicenseValidator.Configure(options);
        if (error is not null)
        {
            throw new InvalidOperationException($"QuestPDF: {error.Code} - {error.Message}");
        }
        _logger = (ILogger?)logger ?? NullLogger.Instance;
    }
    /// <summary>Converts the images to a PDF held in memory.</summary>
    /// <param name="images">Image files, in page order. Each item is the full content of one file.</param>
    /// <param name="options">Conversion options; <see cref="ImageToPdfOptions.Default"/> when <c>null</c>.</param>
    /// <returns>Success with the PDF bytes, or failure with a <see cref="ReportError"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="images"/> is <c>null</c>.</exception>
    public Result<byte[]> Convert(IReadOnlyList<ReadOnlyMemory<byte>> images, ImageToPdfOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(images);
        var settings = options ?? ImageToPdfOptions.Default;
        var optionsError = ValidateOptions(settings);
        if (optionsError is not null)
        {
            return Result.Fail<byte[]>(optionsError);
        }
        if (images.Count == 0)
        {
            return Result.Fail<byte[]>(ReportError.Validation("Images", ReportErrorCodes.ImageToPdfNoImages, "At least one image is required."));
        }
        var pages = new List<ImagePage>(images.Count);
        try
        {
            for (var index = 0; index < images.Count; index++)
            {
                var page = PreparePage(images[index], index, settings, out var error);
                if (error is not null)
                {
                    DisposeAll(pages);
                    return Result.Fail<byte[]>(error);
                }
                pages.Add(page!);
            }
        }
        catch
        {
            DisposeAll(pages);
            throw;
        }
        return Render(pages, settings);
    }
    /// <summary>Converts the images to a PDF and writes it to <paramref name="destination"/>, which stays open.</summary>
    /// <param name="images">Image files, in page order.</param>
    /// <param name="destination">Writable destination stream.</param>
    /// <param name="options">Conversion options; <see cref="ImageToPdfOptions.Default"/> when <c>null</c>.</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>Success with the number of bytes written, or failure with a <see cref="ReportError"/>.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="images"/> or <paramref name="destination"/> is <c>null</c>.</exception>
    public async ValueTask<Result<RenderReceipt>> ConvertAsync(
        IReadOnlyList<ReadOnlyMemory<byte>> images,
        Stream destination,
        ImageToPdfOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        cancellationToken.ThrowIfCancellationRequested();
        var converted = Convert(images, options);
        if (converted.IsFailed)
        {
            return converted.ToResult<RenderReceipt>();
        }
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            await destination.WriteAsync(converted.Value.AsMemory(), cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            QuestPdfLog.StreamWriteFailed(_logger, ex);
            return Result.Fail<RenderReceipt>(new ReportError(
                PipelineStage.Rendering,
                ReportErrorCodes.StreamWriteFailed,
                "Failed to write the converted PDF to the destination stream."));
        }
        return Result.Ok(new RenderReceipt(converted.Value.Length));
    }
    private static ReportError? ValidateOptions(ImageToPdfOptions options)
    {
        if (!Enum.IsDefined(options.PageSizing))
        {
            return ReportError.Validation("Options.PageSizing", ReportErrorCodes.ImageToPdfPageSizingInvalid, "Page sizing mode is not supported.");
        }
        if (options.Fit is not (ImageFit.Contain or ImageFit.Fill))
        {
            return ReportError.Validation("Options.Fit", ReportErrorCodes.ImageToPdfFitInvalid, "Only Contain and Fill are supported: the other modes can exceed the page.");
        }
        if (!double.IsFinite(options.Margin) || options.Margin < 0)
        {
            return ReportError.Validation("Options.Margin", ReportErrorCodes.ImageToPdfMarginInvalid, "Margin must be a finite number of points, zero or greater.");
        }
        if (!double.IsFinite(options.Dpi) || options.Dpi < 1 || options.Dpi > MaxDpi)
        {
            return ReportError.Validation("Options.Dpi", ReportErrorCodes.ImageToPdfDpiInvalid, "Dpi must be between 1 and 2400.");
        }
        if (options.Orientation is { } orientation && !Enum.IsDefined(orientation))
        {
            return ReportError.Validation("Options.Orientation", ReportErrorCodes.ImageToPdfPageSizeInvalid, "Page orientation is not supported.");
        }
        if (options.PageSizing != ImagePageSizing.Fixed)
        {
            return null;
        }
        if (!Enum.IsDefined(options.PageSize))
        {
            return ReportError.Validation("Options.PageSize", ReportErrorCodes.ImageToPdfPageSizeInvalid, "Page size is not supported.");
        }
        if (options.PageSize == PageSize.Custom
            && (options.CustomPageSize is not { } custom
                || !double.IsFinite(custom.Width) || custom.Width <= 0
                || !double.IsFinite(custom.Height) || custom.Height <= 0
                || !Enum.IsDefined(custom.Unit) || custom.Unit == SizeUnit.Percent))
        {
            return ReportError.Validation(
                "Options.CustomPageSize",
                ReportErrorCodes.ImageToPdfPageSizeInvalid,
                "A custom page size needs a finite width and height greater than zero, in a physical unit.");
        }
        return null;
    }
    private ImagePage? PreparePage(ReadOnlyMemory<byte> bytes, int index, ImageToPdfOptions options, out ReportError? error)
    {
        var field = $"Images[{index}]";
        error = null;
        if (bytes.IsEmpty)
        {
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfImageEmpty, "The image is empty.");
            return null;
        }
        if (bytes.Length > AssetPolicyValidator.AbsoluteMaxAssetBytes)
        {
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfImageTooLarge, "The image is larger than 10 MiB.");
            return null;
        }
        var format = FileSystemAssetProvider.DetectFormat(bytes.Span);
        if (format is not (AssetFormat.Png or AssetFormat.Jpeg or AssetFormat.Bmp or AssetFormat.WebP or AssetFormat.Svg))
        {
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfFormatUnsupported, "The image format is not supported. Use PNG, JPEG, BMP, WebP or SVG.");
            return null;
        }
        if (format == AssetFormat.Svg)
        {
            return PrepareSvg(bytes, field, options, out error);
        }
        var hasDimensions = ImageDimensions.TryRead(format, bytes.Span, out var pixelWidth, out var pixelHeight);
        if (options.PageSizing == ImagePageSizing.FitToImage && !hasDimensions)
        {
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfImageUnreadable, "The image size could not be read from its header.");
            return null;
        }
        Image image;
        try
        {
            image = Image.FromBinaryData(bytes.ToArray());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            QuestPdfLog.ImageUnreadable(_logger, ex, index);
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfImageUnreadable, "The image could not be decoded.");
            return null;
        }
        var size = options.PageSizing == ImagePageSizing.FitToImage
            ? ToImageSize(pixelWidth, pixelHeight, options)
            : PageSizeMapper.Map(
                options.PageSize,
                options.Orientation ?? (hasDimensions && pixelWidth > pixelHeight ? PageOrientation.Landscape : PageOrientation.Portrait),
                options.CustomPageSize);
        error = ValidateMargin(field, size, options.Margin);
        if (error is not null)
        {
            image.Dispose();
            return null;
        }
        return new ImagePage(image, null, size);
    }
    private ImagePage? PrepareSvg(ReadOnlyMemory<byte> bytes, string field, ImageToPdfOptions options, out ReportError? error)
    {
        error = null;
        if (options.PageSizing == ImagePageSizing.FitToImage)
        {
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfSvgPageSizingUnsupported, "SVG images have no pixel size; use a fixed page size.");
            return null;
        }
        if (options.Fit == ImageFit.Fill)
        {
            error = ReportError.Validation(field, ReportErrorCodes.ImageSvgUnproportionalFitUnsupported, "SVG images cannot use unproportional fill; use Contain, FitWidth, FitHeight or None instead.");
            return null;
        }
        SvgImage svg;
        try
        {
            svg = SvgImage.FromText(Encoding.UTF8.GetString(bytes.Span));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            QuestPdfLog.ImageUnreadable(_logger, ex, -1);
            error = ReportError.Validation(field, ReportErrorCodes.ImageToPdfImageUnreadable, "The image could not be decoded.");
            return null;
        }
        var size = PageSizeMapper.Map(options.PageSize, options.Orientation ?? PageOrientation.Portrait, options.CustomPageSize);
        error = ValidateMargin(field, size, options.Margin);
        if (error is not null)
        {
            svg.Dispose();
            return null;
        }
        return new ImagePage(null, svg, size);
    }
    private static QuestPageSize ToImageSize(int pixelWidth, int pixelHeight, ImageToPdfOptions options)
    {
        var toPoints = (float)(PointsPerInch / options.Dpi);
        var margin = (float)options.Margin * 2;
        return new QuestPageSize((pixelWidth * toPoints) + margin, (pixelHeight * toPoints) + margin);
    }
    private static ReportError? ValidateMargin(string field, QuestPageSize size, double margin) =>
        margin * 2 < Math.Min(size.Width, size.Height)
            ? null
            : ReportError.Validation(field, ReportErrorCodes.ImageToPdfMarginInvalid, "The margin leaves no room for the image on the page.");
    private Result<byte[]> Render(List<ImagePage> pages, ImageToPdfOptions options)
    {
        try
        {
            var document = new ImagePagesDocument(pages, (float)options.Margin, options.Fit, options.Metadata);
            return Result.Ok(document.GeneratePdf());
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            QuestPdfLog.RenderFailed(_logger, ex);
            return Result.Fail<byte[]>(new ReportError(PipelineStage.Rendering, ReportErrorCodes.RenderingFailed, "Image conversion failed."));
        }
        finally
        {
            DisposeAll(pages);
        }
    }
    private static void DisposeAll(List<ImagePage> pages)
    {
        foreach (var page in pages)
        {
            page.Raster?.Dispose();
            page.Svg?.Dispose();
        }
    }
}
