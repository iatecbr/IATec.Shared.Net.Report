namespace IATec.Shared.Net.Report.Tests.NetCore.AspNetCore;

using System.Collections.Immutable;
using System.Globalization;
using FsCheck;
using FsCheck.Xunit;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.AspNetCore.DependencyInjection;
using IATec.Shared.Net.Report.AspNetCore.HttpResults;
using IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.Core.Registry;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Result = FluentResults.Result;

public sealed class AspNetCoreIntegrationTests
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly ImmutableHashSet<string> HttpsSchemes = new[] { "https" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);
    private static readonly ImmutableHashSet<string> CdnHosts = new[] { "cdn.example.com" }.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase);

    // Feature: iatec-report-library, Property 22: Cardinalidade e completude do startup
    [Property(MaxTest = 100)]
    public Property StartupValidationAcceptsOnlySingleRendererAndValidRequiredOptions()
    {
        var gen = from rendererCount in Gen.Elements(0, 1, 2)
                  from hasSupportedCultures in Arb.Generate<bool>()
                  from hasDefaultCulture in Arb.Generate<bool>()
                  from hasFallbackCulture in Arb.Generate<bool>()
                  from validAssets in Arb.Generate<bool>()
                  select (rendererCount, hasSupportedCultures, hasDefaultCulture, hasFallbackCulture, validAssets);

        return Prop.ForAll(Arb.From(gen), c =>
        {
            var services = new ServiceCollection();
            var builder = services.AddIATecReports(options =>
            {
                options.SupportedCultures = c.hasSupportedCultures ? [EnUs] : [];
                options.DefaultCulture = c.hasDefaultCulture ? EnUs : null;
                options.FallbackCulture = c.hasFallbackCulture ? EnUs : null;
                options.AssetPolicy = c.validAssets
                    ? new AssetPolicyOptions
                    {
                        LocalRoots = [new LocalAssetRoot(Path.GetTempPath())],
                        AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
                    }
                    : new AssetPolicyOptions();
            });

            for (var i = 0; i < c.rendererCount; i++)
            {
                builder.UseRenderer<DummyRenderer>();
            }

            using var provider = services.BuildServiceProvider();
            var result = provider.ValidateIATecReports();

            var expectedValid = c.rendererCount == 1
                && c.hasSupportedCultures
                && c.hasDefaultCulture
                && c.hasFallbackCulture
                && c.validAssets;

            return result.IsSuccess == expectedValid;
        });
    }

    [Fact]
    public async Task HostedServiceShouldRunStartupValidationAutomaticallyAndFailFastOnInvalidConfig()
    {
        var services = new ServiceCollection();
        services.AddIATecReports(options =>
        {
            // Missing renderer and cultures -> invalid.
            options.SupportedCultures = [];
        });

        using var provider = services.BuildServiceProvider();
        var hostedServices = provider.GetServices<IHostedService>().ToList();
        Assert.NotEmpty(hostedServices);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            foreach (var hs in hostedServices)
            {
                await hs.StartAsync(CancellationToken.None);
            }
        });

        Assert.Contains("Renderer", ex.Message, StringComparison.Ordinal);
        Assert.Contains("SupportedCultures", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void StartupValidationShouldRejectDefaultOrFallbackOutsideSupportedCulturesAndBeIdempotent()
    {
        var invalidServices = new ServiceCollection();
        invalidServices.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = PtBr;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        }).UseRenderer<DummyRenderer>();

        using var invalidProvider = invalidServices.BuildServiceProvider();
        var invalidResult = invalidProvider.ValidateIATecReports();
        Assert.True(invalidResult.IsFailed);
        Assert.Contains(invalidResult.Errors, e => e.Message.Contains("DefaultCulture", StringComparison.Ordinal));

        // Valid config: calling ValidateIATecReports twice is idempotent (no duplicate registration conflict).
        var validServices = new ServiceCollection();
        validServices.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        })
        .AddDefinition<StubDefinition>(ReportIdentifier.Create("rep"))
        .UseRenderer<DummyRenderer>();

        using var validProvider = validServices.BuildServiceProvider();
        Assert.True(validProvider.ValidateIATecReports().IsSuccess);
        Assert.True(validProvider.ValidateIATecReports().IsSuccess);
    }

    [Fact]
    public void StartupValidationShouldRegisterDefinitionsInTheRegisteredRegistry()
    {
        // A custom IReportRegistry registered before AddIATecReports must receive the definitions,
        // not a hidden concrete ReportRegistry.
        var custom = new ReportRegistry();
        var services = new ServiceCollection();
        services.AddSingleton<IReportRegistry>(custom);
        services.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        })
        .AddDefinition<StubDefinition>(ReportIdentifier.Create("rep"))
        .UseRenderer<DummyRenderer>();
        using var provider = services.BuildServiceProvider();
        Assert.True(provider.ValidateIATecReports().IsSuccess);
        Assert.True(custom.Resolve(ReportIdentifier.Create("rep"), typeof(string)).IsSuccess);
    }
    [Fact]
    public void StartupErrorsShouldCarryStableReportErrorCodes()
    {
        var services = new ServiceCollection();
        services.AddIATecReports(options =>
        {
            options.AssetPolicy = ValidLocalAssetPolicy();
        });
        using var provider = services.BuildServiceProvider();
        var result = provider.ValidateIATecReports();
        Assert.True(result.IsFailed);
        var codes = result.Errors.OfType<ReportError>().Select(e => e.Code).ToList();
        Assert.Equal(result.Errors.Count, codes.Count);
        Assert.Contains(ReportErrorCodes.StartupRendererMissing, codes);
        Assert.Contains(ReportErrorCodes.StartupCulturesEmpty, codes);
        Assert.Contains(ReportErrorCodes.StartupDefaultCultureMissing, codes);
        Assert.Contains(ReportErrorCodes.StartupFallbackCultureMissing, codes);
    }
    [Fact]
    public void GeneratorShouldBeASingletonSharedAcrossScopes()
    {
        var services = new ServiceCollection();
        services.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        }).UseRenderer<DummyRenderer>();
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();
        var root = provider.GetRequiredService<IReportGenerator>();
        Assert.Same(root, scope1.ServiceProvider.GetRequiredService<IReportGenerator>());
        Assert.Same(root, scope2.ServiceProvider.GetRequiredService<IReportGenerator>());
    }
    [Fact]
    public void OptionsShouldBeAvailableThroughTheOptionsPatternAndAcceptFurtherConfiguration()
    {
        var services = new ServiceCollection();
        services.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        }).UseRenderer<DummyRenderer>();
        services.Configure<ReportLibraryOptions>(options => options.SupportedCultures = [EnUs, PtBr]);
        using var provider = services.BuildServiceProvider();
        var resolved = provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<ReportLibraryOptions>>().Value;
        Assert.Equal(["en-US", "pt-BR"], resolved.SupportedCultures.Select(c => c.Name).ToArray());
        Assert.Same(EnUs, resolved.DefaultCulture);
    }
    [Fact]
    public void RendererFactoryShouldBeUsedAndExposedAsTheSingleRenderer()
    {
        var renderer = new DummyRenderer();
        var services = new ServiceCollection();
        services.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        }).UseRenderer(_ => renderer);
        using var provider = services.BuildServiceProvider();
        Assert.True(provider.ValidateIATecReports().IsSuccess);
        Assert.Same(renderer, provider.GetRequiredService<IReportRenderer>());
    }
    [Fact]
    public void RendererFactoryRejectingItsConfigurationShouldBecomeAStartupError()
    {
        var services = new ServiceCollection();
        services.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = ValidLocalAssetPolicy();
        }).UseRenderer(_ => new IATec.Shared.Net.Report.QuestPdf.Renderers.QuestPdfReportRenderer(
            new IATec.Shared.Net.Report.QuestPdf.Configuration.QuestPdfRendererOptions()));
        using var provider = services.BuildServiceProvider();
        var result = provider.ValidateIATecReports();
        Assert.True(result.IsFailed);
        var error = Assert.Single(result.Errors.OfType<ReportError>());
        Assert.Equal(ReportErrorCodes.StartupRendererFailed, error.Code);
        Assert.Contains("questpdf.license.missing", error.Message, StringComparison.Ordinal);
    }
    [Fact]
    public void DiShouldWireLocalRemoteAndCompositeAssetProvidersAccordingToPolicy()
    {
        // 1. Local only -> FileSystemAssetProvider
        using (var sp1 = BuildProviderWithPolicy(ValidLocalAssetPolicy()))
        {
            Assert.IsType<FileSystemAssetProvider>(sp1.GetRequiredService<IAssetProvider>());
        }

        // 2. Remote only -> RemoteAssetProvider
        var remoteOnly = new AssetPolicyOptions
        {
            AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
            Remote = new RemoteAssetPolicyOptions
            {
                Enabled = true,
                AllowedSchemes = HttpsSchemes,
                AllowedHosts = CdnHosts,
                Bases = [new RemoteAssetBase(new Uri("https://cdn.example.com"))],
            },
        };
        using (var sp2 = BuildProviderWithPolicy(remoteOnly))
        {
            Assert.IsType<RemoteAssetProvider>(sp2.GetRequiredService<IAssetProvider>());
        }

        // 3. Local + Remote -> CompositeAssetProvider
        var both = new AssetPolicyOptions
        {
            LocalRoots = [new LocalAssetRoot(Path.GetTempPath())],
            AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
            Remote = remoteOnly.Remote,
        };
        using (var sp3 = BuildProviderWithPolicy(both))
        {
            Assert.IsType<CompositeAssetProvider>(sp3.GetRequiredService<IAssetProvider>());
        }
    }

    [Fact]
    public async Task DiRemoteProviderUsesTheGuardedTransportAndTheRegisteredLogger()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
        var logger = new Core.CapturingLogger<RemoteAssetProvider>();
        using var sp = BuildProviderWithPolicy(
            Core.RemoteAssetTransportTests.LoopbackPolicy(port),
            services => services.AddSingleton<Microsoft.Extensions.Logging.ILogger<RemoteAssetProvider>>(logger));

        var result = await sp.GetRequiredService<IAssetProvider>().GetAsync(AssetIdentifier.Create("logo.png"));

        // Loopback is refused by the guarded transport (no connection reaches the listener) and the
        // failure detail reaches the application's logger.
        Assert.Equal(ReportErrorCodes.AssetRemoteDownloadFailed, result.Errors.OfType<ReportError>().Single().Code);
        Assert.False(listener.Pending());
        Assert.Equal(1201, Assert.Single(logger.Entries).EventId);
    }

    [Theory]
    [InlineData(PipelineStage.Validation, "request.invalid", StatusCodes.Status400BadRequest)]
    [InlineData(PipelineStage.Definition, "definition.not_found", StatusCodes.Status404NotFound)]
    [InlineData(PipelineStage.Definition, "definition.data_type_mismatch", StatusCodes.Status400BadRequest)]
    [InlineData(PipelineStage.Localization, "localization.key_not_found", StatusCodes.Status422UnprocessableEntity)]
    [InlineData(PipelineStage.Assets, "asset.outside_root", StatusCodes.Status422UnprocessableEntity)]
    [InlineData(PipelineStage.Rendering, "rendering.failed", StatusCodes.Status500InternalServerError)]
    public async Task HttpMapperShouldMapEveryStageFailureToExpectedStatusCode(PipelineStage stage, string code, int expectedStatus)
    {
        var failure = Result.Fail<ReportContent>(new ReportError(stage, code, "failure detail"));
        var httpResult = ReportResultHttpMapper.ToHttpResult(failure);

        var httpContext = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        httpContext.Response.Body = new MemoryStream();

        await httpResult.ExecuteAsync(httpContext);

        Assert.Equal(expectedStatus, httpContext.Response.StatusCode);
    }

    // Feature: iatec-report-library, Property 23: Content-Disposition seguro
    [Property(MaxTest = 150)]
    public Property SanitizeFileNameNeverContainsControlCharsQuotesSlashesOrSemicolons()
    {
        var hostileNames = Gen.Elements(
            "",
            "   ",
            "invoice.pdf",
            "report\r\nX-Injected: evil.pdf",
            "report\nSet-Cookie: a=b",
            "../../etc/passwd",
            "a\\b\\c.pdf",
            "bad\"quote;semi.pdf",
            "relatório-2026.pdf",
            "\t\r\n");

        return Prop.ForAll(Arb.From(hostileNames), raw =>
        {
            var sanitized = ReportResultHttpMapper.SanitizeFileName(raw);
            return !string.IsNullOrWhiteSpace(sanitized)
                && !sanitized.Any(char.IsControl)
                && !sanitized.Contains('\r', StringComparison.Ordinal)
                && !sanitized.Contains('\n', StringComparison.Ordinal)
                && !sanitized.Contains('"', StringComparison.Ordinal)
                && !sanitized.Contains('/', StringComparison.Ordinal)
                && !sanitized.Contains('\\', StringComparison.Ordinal)
                && !sanitized.Contains(';', StringComparison.Ordinal);
        });
    }

    private static ServiceProvider BuildProviderWithPolicy(AssetPolicyOptions policy, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        configure?.Invoke(services);
        services.AddIATecReports(options =>
        {
            options.SupportedCultures = [EnUs];
            options.DefaultCulture = EnUs;
            options.FallbackCulture = EnUs;
            options.AssetPolicy = policy;
        }).UseRenderer<DummyRenderer>();

        return services.BuildServiceProvider();
    }

    private static AssetPolicyOptions ValidLocalAssetPolicy() => new()
    {
        LocalRoots = [new LocalAssetRoot(Path.GetTempPath())],
        AllowedFormats = new[] { AssetFormat.Png }.ToImmutableHashSet(),
    };

}
