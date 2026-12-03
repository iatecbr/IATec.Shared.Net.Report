namespace IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Binary or vector format detected for a report asset.
/// </summary>
public enum AssetFormat
{
    /// <summary>Format could not be identified from content signatures.</summary>
    Unknown = 0,

    /// <summary>Portable Network Graphics raster image.</summary>
    Png = 1,

    /// <summary>JPEG raster image.</summary>
    Jpeg = 2,

    /// <summary>Graphics Interchange Format raster image.</summary>
    Gif = 3,

    /// <summary>Windows Bitmap raster image.</summary>
    Bmp = 4,

    /// <summary>Tagged Image File Format raster image.</summary>
    Tiff = 5,

    /// <summary>WebP raster image.</summary>
    WebP = 6,

    /// <summary>Scalable Vector Graphics vector image.</summary>
    Svg = 7,

    /// <summary>Portable Document Format document.</summary>
    Pdf = 8,

    /// <summary>TrueType font binary.</summary>
    Ttf = 9,

    /// <summary>OpenType font binary.</summary>
    Otf = 10,

    /// <summary>Web Open Font Format 1.0 binary.</summary>
    Woff = 11,

    /// <summary>Web Open Font Format 2.0 binary.</summary>
    Woff2 = 12,
}
