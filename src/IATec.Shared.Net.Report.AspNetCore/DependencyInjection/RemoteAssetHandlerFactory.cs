namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;
using System.Net;
using System.Net.Sockets;
using IATec.Shared.Net.Report.Core.Assets;
/// <summary>Creates the <see cref="SocketsHttpHandler"/> used for remote assets.</summary>
internal static class RemoteAssetHandlerFactory
{
    public static SocketsHttpHandler Create(RemoteAssetPolicyOptions policy)
    {
        var allowPrivate = policy.AllowPrivateNetworkAddresses;
        return new SocketsHttpHandler
        {
            // Redirects are validated hop by hop by RemoteAssetProvider.
            AllowAutoRedirect = false,
            // Never use a system/environment proxy: ConnectCallback below would then validate the
            // proxy's address instead of the asset server's, and a public proxy could reach a
            // private destination that the address check is meant to refuse.
            UseProxy = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            ConnectCallback = (context, cancellationToken) =>
                ConnectAsync(context.DnsEndPoint, allowPrivate, cancellationToken),
        };
    }
    /// <summary>
    /// Resolves the host and connects only to addresses accepted by <see cref="RemoteNetworkPolicy"/>,
    /// so DNS answers cannot redirect an allowlisted host to an internal address.
    /// </summary>
    internal static async ValueTask<Stream> ConnectAsync(DnsEndPoint endPoint, bool allowPrivateAddresses, CancellationToken cancellationToken)
    {
        var addresses = await Dns.GetHostAddressesAsync(endPoint.Host, cancellationToken).ConfigureAwait(false);
        var allowed = allowPrivateAddresses
            ? addresses
            : addresses.Where(RemoteNetworkPolicy.IsPublicAddress).ToArray();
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
            socket = null; // Ownership transferred to the stream.
            return stream;
        }
        finally
        {
            socket?.Dispose();
        }
    }
}
