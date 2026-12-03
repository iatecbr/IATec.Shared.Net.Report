namespace IATec.Shared.Net.Report.Abstractions.Requests;


/// <summary>Output written directly to a caller-provided stream (Stream_Output).</summary>
/// <param name="Destination">Destination stream provided by the caller.</param>
public sealed record ReportOutputStreamWriter(Stream Destination) : ReportOutputTarget;
