namespace IATec.Shared.Net.Report.QuestPdf.Configuration;

/// <summary>
/// QuestPDF license kinds supported by the adapter.
/// The <see cref="Unspecified"/> value represents the absence of explicit
/// configuration and is never accepted by the <see cref="QuestPdfLicenseValidator"/>.
/// </summary>
public enum QuestPdfLicenseKind
{
    /// <summary>
    /// No kind was chosen. Invalid default value that forces the consumer to
    /// explicitly select the license.
    /// </summary>
    Unspecified = 0,

    /// <summary>QuestPDF Community license.</summary>
    Community = 1,

    /// <summary>QuestPDF Professional license.</summary>
    Professional = 2,

    /// <summary>QuestPDF Enterprise license.</summary>
    Enterprise = 3,
}
