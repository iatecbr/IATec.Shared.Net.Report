namespace IATec.Shared.Net.Report.Abstractions.Interfaces;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Generates a report from a typed request. Success produces the content
/// (bytes or stream receipt) and handleable failures are reported via
/// <see cref="Result{TValue}"/> with typed pipeline errors.
/// </summary>
public interface IReportGenerator
{
    /// <summary>Generates the report described by the request.</summary>
    /// <typeparam name="TData">Type of the report data.</typeparam>
    /// <param name="request">Generation request.</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>Success with the generated content, or failure with the pipeline errors.</returns>
    ValueTask<Result<ReportContent>> GenerateAsync<TData>(
        ReportRequest<TData> request,
        CancellationToken cancellationToken = default)
        where TData : notnull;
}
