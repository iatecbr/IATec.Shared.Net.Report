namespace IATec.Shared.Net.Report.Core.Assets;

/// <summary>
/// Represents an authorized local directory root from which logical asset identifiers may be loaded.
/// </summary>
/// <param name="Path">Filesystem directory path for the authorized root.</param>
public sealed record LocalAssetRoot(string Path)
{
    /// <summary>Initializes an empty <see cref="LocalAssetRoot"/> for configuration binding.</summary>
    public LocalAssetRoot()
        : this(string.Empty)
    {
    }
}
