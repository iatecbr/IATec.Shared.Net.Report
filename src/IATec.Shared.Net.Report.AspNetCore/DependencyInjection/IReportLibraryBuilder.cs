namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using IATec.Shared.Net.Report.Abstractions.Interfaces;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Fluent builder to configure the report library in the DI container.
/// </summary>
public interface IReportLibraryBuilder
{
    /// <summary>Underlying service collection.</summary>
    IServiceCollection Services { get; }

    /// <summary>
    /// Registers a report definition under the given identifier. The definition
    /// is instantiated as a singleton and added to the registry at startup.
    /// </summary>
    /// <typeparam name="TDefinition">Concrete definition type.</typeparam>
    /// <param name="reportId">Report identifier.</param>
    /// <returns>The builder itself, for chaining.</returns>
    IReportLibraryBuilder AddDefinition<TDefinition>(Abstractions.Models.ReportIdentifier reportId)
        where TDefinition : class, IReportDefinition;

    /// <summary>
    /// Registers the single <see cref="IReportRenderer"/> implementation.
    /// Registering more than one makes the startup validation fail.
    /// </summary>
    /// <typeparam name="TRenderer">Concrete renderer type.</typeparam>
    /// <returns>The builder itself, for chaining.</returns>
    IReportLibraryBuilder UseRenderer<TRenderer>()
        where TRenderer : class, IReportRenderer;
    /// <summary>
    /// Registers the single <see cref="IReportRenderer"/> created by <paramref name="factory"/>. Use it when the
    /// renderer needs configuration that is not resolvable from the container (for example the QuestPDF license).
    /// </summary>
    /// <typeparam name="TRenderer">Concrete renderer type.</typeparam>
    /// <param name="factory">Factory that creates the renderer from the root service provider.</param>
    /// <returns>The builder itself, for chaining.</returns>
    IReportLibraryBuilder UseRenderer<TRenderer>(Func<IServiceProvider, TRenderer> factory)
        where TRenderer : class, IReportRenderer;
}
