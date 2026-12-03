namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using System.Collections.Immutable;
using System.Net;
using System.Net.Sockets;
using System.Text;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;

/// <summary>
/// Exercises the guarded transport that production uses (RemoteAssetHttpClientFactory and the
/// RemoteAssetProvider(policy, logger) constructor, which AddIATecReports calls). net10.0 only: on net481
/// the transport refuses to block private addresses (see Tests.NetFramework/NetFramework).
/// </summary>
public sealed class RemoteAssetTransportTests
{
    private static readonly ImmutableHashSet<string> HttpScheme = new[] { "http" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
    private static readonly ImmutableHashSet<string> LoopbackHost = new[] { "127.0.0.1" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
    private static readonly ImmutableHashSet<AssetFormat> PngOnly = new[] { AssetFormat.Png }.ToImmutableHashSet();

    [Fact]
    public void HandlerDisablesProxyAndAutomaticRedirects()
    {
        using var handler = RemoteAssetTransport.CreateHandler(new RemoteAssetPolicyOptions());

        Assert.False(handler.UseProxy);
        Assert.False(handler.AllowAutoRedirect);
        Assert.NotNull(handler.ConnectCallback);
    }

    [Theory]
    [InlineData("127.0.0.1")]
    [InlineData("localhost")]
    public async Task FactoryClientRefusesLoopbackByDefaultWithoutConnecting(string host)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var client = RemoteAssetHttpClientFactory.Create(new RemoteAssetPolicyOptions());

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(new Uri($"http://{host}:{port}/logo.png")));

        Assert.False(listener.Pending());
    }

    [Fact]
    public async Task FactoryClientReachesLoopbackWhenPrivateAddressesAreExplicitlyAllowed()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var client = RemoteAssetHttpClientFactory.Create(new RemoteAssetPolicyOptions { AllowPrivateNetworkAddresses = true });

        var request = client.GetAsync(new Uri($"http://127.0.0.1:{port}/logo.png"));
        await RespondOnceAsync(listener);
        using var response = await request;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GuardedProviderFailsClosedOnLoopbackAndLogsTheCause()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var logger = new CapturingLogger<RemoteAssetProvider>();
        using var provider = new RemoteAssetProvider(LoopbackPolicy(port), logger);

        var result = await provider.GetAsync(AssetIdentifier.Create("logo.png"));

        Assert.True(result.IsFailed);
        Assert.Equal(ReportErrorCodes.AssetRemoteDownloadFailed, result.Errors.OfType<ReportError>().Single().Code);
        Assert.False(listener.Pending());
        // The exception detail goes to the logger (EventId 1201), not to the returned error.
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(1201, entry.EventId);
        Assert.IsType<HttpRequestException>(entry.Exception);
    }

    internal static AssetPolicyOptions LoopbackPolicy(int port) => new()
    {
        AllowedFormats = PngOnly,
        Remote = new RemoteAssetPolicyOptions
        {
            Enabled = true,
            AllowedSchemes = HttpScheme,
            AllowedHosts = LoopbackHost,
            Bases = [new RemoteAssetBase(new Uri($"http://127.0.0.1:{port}/assets"))],
        },
    };

    private static async Task RespondOnceAsync(TcpListener listener)
    {
        using var socket = await listener.AcceptSocketAsync();
        var buffer = new byte[4096];
        _ = await socket.ReceiveAsync(buffer, SocketFlags.None);
        await socket.SendAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 0\r\nConnection: close\r\n\r\n"), SocketFlags.None);
    }
}
