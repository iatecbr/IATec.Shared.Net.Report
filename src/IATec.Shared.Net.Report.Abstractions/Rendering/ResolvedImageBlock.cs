namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Resolved image block (materialized asset content).</summary>
/// <param name="Asset">Asset identifier.</param>
/// <param name="Fit">Image fit mode.</param>
/// <param name="Size">Desired size.</param>
/// <param name="Content">Asset content.</param>
public sealed record ResolvedImageBlock(AssetIdentifier Asset, ImageFit Fit, OptionalSize Size, AssetContent Content) : ResolvedBlock;
