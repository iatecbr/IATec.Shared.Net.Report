namespace IATec.Shared.Net.Report.QuestPdf.Components;
using System.Buffers.Binary;
using IATec.Shared.Net.Report.Abstractions.Models;
/// <summary>Reads the pixel size of raster images from their headers, without decoding the pixels.</summary>
internal static class ImageDimensions
{
    public static bool TryRead(AssetFormat format, ReadOnlySpan<byte> bytes, out int width, out int height)
    {
        (width, height) = format switch
        {
            AssetFormat.Png => ReadPng(bytes),
            AssetFormat.Jpeg => ReadJpeg(bytes),
            AssetFormat.Bmp => ReadBmp(bytes),
            AssetFormat.WebP => ReadWebP(bytes),
            _ => (0, 0),
        };
        return width > 0 && height > 0;
    }
    private static (int Width, int Height) ReadPng(ReadOnlySpan<byte> b)
    {
        // Signature (8) + chunk length (4) + "IHDR" (4) + width (4) + height (4).
        if (b.Length < 24 || b[12] != (byte)'I' || b[13] != (byte)'H' || b[14] != (byte)'D' || b[15] != (byte)'R')
        {
            return (0, 0);
        }
        return (ToInt(BinaryPrimitives.ReadUInt32BigEndian(b.Slice(16, 4))), ToInt(BinaryPrimitives.ReadUInt32BigEndian(b.Slice(20, 4))));
    }
    private static (int Width, int Height) ReadJpeg(ReadOnlySpan<byte> b)
    {
        var i = 2;
        while (i + 3 < b.Length)
        {
            if (b[i] != 0xFF)
            {
                return (0, 0);
            }
            var marker = b[i + 1];
            if (marker == 0xFF)
            {
                i++;
                continue;
            }
            // Markers without a length: TEM, RSTn, SOI, EOI.
            if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD9))
            {
                i += 2;
                continue;
            }
            var length = BinaryPrimitives.ReadUInt16BigEndian(b.Slice(i + 2, 2));
            var isFrameHeader = marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;
            if (isFrameHeader)
            {
                if (i + 9 > b.Length)
                {
                    return (0, 0);
                }
                return (BinaryPrimitives.ReadUInt16BigEndian(b.Slice(i + 7, 2)), BinaryPrimitives.ReadUInt16BigEndian(b.Slice(i + 5, 2)));
            }
            if (marker == 0xDA)
            {
                return (0, 0);
            }
            i += 2 + length;
        }
        return (0, 0);
    }
    private static (int Width, int Height) ReadBmp(ReadOnlySpan<byte> b)
    {
        if (b.Length < 26)
        {
            return (0, 0);
        }
        var headerSize = BinaryPrimitives.ReadUInt32LittleEndian(b.Slice(14, 4));
        if (headerSize == 12)
        {
            return (BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(18, 2)), BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(20, 2)));
        }
        if (b.Length < 26)
        {
            return (0, 0);
        }
        var width = BinaryPrimitives.ReadInt32LittleEndian(b.Slice(18, 4));
        var height = BinaryPrimitives.ReadInt32LittleEndian(b.Slice(22, 4));
        // A negative height only means a top-down bitmap.
        return (width, height == int.MinValue ? 0 : Math.Abs(height));
    }
    private static (int Width, int Height) ReadWebP(ReadOnlySpan<byte> b)
    {
        // "RIFF" size "WEBP", then the first chunk: fourcc (4) + size (4) + data from offset 20.
        if (b.Length < 30)
        {
            return (0, 0);
        }
        var fourCc = ((uint)b[12] << 24) | ((uint)b[13] << 16) | ((uint)b[14] << 8) | b[15];
        switch (fourCc)
        {
            case 0x56503820: // "VP8 " lossy
                if (b[23] != 0x9D || b[24] != 0x01 || b[25] != 0x2A)
                {
                    return (0, 0);
                }
                return (BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(26, 2)) & 0x3FFF, BinaryPrimitives.ReadUInt16LittleEndian(b.Slice(28, 2)) & 0x3FFF);
            case 0x5650384C: // "VP8L" lossless
                if (b[20] != 0x2F)
                {
                    return (0, 0);
                }
                return (1 + (b[21] | ((b[22] & 0x3F) << 8)), 1 + ((b[22] >> 6) | (b[23] << 2) | ((b[24] & 0x0F) << 10)));
            case 0x56503858: // "VP8X" extended
                return (1 + (b[24] | (b[25] << 8) | (b[26] << 16)), 1 + (b[27] | (b[28] << 8) | (b[29] << 16)));
            default:
                return (0, 0);
        }
    }
    private static int ToInt(uint value) => value > int.MaxValue ? 0 : (int)value;
}
