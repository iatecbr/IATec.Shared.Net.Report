namespace IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Validated logical relative identifier (1 to 256 characters) used to request
/// an authorized asset without exposing physical filesystem paths or remote URLs.
/// </summary>
public readonly record struct AssetIdentifier
{
    private const int MinLength = 1;
    private const int MaxLength = 256;
    private static readonly char[] AllowedChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789._-/".ToCharArray();

    /// <summary>Gets the validated logical identifier string.</summary>
    public string Value { get; }

    private AssetIdentifier(string value)
    {
        Value = value;
    }

    /// <summary>
    /// Attempts to create a validated <see cref="AssetIdentifier"/> without throwing domain exceptions.
    /// Rejects empty values, values exceeding 256 characters, absolute paths or URIs,
    /// <c>..</c> traversal segments, empty path segments and characters outside <c>[A-Za-z0-9._/-]</c>.
    /// </summary>
    /// <param name="value">Candidate relative asset identifier.</param>
    /// <param name="identifier">When this method returns <c>true</c>, contains the validated identifier.</param>
    /// <param name="error">When this method returns <c>false</c>, contains the validation error.</param>
    /// <returns><c>true</c> if <paramref name="value"/> is valid; otherwise <c>false</c>.</returns>
    public static bool TryCreate(string? value, out AssetIdentifier identifier, out ReportError? error)
    {
        identifier = default;
        error = null;

        if (value is null or { Length: 0 })
        {
            error = ReportError.Validation("AssetIdentifier", ReportErrorCodes.AssetIdentifierRequired, "Asset identifier is required.");
            return false;
        }

        if (value.Length < MinLength || value.Length > MaxLength)
        {
            error = ReportError.Validation("AssetIdentifier", ReportErrorCodes.AssetIdentifierLength, $"Asset identifier must be between {MinLength} and {MaxLength} characters.");
            return false;
        }

        if (Path.IsPathRooted(value)
            || value.StartsWith('/')
            || value.StartsWith('\\')
            || value.Contains("://", StringComparison.Ordinal)
            || (value.Length >= 2 && value[1] == ':'))
        {
            error = ReportError.Validation("AssetIdentifier", ReportErrorCodes.AssetIdentifierAbsolute, "Asset identifier must be a relative path.");
            return false;
        }

        foreach (var c in value)
        {
            if (Array.IndexOf(AllowedChars, c) < 0)
            {
                error = ReportError.Validation("AssetIdentifier", ReportErrorCodes.AssetIdentifierInvalidChar, $"Asset identifier contains invalid character '{c}'. Allowed: letters, digits, '.', '_', '-', '/'.");
                return false;
            }
        }

        if (value.StartsWith('/') || value.EndsWith('/') || value.Contains("//", StringComparison.Ordinal))
        {
            error = ReportError.Validation("AssetIdentifier", ReportErrorCodes.AssetIdentifierFormat, "Asset identifier cannot start or end with '/' or contain empty segments.");
            return false;
        }

        foreach (var segment in value.Split('/'))
        {
            if (string.Equals(segment, "..", StringComparison.Ordinal))
            {
                error = ReportError.Validation("AssetIdentifier", ReportErrorCodes.AssetIdentifierTraversal, "Asset identifier cannot contain '..' segments.");
                return false;
            }
        }

        identifier = new AssetIdentifier(value);
        return true;
    }

    /// <summary>Creates a validated <see cref="AssetIdentifier"/> or throws an <see cref="ArgumentException"/>.</summary>
    /// <param name="value">Candidate relative asset identifier.</param>
    /// <returns>The validated <see cref="AssetIdentifier"/>.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> violates identifier rules.</exception>
    public static AssetIdentifier Create(string value)
    {
        if (TryCreate(value, out var identifier, out var error))
        {
            return identifier;
        }

        throw new ArgumentException(error?.Message ?? "Invalid asset identifier.", nameof(value));
    }

    /// <summary>Implicitly converts an <see cref="AssetIdentifier"/> to its underlying string value.</summary>
    /// <param name="identifier">Identifier to convert.</param>
    /// <returns>The underlying identifier string.</returns>
    public static implicit operator string(AssetIdentifier identifier) => identifier.Value;

    /// <inheritdoc />
    public override string ToString() => Value;
}
