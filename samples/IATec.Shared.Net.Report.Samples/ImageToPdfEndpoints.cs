namespace IATec.Shared.Net.Report.Samples;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.QuestPdf.Renderers;
using Microsoft.AspNetCore.Http;
/// <summary>Converts uploaded images into a PDF with <see cref="ImageToPdfConverter"/>; no report definition involved.</summary>
internal static class ImageToPdfEndpoints
{
    private const long MaxRequestBytes = 50L * 1024 * 1024;
    public static IEndpointRouteBuilder MapImageToPdfEndpoints(this IEndpointRouteBuilder app)
    {
        // curl -F files=@a.png -F files=@b.jpg "http://localhost:5000/tools/image-to-pdf?sizing=fit&dpi=150" -o out.pdf
        app.MapPost("/tools/image-to-pdf", async (
                IFormFileCollection files,
                ImageToPdfConverter converter,
                CancellationToken ct,
                string sizing = "fixed",
                double margin = 0,
                double dpi = 96) =>
            {
                var oversized = files.FirstOrDefault(file => file.Length > AssetPolicyValidator.AbsoluteMaxAssetBytes);
                if (oversized is not null)
                {
                    return ReportResultHttpMapper.ToHttpResult(Result.Fail<ReportContent>(ReportError.Validation(
                        "files",
                        ReportErrorCodes.ImageToPdfImageTooLarge,
                        "An image is larger than 10 MiB.")));
                }
                var images = new List<ReadOnlyMemory<byte>>(files.Count);
                foreach (var file in files)
                {
                    using var buffer = new MemoryStream();
                    await file.CopyToAsync(buffer, ct);
                    images.Add(buffer.ToArray());
                }
                var options = new ImageToPdfOptions(
                    PageSizing: string.Equals(sizing, "fit", StringComparison.OrdinalIgnoreCase) ? ImagePageSizing.FitToImage : ImagePageSizing.Fixed,
                    Margin: margin,
                    Dpi: dpi);
                var converted = converter.Convert(images, options);
                return ReportResultHttpMapper.ToHttpResult(converted.IsSuccess
                    ? Result.Ok<ReportContent>(new ReportContentBytes("images.pdf", ReportDefaults.PdfMediaType, converted.Value))
                    : converted.ToResult<ReportContent>());
            })
            .DisableAntiforgery()
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(MaxRequestBytes));
        return app;
    }
}
