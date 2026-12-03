namespace IATec.Shared.Net.Report.Abstractions.Interfaces;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// Concurrent registry of report definitions. Operations report handleable
/// success/failure via <see cref="Result"/>/<see cref="Result{TValue}"/>.
/// </summary>
public interface IReportRegistry
{
    /// <summary>Registers a definition under the given identifier.</summary>
    /// <typeparam name="TData">Data type of the definition.</typeparam>
    /// <param name="id">Report identifier.</param>
    /// <param name="definition">Definition to register.</param>
    /// <returns>Success, or failure with a registry error (e.g. conflict).</returns>
    Result Register<TData>(ReportIdentifier id, IReportDefinition<TData> definition)
        where TData : notnull;

    /// <summary>
    /// Registers a definition whose data type is only known at run time, using
    /// <see cref="IReportDefinition.DataType"/>. Prefer the generic overload when the data type is known at compile time.
    /// </summary>
    /// <param name="id">Report identifier.</param>
    /// <param name="definition">Definition to register.</param>
    /// <returns>Success, or failure with a registry error (e.g. conflict).</returns>
    Result Register(ReportIdentifier id, IReportDefinition definition);
    /// <summary>Resolves the definition registered for the identifier and data type.</summary>
    /// <param name="id">Report identifier.</param>
    /// <param name="suppliedDataType">Data type supplied by the request.</param>
    /// <returns>Success with the definition, or failure (not found / type mismatch).</returns>
    Result<IReportDefinition> Resolve(ReportIdentifier id, Type suppliedDataType);

    /// <summary>Removes the definition registered under the identifier.</summary>
    /// <param name="id">Report identifier.</param>
    /// <returns>Success, or failure if there is no registration.</returns>
    Result Remove(ReportIdentifier id);

    /// <summary>Replaces the definition registered under the identifier.</summary>
    /// <typeparam name="TData">Data type of the definition.</typeparam>
    /// <param name="id">Report identifier.</param>
    /// <param name="definition">New definition.</param>
    /// <returns>Success, or failure if there is no registration to replace.</returns>
    Result Replace<TData>(ReportIdentifier id, IReportDefinition<TData> definition)
        where TData : notnull;
}
