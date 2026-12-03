namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Explicit physical dimensions used when <see cref="PageSize.Custom"/> is selected.
/// </summary>
/// <param name="Width">Page width in the specified physical unit (must be positive and finite).</param>
/// <param name="Height">Page height in the specified physical unit (must be positive and finite).</param>
/// <param name="Unit">Physical measurement unit (<see cref="SizeUnit.Percent"/> is not supported).</param>
public readonly record struct CustomPageSize(
    double Width,
    double Height,
    SizeUnit Unit = SizeUnit.Point)
{
    /// <summary>Creates a custom page size measured in typographic points (1/72 inch).</summary>
    /// <param name="width">Page width in points.</param>
    /// <param name="height">Page height in points.</param>
    /// <returns>A custom page size in points.</returns>
    public static CustomPageSize Points(double width, double height) => new(width, height, SizeUnit.Point);

    /// <summary>Creates a custom page size measured in centimeters.</summary>
    /// <param name="width">Page width in centimeters.</param>
    /// <param name="height">Page height in centimeters.</param>
    /// <returns>A custom page size in centimeters.</returns>
    public static CustomPageSize Centimeters(double width, double height) => new(width, height, SizeUnit.Centimeter);

    /// <summary>Creates a custom page size measured in millimeters.</summary>
    /// <param name="width">Page width in millimeters.</param>
    /// <param name="height">Page height in millimeters.</param>
    /// <returns>A custom page size in millimeters.</returns>
    public static CustomPageSize Millimeters(double width, double height) => new(width, height, SizeUnit.Millimeter);

    /// <summary>Creates a custom page size measured in inches.</summary>
    /// <param name="width">Page width in inches.</param>
    /// <param name="height">Page height in inches.</param>
    /// <returns>A custom page size in inches.</returns>
    public static CustomPageSize Inches(double width, double height) => new(width, height, SizeUnit.Inch);
}
