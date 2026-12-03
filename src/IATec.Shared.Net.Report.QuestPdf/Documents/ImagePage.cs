namespace IATec.Shared.Net.Report.QuestPdf.Documents;
using global::QuestPDF.Infrastructure;
using QuestPageSize = global::QuestPDF.Helpers.PageSize;
/// <summary>One validated image together with the page it is drawn on.</summary>
/// <param name="Raster">Decoded raster image, or <c>null</c> for SVG.</param>
/// <param name="Svg">Parsed SVG image, or <c>null</c> for raster.</param>
/// <param name="Size">Page size.</param>
internal sealed record ImagePage(Image? Raster, SvgImage? Svg, QuestPageSize Size);
