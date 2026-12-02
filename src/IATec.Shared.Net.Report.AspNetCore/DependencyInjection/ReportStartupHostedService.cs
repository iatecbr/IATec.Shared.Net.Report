namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using Microsoft.Extensions.Hosting;

/// <summary>
/// Automatically executes <see cref="ReportStartupValidator"/> when the ASP.NET Core
/// host starts so invalid report library configuration fails fast before accepting
/// HTTP requests.
/// </summary>
internal sealed class ReportStartupHostedService(ReportStartupValidator validator) : IHostedService
{
    private readonly ReportStartupValidator _validator = validator;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var result = _validator.Validate();
        if (result.IsFailed)
        {
            var summary = string.Join("; ", result.Errors.Select(e => e.Message));
            throw new InvalidOperationException($"IATec.Shared.Net.Report startup validation failed: {summary}");
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
