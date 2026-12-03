namespace IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Stable validated identifier (1 to 128 characters) with ordinal equality that
/// associates a report definition in the <see cref="Interfaces.IReportRegistry"/>.
/// </summary>
public readonly record struct ReportIdentifier
{
    private const int MinLength = 1;
    private const int MaxLength = 128;

    /// <summary>Gets the validated report identifier value.</summary>
    public string Value { get; }

    private ReportIdentifier(string value)
    {
        Value = value;
    }

    /// <summary>Attempts to create a validated <see cref="ReportIdentifier"/> without throwing.</summary>
    /// <param name="value">Candidate report identifier.</param>
    /// <param name="identifier">When this method returns <c>true</c>, contains the validated identifier.</param>
    /// <param name="error">When this method returns <c>false</c>, contains the validation error.</param>
    /// <returns><c>true</c> if <paramref name="value"/> has length between 1 and 128 inclusive; otherwise <c>false</c>.</returns>
    public static bool TryCreate(string? value, out ReportIdentifier identifier, out ReportError? error)
    {
        identifier = default;
        error = null;

        if (value is null or { Length: 0 })
        {
            error = ReportError.Validation("ReportIdentifier", "identifier.required", "Report identifier is required.");
            return false;
        }

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            error = ReportError.Validation("ReportIdentifier", "identifier.length", $"Report identifier must be between {MinLength} and {MaxLength} characters.");
            return false;
        }

        identifier = new ReportIdentifier(value);
        return true;
    }

    /// <summary>Creates a validated <see cref="ReportIdentifier"/> or throws an <see cref="ArgumentException"/>.</summary>
    /// <param name="value">Candidate report identifier.</param>
    /// <returns>The validated <see cref="ReportIdentifier"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is empty or exceeds 128 characters.</exception>
    public static ReportIdentifier Create(string value)
    {
        if (TryCreate(value, out var identifier, out var error))
        {
            return identifier;
        }

        throw new ArgumentException(error?.Message ?? "Invalid report identifier.", nameof(value));
    }

    /// <summary>Implicitly converts a <see cref="ReportIdentifier"/> to its underlying string value.</summary>
    /// <param name="identifier">Identifier to convert.</param>
    /// <returns>The underlying identifier string.</returns>
    public static implicit operator string(ReportIdentifier identifier) => identifier.Value;

    /// <inheritdoc />
    public override string ToString() => Value;
}
