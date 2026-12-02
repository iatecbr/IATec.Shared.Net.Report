namespace IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Validated localization catalog key (up to 512 characters) with ordinal equality.
/// </summary>
public readonly record struct LocalizationKey
{
    private const int MaxLength = 512;

    /// <summary>Gets the underlying key string (empty for <see cref="None"/>).</summary>
    public string Value { get; }

    private LocalizationKey(string value)
    {
        Value = value;
    }

    /// <summary>Attempts to create a validated <see cref="LocalizationKey"/> without throwing.</summary>
    /// <param name="value">Candidate localization key.</param>
    /// <param name="key">When this method returns <c>true</c>, contains the validated key.</param>
    /// <param name="error">When this method returns <c>false</c>, contains the validation error.</param>
    /// <returns><c>true</c> if valid; otherwise <c>false</c>.</returns>
    public static bool TryCreate(string? value, out LocalizationKey key, out ReportError? error)
    {
        key = default;
        error = null;

        if (value is null or { Length: 0 })
        {
            error = ReportError.Validation("LocalizationKey", ReportErrorCodes.LocalizationKeyRequired, "Localization key is required.");
            return false;
        }

        if (value.Length > MaxLength)
        {
            error = ReportError.Validation("LocalizationKey", ReportErrorCodes.LocalizationKeyLength, $"Localization key cannot exceed {MaxLength} characters.");
            return false;
        }

        key = new LocalizationKey(value);
        return true;
    }

    /// <summary>Creates a validated <see cref="LocalizationKey"/> or throws an <see cref="ArgumentException"/>.</summary>
    /// <param name="value">Candidate localization key.</param>
    /// <returns>The validated <see cref="LocalizationKey"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is empty or exceeds 512 characters.</exception>
    public static LocalizationKey Create(string value)
    {
        if (TryCreate(value, out var key, out var error))
        {
            return key;
        }

        throw new ArgumentException(error?.Message ?? "Invalid localization key.", nameof(value));
    }

    /// <summary>
    /// The "no key" sentinel. Represents literal text that is not looked up in
    /// any localization catalog (its <see cref="Value"/> is empty). Used, for
    /// example, by empty table cells.
    /// </summary>
    public static LocalizationKey None => new(string.Empty);

    /// <summary>Gets a value indicating whether this key is the empty/absent sentinel.</summary>
    public bool IsNone => string.IsNullOrEmpty(Value);

    /// <summary>Implicitly converts a <see cref="LocalizationKey"/> to its underlying string value.</summary>
    /// <param name="key">Key to convert.</param>
    /// <returns>The underlying key string.</returns>
    public static implicit operator string(LocalizationKey key) => key.Value;

    /// <inheritdoc />
    public override string ToString() => Value;
}
