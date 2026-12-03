namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>Text block with localizable content and typographic role.</summary>
/// <param name="Text">Localizable text.</param>
/// <param name="Role">Typographic role.</param>
public sealed record TextBlock(LocalizedText Text, TextRole Role) : ReportBlock;
