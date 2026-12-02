namespace IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Report content written directly to the caller's stream (Stream_Output).
/// Carries only the number of bytes written.
/// </summary>
/// <param name="FileName">Suggested file name.</param>
/// <param name="MediaType">Media type.</param>
/// <param name="BytesWritten">Total bytes written to the stream.</param>
public sealed record ReportContentStreamWriter(string FileName, string MediaType, long BytesWritten)
    : ReportContent(FileName, MediaType);
