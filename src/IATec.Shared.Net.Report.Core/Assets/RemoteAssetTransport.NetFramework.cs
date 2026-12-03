namespace IATec.Shared.Net.Report.Core.Assets;

using System.Net.Http;

internal static class RemoteAssetTransport
{
    public static HttpClient Create(RemoteAssetPolicyOptions policy)
    {
        if (!policy.AllowPrivateNetworkAddresses)
        {
            throw new PlatformNotSupportedException(
                "This runtime cannot verify the connected remote address. Set AllowPrivateNetworkAddresses to true only for trusted internal hosts.");
        }

        HttpClientHandler? handler = null;
        HttpClient? client = null;
        try
        {
            handler = new HttpClientHandler
            {
                AllowAutoRedirect = false,
                CheckCertificateRevocationList = true,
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
}
