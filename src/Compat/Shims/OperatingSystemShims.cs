namespace System;
// .NET Framework runs on Windows only.
internal static class OperatingSystemShims
{
    extension(OperatingSystem)
    {
        public static bool IsWindows() => true;
    }
}
