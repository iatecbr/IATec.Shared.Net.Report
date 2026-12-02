namespace IATec.Shared.Net.Report.QuestPdf.Renderers;
/// <summary>How the size of each PDF page is chosen when converting images.</summary>
public enum ImagePageSizing
{
    /// <summary>Every page uses <see cref="ImageToPdfOptions.PageSize"/> and the image is scaled inside it.</summary>
    Fixed = 0,
    /// <summary>Every page takes the pixel size of its image (converted with <see cref="ImageToPdfOptions.Dpi"/>) plus the margin. Raster images only.</summary>
    FitToImage = 1,
}
