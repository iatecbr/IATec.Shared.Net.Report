namespace IATec.Shared.Net.Report.Core.Assets;
using System.Net;
using System.Net.Http;
// net10.0 implementation. The net481 counterpart is Http2Preference.NetFramework.cs (only one is compiled).
internal static class Http2Preference
{
    public static void Apply(HttpRequestMessage request)
    {
        request.Version = HttpVersion.Version20;
        // Prefer HTTP/2 but keep HTTP/1.1 as a fallback: RequestVersionOrHigher would make HTTP/2
        // mandatory and every download would fail against an asset server that only speaks HTTP/1.1.
        request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
    }
}
