namespace IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Receipt of a successful render.</summary>
/// <param name="BytesWritten">Total bytes written to the destination.</param>
/// <param name="MediaType">Produced media type.</param>
public sealed record RenderReceipt(
    long BytesWritten,
    string MediaType = ReportDefaults.PdfMediaType);
