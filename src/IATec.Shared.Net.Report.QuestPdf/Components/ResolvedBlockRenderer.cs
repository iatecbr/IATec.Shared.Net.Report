namespace IATec.Shared.Net.Report.QuestPdf.Components;
using IATec.Shared.Net.Report.Abstractions.Rendering;

using System.Text;
using global::QuestPDF.Elements.Table;
using global::QuestPDF.Fluent;
using global::QuestPDF.Infrastructure;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Core.Validation;
using IATec.Shared.Net.Report.QuestPdf.Themes;

/// <summary>
/// Translates resolved blocks (<see cref="ResolvedBlock"/>) into QuestPDF
/// elements. All QuestPDF types remain internal to this assembly.
/// The translation is idempotent under the same theme.
/// SVG images created while composing are owned by this instance and released by <see cref="Dispose"/>,
/// which must only be called after the PDF has been generated.
/// </summary>
internal sealed class ResolvedBlockRenderer(ReportTheme theme) : IDisposable
{
    private readonly List<SvgImage> _svgImages = [];

    public void Dispose()
    {
        foreach (var svgImage in _svgImages)
        {
            svgImage.Dispose();
        }

        _svgImages.Clear();
    }

    public void Render(IContainer container, ResolvedBlock block)
    {
        switch (block)
        {
            case ResolvedTextBlock text:
                RenderText(container, text);
                break;
            case ResolvedTableBlock table:
                RenderTable(container, table);
                break;
            case ResolvedImageBlock image:
                RenderImage(container, image);
                break;
            case ResolvedStackBlock stack:
                RenderStack(container, stack);
                break;
            case ResolvedPageBreakBlock:
                container.PageBreak();
                break;
            default:
                throw new InvalidOperationException($"Unsupported resolved block: {block.GetType().Name}");
        }
    }

    private void RenderText(IContainer container, ResolvedTextBlock block)
    {
        container.Text(text =>
        {
            var span = text.Span(block.Text);
            span.FontFamily(theme.FontFamily);
            span.FontSize(theme.FontSizeFor(block.Role));
            span.FontColor(ColorFor(block.Role));

            if (block.Role is TextRole.Title or TextRole.Subtitle or TextRole.Heading)
            {
                span.Bold();
            }
        });
    }

