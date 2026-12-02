namespace IATec.Shared.Net.Report.Abstractions.Requests;

using System.Globalization;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Immutable request describing everything required to generate a single report.
/// </summary>
/// <typeparam name="TData">Input model type expected by the registered <see cref="Interfaces.IReportDefinition{TData}"/>.</typeparam>
/// <param name="ReportId">Registered report identifier.</param>
/// <param name="Data">Strongly-typed input data passed to the report definition.</param>
/// <param name="Culture">Optional culture for localization; when <c>null</c>, the configured default culture is used.</param>
/// <param name="Output">Requested output target (<see cref="ReportOutputBytes"/> or <see cref="ReportOutputStreamWriter"/>).</param>
/// <param name="Options">Typed layout, theme, page and metadata rendering options.</param>
public sealed record ReportRequest<TData>(
    ReportIdentifier ReportId,
    TData Data,
    CultureInfo? Culture,
    ReportOutputTarget Output,
    ReportRenderOptions Options)
    where TData : notnull
{
    /// <summary>Creates a report request using the configured default culture.</summary>
    /// <param name="reportId">Registered report identifier.</param>
    /// <param name="data">Strongly-typed input data.</param>
    /// <param name="output">Requested output target.</param>
    /// <param name="options">Typed rendering options.</param>
    public ReportRequest(ReportIdentifier reportId, TData data, ReportOutputTarget output, ReportRenderOptions options)
        : this(reportId, data, null, output, options)
    {
    }

    /// <summary>Creates a report request using the default culture and standard A4 portrait layout/theme options.</summary>
    /// <param name="reportId">Registered report identifier.</param>
    /// <param name="data">Strongly-typed input data.</param>
    /// <param name="output">Requested output target.</param>
    public ReportRequest(ReportIdentifier reportId, TData data, ReportOutputTarget output)
        : this(reportId, data, null, output, ReportRenderOptions.Standard)
    {
    }
}
