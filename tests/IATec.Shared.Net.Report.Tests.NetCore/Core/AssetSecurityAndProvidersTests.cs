namespace IATec.Shared.Net.Report.Tests.NetCore.Core;

using System.Collections.Immutable;
using System.Net;
using System.Text;
using FsCheck;
using FsCheck.Xunit;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Assets;

public sealed class AssetSecurityAndProvidersTests
{
    private static readonly byte[] MinimalPngHeader = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    private static readonly byte[] MinimalSvgBytes = Encoding.UTF8.GetBytes("<svg xmlns=\"http://www.w3.org/2000/svg\"></svg>");
    private static readonly ImmutableHashSet<string> HttpsSchemes = new[] { "https" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
    private static readonly ImmutableHashSet<string> CdnHosts = new[] { "cdn.example.com" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

    // Feature: iatec-report-library, Property 16: Limites da Asset Policy
    [Property(MaxTest = 150)]
    public Property AssetPolicyValidatorEnforcesAllBoundaries()
    {
        var gen = from hasLocal in Arb.Generate<bool>()
                  from remoteEnabled in Arb.Generate<bool>()
                  from hasFormat in Arb.Generate<bool>()
                  from maxBytes in Gen.Elements(0L, 1L, 1024L, 10L * 1024 * 1024, (10L * 1024 * 1024) + 1)
                  from hasScheme in Arb.Generate<bool>()
                  from hasHost in Arb.Generate<bool>()
                  from timeoutSec in Gen.Elements(0, 1, 30, 120, 121)
                  select (hasLocal, remoteEnabled, hasFormat, maxBytes, hasScheme, hasHost, timeoutSec);

        return Prop.ForAll(Arb.From(gen), c =>
        {
            var policy = new AssetPolicyOptions
            {
                LocalRoots = c.hasLocal ? [new LocalAssetRoot("/tmp")] : [],
                AllowedFormats = c.hasFormat ? new[] { AssetFormat.Png }.ToImmutableHashSet() : ImmutableHashSet<AssetFormat>.Empty,
                MaxAssetBytes = c.maxBytes,
                Remote = new RemoteAssetPolicyOptions
                {
                    Enabled = c.remoteEnabled,
                    AllowedSchemes = c.hasScheme ? HttpsSchemes : ImmutableHashSet<string>.Empty,
                    AllowedHosts = c.hasHost ? CdnHosts : ImmutableHashSet<string>.Empty,
                    Timeout = TimeSpan.FromSeconds(c.timeoutSec),
                    MaxDownloadBytes = 1024,
                },
            };

            var expectedValid = (c.hasLocal || c.remoteEnabled)
                && c.hasFormat
                && c.maxBytes is >= 1 and <= 10L * 1024 * 1024
                && (!c.remoteEnabled || (c.hasScheme && c.hasHost && c.timeoutSec is >= 1 and <= 120));

            return AssetPolicyValidator.Validate(policy).IsSuccess == expectedValid;
        });
    }

    // Feature: iatec-report-library, Property 17: Gramática de AssetIdentifier
    [Property(MaxTest = 150)]
    public Property AssetIdentifierTryCreateMatchesExactGrammar()
    {
        var validSegment = Gen.Elements("logo", "a", "img_1-2.png", "v2", "sub.dir");
        var validPath = Gen.NonEmptyListOf(validSegment)
            .Select(parts => string.Join('/', parts.Take(4)));

        var hostile = Gen.Elements(
            "",
            "/etc/passwd",
            "\\windows\\system32",
            "../secret.png",
            "a/../b.png",
            "a/..",
            "..",
            "https://evil.com/logo.png",
            "C:/secret.png",
            "a//b.png",
            "a/",
            "bad space.png",
            "bad?query=1",
            new string('a', 257));

        var gen = Gen.OneOf(validPath, hostile);

        return Prop.ForAll(Arb.From(gen), candidate =>
        {
            var expected = !string.IsNullOrEmpty(candidate)
                && candidate.Length <= 256
                && !Path.IsPathRooted(candidate)
                && !candidate.StartsWith('/')
                && !candidate.EndsWith('/')
                && !candidate.Contains("//", StringComparison.Ordinal)
                && !candidate.Contains("://", StringComparison.Ordinal)
                && candidate.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '.' or '_' or '-' or '/')
                && !candidate.Split('/').Any(seg => seg == "..");

            return AssetIdentifier.TryCreate(candidate, out _, out _) == expected;
        });
    }

    // Feature: iatec-report-library, Property 18: Identificador hostil causa zero I/O
    [Property(MaxTest = 100)]
    public Property HostileAssetIdentifierFailsBeforeAnyIo()
    {
        var hostileGen = Gen.Elements(
            "",
            "/etc/passwd",
            "../secret.png",
            "a/../b.png",
            "C:\\secret.png",
            "https://evil.com/a.png",
            "logo.png?token=secret",
            new string('x', 257));

        return Prop.ForAll(Arb.From(hostileGen), candidate =>
        {
            var ok = AssetIdentifier.TryCreate(candidate, out _, out var error);
            return !ok && error is not null;
        });
    }

    [Fact]
    public async Task FileSystemProviderShouldLoadValidPngAndSvgAndHidePhysicalPathOnError()
    {
        var tempRoot = CreateTempDirectory();
        try
        {
            var pngPath = Path.Combine(tempRoot, "brand.png");
            var svgPath = Path.Combine(tempRoot, "chart.svg");
            await File.WriteAllBytesAsync(pngPath, MinimalPngHeader);
            await File.WriteAllBytesAsync(svgPath, MinimalSvgBytes);

            var provider = new FileSystemAssetProvider(new AssetPolicyOptions
            {
                LocalRoots = [new LocalAssetRoot(tempRoot)],
                AllowedFormats = new[] { AssetFormat.Png, AssetFormat.Svg }.ToImmutableHashSet(),
                MaxAssetBytes = 1024,
            });

            var pngResult = await provider.GetAsync(AssetIdentifier.Create("brand.png"));
            Assert.True(pngResult.IsSuccess);
            Assert.Equal(AssetFormat.Png, pngResult.Value.Format);
            Assert.Equal("image/png", pngResult.Value.MediaType);

            var svgResult = await provider.GetAsync(AssetIdentifier.Create("chart.svg"));
            Assert.True(svgResult.IsSuccess);
            Assert.Equal(AssetFormat.Svg, svgResult.Value.Format);
            Assert.Equal("image/svg+xml", svgResult.Value.MediaType);

            var missingResult = await provider.GetAsync(AssetIdentifier.Create("missing.png"));
            Assert.True(missingResult.IsFailed);
            var error = missingResult.Errors.OfType<ReportError>().Single();
            Assert.Equal("asset.not_found", error.Code);
            Assert.DoesNotContain(tempRoot, error.Message, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task FileSystemProviderShouldRejectOversizedFileAndDisallowedFormat()
    {
        var tempRoot = CreateTempDirectory();
        try
        {
            var bigPath = Path.Combine(tempRoot, "big.png");
            var bigBytes = new byte[64];
            MinimalPngHeader.CopyTo(bigBytes, 0);
            await File.WriteAllBytesAsync(bigPath, bigBytes);

            var pdfPath = Path.Combine(tempRoot, "doc.pdf");
            await File.WriteAllBytesAsync(pdfPath, "%PDF-1.7\n"u8.ToArray());

            var provider = new FileSystemAssetProvider(new AssetPolicyOptions
            {
                LocalRoots = [new LocalAssetRoot(tempRoot)],
                AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
                MaxAssetBytes = 32,
            });

            var tooLarge = await provider.GetAsync(AssetIdentifier.Create("big.png"));
            Assert.True(tooLarge.IsFailed);
            Assert.Equal("asset.too_large", tooLarge.Errors.OfType<ReportError>().Single().Code);

            var wrongFormat = await provider.GetAsync(AssetIdentifier.Create("doc.pdf"));
            Assert.True(wrongFormat.IsFailed);
            Assert.Equal("asset.format_not_allowed", wrongFormat.Errors.OfType<ReportError>().Single().Code);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public async Task RemoteAssetProviderWithUnguardedClientFailsBeforeNetworkIo()
    {
        var calls = 0;
        using var handler = new StubHttpHandler((_, _) =>
        {
            calls++;
            return Task.FromResult(CreateBytesResponse(MinimalPngHeader));
        });
        using var client = new HttpClient(handler, disposeHandler: false);
        using var provider = new RemoteAssetProvider(CreateRemotePolicy(allowPrivateNetworkAddresses: false), client, disposeHttpClient: false);

        var result = await provider.GetAsync(AssetIdentifier.Create("logo.png"));

        Assert.True(result.IsFailed);
        Assert.Equal(ReportErrorCodes.AssetRemoteNetworkProtectionUnavailable, result.Errors.OfType<ReportError>().Single().Code);
        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task RemoteAssetProviderShouldAllowUpToFiveRedirectsAndBlockSixth()
    {
        var policy = CreateRemotePolicy();
        var assetId = AssetIdentifier.Create("logo.png");

        var fiveCalls = 0;
        using (var fiveHandler = new StubHttpHandler((_, _) =>
        {
            fiveCalls++;
            if (fiveCalls <= 5)
            {
                return Task.FromResult(CreateRedirect($"https://cdn.example.com/hop-{fiveCalls}.png"));
            }

            return Task.FromResult(CreateBytesResponse(MinimalPngHeader));
        }))
        using (var fiveClient = new HttpClient(fiveHandler, disposeHandler: false))
        using (var fiveProvider = new RemoteAssetProvider(policy, fiveClient, disposeHttpClient: false))
        {
            var okResult = await fiveProvider.GetAsync(assetId);
            Assert.True(okResult.IsSuccess);
            Assert.Equal(assetId, okResult.Value.Identifier);
        }

        var sixCalls = 0;
        using (var sixHandler = new StubHttpHandler((_, _) =>
        {
            sixCalls++;
            return Task.FromResult(CreateRedirect($"https://cdn.example.com/hop-{sixCalls}.png"));
        }))
        using (var sixClient = new HttpClient(sixHandler, disposeHandler: false))
        using (var sixProvider = new RemoteAssetProvider(policy, sixClient, disposeHttpClient: false))
        {
            var failResult = await sixProvider.GetAsync(assetId);
            Assert.True(failResult.IsFailed);
            Assert.Equal("asset.redirect_limit", failResult.Errors.OfType<ReportError>().Single().Code);
            Assert.Equal(6, sixCalls);
        }
    }

    [Fact]
    public async Task RemoteAssetProviderShouldBlockRedirectToUnauthorizedHostBeforeConnecting()
    {
        var calledHosts = new List<string>();
        using var handler = new StubHttpHandler((req, _) =>
        {
            calledHosts.Add(req.RequestUri!.Host);
            return Task.FromResult(CreateRedirect("https://evil.attacker.test/steal.png"));
        });
        using var client = new HttpClient(handler, disposeHandler: false);
        using var provider = new RemoteAssetProvider(CreateRemotePolicy(), client, disposeHttpClient: false);

        var result = await provider.GetAsync(AssetIdentifier.Create("logo.png"));

        Assert.True(result.IsFailed);
        Assert.Equal("asset.redirect_not_allowed", result.Errors.OfType<ReportError>().Single().Code);
        Assert.Single(calledHosts);
        Assert.Equal("cdn.example.com", calledHosts[0]);
    }

    [Fact]
    public async Task RemoteAssetProviderShouldReturnTimeoutErrorDistinctFromCallerCancellation()
    {
        var policy = CreateRemotePolicy(timeout: TimeSpan.FromMilliseconds(50));
        using var handler = new StubHttpHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(5), ct);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var client = new HttpClient(handler, disposeHandler: false);
        using var provider = new RemoteAssetProvider(policy, client, disposeHttpClient: false);

        var result = await provider.GetAsync(AssetIdentifier.Create("slow.png"));

        Assert.True(result.IsFailed);
        Assert.Equal("asset.timeout", result.Errors.OfType<ReportError>().Single().Code);
    }

    [Fact]
    public async Task RemoteAssetProviderShouldEnforceDownloadSizeLimitOnUnknownContentLength()
    {
        var policy = CreateRemotePolicy(maxBytes: 16);
        var oversized = new byte[64];
        MinimalPngHeader.CopyTo(oversized, 0);

        using var handler = new StubHttpHandler((_, _) => Task.FromResult(CreateChunkedResponse(oversized)));
        using var client = new HttpClient(handler, disposeHandler: false);
        using var provider = new RemoteAssetProvider(policy, client, disposeHttpClient: false);

        var result = await provider.GetAsync(AssetIdentifier.Create("chunked.png"));

        Assert.True(result.IsFailed);
        Assert.Equal("asset.too_large", result.Errors.OfType<ReportError>().Single().Code);
    }

    [Fact]
    public async Task CompositeAssetProviderShouldFallThroughOnlyOnNotFoundAndFailClosedOnSecurityError()
    {
        var remoteCalled = false;
        var localNotFound = new DelegateAssetProvider(_ =>
            new(FluentResults.Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "asset.not_found", "not found"))));
        var remoteSuccess = new DelegateAssetProvider(id =>
        {
            remoteCalled = true;
            return new(FluentResults.Result.Ok(new AssetContent(id, AssetFormat.Png, "image/png", MinimalPngHeader)));
        });

        using var composite1 = new CompositeAssetProvider([localNotFound, remoteSuccess]);
        var ok = await composite1.GetAsync(AssetIdentifier.Create("logo.png"));
        Assert.True(ok.IsSuccess);
        Assert.True(remoteCalled);

        remoteCalled = false;
        var localOutsideRoot = new DelegateAssetProvider(_ =>
            new(FluentResults.Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, "asset.outside_root", "blocked"))));

        using var composite2 = new CompositeAssetProvider([localOutsideRoot, remoteSuccess]);
        var blocked = await composite2.GetAsync(AssetIdentifier.Create("logo.png"));
        Assert.True(blocked.IsFailed);
        Assert.Equal("asset.outside_root", blocked.Errors.OfType<ReportError>().Single().Code);
        Assert.False(remoteCalled);
    }

    private static HttpResponseMessage CreateRedirect(string location)
    {
        var response = new HttpResponseMessage(HttpStatusCode.Found);
        response.Headers.Location = new Uri(location);
        return response;
    }

    private static HttpResponseMessage CreateBytesResponse(byte[] bytes) =>
        new(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) };

    private static HttpResponseMessage CreateChunkedResponse(byte[] bytes)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StreamContent(new MemoryStream(bytes)),
        };
        response.Content.Headers.ContentLength = null;
        return response;
    }

    private static AssetPolicyOptions CreateRemotePolicy(TimeSpan? timeout = null, long maxBytes = 1024, bool allowPrivateNetworkAddresses = true) => new()
    {
        AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
        MaxAssetBytes = maxBytes,
        Remote = new RemoteAssetPolicyOptions
        {
            Enabled = true,
            AllowedSchemes = HttpsSchemes,
            AllowedHosts = CdnHosts,
            Timeout = timeout ?? TimeSpan.FromSeconds(5),
            MaxDownloadBytes = maxBytes,
            AllowPrivateNetworkAddresses = allowPrivateNetworkAddresses,
            Bases = [new RemoteAssetBase(new Uri("https://cdn.example.com/assets"))],
        },
    };

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "iatec-report-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private sealed class StubHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            handler(request, cancellationToken);
    }

    private sealed class DelegateAssetProvider(Func<AssetIdentifier, ValueTask<FluentResults.Result<AssetContent>>> fn) : IAssetProvider
    {
        public ValueTask<FluentResults.Result<AssetContent>> GetAsync(AssetIdentifier identifier, CancellationToken cancellationToken = default) =>
            fn(identifier);
    }
}
