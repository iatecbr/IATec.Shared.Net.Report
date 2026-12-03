namespace IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
/// <summary>Output written straight to a caller-owned stream, which is never disposed.</summary>
internal sealed class StreamReportOutput(Stream destination) : ReportOutput
{
    private readonly NonDisposingWriteStream _stream = new(destination);
    public override Stream Stream => _stream;
    public override ReportContent CreateContent(string fileName, RenderReceipt receipt) =>
        new ReportContentStreamWriter(fileName, ReportDefaults.PdfMediaType, receipt.BytesWritten);
    public override void Dispose() => _stream.Dispose();
}
