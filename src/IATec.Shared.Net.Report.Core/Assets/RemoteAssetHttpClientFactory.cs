namespace IATec.Shared.Net.Report.Core.Assets;

using System.Net.Http;

/// <summary>Creates HTTP clients that enforce the remote asset network-address policy.</summary>
public static class RemoteAssetHttpClientFactory
{
    /// <summary>Creates a client that disables automatic redirects and validates the address connected to.</summary>
    /// <exception cref="PlatformNotSupportedException">Thrown when the current runtime cannot enforce the policy that blocks private addresses.</exception>
    public static HttpClient Create(RemoteAssetPolicyOptions policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        return RemoteAssetTransport.Create(policy);
    }

    /// <summary>Creates a remote asset provider with the guarded transport.</summary>
    public static RemoteAssetProvider CreateProvider(AssetPolicyOptions policy)
    {
        ArgumentNullException.ThrowIfNull(policy);
        var provider = new RemoteAssetProvider(policy, Create(policy.Remote), disposeHttpClient: true);
        provider.MarkNetworkAddressPolicyEnforced();
        return provider;
    }
}
