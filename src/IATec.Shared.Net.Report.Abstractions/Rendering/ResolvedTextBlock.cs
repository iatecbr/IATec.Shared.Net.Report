namespace IATec.Shared.Net.Report.Abstractions.Rendering;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Resolved text block (text already localized).</summary>
/// <param name="Text">Resolved text.</param>
/// <param name="Role">Typographic role of the text.</param>
public sealed record ResolvedTextBlock(string Text, TextRole Role) : ResolvedBlock;
