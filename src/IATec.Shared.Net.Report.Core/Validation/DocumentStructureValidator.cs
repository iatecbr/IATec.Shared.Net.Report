namespace IATec.Shared.Net.Report.Core.Validation;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Generation;
/// <summary>
/// Validates the structure of a report document produced by a definition: table grids and image layout
/// before any localization or asset work, and image/asset compatibility once assets are loaded.
/// </summary>
internal static class DocumentStructureValidator
{
    public static ReportError? ValidateLayout(ReportDocument document)
    {
        foreach (var block in ReportBlockWalker.Enumerate(document.Body))
        {
            var error = block switch
            {
                TableBlock table => TableLayoutValidator.Validate(table),
                ImageBlock image => ImageBlockValidator.ValidateLayout(image),
                _ => null,
            };
            if (error is not null)
            {
                return error;
            }
        }
        return null;
    }
    public static ReportError? ValidateImageAssets(ReportDocument document, Dictionary<AssetIdentifier, AssetContent> assets)
    {
        foreach (var block in ReportBlockWalker.Enumerate(document.Body))
        {
            if (block is ImageBlock image)
            {
                var error = ImageBlockValidator.ValidateAsset(image, assets[image.Asset]);
                if (error is not null)
                {
                    return error;
                }
            }
        }
        return null;
    }
}
