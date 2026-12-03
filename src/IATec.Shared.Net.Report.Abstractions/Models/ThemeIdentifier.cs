namespace IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Validated identifier (1 to 64 characters) selecting a registered visual theme.
/// </summary>
public readonly record struct ThemeIdentifier
{
    private const int MaxLength = 64;

    /// <summary>Gets the validated theme identifier value.</summary>
    public string Value { get; }

    private ThemeIdentifier(string value)
    {
        Value = value;
    }

    /// <summary>Attempts to create a validated <see cref="ThemeIdentifier"/> without throwing.</summary>
    /// <param name="value">Candidate theme identifier.</param>
    /// <param name="identifier">When this method returns <c>true</c>, contains the validated identifier.</param>
    /// <param name="error">When this method returns <c>false</c>, contains the validation error.</param>
    /// <returns><c>true</c> if valid; otherwise <c>false</c>.</returns>
    public static bool TryCreate(string? value, out ThemeIdentifier identifier, out ReportError? error)
    {
        identifier = default;
        error = null;

        if (value is null or { Length: 0 })
        {
            error = ReportError.Validation("ThemeIdentifier", "theme.identifier.required", "Theme identifier is required.");
            return false;
        }

        if (value.Length > MaxLength)
        {
            error = ReportError.Validation("ThemeIdentifier", "theme.identifier.length", $"Theme identifier cannot exceed {MaxLength} characters.");
            return false;
        }

        identifier = new ThemeIdentifier(value);
        return true;
    }

    /// <summary>Creates a validated <see cref="ThemeIdentifier"/> or throws an <see cref="ArgumentException"/>.</summary>
    /// <param name="value">Candidate theme identifier.</param>
    /// <returns>The validated <see cref="ThemeIdentifier"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is invalid.</exception>
    public static ThemeIdentifier Create(string value)
    {
        if (TryCreate(value, out var identifier, out var error))
        {
            return identifier;
        }

        throw new ArgumentException(error?.Message ?? "Invalid theme identifier.", nameof(value));
    }

    /// <summary>Implicitly converts a <see cref="ThemeIdentifier"/> to its underlying string value.</summary>
    /// <param name="identifier">Identifier to convert.</param>
    /// <returns>The underlying identifier string.</returns>
    public static implicit operator string(ThemeIdentifier identifier) => identifier.Value;

    /// <inheritdoc />
    public override string ToString() => Value;
}