    private void RenderTable(IContainer container, ResolvedTableBlock block)
    {
        container.Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                foreach (var column in block.Columns)
                {
                    if (column.Width is { } width)
                    {
                        if (width.Mode == TableColumnWidthMode.Constant)
                        {
                            columns.ConstantColumn(width.Value);
                        }
                        else
                        {
                            columns.RelativeColumn(width.Value);
                        }
                    }
                    else
                    {
                        columns.RelativeColumn();
                    }
                }
            });

            var shouldRenderHeader = block.Options.HasHeader
                && block.Options.HeaderRepeat != TableHeaderRepeat.None;
            var repeatHeader = shouldRenderHeader
                && block.Options.HeaderRepeat == TableHeaderRepeat.AllPages;

            // QuestPDF table.Header is separate from body rows and repeats on
            // every page. FirstPage headers are emitted in the body instead.
            if (repeatHeader)
            {
                table.Header(header => RenderTableHeader(header.Cell, block));
            }

            var bodyStartRow = 1u;
            if (shouldRenderHeader && !repeatHeader)
            {
                RenderTableHeader(table.Cell, block);
                bodyStartRow += (uint)HeaderRowCount(block);
            }

            RenderTableBody(table, block, bodyStartRow);
        });
    }

    private void RenderTableHeader(Func<ITableCellContainer> createCell, ResolvedTableBlock block)
    {
        var row = 1u;

        if (block.ColumnGroups is { Count: > 0 })
        {
            var column = 1u;
            foreach (var group in block.ColumnGroups)
            {
                StyleCell(
                    createCell().Row(row).Column(column).ColumnSpan((uint)group.ColumnSpan),
                    c => HeaderCell(c, block.Options.Bordered),
                    group.Alignment)
                    .Text(group.Header)
                    .FontFamily(theme.FontFamily)
                    .FontSize(theme.FontSizeFor(TextRole.Heading))
                    .Bold()
                    .FontColor(theme.AccentColor);
                column += (uint)group.ColumnSpan;
            }

            row++;
        }

        for (var column = 0; column < block.Columns.Count; column++)
        {
            StyleCell(
                createCell().Row(row).Column((uint)(column + 1)),
                c => HeaderCell(c, block.Options.Bordered),
                block.Columns[column].Alignment)
                .Text(block.Columns[column].Header)
                .FontFamily(theme.FontFamily)
                .FontSize(theme.FontSizeFor(TextRole.Heading))
                .Bold()
                .FontColor(theme.PrimaryTextColor);
        }
    }

    private void RenderTableBody(TableDescriptor table, ResolvedTableBlock block, uint firstRow)
    {
        var columnCount = block.Columns.Count;
        var occupancy = new RowSpanTracker(columnCount);
        var currentRow = firstRow;
        var stripeMode = block.Options.StripeMode;

        // Per-group striping advances the parity only when a new span group
        // begins, so an entire group shares one background. Starts at -1 so the
        // first group becomes index 0 (unshaded).
        var groupIndex = -1;

        for (var rowIndex = 0; rowIndex < block.Rows.Count; rowIndex++)
        {
            var row = block.Rows[rowIndex];

            // A continuation row is one still covered by a RowSpan opened above;
            // the starting row of a group has no active reservations yet.
            var isGroupStart = !occupancy.HasActiveReservations();
            if (isGroupStart)
            {
                groupIndex++;
            }

            var rowShaded = stripeMode switch
            {
                TableStripeMode.PerRow => (currentRow - firstRow) % 2 == 1,
                TableStripeMode.PerRowSpanGroup => groupIndex % 2 == 1,
                _ => false,
            };
            var column = 1;

            foreach (var cell in row.Cells)
            {
                column = occupancy.NextFreeColumn(column);
                if (column > columnCount)
                {
                    break;
                }

                var columnAlignment = block.Columns[column - 1].Alignment;
                var alignment = cell.Alignment ?? columnAlignment;

                var shade = rowShaded
                    && (stripeMode == TableStripeMode.PerRowSpanGroup || cell.RowSpan <= 1);

                var background = row.Emphasize
                    ? theme.EmphasisBackgroundColor
                    : shade ? theme.StripeBackgroundColor : null;

                var builder = table.Cell()
                    .Row(currentRow)
                    .Column((uint)column)
                    .ColumnSpan((uint)cell.ColumnSpan)
                    .RowSpan((uint)cell.RowSpan);

                var text = StyleCell(
                        builder,
                        c => BodyCell(c, background, block.Options.Bordered),
                        alignment)
                    .Text(cell.Text)
                    .FontFamily(theme.FontFamily)
                    .FontSize(theme.FontSizeFor(TextRole.Body))
                    .FontColor(cell.Emphasize ? theme.AccentColor : theme.PrimaryTextColor);

                if (cell.Emphasize)
                {
                    text.Bold();
                }

                if (cell.RowSpan > 1)
                {
                    occupancy.Reserve(column, cell.ColumnSpan, cell.RowSpan);
                }

                column += cell.ColumnSpan;
            }

            occupancy.AdvanceRow();
            currentRow++;
        }
    }

    private static int HeaderRowCount(ResolvedTableBlock block) =>
        block.ColumnGroups is { Count: > 0 } ? 2 : 1;

    private static IContainer StyleCell(IContainer cell, Func<IContainer, IContainer> decorate, TableColumnAlignment? alignment)
    {
        var styled = decorate(cell);
        return alignment switch
        {
            TableColumnAlignment.Right => styled.AlignRight(),
            TableColumnAlignment.Center => styled.AlignCenter(),
            _ => styled.AlignLeft(),
        };
    }

    // Background and border wrap the cell (outermost) and the padding goes inside them, so a shaded or bordered
    // cell fills its whole grid slot and adjacent cells form one continuous band instead of separate blocks.
    private IContainer HeaderCell(IContainer container, bool bordered)
    {
        var cell = bordered ? container.BorderBottom(1).BorderColor(theme.BorderColor) : container;
        return cell.PaddingVertical(theme.TableHeaderCellVerticalPadding).PaddingHorizontal(theme.TableCellHorizontalPadding);
    }

    private IContainer BodyCell(IContainer container, string? background, bool bordered)
    {
        var cell = background is null ? container : container.Background(background);
        if (bordered)
        {
            cell = cell.BorderBottom(0.5f).BorderColor(theme.BorderColor);
        }

        return cell.PaddingVertical(theme.TableBodyCellVerticalPadding).PaddingHorizontal(theme.TableCellHorizontalPadding);
    }

    private void RenderImage(IContainer container, ResolvedImageBlock block)
    {
        var sizedContainer = ApplyImageSize(container, block.Size);

        if (block.Content.Format == AssetFormat.Svg)
        {
            // Svg(string) is not used on purpose: it calls Path.GetExtension on the markup to decide whether it is a
            // file path, and on .NET Framework that throws ArgumentException for '<', '>' and '"'.
            var svgImage = SvgImage.FromText(Encoding.UTF8.GetString(block.Content.Bytes.Span));
            _svgImages.Add(svgImage);
            var svg = sizedContainer.Svg(svgImage);

            _ = block.Fit switch
            {
                ImageFit.Contain => svg.FitArea(),
                ImageFit.FitWidth => svg.FitWidth(),
                ImageFit.FitHeight => svg.FitHeight(),
                _ => svg,
            };

            return;
        }

        var image = sizedContainer.Image(block.Content.Bytes.ToArray());
        _ = block.Fit switch
        {
            ImageFit.Contain => image.FitArea(),
            ImageFit.FitWidth => image.FitWidth(),
            ImageFit.FitHeight => image.FitHeight(),
            ImageFit.Fill => image.FitUnproportionally(),
            _ => image,
        };
    }

    private static IContainer ApplyImageSize(IContainer container, OptionalSize size)
    {
        var result = container;
        var unit = ToQuestUnit(size.Unit);

        if (size.Width is { } width)
        {
            result = result.Width((float)width, unit);
        }

        if (size.Height is { } height)
        {
            result = result.Height((float)height, unit);
        }

        return result;
    }

    internal static Unit ToQuestUnit(SizeUnit unit) => unit switch
    {
        SizeUnit.Centimeter => Unit.Centimetre,
        SizeUnit.Millimeter => Unit.Millimetre,
        SizeUnit.Inch => Unit.Inch,
        _ => Unit.Point,
    };

    private void RenderStack(IContainer container, ResolvedStackBlock block)
    {
        container.Column(column =>
        {
            column.Spacing(SpacingToPoints(block.Gap));
            foreach (var child in block.Children)
            {
                Render(column.Item().Container(), child);
            }
        });
    }

    private string ColorFor(TextRole role) => role switch
    {
        TextRole.Title or TextRole.Heading => theme.AccentColor,
        _ => theme.PrimaryTextColor,
    };

    private static float SpacingToPoints(SpacingToken gap) => (float)gap.Value;
}
