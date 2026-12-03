namespace IATec.Shared.Net.Report.Core.Logging;
using Microsoft.Extensions.Logging;
/// <summary>
/// Log messages of the core package. Errors returned to callers are sanitized, so the underlying
/// exception is recorded here instead. Asset identifiers are logical ids, never physical paths or URLs.
/// </summary>
internal static partial class CoreLog
{
    [LoggerMessage(EventId = 1001, Level = LogLevel.Error, Message = "Report definition '{ReportId}' failed to create the document.")]
    public static partial void DefinitionFailed(ILogger logger, Exception exception, string reportId);
    [LoggerMessage(EventId = 1002, Level = LogLevel.Warning, Message = "Report '{ReportId}' failed at stage {Stage} with code {Code}.")]
    public static partial void StageFailed(ILogger logger, string reportId, string stage, string code);
    [LoggerMessage(EventId = 1101, Level = LogLevel.Error, Message = "Failed to read local asset '{AssetId}'.")]
    public static partial void LocalAssetReadFailed(ILogger logger, Exception exception, string assetId);
    [LoggerMessage(EventId = 1102, Level = LogLevel.Warning, Message = "Local asset '{AssetId}' was rejected: it resolves outside the authorized roots.")]
    public static partial void LocalAssetOutsideRoot(ILogger logger, string assetId);
    [LoggerMessage(EventId = 1201, Level = LogLevel.Error, Message = "Remote asset '{AssetId}' download failed (host {Host}).")]
    public static partial void RemoteDownloadFailed(ILogger logger, Exception exception, string assetId, string host);
    [LoggerMessage(EventId = 1202, Level = LogLevel.Warning, Message = "Remote asset '{AssetId}' timed out (host {Host}).")]
    public static partial void RemoteTimeout(ILogger logger, string assetId, string host);
}
