namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Orientation applied to a report page size.
/// </summary>
public enum PageOrientation
{
    /// <summary>Vertical page orientation (height greater than or equal to width).</summary>
    Portrait = 0,

    /// <summary>Horizontal page orientation (width greater than or equal to height).</summary>
    Landscape = 1,
}
