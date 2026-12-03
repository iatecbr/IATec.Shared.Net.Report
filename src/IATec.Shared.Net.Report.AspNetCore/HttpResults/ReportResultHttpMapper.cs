namespace IATec.Shared.Net.Report.AspNetCore.HttpResults;

using System.Globalization;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Requests;
using IATec.Shared.Net.Report.Abstractions.Results;
using Microsoft.AspNetCore.Http;

/// <summary>
/// Maps report generation results to ASP.NET Core HTTP responses, applying
/// status codes, <c>application/pdf</c> media type and safe
/// <c>Content-Disposition</c> headers on success, Problem Details with stable
/// codes on pre-response failures, and connection abort on mid-stream failures.
/// </summary>
public static class ReportResultHttpMapper
{
    private const string PdfMediaType = ReportDefaults.PdfMediaType;

    /// <summary>
    /// Converts a Byte_Output generation result into an <see cref="IResult"/>.
    /// </summary>
    /// <param name="result">Pipeline result.</param>
    /// <returns>The corresponding HTTP result.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="result"/> is <c>null</c>.</exception>
    public static IResult ToHttpResult(Result<ReportContent> result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return result.IsSuccess
            ? ToSuccessResult(result.Value)
            : ToFailureResult(result.Errors);
    }

    /// <summary>
    /// Executes a Stream_Output report request directly against
    /// <see cref="HttpResponse.Body"/> while propagating
    /// <see cref="HttpContext.RequestAborted"/>. Failures before the response
    /// starts return Problem Details; failures after <see cref="HttpResponse.HasStarted"/>
    /// abort the response without signaling completion.
    /// </summary>
    /// <typeparam name="TData">Type of the report request data.</typeparam>
    /// <param name="generator">Report generator pipeline.</param>
    /// <param name="httpContext">Current HTTP context.</param>
    /// <param name="reportId">Registered report identifier.</param>
    /// <param name="data">Report input data.</param>
    /// <param name="culture">Optional localization culture.</param>
    /// <param name="options">Render options.</param>
    /// <returns>An <see cref="IResult"/> representing the streaming outcome or pre-response error.</returns>
    /// <exception cref="ArgumentNullException">Thrown when a required argument is <c>null</c>.</exception>
    public static async Task<IResult> StreamAsync<TData>(
        IReportGenerator generator,
        HttpContext httpContext,
        ReportIdentifier reportId,
        TData data,
        CultureInfo? culture,
        ReportRenderOptions options)
        where TData : notnull
    {
        ArgumentNullException.ThrowIfNull(generator);
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(options);

        var request = new ReportRequest<TData>(
            reportId,
            data,
            culture,
            new ReportOutputStreamWriter(httpContext.Response.Body),
            options);

        httpContext.Response.ContentType = PdfMediaType;

        var result = await generator.GenerateAsync(request, httpContext.RequestAborted).ConfigureAwait(false);

        if (result.IsSuccess)
        {
            return Results.Empty;
        }

        if (!httpContext.Response.HasStarted)
        {
            httpContext.Response.Clear();
            return ToFailureResult(result.Errors);
        }

        // Failure occurred after response bytes were already sent: abort without signaling success.
        httpContext.Abort();
        return Results.Empty;
    }

    private static IResult ToSuccessResult(ReportContent content)
    {
        if (content is not ReportContentBytes bytes)
        {
            // Stream_Output does not produce bytes to return via this mapper.
            return Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "The success result does not contain bytes for the response.",
                extensions: new Dictionary<string, object?> { ["code"] = "report.no_bytes" });
        }

