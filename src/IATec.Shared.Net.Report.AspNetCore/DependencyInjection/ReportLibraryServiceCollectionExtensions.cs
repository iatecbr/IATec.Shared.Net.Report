namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.Core.Generation;
using IATec.Shared.Net.Report.Core.Localization;
using IATec.Shared.Net.Report.Core.Registry;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// <see cref="IServiceCollection"/> extensions to register the report library
/// in ASP.NET Core applications.
/// </summary>
public static class ReportLibraryServiceCollectionExtensions
{
    /// <summary>
    /// Registers the generation pipeline, the registry, localization, asset
    /// provider(s), automatic startup validation and fluent builder extension
    /// points of the report library.
    /// </summary>
    /// <param name="services">Service collection.</param>
    /// <param name="configure">Configuration callback for library options.</param>
    /// <returns>An <see cref="IReportLibraryBuilder"/> for fluent configuration.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="services"/> or <paramref name="configure"/> is <c>null</c>.</exception>
    public static IReportLibraryBuilder AddIATecReports(
        this IServiceCollection services,
        Action<ReportLibraryOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        // Options flow through the options pattern, so they can also be bound from configuration
        // (services.Configure<ReportLibraryOptions>(...)) and validated by the startup validator.
        services.AddOptions<ReportLibraryOptions>().Configure(configure);

        // Registry is a singleton: shared immutable-snapshot definition state.
        services.TryAddSingleton<ReportRegistry>();
        services.TryAddSingleton<IReportRegistry>(sp => sp.GetRequiredService<ReportRegistry>());

        // Localization: immutable catalogs -> singleton.
        services.TryAddSingleton<ILocalizationService>(sp =>
        {
            var opts = sp.GetRequiredService<IOptions<ReportLibraryOptions>>().Value;
            return new DictionaryLocalizationService(
                opts.SupportedCultures,
                opts.DefaultCulture ?? System.Globalization.CultureInfo.InvariantCulture,
                opts.FallbackCulture ?? opts.DefaultCulture ?? System.Globalization.CultureInfo.InvariantCulture,
                opts.Catalogs);
        });

        // Asset provider: wires local, remote (when explicitly enabled), or composite.
        // Remote HTTP transport is never initialized when Remote.Enabled is false.
        services.TryAddSingleton<IAssetProvider>(sp =>
        {
            var policy = sp.GetRequiredService<IOptions<ReportLibraryOptions>>().Value.AssetPolicy;
            return CreateAssetProvider(policy, sp);
        });

        // The pipeline is stateless and every dependency is a singleton, so a single instance is shared.
        services.TryAddSingleton<IReportGenerator>(sp => new ReportGenerationPipeline(
            sp.GetRequiredService<IReportRegistry>(),
            sp.GetRequiredService<ILocalizationService>(),
            sp.GetRequiredService<IAssetProvider>(),
            sp.GetRequiredService<IReportRenderer>(),
            sp.GetService<TimeProvider>(),
            sp.GetService<ILogger<ReportGenerationPipeline>>()));

        services.TryAddSingleton<ReportStartupValidator>();
        services.AddHostedService(sp => new ReportStartupHostedService(sp.GetRequiredService<ReportStartupValidator>()));

        return new ReportLibraryBuilder(services);
    }

    private static IAssetProvider CreateAssetProvider(AssetPolicyOptions policy, IServiceProvider services)
    {
        var hasLocal = policy.LocalRoots.Count > 0;
        if (!policy.Remote.Enabled)
        {
            return new FileSystemAssetProvider(policy, services.GetService<ILogger<FileSystemAssetProvider>>());
        }

        RemoteAssetProvider? remoteProvider = null;
        try
        {
            // Guarded transport from Core: no automatic redirects, no proxy, and connections to non-public
            // addresses are refused unless AllowPrivateNetworkAddresses is set.
            remoteProvider = new RemoteAssetProvider(policy, services.GetService<ILogger<RemoteAssetProvider>>());
            if (!hasLocal)
            {
                var result = remoteProvider;
                remoteProvider = null;
                return result;
            }

            var composite = new CompositeAssetProvider(
                [new FileSystemAssetProvider(policy, services.GetService<ILogger<FileSystemAssetProvider>>()), remoteProvider],
                disposeProviders: true);
            remoteProvider = null;
            return composite;
        }
        finally
        {
            remoteProvider?.Dispose();
        }
    }
}
