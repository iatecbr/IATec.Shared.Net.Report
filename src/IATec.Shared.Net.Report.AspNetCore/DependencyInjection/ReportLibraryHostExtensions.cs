namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using FluentResults;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extensions to trigger the startup validation of the report library.
/// </summary>
public static class ReportLibraryHostExtensions
{
    /// <summary>
    /// Runs the startup validation (renderer, cultures, asset policy) and
    /// applies the definitions to the registry. Must be called once during
    /// application startup, before accepting requests.
    /// </summary>
    /// <param name="services">Root service provider of the application.</param>
    /// <returns>Ok if the configuration is valid; otherwise, a failure with the errors.</returns>
    public static Result ValidateIATecReports(this IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return services.GetRequiredService<ReportStartupValidator>().Validate();
    }
}