        var fileName = SanitizeFileName(content.FileName);
        return Results.File(bytes.Value.ToArray(), PdfMediaType, fileName);
    }

    private static IResult ToFailureResult(IReadOnlyList<IError> errors)
    {
        var first = errors.OfType<ReportError>().FirstOrDefault();
        var stage = first?.Stage ?? PipelineStage.Validation;
        var classification = Classify(stage, first?.Code);
        var detail = first?.Message ?? (errors.Count > 0 ? errors[0].Message : null);

        return Results.Problem(
            statusCode: classification.Status,
            title: classification.Title,
            detail: detail,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = first?.Code,
                ["stage"] = stage.ToString(),
                ["errors"] = errors.Select(ToErrorView).ToArray(),
            });
    }

    private static ErrorView ToErrorView(IError error) => error is ReportError reportError
        ? new ErrorView(reportError.Code, reportError.Message, reportError.Stage.ToString())
        : new ErrorView(null, error.Message, null);

    private sealed record ErrorView(string? Code, string Message, string? Stage);

    private sealed record Classification(int Status, string Title);
    private static Classification Classify(PipelineStage stage, string? code) => stage switch
    {
        PipelineStage.Validation => new(StatusCodes.Status400BadRequest, "The report request is invalid."),
        PipelineStage.Definition => ClassifyDefinition(code),
        PipelineStage.Localization => new(StatusCodes.Status422UnprocessableEntity, "Report localization failed."),
        PipelineStage.Assets => ClassifyAsset(code),
        PipelineStage.Rendering => ClassifyRendering(code),
        _ => new(StatusCodes.Status500InternalServerError, "Failed to generate the report."),
    };
    private static Classification ClassifyDefinition(string? code) => code switch
    {
        ReportErrorCodes.DefinitionNotFound => new(StatusCodes.Status404NotFound, "Report definition not found."),
        ReportErrorCodes.DefinitionDataTypeMismatch => new(StatusCodes.Status400BadRequest, "Report data type does not match definition."),
        ReportErrorCodes.DefinitionFailed => new(StatusCodes.Status500InternalServerError, "Report definition failed to create the document."),
        _ when IsDocumentStructureError(code) => new(StatusCodes.Status400BadRequest, "The report document is invalid."),
        _ => new(StatusCodes.Status500InternalServerError, "Report definition error."),
    };
    private static Classification ClassifyAsset(string? code) => code switch
    {
        ReportErrorCodes.AssetTimeout => new(StatusCodes.Status504GatewayTimeout, "A report asset could not be retrieved in time."),
        ReportErrorCodes.AssetRemoteDownloadFailed or ReportErrorCodes.AssetRemoteHttpError =>
            new(StatusCodes.Status502BadGateway, "A report asset could not be retrieved."),
        ReportErrorCodes.AssetReadFailed => new(StatusCodes.Status500InternalServerError, "A report asset could not be read."),
        _ => new(StatusCodes.Status422UnprocessableEntity, "A report asset was rejected."),
    };
    private static Classification ClassifyRendering(string? code) => code switch
    {
        ReportErrorCodes.RenderingLayoutNotFound or ReportErrorCodes.RenderingThemeNotFound =>
            new(StatusCodes.Status400BadRequest, "The requested layout or theme is not available."),
        _ => new(StatusCodes.Status500InternalServerError, "Report rendering failed."),
    };
    private static bool IsDocumentStructureError(string? code) =>
        code is not null
        && (code.StartsWith("table.", StringComparison.Ordinal) || code.StartsWith("image.", StringComparison.Ordinal));
    /// <summary>Sanitizes a file name for safe inclusion in a <c>Content-Disposition</c> header.</summary>
    /// <param name="fileName">Proposed file name.</param>
    /// <returns>A sanitized file name free of CR/LF, control characters, quotes and path separators.</returns>
    public static string SanitizeFileName(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return "report.pdf";
        }

        // Remove CR/LF and other control characters to prevent HTTP header injection.
        var cleaned = new string(fileName.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (cleaned.Length == 0)
        {
            return "report.pdf";
        }

        // Remove path characters, quotes and semicolons; keep a simple safe file name.
        foreach (var invalid in new[] { '/', '\\', '"', ';' })
        {
            cleaned = cleaned.Replace(invalid, '_');
        }

        return cleaned;
    }
}
