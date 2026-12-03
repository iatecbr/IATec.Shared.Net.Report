namespace IATec.Shared.Net.Report.Tests.NetCore.QuestPdf;
using System.Buffers.Binary;
using System.Text;
/// <summary>Builds tiny valid images in memory so the tests need no files.</summary>
internal static class TestImages
{
    public const string Svg = "<?xml version=\"1.0\"?><svg xmlns=\"http://www.w3.org/2000/svg\" width=\"80\" height=\"40\"><rect width=\"80\" height=\"40\" fill=\"#0B5FFF\"/></svg>";
    public static byte[] SvgBytes() => Encoding.UTF8.GetBytes(Svg);
    /// <summary>Opaque RGB PNG filled with one color (stored, uncompressed deflate blocks).</summary>
    public static byte[] Png(int width, int height)
    {
        var raw = new byte[height * ((width * 3) + 1)];
        for (var row = 0; row < height; row++)
        {
            var start = row * ((width * 3) + 1);
            for (var x = 0; x < width; x++)
            {
                raw[start + 1 + (x * 3)] = 0x0B;
                raw[start + 2 + (x * 3)] = 0x5F;
                raw[start + 3 + (x * 3)] = 0xFF;
            }
        }
        using var zlib = new MemoryStream();
        zlib.Write([0x78, 0x01]);
        const int block = 60000;
        for (var offset = 0; offset < raw.Length; offset += block)
        {
            var length = Math.Min(block, raw.Length - offset);
            zlib.WriteByte(offset + length >= raw.Length ? (byte)1 : (byte)0);
            zlib.Write(BitConverter.GetBytes((ushort)length));
            zlib.Write(BitConverter.GetBytes((ushort)~length));
            zlib.Write(raw, offset, length);
        }
        uint a = 1, b = 0;
        foreach (var value in raw)
        {
            a = (a + value) % 65521;
            b = (b + a) % 65521;
        }
        var adler = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(adler, (b << 16) | a);
        zlib.Write(adler);
        var header = new byte[13];
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(0, 4), (uint)width);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(4, 4), (uint)height);
        header[8] = 8;
        header[9] = 2;
        using var png = new MemoryStream();
        png.Write([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        Chunk(png, "IHDR", header);
        Chunk(png, "IDAT", zlib.ToArray());
        Chunk(png, "IEND", []);
        return png.ToArray();
    }
    /// <summary>24-bit BMP filled with one color.</summary>
    public static byte[] Bmp(int width, int height)
    {
        var stride = ((width * 3) + 3) / 4 * 4;
        var bytes = new byte[54 + (stride * height)];
        bytes[0] = (byte)'B';
        bytes[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(2, 4), bytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(10, 4), 54);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(14, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(18, 4), width);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(22, 4), height);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(26, 2), 1);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(28, 2), 24);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(34, 4), stride * height);
        bytes.AsSpan(54, stride * height).Fill(0x80);
        return bytes;
    }
    /// <summary>Header-only JPEG: SOI, an APPn segment, then a SOF0 frame header with the given size.</summary>
    public static byte[] JpegHeader(int width, int height) =>
    [
        0xFF, 0xD8,
        0xFF, 0xE0, 0x00, 0x04, 0x00, 0x00,
        0xFF, 0xC0, 0x00, 0x0B, 0x08, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 0x01, 0x01, 0x11, 0x00,
    ];
    private static void Chunk(Stream stream, string type, byte[] data)
    {
        var typeBytes = Encoding.ASCII.GetBytes(type);
        var length = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(length, (uint)data.Length);
        stream.Write(length);
        stream.Write(typeBytes);
        stream.Write(data);
        var crc = Crc32(typeBytes, data);
        var crcBytes = new byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        stream.Write(crcBytes);
    }
    private static uint Crc32(byte[] first, byte[] second)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var value in first.Concat(second))
        {
            crc ^= value;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }
        return ~crc;
    }
}
