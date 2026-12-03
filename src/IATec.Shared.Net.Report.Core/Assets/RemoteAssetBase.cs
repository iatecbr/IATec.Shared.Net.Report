namespace IATec.Shared.Net.Report.Core.Assets;
/// <summary>
/// Represents an authorized remote base URL combined with a logical <see cref="Abstractions.Models.AssetIdentifier"/>.
/// </summary>
/// <param name="BaseUrl">
/// Absolute base URL prefix. Its scheme and host must match the configured allowed schemes and hosts;
/// they are validated again before any connection is made.
/// </param>
public sealed record RemoteAssetBase(Uri BaseUrl);
