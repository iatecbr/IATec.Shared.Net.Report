namespace IATec.Shared.Net.Report.QuestPdf.Documents;
using global::QuestPDF.Fluent;
using global::QuestPDF.Infrastructure;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using QuestDocumentMetadata = global::QuestPDF.Infrastructure.DocumentMetadata;
/// <summary>PDF made only of images: no header, no footer, one page per image.</summary>
internal sealed class ImagePagesDocument(
    IReadOnlyList<ImagePage> pages,
    float margin,
    ImageFit fit,
    DocumentMetadataOptions? metadata) : IDocument
{
    public QuestDocumentMetadata GetMetadata() => new()
    {
        Title = metadata?.Title ?? string.Empty,
        Author = metadata?.Author ?? string.Empty,
        Subject = metadata?.Subject ?? string.Empty,
        Keywords = metadata?.Keywords ?? string.Empty,
        Producer = metadata?.Producer ?? string.Empty,
        Creator = metadata?.Creator ?? string.Empty,
    };
    public DocumentSettings GetSettings() => DocumentSettings.Default;
    public void Compose(IDocumentContainer container)
    {
        foreach (var imagePage in pages)
        {
            container.Page(page =>
            {
                page.Size(imagePage.Size);
                page.Margin(margin, Unit.Point);
                var content = page.Content().AlignCenter().AlignMiddle();
                if (imagePage.Svg is { } svgImage)
                {
                    _ = content.Svg(svgImage).FitArea();
                    return;
                }
                var image = content.Image(imagePage.Raster!);
                _ = fit == ImageFit.Fill ? image.FitUnproportionally() : image.FitArea();
            });
        }
    }
}
