namespace IATec.Shared.Net.Report.Samples;

using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Feature showcase definition exercising capabilities that are easy to miss:
/// the full <see cref="SpacingToken"/> scale in nested stacks, every
/// <see cref="ImageFit"/> mode with <see cref="OptionalSize"/> unit variants,
/// <see cref="TextRole.Footer"/> and <see cref="TextRole.Metadata"/> inside the
/// body, and <see cref="LocalizedText.FromKey"/> texts whose localization keys
/// and image assets are discovered automatically — the document is built with
/// the two-argument <see cref="ReportDocument"/> constructor, so neither set is
/// declared by hand.
/// </summary>
public sealed class FeatureShowcaseDefinition : IReportDefinition<FeatureShowcaseData>
{
    /// <inheritdoc />
    public Type DataType => typeof(FeatureShowcaseData);

    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((FeatureShowcaseData)data);

    /// <inheritdoc />
    public ReportDocument Create(FeatureShowcaseData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var asset = AssetIdentifier.Create(data.LogoAsset);

        var body = new List<ReportBlock>
        {
            new StackBlock(
            [
                new TextBlock(LocalizedText.FromString(data.Title), TextRole.Title),
                new TextBlock(
                    LocalizedText.FromString("Image fits, size units, spacing tokens and typography roles"),
                    TextRole.Subtitle),
            ],
            SpacingToken.Small),

            // --- Spacing scale ------------------------------------------------
            // One nested stack per token: the gap INSIDE each group is the token
            // under test, the gap between groups is Medium.
            new TextBlock(SectionHeading("showcase.section.spacing"), TextRole.Heading),
            new StackBlock(
            [
                SpacingSample("SpacingToken.None — 0 pt", SpacingToken.None),
                SpacingSample("SpacingToken.ExtraSmall — 2 pt", SpacingToken.ExtraSmall),
                SpacingSample("SpacingToken.Small — 4 pt", SpacingToken.Small),
                SpacingSample("SpacingToken.Medium — 8 pt", SpacingToken.Medium),
                SpacingSample("SpacingToken.Large — 16 pt", SpacingToken.Large),
                SpacingSample("SpacingToken.ExtraLarge — 24 pt", SpacingToken.ExtraLarge),
                SpacingSample("SpacingToken.Custom(12) — 12 pt", SpacingToken.Custom(12)),
            ],
            SpacingToken.Medium),

            // --- Image fits + OptionalSize units ------------------------------
            // Each sample uses a different physical unit. Fill is raster-only
            // (SVG rejects unproportional fill), so all samples use the raster
            // asset from the request data.
            new TextBlock(SectionHeading("showcase.section.images"), TextRole.Heading),
            FitSample(
                "ImageFit.Contain + OptionalSize.Points(140, 80)",
                asset,
                ImageFit.Contain,
                data.ImageSizeOverride ?? OptionalSize.Points(140, 80)),
            FitSample(
                "ImageFit.FitWidth + OptionalSize.Centimeters(6)",
                asset,
                ImageFit.FitWidth,
                data.ImageSizeOverride ?? OptionalSize.Centimeters(6)),
            FitSample(
                "ImageFit.FitHeight + OptionalSize.Millimeters(null, 40)",
                asset,
                ImageFit.FitHeight,
                data.ImageSizeOverride ?? OptionalSize.Millimeters(null, 40)),
            FitSample(
                "ImageFit.Fill + OptionalSize.Inches(2.5, 1.2) — raster only",
                asset,
                ImageFit.Fill,
                data.ImageSizeOverride ?? OptionalSize.Inches(2.5, 1.2)),
            FitSample(
                "ImageFit.None + OptionalSize.Auto()",
                asset,
                ImageFit.None,
                data.ImageSizeOverride ?? OptionalSize.Auto()),

            // --- Typography roles in the body ---------------------------------
            new TextBlock(SectionHeading("showcase.section.typography"), TextRole.Heading),
            new TextBlock(LocalizedText.FromString("Body — the default reading size."), TextRole.Body),
            new TextBlock(LocalizedText.FromString("Caption — a small supporting note."), TextRole.Caption),
            new TextBlock(
                LocalizedText.FromString("Footer role inside the body, not only in the shared layout."),
                TextRole.Footer),
            new TextBlock(
                LocalizedText.FromString("Metadata role inside the body for auxiliary information."),
                TextRole.Metadata),

            // FromKey has no literal fallback, so the key MUST resolve from a
            // catalog. It is not declared anywhere: the pipeline discovers it
            // while walking this body (as it does for the section headings).
            new TextBlock(
                LocalizedText.FromKey(LocalizationKey.Create("showcase.footer.note")),
                TextRole.Footer),
        };

        // Two-argument constructor: localization keys and image assets referenced
        // by the body above are discovered automatically.
        return new ReportDocument(
            new DocumentMetadata(data.Title, Author: "IATec.Shared.Net.Report Samples"),
            body);
    }

    private static LocalizedText SectionHeading(string key) =>
        LocalizedText.FromKey(LocalizationKey.Create(key));

    private static StackBlock SpacingSample(string label, SpacingToken gap) =>
        new StackBlock(
        [
            new TextBlock(LocalizedText.FromString(label), TextRole.Caption),
            new TextBlock(
                LocalizedText.FromString("Line separated from the label by the token under test."),
                TextRole.Body),
        ],
        gap);

    private static StackBlock FitSample(string label, AssetIdentifier asset, ImageFit fit, OptionalSize size) =>
        new StackBlock(
        [
            new TextBlock(LocalizedText.FromString(label), TextRole.Caption),
            new ImageBlock(asset, fit, size),
        ],
        SpacingToken.Small);
}
