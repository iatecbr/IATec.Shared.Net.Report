namespace IATec.Shared.Net.Report.Core.Assets;

using System.Collections.Immutable;

/// <summary>
/// Fail-closed policy governing remote HTTP/HTTPS asset resolution.
/// Remote assets remain disabled until <see cref="Enabled"/> is explicitly set to <c>true</c>.
/// </summary>
public sealed class RemoteAssetPolicyOptions
{
    /// <summary>Whether remote asset retrieval is explicitly enabled (defaults to <c>false</c>).</summary>
    public bool Enabled { get; init; }

    /// <summary>Non-empty allowlist of permitted URI schemes (e.g., <c>https</c>) when enabled.</summary>
    public ImmutableHashSet<string> AllowedSchemes { get; init; } = ImmutableHashSet<string>.Empty;

    /// <summary>Non-empty allowlist of permitted hostnames when enabled.</summary>
    public ImmutableHashSet<string> AllowedHosts { get; init; } = ImmutableHashSet<string>.Empty;

    /// <summary>Request timeout per remote asset retrieval (inclusive range: 1 to 120 seconds).</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(30);

    /// <summary>Maximum remote download size in bytes; effective cap is <c>min(MaxDownloadBytes, 10 MiB)</c>.</summary>
    public long MaxDownloadBytes { get; init; } = 10 * 1024 * 1024;

    /// <summary>
    /// When <c>false</c> (default), connections to loopback, private, link-local and other non-public addresses are refused
    /// (see <see cref="RemoteNetworkPolicy"/>), even if the host is on the allowlist. Enable only for trusted internal CDNs.
    /// </summary>
    public bool AllowPrivateNetworkAddresses { get; init; }
    /// <summary>Trusted remote base URLs combined with logical asset identifiers.</summary>
    public IReadOnlyList<RemoteAssetBase> Bases { get; init; } = [];

    /// <summary>Initializes a new <see cref="RemoteAssetPolicyOptions"/> instance with remote access disabled.</summary>
    public RemoteAssetPolicyOptions()
    {
    }
}
