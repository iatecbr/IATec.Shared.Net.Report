namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

/// <summary>Default implementation of <see cref="IReportLibraryBuilder"/>.</summary>
internal sealed class ReportLibraryBuilder(IServiceCollection services) : IReportLibraryBuilder
{
    public IServiceCollection Services { get; } = services;

    public IReportLibraryBuilder AddDefinition<TDefinition>(ReportIdentifier reportId)
        where TDefinition : class, IReportDefinition
    {
        Services.TryAddSingleton<TDefinition>();

        Services.AddSingleton(sp => new ReportDefinitionDescriptor(
            reportId,
            typeof(TDefinition),
            () => sp.GetRequiredService<TDefinition>()));

        return this;
    }

    public IReportLibraryBuilder UseRenderer<TRenderer>()
        where TRenderer : class, IReportRenderer
    {
        Services.AddSingleton<IReportRenderer, TRenderer>();
        return this;
    }
    public IReportLibraryBuilder UseRenderer<TRenderer>(Func<IServiceProvider, TRenderer> factory)
        where TRenderer : class, IReportRenderer
    {
        ArgumentNullException.ThrowIfNull(factory);
        Services.AddSingleton<IReportRenderer>(sp => factory(sp));
        return this;
    }
}
