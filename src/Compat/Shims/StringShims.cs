namespace System;
// Char-based string overloads missing from .NET Framework.
internal static class StringShims
{
    extension(string value)
    {
        public bool StartsWith(char c) => value.Length > 0 && value[0] == c;
        public bool EndsWith(char c) => value.Length > 0 && value[value.Length - 1] == c;
        public bool Contains(char c) => value.IndexOf(c) >= 0;
    }
}
