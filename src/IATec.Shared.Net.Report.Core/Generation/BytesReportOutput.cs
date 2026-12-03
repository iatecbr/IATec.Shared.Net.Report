namespace IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
/// <summary>Output materialized as bytes in an in-memory buffer.</summary>
internal sealed class BytesReportOutput : ReportOutput
{
    private readonly MemoryStream _buffer = new();
    public override Stream Stream => _buffer;
    public override ReportContent CreateContent(string fileName, RenderReceipt receipt)
    {
        // The buffer was created here with a visible array: hand it over without copying.
        ReadOnlyMemory<byte> bytes = _buffer.TryGetBuffer(out var segment)
            ? new ReadOnlyMemory<byte>(segment.Array!, segment.Offset, segment.Count)
            : _buffer.ToArray();
        return new ReportContentBytes(fileName, ReportDefaults.PdfMediaType, bytes);
    }
    public override void Dispose() => _buffer.Dispose();
}
