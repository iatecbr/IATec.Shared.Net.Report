namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Document-level metadata embedded in the generated PDF and displayed in shared layout slots.
/// </summary>
/// <param name="Title">Document title displayed in headers and PDF metadata.</param>
/// <param name="Author">Optional document author displayed in footers and PDF metadata.</param>
/// <param name="Subject">Optional document subject metadata.</param>
/// <param name="Keywords">Optional comma-separated document keywords.</param>
/// <param name="Producer">Optional PDF producer metadata.</param>
/// <param name="Creator">Optional PDF creator metadata.</param>
/// <param name="CreationDate">Optional document creation timestamp.</param>
/// <param name="ModificationDate">Optional document modification timestamp.</param>
public sealed record DocumentMetadata(
    string Title,
    string? Author = null,
    string? Subject = null,
    string? Keywords = null,
    string? Producer = null,
    string? Creator = null,
    DateTimeOffset? CreationDate = null,
    DateTimeOffset? ModificationDate = null)
{
    /// <summary>Creates metadata containing only a document title.</summary>
    /// <param name="title">Document title.</param>
    public DocumentMetadata(string title)
        : this(title, null, null, null, null, null, null, null)
    {
    }
}
