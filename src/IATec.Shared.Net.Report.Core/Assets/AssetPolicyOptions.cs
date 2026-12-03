namespace IATec.Shared.Net.Report.Core.Assets;

using System.Collections.Immutable;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Security and resource policy governing how local and remote assets are resolved.
/// </summary>
public sealed class AssetPolicyOptions
{
    /// <summary>Authorized local filesystem root directories.</summary>
    public IReadOnlyList<LocalAssetRoot> LocalRoots { get; init; } = [];

    /// <summary>Set of detected asset formats permitted for use in reports.</summary>
    public ImmutableHashSet<AssetFormat> AllowedFormats { get; init; } = ImmutableHashSet<AssetFormat>.Empty;

    /// <summary>Maximum allowed size in bytes for a single local asset (between 1 byte and 10 MiB).</summary>
    public long MaxAssetBytes { get; init; } = 10 * 1024 * 1024;

    /// <summary>Policy governing optional remote HTTP/HTTPS asset resolution (disabled by default).</summary>
    public RemoteAssetPolicyOptions Remote { get; init; } = new();

    /// <summary>Initializes a new <see cref="AssetPolicyOptions"/> instance with secure defaults.</summary>
    public AssetPolicyOptions()
    {
    }
}
