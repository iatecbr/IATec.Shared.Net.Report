namespace IATec.Shared.Net.Report.Core.Assets;
// net481 implementation. .NET Framework cannot resolve link targets without P/Invoke, so any reparse
// point below the trusted prefix (the authorized root) makes the path unverifiable and callers fail
// closed. The net10.0 counterpart is SymbolicLinks.Modern.cs (only one is compiled).
internal static class SymbolicLinks
{
    public static string? ResolveRealPath(string fullPath, string trustedPrefix)
    {
        var prefix = trustedPrefix.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        // Walk upwards from the file to (but not including) the trusted prefix.
        string? path = fullPath;
        while (!string.IsNullOrEmpty(path)
               && path.Length > prefix.Length
               && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            FileSystemInfo info = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            if (info.Exists && (info.Attributes & FileAttributes.ReparsePoint) != 0)
            {
                return null;
            }
            path = Path.GetDirectoryName(path);
        }
        return fullPath;
    }
}
