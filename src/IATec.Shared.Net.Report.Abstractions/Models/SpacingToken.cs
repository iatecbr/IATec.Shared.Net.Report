namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Typed spacing token measured in typographic points for layout gaps.
/// </summary>
public readonly record struct SpacingToken
{
    /// <summary>Gets the spacing magnitude in points.</summary>
    public double Value { get; }

    /// <summary>Gets the semantic scale classification for this spacing token.</summary>
    public SpacingScale Scale { get; }

    private SpacingToken(double value, SpacingScale scale)
    {
        Value = value;
        Scale = scale;
    }

    /// <summary>Zero spacing (0 pt).</summary>
    public static SpacingToken None => new(0, SpacingScale.Custom);

    /// <summary>Extra-small spacing (2 pt).</summary>
    public static SpacingToken ExtraSmall => new(2, SpacingScale.ExtraSmall);

    /// <summary>Small spacing (4 pt).</summary>
    public static SpacingToken Small => new(4, SpacingScale.Small);

    /// <summary>Medium spacing (8 pt).</summary>
    public static SpacingToken Medium => new(8, SpacingScale.Medium);

    /// <summary>Large spacing (16 pt).</summary>
    public static SpacingToken Large => new(16, SpacingScale.Large);

    /// <summary>Extra-large spacing (24 pt).</summary>
    public static SpacingToken ExtraLarge => new(24, SpacingScale.ExtraLarge);

    /// <summary>Creates a custom spacing token in typographic points.</summary>
    /// <param name="value">Spacing distance in points.</param>
    /// <returns>A custom <see cref="SpacingToken"/>.</returns>
    public static SpacingToken Custom(double value) => new(value, SpacingScale.Custom);
}
