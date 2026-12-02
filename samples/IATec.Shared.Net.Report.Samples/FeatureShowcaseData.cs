namespace IATec.Shared.Net.Report.Samples;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Input data for the feature showcase sample report.</summary>
/// <param name="Title">Report title.</param>
/// <param name="LogoAsset">
/// Relative identifier of the raster asset used by every image sample
/// (<c>logo.png</c> or <c>logo.jpg</c>).
/// </param>
/// <param name="ImageSizeOverride">
/// Optional size applied to every image sample instead of the per-mode
/// default. Used by the percent-size failure demo.
/// </param>
public sealed record FeatureShowcaseData(
    string Title,
    string LogoAsset,
    OptionalSize? ImageSizeOverride = null);
