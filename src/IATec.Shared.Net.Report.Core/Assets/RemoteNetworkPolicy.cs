namespace IATec.Shared.Net.Report.Core.Assets;
using System.Net;
using System.Net.Sockets;
/// <summary>
/// Decides whether a resolved IP address may be contacted for remote assets. Hosts on the allowlist can
/// still resolve (or be rebound by DNS) to loopback, private or link-local addresses, which would turn
/// the provider into a server-side request forgery vector. Callers that create the <c>HttpClient</c>
/// should apply this check to the address they actually connect to.
/// </summary>
public static class RemoteNetworkPolicy
{
    /// <summary>Returns <c>true</c> when <paramref name="address"/> is a publicly routable unicast address.</summary>
    /// <param name="address">Resolved address.</param>
    /// <returns><c>true</c> for public addresses; <c>false</c> for loopback, private, link-local, site-local, multicast, reserved or unspecified ranges.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="address"/> is <c>null</c>.</exception>
    public static bool IsPublicAddress(IPAddress address)
    {
        ArgumentNullException.ThrowIfNull(address);
        var bytes = address.GetAddressBytes();
        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => IsPublicIPv4(bytes),
            AddressFamily.InterNetworkV6 => IsPublicIPv6(address, bytes),
            _ => false,
        };
    }
    private static bool IsPublicIPv4(byte[] b)
    {
        var first = b[0];
        var second = b[1];
        return !(first == 0
            || first == 10
            || first == 127
            || (first == 100 && second is >= 64 and <= 127)
            || (first == 169 && second == 254)
            || (first == 172 && second is >= 16 and <= 31)
            || (first == 192 && second == 0 && b[2] == 0)
            || (first == 192 && second == 168)
            || (first == 198 && second is 18 or 19)
            || first >= 224);
    }
    private static bool IsPublicIPv6(IPAddress address, byte[] b)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            return IsPublicIPv4(address.MapToIPv4().GetAddressBytes());
        }
        if (IPAddress.IPv6None.Equals(address) || IPAddress.IPv6Loopback.Equals(address))
        {
            return false;
        }
        var first = b[0];
        return !(first == 0xff                                   // multicast ff00::/8
            || (first & 0xfe) == 0xfc                            // unique local fc00::/7
            || (first == 0xfe && (b[1] & 0xc0) == 0x80)          // link-local fe80::/10
            || (first == 0xfe && (b[1] & 0xc0) == 0xc0)          // site-local fec0::/10
            || (b[0] == 0x00 && b[1] == 0x64 && b[2] == 0xff && b[3] == 0x9b && b[4] == 0x00 && b[5] == 0x01) // local-use NAT64 64:ff9b:1::/48
            || (b[0] == 0x01 && b[1] == 0x00 && b[2] == 0x00 && b[3] == 0x00 && b[4] == 0x00 && b[5] == 0x00 && b[6] == 0x00 && b[7] == 0x00) // discard-only 100::/64
            || (b[0] == 0x20 && b[1] == 0x01 && b[2] == 0x00 && b[3] == 0x02 && b[4] == 0x00 && b[5] == 0x00) // benchmarking 2001:2::/48
            || (first == 0x20 && b[1] == 0x01 && b[2] == 0x0d && b[3] == 0xb8)); // documentation 2001:db8::/32
    }
}
