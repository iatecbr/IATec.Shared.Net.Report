namespace IATec.Shared.Net.Report.AspNetCore.DependencyInjection;
using IATec.Shared.Net.Report.Abstractions.Results;

using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Core.Assets;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

/// <summary>
/// Validates the report library configuration and applies the definitions to
/// the registry before accepting requests. Aggregates all errors found and
/// reports them via <see cref="Result"/> (without using exceptions for flow).
/// Safe to invoke both explicitly and automatically via startup hosting.
/// </summary>
/// <param name="services">Root service provider.</param>
public sealed class ReportStartupValidator(IServiceProvider services)
{
    private readonly IServiceProvider _services = services ?? throw new ArgumentNullException(nameof(services));
    private readonly Lock _syncRoot = new();
    private Result? _cachedResult;

    /// <summary>
    /// Runs the startup validation and, on success, applies the registered
    /// definitions to the <see cref="IReportRegistry"/>. Subsequent calls return
    /// the idempotent validation result without re-registering definitions.
    /// </summary>
    /// <returns>Ok if the configuration is valid; otherwise, a failure aggregating the errors.</returns>
    public Result Validate()
    {
        lock (_syncRoot)
        {
            if (_cachedResult is not null)
            {
                return _cachedResult;
            }

            var errors = new List<IError>();

            ValidateRenderer(errors);
            ValidateCultures(errors);
            ValidateAssetPolicy(errors);

            if (errors.Count > 0)
            {
                _cachedResult = Result.Fail(errors);
                return _cachedResult;
            }

            ApplyDefinitions(errors);

            _cachedResult = errors.Count > 0 ? Result.Fail(errors) : Result.Ok();
            return _cachedResult;
        }
    }

    private void ValidateRenderer(List<IError> errors)
    {
        List<IReportRenderer> renderers;
        try
        {
            renderers = _services.GetServices<IReportRenderer>().ToList();
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            // A renderer factory rejected its configuration (for example an invalid QuestPDF license).
            errors.Add(new ReportError(
                PipelineStage.Validation,
                ReportErrorCodes.StartupRendererFailed,
                $"Renderer: the renderer could not be created: {ex.Message}"));
            return;
        }
        if (renderers.Count == 0)
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupRendererMissing, "Renderer: no IReportRenderer implementation was registered. Use UseRenderer<T>()."));
        }
        else if (renderers.Count > 1)
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupRendererMultiple, $"Renderer: {renderers.Count} IReportRenderer implementations were registered; exactly one is allowed."));
        }
    }
    private void ValidateCultures(List<IError> errors)
    {
        var options = _services.GetRequiredService<IOptions<ReportLibraryOptions>>().Value;
        var supportedNames = new HashSet<string>(
            options.SupportedCultures.Select(c => c.Name),
            StringComparer.Ordinal);

        if (options.SupportedCultures.Count == 0)
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupCulturesEmpty, "SupportedCultures: at least one supported culture must be configured."));
        }

        if (options.DefaultCulture is null)
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupDefaultCultureMissing, "DefaultCulture: the default culture is required."));
        }
        else if (supportedNames.Count > 0 && !supportedNames.Contains(options.DefaultCulture.Name))
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupDefaultCultureNotSupported, $"DefaultCulture: '{options.DefaultCulture.Name}' must be included in SupportedCultures."));
        }

        if (options.FallbackCulture is null)
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupFallbackCultureMissing, "FallbackCulture: the fallback culture is required."));
        }
        else if (supportedNames.Count > 0 && !supportedNames.Contains(options.FallbackCulture.Name))
        {
            errors.Add(new ReportError(PipelineStage.Validation, ReportErrorCodes.StartupFallbackCultureNotSupported, $"FallbackCulture: '{options.FallbackCulture.Name}' must be included in SupportedCultures."));
        }
    }

    private void ValidateAssetPolicy(List<IError> errors)
    {
        var options = _services.GetRequiredService<IOptions<ReportLibraryOptions>>().Value;
        var policyResult = AssetPolicyValidator.Validate(options.AssetPolicy);
        if (policyResult.IsFailed)
        {
            errors.AddRange(policyResult.Errors);
        }
    }

    private void ApplyDefinitions(List<IError> errors)
    {
        var registry = _services.GetRequiredService<IReportRegistry>();
        var descriptors = _services.GetServices<ReportDefinitionDescriptor>();

        foreach (var descriptor in descriptors)
        {
            var definition = descriptor.Resolve();
            var registration = registry.Register(descriptor.ReportId, definition);
            if (registration.IsFailed)
            {
                errors.AddRange(registration.Errors);
            }
        }
    }
}
