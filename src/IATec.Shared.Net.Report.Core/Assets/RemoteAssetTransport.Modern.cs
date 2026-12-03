namespace IATec.Shared.Net.Report.Core.Assets;

using System.Net;
using System.Net.Http;
using System.Net.Sockets;

internal static class RemoteAssetTransport
{
    public static HttpClient Create(RemoteAssetPolicyOptions policy)
    {
        SocketsHttpHandler? handler = null;
        HttpClient? client = null;
        try
        {
            handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                UseProxy = false,
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
                ConnectCallback = (context, cancellationToken) =>
                    ConnectAsync(context.DnsEndPoint, policy.AllowPrivateNetworkAddresses, cancellationToken),
            };
            client = new HttpClient(handler, disposeHandler: true);
            handler = null;
            var result = client;
            client = null;
            return result;
        }
        finally
        {
            handler?.Dispose();
        }
    }

    private static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, bool allowPrivateAddresses, CancellationToken cancellationToken)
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
