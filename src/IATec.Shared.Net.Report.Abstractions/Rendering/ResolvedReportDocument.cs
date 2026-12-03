namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Fully resolved report document (localized text and materialized assets),
/// ready for the renderer.
/// </summary>
/// <param name="Metadata">Resolved document metadata.</param>
/// <param name="Body">Resolved blocks, in order.</param>
/// <param name="Assets">Resolved assets, indexed by identifier.</param>
/// <param name="Options">Resolved render options.</param>
public sealed record ResolvedReportDocument(
    ResolvedMetadata Metadata,
    IReadOnlyList<ResolvedBlock> Body,
    IReadOnlyDictionary<AssetIdentifier, AssetContent> Assets,
    ResolvedRenderOptions Options);
