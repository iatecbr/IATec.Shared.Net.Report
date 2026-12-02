namespace IATec.Shared.Net.Report.Core.Assets;
using System.Net.Http;
// net481 implementation. HttpRequestMessage.VersionPolicy and HTTP/2 negotiation are not available on
// .NET Framework, so nothing is requested. The net10.0 counterpart is Http2Preference.Modern.cs.
internal static class Http2Preference
{
    public static void Apply(HttpRequestMessage request)
    {
    }
}
