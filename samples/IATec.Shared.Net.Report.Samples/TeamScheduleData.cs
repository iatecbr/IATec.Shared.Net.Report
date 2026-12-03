namespace IATec.Shared.Net.Report.Samples;

/// <summary>Input data for the schedule sample that demonstrates row/column spans.</summary>
/// <param name="Title">Report title.</param>
/// <param name="Lines">Schedule lines, grouped by team for the RowSpan demo.</param>
public sealed record TeamScheduleData(string Title, IReadOnlyList<ScheduleLine> Lines);
