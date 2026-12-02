namespace IATec.Shared.Net.Report.Abstractions.Models;

using System.Collections.Immutable;

/// <summary>
/// Renderer-neutral logical representation of a report produced by an
/// <see cref="Interfaces.IReportDefinition"/>.
/// </summary>
/// <param name="Metadata">Document metadata and shared-layout header/footer text.</param>
/// <param name="Body">Ordered list of logical content blocks.</param>
/// <param name="LocalizationKeys">Optional explicit set of localization keys; pure keys inside <paramref name="Body"/> are also discovered automatically.</param>
/// <param name="AssetIdentifiers">Optional explicit set of asset identifiers; assets referenced by <see cref="ImageBlock"/> inside <paramref name="Body"/> are also discovered automatically.</param>
public sealed record ReportDocument(
    DocumentMetadata Metadata,
    IReadOnlyList<ReportBlock> Body,
    ImmutableHashSet<LocalizationKey> LocalizationKeys,
    ImmutableHashSet<AssetIdentifier> AssetIdentifiers)
{
    /// <summary>
    /// Creates a logical report document relying on automatic discovery of pure
    /// localization keys and image assets from <paramref name="body"/>.
    /// </summary>
    /// <param name="metadata">Document metadata.</param>
    /// <param name="body">Ordered list of logical content blocks.</param>
    public ReportDocument(DocumentMetadata metadata, IReadOnlyList<ReportBlock> body)
        : this(metadata, body, ImmutableHashSet<LocalizationKey>.Empty, ImmutableHashSet<AssetIdentifier>.Empty)
    {
    }
}
