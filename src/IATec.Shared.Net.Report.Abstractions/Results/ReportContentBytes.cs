namespace IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>Report content materialized as bytes (Byte_Output).</summary>
/// <param name="FileName">Suggested file name.</param>
/// <param name="MediaType">Media type.</param>
/// <param name="Value">Bytes of the generated content.</param>
public sealed record ReportContentBytes(string FileName, string MediaType, ReadOnlyMemory<byte> Value)
    : ReportContent(FileName, MediaType);
