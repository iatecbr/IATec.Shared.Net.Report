namespace IATec.Shared.Net.Report.Tests.NetCore.AspNetCore;
using System.Net;
using System.Net.Sockets;
using IATec.Shared.Net.Report.AspNetCore.DependencyInjection;
using IATec.Shared.Net.Report.Core.Assets;
public sealed class RemoteAssetHandlerFactoryTests
{
    [Fact]
    public void HandlerDoesNotUseSystemOrEnvironmentProxy()
    {
        using var handler = RemoteAssetHandlerFactory.Create(new RemoteAssetPolicyOptions());

        Assert.False(handler.UseProxy);
    }

    [Fact]
    public async Task ConnectionToLoopbackIsRefusedByDefault()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        await Assert.ThrowsAsync<HttpRequestException>(async () =>
            await RemoteAssetHandlerFactory.ConnectAsync(new DnsEndPoint("127.0.0.1", port), allowPrivateAddresses: false, CancellationToken.None));
    }
    [Fact]
    public async Task HostnameResolvingToLoopbackIsRefusedByDefault()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        await Assert.ThrowsAsync<HttpRequestException>(async () =>
            await RemoteAssetHandlerFactory.ConnectAsync(new DnsEndPoint("localhost", port), allowPrivateAddresses: false, CancellationToken.None));
    }
    [Fact]
    public async Task ConnectionToLoopbackSucceedsWhenPrivateAddressesAreExplicitlyAllowed()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var accept = listener.AcceptTcpClientAsync();
        await using var stream = await RemoteAssetHandlerFactory.ConnectAsync(new DnsEndPoint("127.0.0.1", port), allowPrivateAddresses: true, CancellationToken.None);
        using var accepted = await accept;
        Assert.True(stream.CanWrite);
        Assert.True(accepted.Connected);
    }
}
