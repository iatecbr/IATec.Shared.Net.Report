namespace IATec.Shared.Net.Report.Core.Assets;

using System.Net;
using System.Net.Http;
using System.Net.Sockets;

internal static class RemoteAssetTransport
{
    public static HttpClient Create(RemoteAssetPolicyOptions policy)
    {
        SocketsHttpHandler? handler = null;
        try
        {
            handler = CreateHandler(policy);
            var client = new HttpClient(handler, disposeHandler: true);
            handler = null; // Ownership transferred to the client.
            return client;
        }
        finally
        {
            handler?.Dispose();
        }
    }

    // Internal so tests can assert the handler settings that production uses.
    internal static SocketsHttpHandler CreateHandler(RemoteAssetPolicyOptions policy) => new()
    {
        // Redirects are validated hop by hop by RemoteAssetProvider.
        AllowAutoRedirect = false,
        // A system/environment proxy would make ConnectCallback validate the proxy's address instead of
        // the asset server's, letting a public proxy reach a private destination.
        UseProxy = false,
        PooledConnectionLifetime = TimeSpan.FromMinutes(2),
        ConnectCallback = (context, cancellationToken) =>
            ConnectAsync(context.DnsEndPoint, policy.AllowPrivateNetworkAddresses, cancellationToken),
    };

    /// <summary>Resolves the host and connects only to addresses accepted by <see cref="RemoteNetworkPolicy"/>.</summary>
    internal static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, bool allowPrivateAddresses, CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(endPoint.Host, cancellationToken).ConfigureAwait(false);
        var allowed = allowPrivateAddresses ? addresses : addresses.Where(RemoteNetworkPolicy.IsPublicAddress).ToArray();
        if (allowed.Length == 0)
        {
            throw new HttpRequestException("The remote host resolves only to addresses that are not allowed.");
        }

        Socket? socket = null;
        try
        {
            socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
            await socket.ConnectAsync(allowed, endPoint.Port, cancellationToken).ConfigureAwait(false);
            var stream = new NetworkStream(socket, ownsSocket: true);
            socket = null;
            return stream;
        }
        finally
        {
            socket?.Dispose();
        }
    }
}
