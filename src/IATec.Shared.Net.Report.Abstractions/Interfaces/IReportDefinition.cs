namespace IATec.Shared.Net.Report.Abstractions.Interfaces;

using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Non-generic report definition: exposes the data type and creates the
/// logical document from weakly typed data.
/// </summary>
public interface IReportDefinition
{
    /// <summary>Data type expected by the definition.</summary>
    Type DataType { get; }

    /// <summary>Creates the logical document from the given data.</summary>
    /// <param name="data">Report data (must be of type <see cref="DataType"/>).</param>
    /// <returns>The logical report document.</returns>
    ReportDocument Create(object data);
}
