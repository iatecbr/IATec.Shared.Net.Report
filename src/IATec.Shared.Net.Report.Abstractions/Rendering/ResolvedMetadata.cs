namespace IATec.Shared.Net.Report.Abstractions.Rendering;

/// <summary>Resolved metadata of a report document.</summary>
/// <param name="Title">Document title.</param>
/// <param name="Author">Author, if any.</param>
/// <param name="Subject">Subject, if any.</param>
/// <param name="Keywords">Keywords, if any.</param>
/// <param name="Producer">Producer, if any.</param>
/// <param name="Creator">Creator, if any.</param>
/// <param name="CreationDate">Creation date, if any.</param>
/// <param name="ModificationDate">Modification date, if any.</param>
public sealed record ResolvedMetadata(
    string Title,
    string? Author = null,
    string? Subject = null,
    string? Keywords = null,
    string? Producer = null,
    string? Creator = null,
    DateTimeOffset? CreationDate = null,
    DateTimeOffset? ModificationDate = null);
