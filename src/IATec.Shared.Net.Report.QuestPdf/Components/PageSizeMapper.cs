namespace IATec.Shared.Net.Report.QuestPdf.Components;
using global::QuestPDF.Helpers;
using IATec.Shared.Net.Report.Abstractions.Models;
using QuestPageSize = global::QuestPDF.Helpers.PageSize;
using ReportPageSize = IATec.Shared.Net.Report.Abstractions.Models.PageSize;
/// <summary>Maps the logical page size and orientation to the QuestPDF page size.</summary>
internal static class PageSizeMapper
{
    public static QuestPageSize Map(ReportPageSize size, PageOrientation orientation, CustomPageSize? customPageSize)
    {
        var baseSize = size == ReportPageSize.Custom && customPageSize is { } custom
            ? new QuestPageSize((float)custom.Width, (float)custom.Height, ResolvedBlockRenderer.ToQuestUnit(custom.Unit))
            : Standard(size);
        return orientation == PageOrientation.Landscape ? baseSize.Landscape() : baseSize.Portrait();
    }
    private static QuestPageSize Standard(ReportPageSize size) => size switch
    {
        ReportPageSize.A0 => PageSizes.A0,
        ReportPageSize.A1 => PageSizes.A1,
        ReportPageSize.A2 => PageSizes.A2,
        ReportPageSize.A3 => PageSizes.A3,
        ReportPageSize.A4 => PageSizes.A4,
        ReportPageSize.A5 => PageSizes.A5,
        ReportPageSize.A6 => PageSizes.A6,
        ReportPageSize.B0 => PageSizes.B0,
        ReportPageSize.B1 => PageSizes.B1,
        ReportPageSize.B2 => PageSizes.B2,
        ReportPageSize.B3 => PageSizes.B3,
        ReportPageSize.B4 => PageSizes.B4,
        ReportPageSize.B5 => PageSizes.B5,
        ReportPageSize.B6 => PageSizes.B6,
        ReportPageSize.Letter => PageSizes.Letter,
        ReportPageSize.Legal => PageSizes.Legal,
        ReportPageSize.Executive => PageSizes.Executive,
        _ => PageSizes.A4,
    };
}
