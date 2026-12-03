namespace IATec.Shared.Net.Report.QuestPdf.Renderers;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
/// <summary>Options of <see cref="ImageToPdfConverter"/>. Every image becomes one page.</summary>
/// <param name="PageSizing">How the page size is chosen.</param>
/// <param name="PageSize">Page size preset used by <see cref="ImagePageSizing.Fixed"/>; <see cref="Abstractions.Models.PageSize.Custom"/> requires <paramref name="CustomPageSize"/>.</param>
/// <param name="CustomPageSize">Physical page dimensions used when <paramref name="PageSize"/> is <see cref="Abstractions.Models.PageSize.Custom"/>.</param>
/// <param name="Orientation">Page orientation for <see cref="ImagePageSizing.Fixed"/>. When <c>null</c>, raster images pick landscape if they are wider than tall; SVG images use portrait.</param>
/// <param name="Margin">Margin around the image, in points (1/72 inch). Zero means the image touches the page edge.</param>
/// <param name="Fit"><see cref="ImageFit.Contain"/> keeps the proportions and shows the whole image; <see cref="ImageFit.Fill"/> stretches raster images over the whole area inside the margin. Other values are rejected because they can exceed the page. Ignored by <see cref="ImagePageSizing.FitToImage"/>.</param>
/// <param name="Dpi">Pixels per inch used to convert pixels to page size by <see cref="ImagePageSizing.FitToImage"/>; between 1 and 2400.</param>
/// <param name="Metadata">Optional PDF metadata.</param>
public sealed record ImageToPdfOptions(
    ImagePageSizing PageSizing = ImagePageSizing.Fixed,
    PageSize PageSize = PageSize.A4,
    CustomPageSize? CustomPageSize = null,
    PageOrientation? Orientation = null,
    double Margin = 0,
    ImageFit Fit = ImageFit.Contain,
    double Dpi = 96,
    DocumentMetadataOptions? Metadata = null)
{
    /// <summary>Default options: A4 pages, automatic orientation, no margin, image scaled to fit the page.</summary>
    public static ImageToPdfOptions Default { get; } = new();
}
