namespace IATec.Shared.Net.Report.Abstractions.Requests;

/// <summary>Optional document metadata provided in the request.</summary>
/// <param name="Title">Title.</param>
/// <param name="Author">Author.</param>
/// <param name="Subject">Subject.</param>
/// <param name="Keywords">Keywords.</param>
/// <param name="Producer">Producer.</param>
/// <param name="Creator">Creator.</param>
public sealed record DocumentMetadataOptions(
    string? Title = null,
    string? Author = null,
    string? Subject = null,
    string? Keywords = null,
    string? Producer = null,
    string? Creator = null);
