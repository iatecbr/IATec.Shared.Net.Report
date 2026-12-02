namespace IATec.Shared.Net.Report.Core.Validation;

using System.Collections.Immutable;
using System.Globalization;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Deterministic validation of report requests. Returns <see cref="Result"/>:
/// ok when valid, or a failure aggregating all detected errors in canonical order
/// as <see cref="ReportError"/> instances of <see cref="PipelineStage.Validation"/>.
/// </summary>
public static class RequestValidator
{
    /// <summary>Validates the request and returns the aggregated result.</summary>
    /// <typeparam name="TData">Type of the request data.</typeparam>
    /// <param name="request">Request to validate.</param>
    /// <returns>Ok if valid; otherwise, a failure containing canonically ordered validation errors.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is <c>null</c>.</exception>
    public static Result Validate<TData>(ReportRequest<TData> request)
        where TData : notnull
    {
        ArgumentNullException.ThrowIfNull(request);

        var errors = ImmutableArray.CreateBuilder<ReportError>();

        ValidateIdentifier(request.ReportId, errors);
        ValidateData(request.Data, errors);
        ValidateCulture(request.Culture, errors);
        ValidateOutput(request.Output, errors);
        ValidateOptions(request.Options, errors);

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

    private static void ValidateIdentifier(ReportIdentifier reportId, ImmutableArray<ReportError>.Builder errors)
    {
        if (string.IsNullOrEmpty(reportId.Value))
        {
            errors.Add(ReportError.Validation("ReportId", "reportid.required", "Report identifier is required."));
        }
        else if (reportId.Value.Length > 128)
        {
            errors.Add(ReportError.Validation("ReportId", "reportid.length", "Report identifier cannot exceed 128 characters."));
        }
    }

    private static void ValidateData<TData>(TData data, ImmutableArray<ReportError>.Builder errors)
        where TData : notnull
    {
        if (data is null)
        {
            errors.Add(ReportError.Validation("Data", "data.required", "Report data is required."));
        }
    }

    private static void ValidateCulture(CultureInfo? culture, ImmutableArray<ReportError>.Builder errors)
    {
        if (culture is not null && string.IsNullOrEmpty(culture.Name))
        {
            errors.Add(ReportError.Validation("Culture", "culture.invalid", "Invalid culture specified."));
        }
    }

    private static void ValidateOutput(ReportOutputTarget output, ImmutableArray<ReportError>.Builder errors)
    {
        if (output is null)
        {
            errors.Add(ReportError.Validation("Output", "output.required", "Report output target is required."));
            return;
        }

        if (output is ReportOutputStreamWriter stream)
        {
            if (stream.Destination is null)
            {
                errors.Add(ReportError.Validation("Output.Stream.Destination", "stream.null", "Stream destination cannot be null."));
            }
            else if (!stream.Destination.CanWrite)
            {
                errors.Add(ReportError.Validation("Output.Stream.Destination", "stream.not_writable", "Stream must be writable."));
            }
        }
        else if (output is not ReportOutputBytes)
        {
            errors.Add(ReportError.Validation("Output", ReportErrorCodes.OutputUnsupported, "Unsupported output target type."));
        }
    }

    private static void ValidateOptions(ReportRenderOptions options, ImmutableArray<ReportError>.Builder errors)
    {
        if (options is null)
        {
            errors.Add(ReportError.Validation("Options", "options.required", "Render options are required."));
            return;
        }

        if (string.IsNullOrEmpty(options.Layout.Value))
        {
            errors.Add(ReportError.Validation("Options.Layout", "layout.required", "Layout identifier is required."));
        }

        if (string.IsNullOrEmpty(options.Theme.Value))
        {
            errors.Add(ReportError.Validation("Options.Theme", "theme.required", "Theme identifier is required."));
        }

        if (!Enum.IsDefined(options.PageSize))
        {
            errors.Add(ReportError.Validation("Options.PageSize", "page_size.invalid", "Page size is not supported."));
        }
        else if (options.PageSize == PageSize.Custom)
        {
            ValidateCustomPageSize(options.CustomPageSize, errors);
        }
        else if (options.CustomPageSize.HasValue)
        {
            errors.Add(ReportError.Validation(
                "Options.CustomPageSize",
                "page_size.custom_dimensions_unexpected",
                "CustomPageSize can only be supplied when PageSize is PageSize.Custom."));
        }

        if (!Enum.IsDefined(options.Orientation))
        {
            errors.Add(ReportError.Validation("Options.Orientation", "page_orientation.invalid", "Page orientation is not supported."));
        }
    }

    private static void ValidateCustomPageSize(CustomPageSize? customPageSize, ImmutableArray<ReportError>.Builder errors)
    {
        if (!customPageSize.HasValue)
        {
            errors.Add(ReportError.Validation(
                "Options.CustomPageSize",
                "page_size.custom_dimensions_required",
                "Custom page size requires explicit positive dimensions in Options.CustomPageSize."));
            return;
        }

        var size = customPageSize.Value;
        if (!double.IsFinite(size.Width) || size.Width <= 0 || !double.IsFinite(size.Height) || size.Height <= 0)
        {
            errors.Add(ReportError.Validation(
                "Options.CustomPageSize",
                "page_size.custom_dimensions_invalid",
                "Custom page width and height must be finite numbers greater than zero."));
        }

        if (!Enum.IsDefined(size.Unit) || size.Unit == SizeUnit.Percent)
        {
            errors.Add(ReportError.Validation(
                "Options.CustomPageSize.Unit",
                "page_size.custom_unit_unsupported",
                "Custom page size requires a physical unit (Point, Centimeter, Millimeter or Inch)."));
        }
    }
}
