namespace IATec.Shared.Net.Report.QuestPdf.Configuration;

/// <summary>
/// Configuration options for the QuestPDF adapter. The license kind is
/// required and must be set explicitly by the consumer.
/// </summary>
public sealed record QuestPdfRendererOptions
{
    /// <summary>
    /// QuestPDF license kind chosen by the consumer. It has no valid default
    /// value: it must be set explicitly.
    /// </summary>
    public QuestPdfLicenseKind License { get; init; } = QuestPdfLicenseKind.Unspecified;
}
