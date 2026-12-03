namespace IATec.Shared.Net.Report.Tests.NetFramework;
using IATec.Shared.Net.Report.Core.Assets;
public sealed class Http2PreferenceTests
{
    [Fact]
    public void RequestKeepsHttp11BecauseHttp2NegotiationIsNotAvailable()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://cdn.example.com/logo.png");
        Http2Preference.Apply(request);
        Assert.Equal(new Version(1, 1), request.Version);
    }
}
