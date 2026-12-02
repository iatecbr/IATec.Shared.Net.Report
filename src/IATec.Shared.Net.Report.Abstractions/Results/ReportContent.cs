namespace IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Success content of a report generation. Carries the file name and media
/// type, plus the payload (bytes or stream receipt). It is the success value
/// of <c>Result&lt;ReportContent&gt;</c>.
/// </summary>
/// <param name="FileName">Suggested file name for the content.</param>
/// <param name="MediaType">Media type of the content (e.g. <c>application/pdf</c>).</param>
public abstract record ReportContent(string FileName, string MediaType);
