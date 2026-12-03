namespace IATec.Shared.Net.Report.Core.Registry;

using System.Collections.Concurrent;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Concurrent registry of report definitions with immutable snapshots and atomic
/// ordinal-keyed operations. Handleable failures are returned as <see cref="Result"/>.
/// </summary>
public sealed class ReportRegistry : IReportRegistry
{
    private readonly ConcurrentDictionary<string, RegistryEntry> _entries = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public Result Register<TData>(ReportIdentifier id, IReportDefinition<TData> definition)
        where TData : notnull
    {
        ArgumentNullException.ThrowIfNull(definition);
        return RegisterCore(id, typeof(TData), definition);
    }
    /// <inheritdoc />
    public Result Register(ReportIdentifier id, IReportDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return RegisterCore(id, definition.DataType, definition);
    }
    private Result RegisterCore(ReportIdentifier id, Type dataType, IReportDefinition definition)
    {
        var invalid = ValidateIdentifier(id);
        if (invalid is not null)
        {
            return Result.Fail(invalid);
        }
        var key = id.Value;
        if (!_entries.TryAdd(key, new RegistryEntry(dataType, definition)))
        {
            return Result.Fail(new ReportError(
                PipelineStage.Definition,
                ReportErrorCodes.RegistryConflict,
                $"A report definition is already registered for '{key}'.",
                new Dictionary<string, string> { ["reportId"] = key }));
        }
        return Result.Ok();
    }
    /// <inheritdoc />
    public Result<IReportDefinition> Resolve(ReportIdentifier id, Type suppliedDataType)
    {
        ArgumentNullException.ThrowIfNull(suppliedDataType);

        var invalid = ValidateIdentifier(id);
        if (invalid is not null)
        {
            return Result.Fail<IReportDefinition>(invalid);
        }

        var key = id.Value;

        if (!_entries.TryGetValue(key, out var entry))
        {
            return Result.Fail<IReportDefinition>(new ReportError(
                PipelineStage.Definition,
                ReportErrorCodes.DefinitionNotFound,
                $"Report definition '{key}' not found.",
                new Dictionary<string, string> { ["reportId"] = key }));
        }

        if (entry.DataType != suppliedDataType)
        {
            return Result.Fail<IReportDefinition>(new ReportError(
                PipelineStage.Definition,
                ReportErrorCodes.DefinitionDataTypeMismatch,
                $"Report definition '{key}' expects data type '{entry.DataType.Name}' but received '{suppliedDataType.Name}'.",
                new Dictionary<string, string>
                {
                    ["reportId"] = key,
                    ["expectedType"] = entry.DataType.Name,
                    ["actualType"] = suppliedDataType.Name,
                }));
        }

        return Result.Ok(entry.Definition);
    }

    /// <inheritdoc />
    public Result Remove(ReportIdentifier id)
    {
        var invalid = ValidateIdentifier(id);
        if (invalid is not null)
        {
            return Result.Fail(invalid);
        }

        var key = id.Value;

        if (!_entries.TryRemove(key, out _))
        {
            return Result.Fail(new ReportError(
                PipelineStage.Definition,
                ReportErrorCodes.DefinitionNotFound,
                $"Report definition '{key}' not found.",
                new Dictionary<string, string> { ["reportId"] = key }));
        }

        return Result.Ok();
    }

    /// <inheritdoc />
    public Result Replace<TData>(ReportIdentifier id, IReportDefinition<TData> definition)
        where TData : notnull
    {
        ArgumentNullException.ThrowIfNull(definition);

        var invalid = ValidateIdentifier(id);
        if (invalid is not null)
        {
            return Result.Fail(invalid);
        }

        var key = id.Value;
        var newEntry = new RegistryEntry(typeof(TData), definition);

        while (true)
        {
            if (!_entries.TryGetValue(key, out var existing))
            {
                return Result.Fail(new ReportError(
                    PipelineStage.Definition,
                    ReportErrorCodes.DefinitionNotFound,
                    $"Report definition '{key}' not found.",
                    new Dictionary<string, string> { ["reportId"] = key }));
            }

            if (_entries.TryUpdate(key, newEntry, existing))
            {
                return Result.Ok();
            }
        }
    }

    private static ReportError? ValidateIdentifier(ReportIdentifier id)
    {
        if (string.IsNullOrEmpty(id.Value))
        {
            return new ReportError(PipelineStage.Validation, "identifier.required", "Report identifier is required.");
        }

        if (id.Value.Length > 128)
        {
            return new ReportError(PipelineStage.Validation, "identifier.length", "Report identifier must be between 1 and 128 characters.");
        }

        return null;
    }

    private sealed record RegistryEntry(Type DataType, IReportDefinition Definition);
}
