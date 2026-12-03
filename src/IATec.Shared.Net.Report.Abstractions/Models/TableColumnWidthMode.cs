namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Sizing mode for a table column width.
/// </summary>
public enum TableColumnWidthMode
{
    /// <summary>Distributes remaining table width proportionally according to a relative weight.</summary>
    Relative = 0,

    /// <summary>Allocates a fixed column width in typographic points.</summary>
    Constant = 1,
}
