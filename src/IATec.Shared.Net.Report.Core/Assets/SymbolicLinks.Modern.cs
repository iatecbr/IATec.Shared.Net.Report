namespace IATec.Shared.Net.Report.Core.Assets;
// net10.0 implementation. The net481 counterpart is SymbolicLinks.NetFramework.cs (only one is compiled).
internal static class SymbolicLinks
{
    private const int MaxLinkHops = 40;
    /// <summary>
    /// Resolves every symbolic link found in <paramref name="fullPath"/> (every directory component and the
    /// file itself) and returns the real location, or <c>null</c> when a link cannot be verified.
    /// <paramref name="trustedPrefix"/> is only used by the net481 build.
    /// </summary>
    public static string? ResolveRealPath(string fullPath, string trustedPrefix)
    {
        _ = trustedPrefix;
        var hops = 0;
        return Resolve(fullPath, ref hops);
    }
    private static string? Resolve(string path, ref int hops)
    {
        var pathRoot = Path.GetPathRoot(path);
        if (string.IsNullOrEmpty(pathRoot))
        {
            return null;
        }
        var current = pathRoot;
        var parts = path[pathRoot.Length..].Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var next = Path.Combine(current, part);
            FileSystemInfo info = Directory.Exists(next) ? new DirectoryInfo(next) : new FileInfo(next);
            if (info.LinkTarget is not null)
            {
                if (++hops > MaxLinkHops)
                {
                    return null;
                }
                var target = info.ResolveLinkTarget(returnFinalTarget: false);
                if (target is null)
                {
                    return null;
                }
                // The target may itself contain links in its own ancestors: resolve it recursively.
                var resolved = Resolve(Path.GetFullPath(target.FullName), ref hops);
                if (resolved is null)
                {
                    return null;
                }
                next = resolved;
            }
            current = next;
        }
        return current;
    }
}
