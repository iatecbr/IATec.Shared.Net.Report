namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using IATec.Shared.Net.Report.Core.Assets;
public sealed class BoundedStreamReaderTests
{
    [Theory]
    [InlineData(0, 10, null)]
    [InlineData(1, 10, null)]
    [InlineData(10, 10, null)]
    [InlineData(10, 10, 10)]
    [InlineData(10, 10, 3)]
    [InlineData(10_000, 20_000, null)]
    [InlineData(10_000, 20_000, 5)]
    [InlineData(10_000, 20_000, 1_000_000)]
    public async Task ContentWithinTheLimitIsReturnedCompletely(int size, int maxBytes, int? hint)
    {
        var data = Enumerable.Range(0, size).Select(i => (byte)(i % 251)).ToArray();
        using var stream = new MemoryStream(data);
        var result = await BoundedStreamReader.ReadAsync(stream, maxBytes, hint, CancellationToken.None);
        Assert.NotNull(result);
        Assert.True(data.AsSpan().SequenceEqual(result.Value.Span));
    }
    [Theory]
    [InlineData(11, 10, null)]
    [InlineData(11, 10, 11)]
    [InlineData(5_000, 4_096, null)]
    [InlineData(20_001, 20_000, 3)]
    public async Task ContentOverTheLimitReturnsNull(int size, int maxBytes, int? hint)
    {
        using var stream = new MemoryStream(new byte[size]);
        var result = await BoundedStreamReader.ReadAsync(stream, maxBytes, hint, CancellationToken.None);
        Assert.Null(result);
    }
    [Fact]
    public async Task ReadsAcrossShortReads()
    {
        var data = Enumerable.Range(0, 9_000).Select(i => (byte)i).ToArray();
        using var stream = new TrickleStream(data, chunk: 7);
        var result = await BoundedStreamReader.ReadAsync(stream, 10_000, sizeHint: null, CancellationToken.None);
        Assert.NotNull(result);
        Assert.True(data.AsSpan().SequenceEqual(result.Value.Span));
    }
    [Fact]
    public async Task CancellationIsHonored()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        using var stream = new MemoryStream(new byte[10]);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            async () => await BoundedStreamReader.ReadAsync(stream, 100, null, cts.Token));
    }
    private sealed class TrickleStream(byte[] data, int chunk) : MemoryStream(data)
    {
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            base.ReadAsync(buffer, offset, Math.Min(count, chunk), cancellationToken);
#if NET
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            base.ReadAsync(buffer[..Math.Min(buffer.Length, chunk)], cancellationToken);
#endif
    }
}
