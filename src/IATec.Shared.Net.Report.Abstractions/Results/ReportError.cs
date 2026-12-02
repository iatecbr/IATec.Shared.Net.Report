namespace IATec.Shared.Net.Report.Abstractions.Results;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;

/// <summary>
/// FluentResults <see cref="Error"/> that represents a handleable failure of
/// report generation. Carries the pipeline stage, a stable code (contract) and
/// safe metadata. It is not an exception: handleable error flows use
/// <see cref="Result"/>/<see cref="Result{TValue}"/> instead of throw.
/// </summary>
public sealed class ReportError : Error
{
    private const string FieldMetadataKey = "field";
    /// <summary>Pipeline stage where the failure occurred.</summary>
    public PipelineStage Stage { get; }

    /// <summary>Stable error code (part of the public contract).</summary>
    public string Code { get; }

    /// <summary>Creates a report error with stage, code and message.</summary>
    /// <param name="stage">Pipeline stage.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="message">Human-readable message.</param>
    public ReportError(PipelineStage stage, string code, string message)
        : base(message)
    {
        Stage = stage;
        Code = code;
        WithMetadata("stage", stage.ToString());
        WithMetadata("code", code);
    }

    /// <summary>Creates a report error with stage, code, message and details.</summary>
    /// <param name="stage">Pipeline stage.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="message">Human-readable message.</param>
    /// <param name="details">Additional safe metadata (contract keys).</param>
    public ReportError(PipelineStage stage, string code, string message, IReadOnlyDictionary<string, string> details)
        : this(stage, code, message)
    {
        ArgumentNullException.ThrowIfNull(details);
        foreach (var pair in details)
        {
            WithMetadata(pair.Key, pair.Value);
        }
    }
    /// <summary>Logical path of the field that failed validation, or <c>null</c> when the error is not field-specific.</summary>
    public string? FieldPath =>
        Metadata.TryGetValue(FieldMetadataKey, out var value) ? value as string : null;
    /// <summary>Creates a field-specific error (validation of a request, option or value object).</summary>
    /// <param name="stage">Pipeline stage that reports the error.</param>
    /// <param name="fieldPath">Logical path of the invalid field.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="message">Human-readable message.</param>
    /// <returns>The error, carrying the field path in its metadata.</returns>
    public static ReportError ForField(PipelineStage stage, string fieldPath, string code, string message) =>
        new(stage, code, message, new Dictionary<string, string> { [FieldMetadataKey] = fieldPath });
    /// <summary>Creates a <see cref="PipelineStage.Validation"/> error for a field.</summary>
    /// <param name="fieldPath">Logical path of the invalid field.</param>
    /// <param name="code">Stable error code.</param>
    /// <param name="message">Human-readable message.</param>
    /// <returns>The error, carrying the field path in its metadata.</returns>
    public static ReportError Validation(string fieldPath, string code, string message) =>
        ForField(PipelineStage.Validation, fieldPath, code, message);
}
