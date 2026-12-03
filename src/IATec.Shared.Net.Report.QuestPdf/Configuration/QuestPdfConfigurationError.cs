namespace IATec.Shared.Net.Report.QuestPdf.Configuration;

/// <summary>
/// QuestPDF adapter configuration error with a stable code and human-readable
/// message, without exposing QuestPDF internal types or namespaces.
/// </summary>
/// <param name="Code">Stable error code.</param>
/// <param name="Message">Human-readable error message.</param>
public sealed record QuestPdfConfigurationError(string Code, string Message);
