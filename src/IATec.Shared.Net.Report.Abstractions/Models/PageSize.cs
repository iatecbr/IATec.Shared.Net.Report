namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Standard paper size presets and <see cref="Custom"/> for explicit physical dimensions.
/// </summary>
public enum PageSize
{
    /// <summary>ISO 216 A0 (841 x 1189 mm).</summary>
    A0 = 0,

    /// <summary>ISO 216 A1 (594 x 841 mm).</summary>
    A1 = 1,

    /// <summary>ISO 216 A2 (420 x 594 mm).</summary>
    A2 = 2,

    /// <summary>ISO 216 A3 (297 x 420 mm).</summary>
    A3 = 3,

    /// <summary>ISO 216 A4 (210 x 297 mm).</summary>
    A4 = 4,

    /// <summary>ISO 216 A5 (148 x 210 mm).</summary>
    A5 = 5,

    /// <summary>ISO 216 A6 (105 x 148 mm).</summary>
    A6 = 6,

    /// <summary>ISO 216 B0 (1000 x 1414 mm).</summary>
    B0 = 7,

    /// <summary>ISO 216 B1 (707 x 1000 mm).</summary>
    B1 = 8,

    /// <summary>ISO 216 B2 (500 x 707 mm).</summary>
    B2 = 9,

    /// <summary>ISO 216 B3 (353 x 500 mm).</summary>
    B3 = 10,

    /// <summary>ISO 216 B4 (250 x 353 mm).</summary>
    B4 = 11,

    /// <summary>ISO 216 B5 (176 x 250 mm).</summary>
    B5 = 12,

    /// <summary>ISO 216 B6 (125 x 176 mm).</summary>
    B6 = 13,

    /// <summary>North American Letter (8.5 x 11 in).</summary>
    Letter = 14,

    /// <summary>North American Legal (8.5 x 14 in).</summary>
    Legal = 15,

    /// <summary>Executive (7.25 x 10.5 in).</summary>
    Executive = 16,

    /// <summary>Custom physical dimensions provided via <see cref="CustomPageSize"/>.</summary>
    Custom = 17,
}
