namespace IATec.Shared.Net.Report.QuestPdf.Renderers;
using Microsoft.Extensions.Logging;
/// <summary>Log messages of the QuestPDF adapter. Returned errors stay sanitized; details are logged here.</summary>
internal static partial class QuestPdfLog
{
    [LoggerMessage(EventId = 2001, Level = LogLevel.Error, Message = "QuestPDF failed to render the report.")]
    public static partial void RenderFailed(ILogger logger, Exception exception);
    [LoggerMessage(EventId = 2002, Level = LogLevel.Error, Message = "Failed to write the rendered PDF to the destination stream.")]
    public static partial void StreamWriteFailed(ILogger logger, Exception exception);

    [LoggerMessage(EventId = 2003, Level = LogLevel.Warning, Message = "Image {ImageIndex} could not be decoded for PDF conversion.")]
    public static partial void ImageUnreadable(ILogger logger, Exception exception, int imageIndex);
}
