namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Block that stacks child blocks with spacing between them.</summary>
/// <param name="Children">Child blocks, in order.</param>
/// <param name="Gap">Spacing between children.</param>
public sealed record StackBlock(IReadOnlyList<ReportBlock> Children, SpacingToken Gap) : ReportBlock;
