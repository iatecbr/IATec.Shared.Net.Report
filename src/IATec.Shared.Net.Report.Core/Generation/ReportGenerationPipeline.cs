namespace IATec.Shared.Net.Report.Core.Generation;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.Core.Logging;
using IATec.Shared.Net.Report.Core.Validation;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// Linear report generation pipeline executing the five invariant stages in order:
/// Validation, Definition, Localization, Assets and Rendering.
/// Short-circuits on the first failed stage and honors cooperative cancellation.
/// </summary>
/// <param name="registry">Report definition registry.</param>
/// <param name="localization">Localization service.</param>
/// <param name="assetProvider">Controlled asset provider.</param>
/// <param name="renderer">Renderer implementation.</param>
/// <param name="timeProvider">Clock used to stamp generated file names; defaults to <see cref="TimeProvider.System"/>.</param>
/// <param name="logger">Optional logger. Failures returned to callers are sanitized, so details are logged here.</param>
public sealed class ReportGenerationPipeline(
    IReportRegistry registry,
    ILocalizationService localization,
    IAssetProvider assetProvider,
    IReportRenderer renderer,
    TimeProvider? timeProvider = null,
    ILogger<ReportGenerationPipeline>? logger = null) : IReportGenerator
{
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;
    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;
    private readonly IReportRegistry _registry = registry ?? throw new ArgumentNullException(nameof(registry));
    private readonly ILocalizationService _localization = localization ?? throw new ArgumentNullException(nameof(localization));
    private readonly IAssetProvider _assetProvider = assetProvider ?? throw new ArgumentNullException(nameof(assetProvider));
    private readonly IReportRenderer _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));

    /// <inheritdoc />
    public async ValueTask<Result<ReportContent>> GenerateAsync<TData>(
        ReportRequest<TData> request,
        CancellationToken cancellationToken = default)
        where TData : notnull
    {
        ArgumentNullException.ThrowIfNull(request);
        var result = await GenerateCoreAsync(request, cancellationToken).ConfigureAwait(false);
        if (result.IsFailed && result.Errors.OfType<ReportError>().FirstOrDefault() is { } error)
        {
            CoreLog.StageFailed(_logger, request.ReportId.Value ?? string.Empty, error.Stage.ToString(), error.Code);
        }
        return result;
    }
    private async ValueTask<Result<ReportContent>> GenerateCoreAsync<TData>(
        ReportRequest<TData> request,
        CancellationToken cancellationToken)
        where TData : notnull
    {

        cancellationToken.ThrowIfCancellationRequested();

        // Stage 1: Validation
        var validation = RequestValidator.Validate(request);
        if (validation.IsFailed)
        {
            return validation.ToResult<ReportContent>();
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Stage 2: Definition Resolution
        var definitionResult = _registry.Resolve(request.ReportId, typeof(TData));
        if (definitionResult.IsFailed)
        {
            return definitionResult.ToResult<ReportContent>();
        }

        var definition = (IReportDefinition<TData>)definitionResult.Value;
        ReportDocument document;
        try
        {
            document = definition.Create(request.Data);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            CoreLog.DefinitionFailed(_logger, ex, request.ReportId.Value);
            return Result.Fail<ReportContent>(new ReportError(
                PipelineStage.Definition,
                ReportErrorCodes.DefinitionFailed,
                $"Report definition '{request.ReportId.Value}' failed to create document.",
                new Dictionary<string, string> { ["reportId"] = request.ReportId.Value }));
        }

        cancellationToken.ThrowIfCancellationRequested();

        // Fail fast on a structurally invalid document, before any localization or asset work.
        var layoutError = DocumentStructureValidator.ValidateLayout(document);
        if (layoutError is not null)
        {
            return Result.Fail<ReportContent>(layoutError);
        }
        // Discover localization keys and asset identifiers referenced by the body
        // in addition to any sets explicitly declared on ReportDocument.
        var localizationKeys = ReportDocumentResolver.CollectLocalizationKeys(document);
        var assetIdentifiers = ReportDocumentResolver.CollectAssetIdentifiers(document);
        // Stage 3: Localization
        var localizationResult = await _localization.ResolveAsync(
            localizationKeys,
            request.Culture,
            cancellationToken).ConfigureAwait(false);
        if (localizationResult.IsFailed)
        {
            return localizationResult.ToResult<ReportContent>();
        }
        var localizedValues = localizationResult.Value;
        cancellationToken.ThrowIfCancellationRequested();
        // Stage 4: Assets (deterministic ordinal order)
        var assetResults = new Dictionary<AssetIdentifier, AssetContent>();
        foreach (var assetId in assetIdentifiers.OrderBy(a => a.Value, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var assetResult = await _assetProvider.GetAsync(assetId, cancellationToken).ConfigureAwait(false);
            if (assetResult.IsFailed)
            {
                return assetResult.ToResult<ReportContent>();
            }
            assetResults[assetId] = assetResult.Value;
        }
        cancellationToken.ThrowIfCancellationRequested();
        // Assets are loaded: check that each image asset can be rendered with the requested fit.
        var assetError = DocumentStructureValidator.ValidateImageAssets(document, assetResults);
        if (assetError is not null)
        {
            return Result.Fail<ReportContent>(assetError);
        }
        // Stage 5: Rendering
        var resolvedDocument = ReportDocumentResolver.Resolve(document, localizedValues, assetResults, request.Options);
        var fileName = GenerateFileName(request.ReportId);
        // Disposing the output never closes a caller-owned stream.
        using var output = ReportOutput.Create(request.Output);
        var renderResult = await _renderer.RenderAsync(resolvedDocument, output.Stream, cancellationToken)
            .ConfigureAwait(false);
        if (renderResult.IsFailed)
        {
            return renderResult.ToResult<ReportContent>();
        }
        return Result.Ok(output.CreateContent(fileName, renderResult.Value));
    }
    private string GenerateFileName(ReportIdentifier reportId)
    {
        var safeName = string.Join("_", reportId.Value.Split(Path.GetInvalidFileNameChars()));
        return $"{safeName}_{_timeProvider.GetUtcNow():yyyyMMdd_HHmmss}.pdf";
    }
}
