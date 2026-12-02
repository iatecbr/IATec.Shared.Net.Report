namespace IATec.Shared.Net.Report.Core.Assets;
using System.Net;
using System.Net.Http;
// net10.0 implementation. The net481 counterpart is Http2Preference.NetFramework.cs (only one is compiled).
internal static class Http2Preference
{
    public static void Apply(HttpRequestMessage request)
    {
        request.Version = HttpVersion.Version20;
        request.VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;
    }
}
