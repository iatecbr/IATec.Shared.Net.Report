namespace IATec.Shared.Net.Report.Abstractions.Requests;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Typed rendering options for a report generation request.
/// </summary>
/// <param name="Layout">Identifier of the layout to apply.</param>
/// <param name="Theme">Identifier of the visual theme to apply.</param>
/// <param name="PageSize">Page size preset or <see cref="PageSize.Custom"/> when paired with <paramref name="CustomPageSize"/>.</param>
/// <param name="Orientation">Page orientation.</param>
/// <param name="Metadata">Optional request-level PDF metadata overrides.</param>
/// <param name="CustomPageSize">Required physical dimensions when <paramref name="PageSize"/> is <see cref="PageSize.Custom"/>.</param>
public sealed record ReportRenderOptions(
    LayoutIdentifier Layout,
    ThemeIdentifier Theme,
    PageSize PageSize = PageSize.A4,
    PageOrientation Orientation = PageOrientation.Portrait,
    DocumentMetadataOptions? Metadata = null,
    CustomPageSize? CustomPageSize = null)
{
    /// <summary>Options using the built-in <c>standard</c> layout and theme, A4 portrait and default metadata.</summary>
    public static ReportRenderOptions Standard { get; } =
        new(LayoutIdentifier.Create(ReportDefaults.StandardLayoutId), ThemeIdentifier.Create(ReportDefaults.StandardThemeId));
}
