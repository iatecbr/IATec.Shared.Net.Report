namespace IATec.Shared.Net.Report.QuestPdf.Documents;
using IATec.Shared.Net.Report.Abstractions.Rendering;

using global::QuestPDF.Fluent;
using global::QuestPDF.Infrastructure;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.QuestPdf.Components;
using IATec.Shared.Net.Report.QuestPdf.Themes;
using QuestDocumentMetadata = global::QuestPDF.Infrastructure.DocumentMetadata;

/// <summary>
/// Multi-page QuestPDF document with a shared layout: header (title), body
/// (resolved blocks) and an institutional footer with "page / total"
/// numbering repeated on every page.
/// </summary>
internal sealed class SharedLayoutDocument(ResolvedReportDocument document, ReportTheme theme) : IDocument, IDisposable
{
    private readonly ResolvedBlockRenderer _blockRenderer = new(theme);

    /// <summary>Releases the native images created while composing. Call it after the PDF has been generated.</summary>
    public void Dispose() => _blockRenderer.Dispose();

    public QuestDocumentMetadata GetMetadata()
    {
        var overrides = document.Options.Metadata;
        var metadata = new QuestDocumentMetadata
        {
            Title = overrides?.Title ?? document.Metadata.Title,
            Author = overrides?.Author ?? document.Metadata.Author ?? string.Empty,
            Subject = overrides?.Subject ?? document.Metadata.Subject ?? string.Empty,
            Keywords = overrides?.Keywords ?? document.Metadata.Keywords ?? string.Empty,
            Producer = overrides?.Producer ?? document.Metadata.Producer ?? string.Empty,
            Creator = overrides?.Creator ?? document.Metadata.Creator ?? string.Empty,
        };

        if (document.Metadata.CreationDate is { } creationDate)
        {
            metadata.CreationDate = creationDate;
        }

        if (document.Metadata.ModificationDate is { } modificationDate)
        {
            metadata.ModifiedDate = modificationDate;
        }

        return metadata;
    }

    public DocumentSettings GetSettings() => DocumentSettings.Default;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizeMapper.Map(document.Options.PageSize, document.Options.Orientation, document.Options.CustomPageSize));
            page.Margin(theme.PageMargin);
            page.DefaultTextStyle(style => style.FontFamily(theme.FontFamily).FontColor(theme.PrimaryTextColor));

            ComposeHeader(page.Header());
            ComposeBody(page.Content());
            ComposeFooter(page.Footer());
        });
    }

    private void ComposeHeader(IContainer header)
    {
        header.PaddingBottom(theme.HeaderBottomPadding).BorderBottom(1).BorderColor(theme.AccentColor)
            .Text(document.Metadata.Title)
            .FontFamily(theme.FontFamily)
            .FontSize(theme.FontSizeFor(TextRole.Title))
            .Bold()
            .FontColor(theme.AccentColor);
    }

    private void ComposeBody(IContainer content)
    {
        content.PaddingVertical(theme.ContentVerticalPadding).Column(column =>
        {
            column.Spacing(theme.BlockSpacing);
            foreach (var block in document.Body)
            {
                _blockRenderer.Render(column.Item().Container(), block);
            }
        });
    }

    private void ComposeFooter(IContainer footer)
    {
        footer.PaddingTop(theme.FooterTopPadding).BorderTop(0.5f).BorderColor(theme.BorderColor)
            .Row(row =>
            {
                row.RelativeItem()
                    .Text(document.Metadata.Author ?? string.Empty)
                    .FontSize(theme.FontSizeFor(TextRole.Footer))
                    .FontColor(theme.PrimaryTextColor);

                row.ConstantItem(theme.PageNumberWidth).AlignRight().Text(text =>
                {
                    text.DefaultTextStyle(style => style
                        .FontFamily(theme.FontFamily)
                        .FontSize(theme.FontSizeFor(TextRole.Footer))
                        .FontColor(theme.PrimaryTextColor));
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
    }
}
