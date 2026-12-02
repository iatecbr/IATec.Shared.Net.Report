namespace IATec.Shared.Net.Report.Tests.NetCore.Samples;

using System.Net;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;

public sealed class SamplesEndToEndTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory = factory;

    [Fact]
    public async Task IndexEndpointShouldListSampleEndpoints()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync(new Uri("/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("/reports/invoice/bytes", body, StringComparison.Ordinal);
        Assert.Contains("/reports/corporate-financial/bytes", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/reports/invoice/bytes")]
    [InlineData("/reports/invoice/stream")]
    [InlineData("/reports/invoice/themed")]
    [InlineData("/reports/invoice/landscape")]
    [InlineData("/reports/invoice/localized")]
    [InlineData("/reports/catalog/bytes")]
    [InlineData("/reports/catalog/svg")]
    [InlineData("/reports/financial/bytes")]
    [InlineData("/reports/financial/multipage")]
    [InlineData("/reports/schedule/bytes")]
    [InlineData("/reports/corporate-financial/bytes")]
    [InlineData("/reports/operations/bytes")]
    [InlineData("/reports/contract/bytes")]
    public async Task AllSuccessSampleEndpointsShouldReturnValidPdf(string path)
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length > 200, $"PDF from '{path}' is unexpectedly small ({bytes.Length} bytes).");
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));

        var tail = Encoding.ASCII.GetString(bytes, Math.Max(0, bytes.Length - 64), Math.Min(64, bytes.Length));
        Assert.Contains("%%EOF", tail, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/reports/fail/validation", HttpStatusCode.BadRequest)]
    [InlineData("/reports/fail/notfound", HttpStatusCode.NotFound)]
    [InlineData("/reports/fail/asset", HttpStatusCode.UnprocessableEntity)]
    [InlineData("/reports/fail/rendering", HttpStatusCode.InternalServerError)]
    [InlineData("/reports/fail/cancelled", (HttpStatusCode)499)]
    public async Task AllFailureSampleEndpointsShouldReturnExpectedHttpStatus(string path, HttpStatusCode expectedStatus)
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(expectedStatus, response.StatusCode);

        if (expectedStatus != (HttpStatusCode)499)
        {
            var body = await response.Content.ReadAsStringAsync();
            Assert.DoesNotContain("QuestPDF", body, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Skia", body, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task ImageToPdfEndpointShouldReturnOnePagePerUploadedImage()
    {
        using var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent();
        using var png = new ByteArrayContent(QuestPdf.TestImages.Png(30, 20));
        using var svg = new ByteArrayContent(QuestPdf.TestImages.SvgBytes());
        form.Add(png, "files", "a.png");
        form.Add(svg, "files", "b.svg");
        using var response = await client.PostAsync(new Uri("/tools/image-to-pdf", UriKind.Relative), form);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal("%PDF-", Encoding.ASCII.GetString(bytes, 0, 5));
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Count(Encoding.ASCII.GetString(bytes), "/Type /Page\\b(?!s)"));
    }
    [Theory]
    [InlineData("none")]
    [InlineData("text")]
    public async Task ImageToPdfEndpointShouldRejectMissingOrUnsupportedFiles(string kind)
    {
        using var client = _factory.CreateClient();
        using var form = new MultipartFormDataContent();
        using var text = new ByteArrayContent(Encoding.ASCII.GetBytes("not an image"));
        using var other = new StringContent("x");
        if (kind == "text")
        {
            form.Add(text, "files", "a.txt");
        }
        else
        {
            form.Add(other, "other");
        }
        using var response = await client.PostAsync(new Uri("/tools/image-to-pdf", UriKind.Relative), form);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
