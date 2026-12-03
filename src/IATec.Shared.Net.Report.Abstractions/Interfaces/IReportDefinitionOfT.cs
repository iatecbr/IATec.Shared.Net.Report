namespace IATec.Shared.Net.Report.Abstractions.Interfaces;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Strongly typed report definition for a specific data type.
/// </summary>
/// <typeparam name="TData">Report data type.</typeparam>
public interface IReportDefinition<in TData> : IReportDefinition
    where TData : notnull
{
    /// <summary>Creates the logical document from the typed data.</summary>
    /// <param name="data">Report data.</param>
    /// <returns>The logical report document.</returns>
    ReportDocument Create(TData data);
}
