namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Optional width and height constraints in a specified <see cref="SizeUnit"/>.
/// </summary>
public readonly record struct OptionalSize
{
    /// <summary>Gets the optional width constraint, or <c>null</c> for automatic width.</summary>
    public double? Width { get; }

    /// <summary>Gets the optional height constraint, or <c>null</c> for automatic height.</summary>
    public double? Height { get; }

    /// <summary>Gets the measurement unit applied to <see cref="Width"/> and <see cref="Height"/>.</summary>
    public SizeUnit Unit { get; }

    private OptionalSize(double? width, double? height, SizeUnit unit)
    {
        Width = width;
        Height = height;
        Unit = unit;
    }

    /// <summary>Creates an unconstrained automatic size.</summary>
    /// <returns>An automatic <see cref="OptionalSize"/>.</returns>
    public static OptionalSize Auto() => new(null, null, SizeUnit.Point);

    /// <summary>Creates an optional size measured in typographic points.</summary>
    /// <param name="width">Optional width in points.</param>
    /// <param name="height">Optional height in points.</param>
    /// <returns>An <see cref="OptionalSize"/> in points.</returns>
    public static OptionalSize Points(double? width = null, double? height = null) => new(width, height, SizeUnit.Point);

    /// <summary>Creates an optional size measured in centimeters.</summary>
    /// <param name="width">Optional width in centimeters.</param>
    /// <param name="height">Optional height in centimeters.</param>
    /// <returns>An <see cref="OptionalSize"/> in centimeters.</returns>
    public static OptionalSize Centimeters(double? width = null, double? height = null) => new(width, height, SizeUnit.Centimeter);

    /// <summary>Creates an optional size measured in millimeters.</summary>
    /// <param name="width">Optional width in millimeters.</param>
    /// <param name="height">Optional height in millimeters.</param>
    /// <returns>An <see cref="OptionalSize"/> in millimeters.</returns>
    public static OptionalSize Millimeters(double? width = null, double? height = null) => new(width, height, SizeUnit.Millimeter);

    /// <summary>Creates an optional size measured in inches.</summary>
    /// <param name="width">Optional width in inches.</param>
    /// <param name="height">Optional height in inches.</param>
    /// <returns>An <see cref="OptionalSize"/> in inches.</returns>
    public static OptionalSize Inches(double? width = null, double? height = null) => new(width, height, SizeUnit.Inch);

    /// <summary>Creates an optional size measured in percentage units.</summary>
    /// <param name="width">Optional width percentage.</param>
    /// <param name="height">Optional height percentage.</param>
    /// <returns>An <see cref="OptionalSize"/> in percent.</returns>
    public static OptionalSize Percent(double? width = null, double? height = null) => new(width, height, SizeUnit.Percent);
}
