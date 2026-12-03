namespace IATec.Shared.Net.Report.Core.Assets;

using System.Net.Http;

/// <summary>
/// Creates HTTP clients that enforce the remote asset network-address policy. To build a provider with this
/// transport, use <see cref="RemoteAssetProvider(AssetPolicyOptions, Microsoft.Extensions.Logging.ILogger{RemoteAssetProvider})"/>.
/// </summary>
public static class RemoteAssetHttpClientFactory
{
    /// <summary>Creates a client that disables automatic redirects and proxies and validates the address connected to.</summary>
    /// <param name="policy">Remote asset policy; <see cref="RemoteAssetPolicyOptions.AllowPrivateNetworkAddresses"/> decides which addresses are accepted.</param>
    /// <returns>A new <see cref="HttpClient"/> owned by the caller.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="policy"/> is <c>null</c>.</exception>
    /// <exception cref="PlatformNotSupportedException">Thrown when the current runtime cannot enforce the policy that blocks private addresses.</exception>
    public static HttpClient Create(RemoteAssetPolicyOptions policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return RemoteAssetTransport.Create(policy);
    }
}
