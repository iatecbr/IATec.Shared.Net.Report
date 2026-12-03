namespace IATec.Shared.Net.Report.Core.Generation;
using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Rendering;
using IATec.Shared.Net.Report.Abstractions.Requests;
/// <summary>
/// Turns the logical <see cref="ReportDocument"/> into the renderer-ready
/// <see cref="ResolvedReportDocument"/>: discovers the localization keys and assets it references and
/// substitutes the localized texts and loaded assets.
/// </summary>
internal static class ReportDocumentResolver
{
    public static ImmutableHashSet<LocalizationKey> CollectLocalizationKeys(ReportDocument document)
    {
        var builder = document.LocalizationKeys.ToBuilder();

        foreach (var block in ReportBlockWalker.Enumerate(document.Body))
        {
            switch (block)
            {
                case TextBlock tb:
                    AddRequiredKey(builder, tb.Text);
                    break;
                case TableBlock tbl:
                    foreach (var column in tbl.Columns)
                    {
                        AddRequiredKey(builder, column.Header);
                    }

                    if (tbl.ColumnGroups is not null)
                    {
                        foreach (var group in tbl.ColumnGroups)
                        {
                            AddRequiredKey(builder, group.Header);
                        }
                    }

                    foreach (var row in tbl.Rows)
                    {
                        foreach (var cell in row.Cells)
                        {
                            AddRequiredKey(builder, cell.Content);
                        }
                    }

                    break;
            }
        }

        return builder.ToImmutable();
    }

    private static void AddRequiredKey(ImmutableHashSet<LocalizationKey>.Builder builder, LocalizedText text)
    {
        // A key with no literal fallback (created via LocalizedText.FromKey) always requires catalog lookup.
        if (!text.Key.IsNone && text.DefaultText is null)
        {
            builder.Add(text.Key);
        }
    }

    public static ImmutableHashSet<AssetIdentifier> CollectAssetIdentifiers(ReportDocument document)
    {
        var builder = document.AssetIdentifiers.ToBuilder();

        foreach (var block in ReportBlockWalker.Enumerate(document.Body))
        {
            if (block is ImageBlock img)
            {
                builder.Add(img.Asset);
            }
        }

        return builder.ToImmutable();
    }

    public static ResolvedReportDocument Resolve(
        ReportDocument document,
        ImmutableDictionary<LocalizationKey, string> localizedValues,
        Dictionary<AssetIdentifier, AssetContent> assets,
        ReportRenderOptions options)
    {
        var resolvedBody = document.Body.Select(b => ResolveBlock(b, localizedValues, assets)).ToList();

        return new ResolvedReportDocument(
            Metadata: new ResolvedMetadata(
                document.Metadata.Title,
                document.Metadata.Author,
                document.Metadata.Subject,
                document.Metadata.Keywords,
                document.Metadata.Producer,
                document.Metadata.Creator,
                document.Metadata.CreationDate,
                document.Metadata.ModificationDate),
            Body: resolvedBody,
            Assets: assets,
            Options: new ResolvedRenderOptions(
                options.Layout,
                options.Theme,
                options.PageSize,
                options.Orientation,
                options.Metadata,
                options.CustomPageSize));
    }

    private static ResolvedBlock ResolveBlock(
        ReportBlock block,
        ImmutableDictionary<LocalizationKey, string> localizedValues,
        Dictionary<AssetIdentifier, AssetContent> assets)
    {
        return block switch
        {
            TextBlock tb => new ResolvedTextBlock(ResolveText(tb.Text, localizedValues), tb.Role),

            TableBlock tbl => new ResolvedTableBlock(
                tbl.Columns.Select(c => new ResolvedTableColumn(
                    ResolveText(c.Header, localizedValues),
                    c.Alignment,
                    c.Width)).ToList(),
                tbl.Rows.Select(r => new ResolvedTableRow(
                    r.Cells.Select(cell => new ResolvedTableCell(
                        ResolveText(cell.Content, localizedValues),
                        cell.Alignment,
                        cell.Emphasize || r.Emphasize,
                        cell.ColumnSpan,
                        cell.RowSpan)).ToList(),
                    r.Emphasize)).ToList(),
                tbl.Options,
                tbl.ColumnGroups?.Select(g => new ResolvedTableColumnGroup(
                    ResolveText(g.Header, localizedValues),
                    g.ColumnSpan,
                    g.Alignment)).ToList()),

            ImageBlock img => new ResolvedImageBlock(
                img.Asset,
                img.Fit,
                img.Size,
                assets[img.Asset]),

            StackBlock stack => new ResolvedStackBlock(
                stack.Children.Select(c => ResolveBlock(c, localizedValues, assets)).ToList(),
                stack.Gap),

            PageBreakBlock => new ResolvedPageBreakBlock(),

            _ => throw new InvalidOperationException($"Unknown block type: {block.GetType().Name}"),
        };
    }

    private static string ResolveText(LocalizedText text, ImmutableDictionary<LocalizationKey, string> localizedValues)
    {
        if (text.Key.IsNone)
        {
            return text.DefaultText ?? string.Empty;
        }

        return localizedValues.TryGetValue(text.Key, out var value)
            ? value
            : text.DefaultText ?? text.Key.Value;
    }
}
