namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Typed width specification for a table column.
/// </summary>
/// <param name="Value">Positive finite numeric value representing either a relative weight or constant points.</param>
/// <param name="Mode">Whether <paramref name="Value"/> is interpreted as relative weight or constant points.</param>
public readonly record struct TableColumnWidth(
    float Value,
    TableColumnWidthMode Mode)
{
    /// <summary>Creates a proportional column width with the specified relative weight.</summary>
    /// <param name="weight">Relative weight (must be positive and finite; defaults to 1).</param>
    /// <returns>A relative column width.</returns>
    public static TableColumnWidth Relative(float weight = 1f) => new(weight, TableColumnWidthMode.Relative);

    /// <summary>Creates a fixed column width measured in typographic points.</summary>
    /// <param name="points">Fixed width in points (must be positive and finite).</param>
    /// <returns>A constant column width.</returns>
    public static TableColumnWidth Constant(float points) => new(points, TableColumnWidthMode.Constant);
}
