namespace IATec.Shared.Net.Report.Samples;

/// <summary>One assignment line in the team schedule.</summary>
/// <param name="Team">Team name. Consecutive lines with the same team are merged with RowSpan.</param>
/// <param name="Member">Team member.</param>
/// <param name="Monday">Monday activity.</param>
/// <param name="Tuesday">Tuesday activity.</param>
public sealed record ScheduleLine(string Team, string Member, string Monday, string Tuesday);
