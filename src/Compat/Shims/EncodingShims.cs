namespace System.Text;
// Span-based Encoding overloads missing from .NET Framework.
internal static class EncodingShims
{
    extension(Encoding encoding)
    {
        public string GetString(ReadOnlySpan<byte> bytes) =>
            bytes.IsEmpty ? string.Empty : encoding.GetString(bytes.ToArray());
    }
}
