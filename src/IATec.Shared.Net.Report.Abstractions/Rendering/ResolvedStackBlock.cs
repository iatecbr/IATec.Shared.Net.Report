namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Resolved stack block (children resolved in order).</summary>
/// <param name="Children">Resolved child blocks.</param>
/// <param name="Gap">Spacing between children.</param>
public sealed record ResolvedStackBlock(IReadOnlyList<ResolvedBlock> Children, SpacingToken Gap) : ResolvedBlock;
