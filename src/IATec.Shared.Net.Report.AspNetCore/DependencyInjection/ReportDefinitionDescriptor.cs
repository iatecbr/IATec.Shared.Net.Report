namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;

using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Resolvable descriptor of a definition: identifier, type and a factory that
/// resolves the instance from the container.
/// </summary>
/// <param name="ReportId">Report identifier.</param>
/// <param name="DefinitionType">Concrete definition type.</param>
/// <param name="Resolve">Factory that resolves the definition instance.</param>
internal sealed record ReportDefinitionDescriptor(
    ReportIdentifier ReportId,
    Type DefinitionType,
    Func<IReportDefinition> Resolve);
