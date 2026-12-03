namespace IATec.Shared.Net.Report.Abstractions.Models;


/// <summary>
/// Resolved content of an asset: identifier, detected format, media type and
/// the bytes. Does not expose the physical origin (path or URL).
/// </summary>
/// <param name="Identifier">Logical identifier of the asset.</param>
/// <param name="Format">Format detected by signature.</param>
/// <param name="MediaType">Corresponding media type.</param>
/// <param name="Bytes">Content in bytes.</param>
public sealed record AssetContent(
    AssetIdentifier Identifier,
    AssetFormat Format,
    string MediaType,
    ReadOnlyMemory<byte> Bytes);
