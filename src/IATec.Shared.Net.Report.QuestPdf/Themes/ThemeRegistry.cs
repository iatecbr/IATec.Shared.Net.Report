namespace IATec.Shared.Net.Report.QuestPdf.Themes;

using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Resolves themes by <see cref="ThemeIdentifier"/>. Provides a built-in
/// <c>"standard"</c> theme and allows registering additional named themes.
/// Resolution is deterministic and does not alter the logical report definition.
/// </summary>
public sealed class ThemeRegistry
{
    private readonly ImmutableDictionary<string, ReportTheme> _themes;
    private readonly ReportTheme _fallback;

    /// <summary>Identifier of the built-in default theme ("standard").</summary>
    public const string StandardThemeId = ReportDefaults.StandardThemeId;

    /// <summary>
    /// Creates a registry with the built-in default theme and any additional named themes.
    /// </summary>
    /// <param name="additionalThemes">Extra themes indexed by identifier.</param>
    public ThemeRegistry(IReadOnlyDictionary<string, ReportTheme>? additionalThemes = null)
    {
        _fallback = CreateStandardTheme();

        var map = new Dictionary<string, ReportTheme>(StringComparer.Ordinal)
        {
            [StandardThemeId] = _fallback,
        };

        if (additionalThemes is not null)
        {
            foreach (var pair in additionalThemes)
            {
                map[pair.Key] = pair.Value;
            }
        }

        _themes = map.ToImmutableDictionary(StringComparer.Ordinal);
    }

    /// <summary>Attempts to resolve a registered theme by identifier without silent fallback.</summary>
    /// <param name="identifier">Theme identifier.</param>
    /// <param name="theme">When this method returns <c>true</c>, contains the resolved theme.</param>
    /// <returns><c>true</c> if the theme is registered; otherwise <c>false</c>.</returns>
    public bool TryResolve(ThemeIdentifier identifier, [NotNullWhen(true)] out ReportTheme? theme)
    {
        var key = identifier.Value;
        if (!string.IsNullOrEmpty(key) && _themes.TryGetValue(key, out theme))
        {
            return true;
        }

        theme = null;
        return false;
    }

    /// <summary>Returns <c>true</c> if a theme with <paramref name="identifier"/> is registered.</summary>
    /// <param name="identifier">Theme identifier.</param>
    /// <returns><c>true</c> when registered; otherwise <c>false</c>.</returns>
    public bool Contains(ThemeIdentifier identifier) =>
        !string.IsNullOrEmpty(identifier.Value) && _themes.ContainsKey(identifier.Value);

    /// <summary>Resolves the theme for the identifier, falling back to the built-in standard theme.</summary>
    /// <param name="identifier">Theme identifier.</param>
    /// <returns>The resolved theme.</returns>
    public ReportTheme Resolve(ThemeIdentifier identifier) =>
        TryResolve(identifier, out var theme) ? theme : _fallback;

    private static ReportTheme CreateStandardTheme() => new()
    {
        FontFamily = "Helvetica",
        PrimaryTextColor = "#1A1A1A",
        AccentColor = "#0B5FFF",
        BorderColor = "#D0D0D0",
        FontSizes = new Dictionary<TextRole, float>
        {
            [TextRole.Title] = 22f,
            [TextRole.Subtitle] = 16f,
            [TextRole.Heading] = 14f,
            [TextRole.Body] = 11f,
            [TextRole.Caption] = 9f,
            [TextRole.Footer] = 8f,
            [TextRole.Metadata] = 8f,
        }.ToImmutableDictionary(),
    };
}
