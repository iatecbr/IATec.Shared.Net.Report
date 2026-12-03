namespace IATec.Shared.Net.Report.Core.Assets;
using IATec.Shared.Net.Report.Core.Logging;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

using System.Collections.Immutable;
using System.Globalization;
using FluentResults;
using IATec.Shared.Net.Report.Abstractions.Interfaces;
using IATec.Shared.Net.Report.Abstractions.Models;
using IATec.Shared.Net.Report.Abstractions.Results;

/// <summary>
/// Resolves assets from authorized local filesystem roots, enforcing root containment,
/// symlink target confinement, bounded reads and content-signature format detection
/// without exposing physical paths in outputs or errors.
/// </summary>
public sealed class FileSystemAssetProvider : IAssetProvider
{
    private static readonly StringComparison PathComparison = OperatingSystem.IsWindows()
        ? StringComparison.OrdinalIgnoreCase
        : StringComparison.Ordinal;

    private readonly AssetPolicyOptions _policy;
    private readonly ILogger _logger;
    private readonly ImmutableHashSet<string> _rootPaths;

    /// <summary>Initializes a new local filesystem asset provider.</summary>
    /// <param name="policy">Asset policy defining local roots, allowed formats and size limit.</param>
    /// <param name="logger">Optional logger for diagnostics that are not exposed in returned errors.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="policy"/> is <c>null</c>.</exception>
    public FileSystemAssetProvider(AssetPolicyOptions policy, ILogger<FileSystemAssetProvider>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(policy);
        _policy = policy;
        _logger = (ILogger?)logger ?? NullLogger.Instance;
        _rootPaths = policy.LocalRoots
            .Where(r => !string.IsNullOrWhiteSpace(r.Path))
            .Select(r => CanonicalizeDirectory(r.Path))
            .ToImmutableHashSet(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public async ValueTask<Result<AssetContent>> GetAsync(
        AssetIdentifier identifier,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!AssetIdentifier.TryCreate(identifier.Value, out _, out var idError))
        {
            return Fail(
                idError?.Code ?? ReportErrorCodes.AssetIdentifierInvalid,
                idError?.Message ?? "Asset identifier is invalid.");
        }

        if (_rootPaths.Count == 0)
        {
            return Fail(ReportErrorCodes.AssetNoLocalRoots, "No local asset roots configured.");
        }

        var relativePath = identifier.Value.Replace('/', Path.DirectorySeparatorChar);

        foreach (var root in _rootPaths)
        {
            var fullPath = Path.GetFullPath(Path.Combine(root, relativePath));

            if (!IsPathContained(fullPath, root))
            {
                return Fail(
                    ReportErrorCodes.AssetOutsideRoot,
                    "Requested asset resolves outside authorized roots.",
                    new Dictionary<string, string> { ["assetId"] = identifier.Value });
            }

            try
            {
                var fileInfo = new FileInfo(fullPath);
                if (!fileInfo.Exists)
                {
                    continue;
                }

                // Resolve every symbolic link / reparse point in the path (directories included) and verify
                // that the real location stays inside the authorized root.
                var realPath = SymbolicLinks.ResolveRealPath(fullPath, root);
                if (realPath is null)
                {
                    return Fail(
                        ReportErrorCodes.AssetOutsideRoot,
                        "Asset path could not be verified within authorized roots.",
                        new Dictionary<string, string> { ["assetId"] = identifier.Value });
                }
                if (!IsPathContained(realPath, root))
                {
                    CoreLog.LocalAssetOutsideRoot(_logger, identifier.Value);
                    return Fail(
                        ReportErrorCodes.AssetOutsideRoot,
                        "Asset path resolves outside authorized roots.",
                        new Dictionary<string, string> { ["assetId"] = identifier.Value });
                }
                if (fileInfo.Length > _policy.MaxAssetBytes)
                {
                    return Fail(
                        ReportErrorCodes.AssetTooLarge,
                        $"Asset exceeds maximum size of {_policy.MaxAssetBytes} bytes.",
                        new Dictionary<string, string>
                        {
                            ["assetId"] = identifier.Value,
                            ["limit"] = _policy.MaxAssetBytes.ToString(CultureInfo.InvariantCulture),
                        });
                }

                var readResult = await ReadLimitedAsync(fullPath, _policy.MaxAssetBytes, fileInfo.Length, cancellationToken).ConfigureAwait(false);
                if (readResult.IsFailed)
                {
                    return readResult.ToResult<AssetContent>();
                }

                var bytes = readResult.Value;
                var format = DetectFormat(bytes.Span);
                var mediaType = GetMediaType(format);

                if (!_policy.AllowedFormats.Contains(format))
                {
                    return Fail(
                        ReportErrorCodes.AssetFormatNotAllowed,
                        $"Asset format '{format}' is not allowed.",
                        new Dictionary<string, string> { ["assetId"] = identifier.Value, ["format"] = format.ToString() });
                }

                return Result.Ok(new AssetContent(identifier, format, mediaType, bytes));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                CoreLog.LocalAssetReadFailed(_logger, ex, identifier.Value);
                return Fail(
                    ReportErrorCodes.AssetReadFailed,
                    "Failed to read asset.",
                    new Dictionary<string, string> { ["assetId"] = identifier.Value });
            }
        }

        return Fail(
            ReportErrorCodes.AssetNotFound,
            "Asset not found in any configured root.",
            new Dictionary<string, string> { ["assetId"] = identifier.Value });
    }

    private static string CanonicalizeDirectory(string path)
    {
        var full = Path.GetFullPath(path);
        try
        {
            full = SymbolicLinks.ResolveRealPath(full, full) ?? full;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Link resolution is best-effort for the root itself; per-file containment still applies.
        }
        return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    private static Result<AssetContent> Fail(string code, string message) =>
        Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, code, message));

