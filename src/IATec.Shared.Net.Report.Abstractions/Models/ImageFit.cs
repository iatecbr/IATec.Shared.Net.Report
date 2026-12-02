namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Controls how an image or SVG asset is scaled inside its allocated space.
/// Every value maps to an exact rendering mode without silent approximations.
/// </summary>
public enum ImageFit
{
    /// <summary>Scales proportionally so the entire asset fits inside the available area.</summary>
    Contain = 0,

    /// <summary>Scales proportionally to match the available width.</summary>
    FitWidth = 1,

    /// <summary>Scales proportionally to match the available height.</summary>
    FitHeight = 2,

    /// <summary>Stretches unproportionally to fill both width and height (raster images only).</summary>
    Fill = 3,

    /// <summary>Renders using natural asset dimensions without explicit fit scaling.</summary>
    None = 4,
}
