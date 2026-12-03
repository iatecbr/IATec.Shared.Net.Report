namespace IATec.Shared.Net.Report.Core.Assets;
/// <summary>
/// Reads a stream into memory without ever holding more than <c>maxBytes + 1</c> bytes, growing the
/// buffer progressively instead of allocating the worst case up front.
/// </summary>
internal static class BoundedStreamReader
{
    private const int MinimumInitialBuffer = 4096;
    /// <summary>
    /// Reads <paramref name="stream"/> to the end.
    /// </summary>
    /// <param name="stream">Stream to read.</param>
    /// <param name="maxBytes">Largest accepted content size, in bytes.</param>
    /// <param name="sizeHint">Expected size when known (file length or <c>Content-Length</c>); used to size the first buffer.</param>
    /// <param name="cancellationToken">Cooperative cancellation token.</param>
    /// <returns>The bytes read, or <c>null</c> when the content exceeds <paramref name="maxBytes"/>.</returns>
    public static async ValueTask<ReadOnlyMemory<byte>?> ReadAsync(
        Stream stream,
        long maxBytes,
        long? sizeHint,
        CancellationToken cancellationToken)
    {
        var limit = maxBytes + 1;
        var initial = sizeHint is { } hint && hint >= 0
            ? Math.Min(hint + 1, limit)
            : Math.Min(MinimumInitialBuffer, limit);
        var buffer = new byte[Math.Max(initial, 1)];
        var total = 0;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (total == buffer.Length)
            {
                if (buffer.Length >= limit)
                {
                    return null;
                }
                var grown = new byte[(int)Math.Min((long)buffer.Length * 2, limit)];
                Buffer.BlockCopy(buffer, 0, grown, 0, total);
                buffer = grown;
            }
            var read = await stream.ReadAsync(buffer.AsMemory(total), cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                return new ReadOnlyMemory<byte>(buffer, 0, total);
            }
            total += read;
            if (total > maxBytes)
            {
                return null;
            }
        }
    }
}
