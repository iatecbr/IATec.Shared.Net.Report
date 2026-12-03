namespace IATec.Shared.Net.Report.Core.Assets;

using System.Collections.Immutable;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Validates <see cref="AssetPolicyOptions"/> against security and resource limits.
/// </summary>
public static class AssetPolicyValidator
{
    /// <summary>Hard upper limit (10 MiB) for any single asset.</summary>
    public const long AbsoluteMaxAssetBytes = 10L * 1024 * 1024;

    /// <summary>Validates an asset policy and returns all violations in canonical order.</summary>
    /// <param name="options">Asset policy options to validate.</param>
    /// <returns>Ok when the policy is valid; otherwise, a failure aggregating ordered policy errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <c>null</c>.</exception>
    public static Result Validate(AssetPolicyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var errors = ImmutableArray.CreateBuilder<ReportError>();

        if (options.LocalRoots.Count == 0 && !options.Remote.Enabled)
        {
            errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets", ReportErrorCodes.AssetPolicyNoSource, "At least one local root or remote assets must be enabled."));
        }

        if (options.AllowedFormats.Count == 0)
        {
            errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets.AllowedFormats", ReportErrorCodes.AssetPolicyNoFormats, "At least one asset format must be allowed."));
        }

        if (options.MaxAssetBytes < 1 || options.MaxAssetBytes > AbsoluteMaxAssetBytes)
        {
            errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets.MaxAssetBytes", ReportErrorCodes.AssetPolicyMaxSize, "Max asset size must be between 1 byte and 10 MiB."));
        }

        if (options.Remote.Enabled)
        {
            if (options.Remote.AllowedSchemes.Count == 0)
            {
                errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets.Remote.AllowedSchemes", ReportErrorCodes.AssetPolicyRemoteNoSchemes, "At least one scheme must be allowed for remote assets."));
            }

            if (options.Remote.AllowedHosts.Count == 0)
            {
                errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets.Remote.AllowedHosts", ReportErrorCodes.AssetPolicyRemoteNoHosts, "At least one host must be allowed for remote assets."));
            }

            if (options.Remote.Timeout < TimeSpan.FromSeconds(1) || options.Remote.Timeout > TimeSpan.FromSeconds(120))
            {
                errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets.Remote.Timeout", ReportErrorCodes.AssetPolicyRemoteTimeout, "Remote timeout must be between 1 and 120 seconds."));
            }

            if (options.Remote.MaxDownloadBytes < 1)
            {
                errors.Add(ReportError.ForField(PipelineStage.Assets, "Assets.Remote.MaxDownloadBytes", ReportErrorCodes.AssetPolicyRemoteMaxSize, "Remote max download size must be at least 1 byte."));
            }
        }

        if (errors.Count == 0)
        {
            return Result.Ok();
        }

        var ordered = errors
            .OrderBy(e => e.FieldPath, StringComparer.Ordinal)
            .ThenBy(e => e.Code, StringComparer.Ordinal)
            .ThenBy(e => e.Message, StringComparer.Ordinal)
            .Select(e => (IError)e);
        return Result.Fail(ordered);
    }
}
