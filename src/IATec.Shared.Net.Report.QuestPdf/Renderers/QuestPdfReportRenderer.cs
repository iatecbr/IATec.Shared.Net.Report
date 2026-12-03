namespace IATec.Shared.Net.Report.QuestPdf.Renderers;
using IATec.Shared.Net.Report.Abstractions.Rendering;

using FluentResults;
using global::QuestPDF.Fluent;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;
using IATec.Shared.Net.Report.QuestPdf.Configuration;
using IATec.Shared.Net.Report.QuestPdf.Documents;
using IATec.Shared.Net.Report.QuestPdf.Themes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// QuestPDF-based report renderer. Translates a
/// <see cref="ResolvedReportDocument"/> into a QuestPDF document, writes the
/// PDF to the provided stream and returns a <see cref="RenderReceipt"/>.
/// Known QuestPDF and destination write failures are converted into sanitized
/// <see cref="Result{TValue}"/> failures without exposing QuestPDF internal
/// types or namespaces.
/// </summary>
/// <remarks>
/// Cancellation is checked before layout begins and cooperatively during the
/// asynchronous copy to the destination stream. Synchronous PDF layout inside
/// QuestPDF itself cannot be interrupted mid-call.
/// </remarks>
/// <param name="themeRegistry">Theme registry; if null, uses the built-in default registry.</param>
/// <param name="logger">Optional logger for details that are not exposed in returned errors.</param>
public sealed class QuestPdfReportRenderer(
    ThemeRegistry? themeRegistry = null,
    ILogger<QuestPdfReportRenderer>? logger = null) : IReportRenderer
{
    /// <summary>Identifier of the built-in shared report layout ("standard").</summary>
    public const string StandardLayoutId = ReportDefaults.StandardLayoutId;

    private readonly ThemeRegistry _themeRegistry = themeRegistry ?? new ThemeRegistry();
    private readonly ILogger _logger = (ILogger?)logger ?? NullLogger.Instance;
    /// <summary>
    /// Creates a renderer and configures the QuestPDF license from <paramref name="options"/>, so a renderer can
    /// never exist without an explicit license choice.
    /// </summary>
    /// <param name="options">Adapter options; the license kind is required.</param>
    /// <param name="themeRegistry">Theme registry; if null, uses the built-in default registry.</param>
    /// <param name="logger">Optional logger for details that are not exposed in returned errors.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <c>null</c>.</exception>
    /// <exception cref="InvalidOperationException">Thrown when the license is missing, unsupported or conflicts with the license already configured.</exception>
    public QuestPdfReportRenderer(
        QuestPdfRendererOptions options,
        ThemeRegistry? themeRegistry = null,
        ILogger<QuestPdfReportRenderer>? logger = null)
        : this(themeRegistry, logger)
    {
        var error = QuestPdfLicenseValidator.Configure(options);
        if (error is not null)
        {
            throw new InvalidOperationException($"QuestPDF: {error.Code} - {error.Message}");
        }
    }

    /// <inheritdoc />
    public async ValueTask<Result<RenderReceipt>> RenderAsync(
        ResolvedReportDocument document,
        Stream destination,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(destination);

        cancellationToken.ThrowIfCancellationRequested();

        if (!string.Equals(document.Options.Layout.Value, StandardLayoutId, StringComparison.Ordinal))
        {
            return Result.Fail<RenderReceipt>(new ReportError(
                PipelineStage.Rendering,
                ReportErrorCodes.RenderingLayoutNotFound,
                $"Layout '{document.Options.Layout.Value}' is not supported by this renderer.",
                new Dictionary<string, string> { ["layout"] = document.Options.Layout.Value }));
        }

        if (!_themeRegistry.TryResolve(document.Options.Theme, out var theme))
        {
            return Result.Fail<RenderReceipt>(new ReportError(
                PipelineStage.Rendering,
                ReportErrorCodes.RenderingThemeNotFound,
                $"Theme '{document.Options.Theme.Value}' is not registered.",
                new Dictionary<string, string> { ["theme"] = document.Options.Theme.Value }));
        }

        using var pdfDocument = new SharedLayoutDocument(document, theme);
        // QuestPDF requires a seekable stream to write the PDF. When the destination is already
        // seekable and empty (e.g. the pipeline's MemoryStream) the PDF is written straight into it.
        // Otherwise (e.g. HttpResponse.Body) it is rendered into a seekable buffer and copied
        // asynchronously, preserving the caller's stream position and keeping it open.
        var writeDirectly = destination is { CanSeek: true, CanWrite: true, Length: 0, Position: 0 };
        using var buffer = writeDirectly ? null : new MemoryStream();
        var target = writeDirectly ? destination : buffer!;
        try
        {
            pdfDocument.GeneratePdf(target);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            QuestPdfLog.RenderFailed(_logger, ex);
            return Result.Fail<RenderReceipt>(new ReportError(
                PipelineStage.Rendering,
                ReportErrorCodes.RenderingFailed,
                "Report rendering failed."));
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (writeDirectly)
        {
            return Result.Ok(new RenderReceipt(destination.Length));
        }
        buffer!.Position = 0;
        try
        {
            await buffer.CopyToAsync(destination, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            QuestPdfLog.StreamWriteFailed(_logger, ex);
            return Result.Fail<RenderReceipt>(new ReportError(
                PipelineStage.Rendering,
                ReportErrorCodes.StreamWriteFailed,
                "Failed to write rendered PDF to the destination stream."));
        }
        return Result.Ok(new RenderReceipt(buffer.Length));
    }
}
