namespace IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
/// <summary>
/// Destination of one rendering: exposes the stream the renderer writes to and builds the success
/// content once rendering finished. Disposing it never closes a stream owned by the caller.
/// </summary>
internal abstract class ReportOutput : IDisposable
{
    /// <summary>Stream the renderer writes to.</summary>
    public abstract Stream Stream { get; }
    /// <summary>Builds the success content for a finished rendering.</summary>
    public abstract ReportContent CreateContent(string fileName, RenderReceipt receipt);
    /// <summary>Creates the output matching a request target. The request validator already rejected unknown targets.</summary>
    public static ReportOutput Create(ReportOutputTarget target) => target switch
    {
        ReportOutputBytes => new BytesReportOutput(),
        ReportOutputStreamWriter writer => new StreamReportOutput(writer.Destination),
        _ => throw new NotSupportedException($"Unsupported output target '{target.GetType().Name}'."),
    };
    public abstract void Dispose();
}
