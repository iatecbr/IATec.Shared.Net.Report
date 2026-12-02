namespace IATec.Shared.Net.Report.Samples;

using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Schedule report that demonstrates cell spanning in body cells:
/// - RowSpan: the "Team" cell merges consecutive rows of the same team.
/// - ColumnSpan: a final notes row spans all four columns.
/// </summary>
public sealed class TeamScheduleDefinition : IReportDefinition<TeamScheduleData>
{
    /// <inheritdoc />
    public Type DataType => typeof(TeamScheduleData);

    /// <inheritdoc />
    public ReportDocument Create(object data) => Create((TeamScheduleData)data);

    /// <inheritdoc />
    public ReportDocument Create(TeamScheduleData data)
    {
        ArgumentNullException.ThrowIfNull(data);

        var columns = new List<TableColumn>
        {
            new(LocalizedText.FromString("Team"), TableColumnAlignment.Left, TableColumnWidth.Constant(90)),
            new(LocalizedText.FromString("Member"), TableColumnAlignment.Left),
            new(LocalizedText.FromString("Monday"), TableColumnAlignment.Left),
            new(LocalizedText.FromString("Tuesday"), TableColumnAlignment.Left),
        };

        var rows = new List<TableRow>();

        // Group consecutive lines by team; the first line of each group carries
        // a "Team" cell with RowSpan = group size, the others omit that column.
        var index = 0;
        while (index < data.Lines.Count)
        {
            var team = data.Lines[index].Team;
            var groupSize = 0;
            while (index + groupSize < data.Lines.Count && data.Lines[index + groupSize].Team == team)
            {
                groupSize++;
            }

            for (var i = 0; i < groupSize; i++)
            {
                var line = data.Lines[index + i];
                var cells = new List<TableCell>();

                if (i == 0)
                {
                    // Merged team cell spanning the whole group, centered vertically-ish via emphasis.
                    cells.Add(new TableCell(LocalizedText.FromString(team), Emphasize: true, RowSpan: groupSize));
                }

                cells.Add(TableCell.FromString(line.Member));
                cells.Add(TableCell.FromString(line.Monday));
                cells.Add(TableCell.FromString(line.Tuesday));

                rows.Add(new TableRow(cells));
            }

            index += groupSize;
        }

        // A notes row spanning all four columns (ColumnSpan demo).
        rows.Add(new TableRow(
        [
            new TableCell(LocalizedText.FromString("Note: schedule is subject to change."), Emphasize: true, ColumnSpan: 4),
        ]));

        var body = new List<ReportBlock>
        {
            new TextBlock(LocalizedText.FromString(data.Title), TextRole.Title),
            new TableBlock(columns, rows, new TableOptions(HasHeader: true, Bordered: true, HeaderRepeat: TableHeaderRepeat.AllPages)),
        };

        return new ReportDocument(
            new DocumentMetadata(data.Title, Author: "IATec.Shared.Net.Report Samples"),
            body,
            ImmutableHashSet<LocalizationKey>.Empty,
            ImmutableHashSet<AssetIdentifier>.Empty);
    }
}