    private static Result<AssetContent> Fail(string code, string message, IReadOnlyDictionary<string, string> details) =>
        Result.Fail<AssetContent>(new ReportError(PipelineStage.Assets, code, message, details));

    private static bool IsPathContained(string fullPath, string root)
    {
        var normalizedFull = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedRoot = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        return normalizedFull.StartsWith(normalizedRoot + Path.DirectorySeparatorChar, PathComparison)
            || normalizedFull.Equals(normalizedRoot, PathComparison);
    }

    private static async Task<Result<ReadOnlyMemory<byte>>> ReadLimitedAsync(string path, long maxBytes, long sizeHint, CancellationToken cancellationToken)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        var bytes = await BoundedStreamReader.ReadAsync(stream, maxBytes, sizeHint, cancellationToken).ConfigureAwait(false);
        if (bytes is null)
        {
            return Result.Fail<ReadOnlyMemory<byte>>(new ReportError(
                PipelineStage.Assets,
                ReportErrorCodes.AssetTooLarge,
                $"Asset exceeds maximum size of {maxBytes} bytes.",
                new Dictionary<string, string>
                {
                    ["limit"] = maxBytes.ToString(CultureInfo.InvariantCulture),
                }));
        }
        return Result.Ok(bytes.Value);
    }
    /// <summary>Detects an <see cref="AssetFormat"/> by inspecting binary magic bytes / content signatures.</summary>
    /// <param name="bytes">Raw content bytes to inspect.</param>
    /// <returns>The detected <see cref="AssetFormat"/>, or <see cref="AssetFormat.Unknown"/>.</returns>
    public static AssetFormat DetectFormat(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47 && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return AssetFormat.Png;
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xD8)
        {
            return AssetFormat.Jpeg;
        }

        if (bytes.Length >= 6 && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x38 && (bytes[4] == 0x37 || bytes[4] == 0x39) && bytes[5] == 0x61)
        {
            return AssetFormat.Gif;
        }

        if (bytes.Length >= 2 && bytes[0] == 0x42 && bytes[1] == 0x4D)
        {
            return AssetFormat.Bmp;
        }

        if (bytes.Length >= 4 && bytes[0] == 0x49 && bytes[1] == 0x49 && bytes[2] == 0x2A && bytes[3] == 0x00)
        {
            return AssetFormat.Tiff;
        }

        if (bytes.Length >= 4 && bytes[0] == 0x4D && bytes[1] == 0x4D && bytes[2] == 0x00 && bytes[3] == 0x2A)
        {
            return AssetFormat.Tiff;
        }

        if (bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46 && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
        {
            return AssetFormat.WebP;
        }

        if (IsSvgSignature(bytes))
        {
            return AssetFormat.Svg;
        }

        if (bytes.Length >= 5 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D)
        {
            return AssetFormat.Pdf;
        }

        return AssetFormat.Unknown;
    }

    /// <summary>Returns the canonical MIME media type corresponding to <paramref name="format"/>.</summary>
    /// <param name="format">Detected asset format.</param>
    /// <returns>The MIME media type string.</returns>
    public static string GetMediaType(AssetFormat format) => format switch
    {
        AssetFormat.Png => "image/png",
        AssetFormat.Jpeg => "image/jpeg",
        AssetFormat.Gif => "image/gif",
        AssetFormat.Bmp => "image/bmp",
        AssetFormat.Tiff => "image/tiff",
        AssetFormat.WebP => "image/webp",
        AssetFormat.Svg => "image/svg+xml",
        AssetFormat.Pdf => "application/pdf",
        AssetFormat.Ttf => "font/ttf",
        AssetFormat.Otf => "font/otf",
        AssetFormat.Woff => "font/woff",
        AssetFormat.Woff2 => "font/woff2",
        _ => "application/octet-stream",
    };

    private static bool IsSvgSignature(ReadOnlySpan<byte> bytes)
    {
        var span = bytes;
        // Skip optional UTF-8 BOM.
        if (span.Length >= 3 && span[0] == 0xEF && span[1] == 0xBB && span[2] == 0xBF)
        {
            span = span.Slice(3);
        }

        // Skip leading ASCII whitespace.
        var offset = 0;
        while (offset < span.Length && span[offset] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
        {
            offset++;
        }

        span = span.Slice(offset);

        // Matches "<?xml" or "<svg"
        if (span.Length >= 5 && span[0] == '<' && span[1] == '?' && span[2] == 'x' && span[3] == 'm' && span[4] == 'l')
        {
            return true;
        }

        if (span.Length >= 4 && span[0] == '<' && span[1] == 's' && span[2] == 'v' && span[3] == 'g')
        {
            return true;
        }

        return false;
    }
}
