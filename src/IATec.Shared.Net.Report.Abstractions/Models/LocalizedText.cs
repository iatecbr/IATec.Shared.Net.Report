namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Text that may be localized via a <see cref="LocalizationKey"/> or used as a
/// literal. When the text is empty or has no key, it is treated as a literal and
/// is never looked up in a localization catalog.
/// </summary>
/// <param name="Key">Localization key, or <see cref="LocalizationKey.None"/> for a literal.</param>
/// <param name="DefaultText">Fallback/literal text used when there is no catalog entry.</param>
public sealed record LocalizedText(
    LocalizationKey Key,
    string? DefaultText = null)
{
    /// <summary>An empty literal cell (renders as blank).</summary>
    public static LocalizedText Empty { get; } = new(LocalizationKey.None, string.Empty);

    /// <summary>
    /// Creates localized text from a string. An empty string produces an empty
    /// literal (no exception); a non-empty string is both the key and the
    /// fallback text, mirroring the previous behavior.
    /// </summary>
    /// <param name="text">The text; may be empty.</param>
    /// <returns>The localized text.</returns>
    public static LocalizedText FromString(string text) =>
        string.IsNullOrEmpty(text) ? Empty : new(LocalizationKey.Create(text), text);

    /// <summary>Creates localized text from a key (no literal fallback).</summary>
    /// <param name="key">The localization key.</param>
    /// <returns>The localized text.</returns>
    public static LocalizedText FromKey(LocalizationKey key) => new(key);

    /// <summary>Alias of <see cref="FromString(string)"/>.</summary>
    /// <param name="text">The text; may be empty.</param>
    /// <returns>The localized text.</returns>
    public static LocalizedText ToLocalizedText(string text) => FromString(text);

    /// <summary>Implicitly converts a string to localized text.</summary>
    public static implicit operator LocalizedText(string text) => FromString(text);

    /// <summary>Implicitly converts a key to localized text.</summary>
    public static implicit operator LocalizedText(LocalizationKey key) => FromKey(key);
}
