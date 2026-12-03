namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Semantic typographic role used by themes to select font size, weight and color.
/// </summary>
public enum TextRole
{
    /// <summary>Primary document or report title.</summary>
    Title = 0,

    /// <summary>Secondary title beneath the primary title.</summary>
    Subtitle = 1,

    /// <summary>Section or table header heading.</summary>
    Heading = 2,

    /// <summary>Standard body copy.</summary>
    Body = 3,

    /// <summary>Small descriptive caption or note.</summary>
    Caption = 4,

    /// <summary>Page footer text.</summary>
    Footer = 5,

    /// <summary>Auxiliary document metadata label.</summary>
    Metadata = 6,
}
