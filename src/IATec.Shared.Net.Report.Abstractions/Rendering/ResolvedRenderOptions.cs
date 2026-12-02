namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;

/// <summary>Resolved render options for a document.</summary>
/// <param name="Layout">Layout identifier.</param>
/// <param name="Theme">Theme identifier.</param>
/// <param name="PageSize">Page size preset or <see cref="PageSize.Custom"/>.</param>
/// <param name="Orientation">Page orientation.</param>
/// <param name="Metadata">Optional request-level document metadata overrides.</param>
/// <param name="CustomPageSize">Explicit physical dimensions when <paramref name="PageSize"/> is <see cref="PageSize.Custom"/>.</param>
public sealed record ResolvedRenderOptions(
    LayoutIdentifier Layout,
    ThemeIdentifier Theme,
    PageSize PageSize,
    PageOrientation Orientation,
    DocumentMetadataOptions? Metadata,
    CustomPageSize? CustomPageSize = null);
