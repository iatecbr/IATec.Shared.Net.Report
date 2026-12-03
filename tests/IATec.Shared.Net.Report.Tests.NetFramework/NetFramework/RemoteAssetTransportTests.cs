namespace IATec.Shared.Net.Report.Tests.NetFramework;
using IATec.Shared.Net.Report.Core.Assets;

/// <summary>
/// net481 counterpart of Tests.NetCore/Core/RemoteAssetTransportTests: this runtime cannot verify the
/// connected address, so the guarded transport refuses to run when private addresses must be blocked.
/// </summary>
public sealed class RemoteAssetTransportTests
{
    [Fact]
    public void FactoryFailsWhenPrivateAddressesMustBeBlocked() =>
        Assert.Throws<PlatformNotSupportedException>(() => RemoteAssetHttpClientFactory.Create(new RemoteAssetPolicyOptions()));

    [Fact]
    public void GuardedProviderFailsWhenPrivateAddressesMustBeBlocked() =>
        Assert.Throws<PlatformNotSupportedException>(() => new RemoteAssetProvider(new AssetPolicyOptions()));

    [Fact]
    public void FactoryCreatesAClientWhenPrivateAddressesAreExplicitlyAllowed()
    {
        using var client = RemoteAssetHttpClientFactory.Create(new RemoteAssetPolicyOptions { AllowPrivateNetworkAddresses = true });

        Assert.NotNull(client);
    }
}
