namespace IATec.Shared.Net.Report.Tests.NetCore.Core;
using IATec.Shared.Net.Report.Core.Generation;
public sealed class NonDisposingWriteStreamTests
{
    [Fact]
    public void SynchronousWritesAreDelegatedToTheInnerStream()
    {
        using var inner = new MemoryStream();
        using var wrapper = new NonDisposingWriteStream(inner);
        wrapper.Write([1, 2, 3], 0, 3);
        wrapper.WriteByte(4);
        wrapper.Flush();
        Assert.Equal([1, 2, 3, 4], inner.ToArray());
    }
    [Fact]
    public async Task AsynchronousWritesAreDelegatedToTheInnerStream()
    {
        using var inner = new MemoryStream();
        using var wrapper = new NonDisposingWriteStream(inner);
        await wrapper.WriteAsync(new byte[] { 5, 6 }.AsMemory(), CancellationToken.None);
        await wrapper.WriteAsync(new byte[] { 7 }.AsMemory(), CancellationToken.None);
        await wrapper.FlushAsync(CancellationToken.None);
        Assert.Equal([5, 6, 7], inner.ToArray());
    }
    [Fact]
    public void DisposingTheWrapperLeavesTheCallersStreamOpen()
    {
        using var inner = new MemoryStream();
        var wrapper = new NonDisposingWriteStream(inner);
        wrapper.Dispose();
        wrapper.Close();
        Assert.True(inner.CanWrite);
        inner.WriteByte(1);
        Assert.Equal(1, inner.Length);
    }
    [Fact]
    public void ItReportsWriteOnlyNonSeekableCapabilitiesAndRejectsOtherOperations()
    {
        using var inner = new MemoryStream();
        using var wrapper = new NonDisposingWriteStream(inner);
        Assert.True(wrapper.CanWrite);
        Assert.False(wrapper.CanRead);
        Assert.False(wrapper.CanSeek);
        Assert.Throws<NotSupportedException>(() => wrapper.Length);
        Assert.Throws<NotSupportedException>(() => wrapper.Position);
        Assert.Throws<NotSupportedException>(() => wrapper.Position = 0);
        Assert.Throws<NotSupportedException>(() => wrapper.Read(new byte[1], 0, 1));
        Assert.Throws<NotSupportedException>(() => wrapper.Seek(0, SeekOrigin.Begin));
        Assert.Throws<NotSupportedException>(() => wrapper.SetLength(0));
    }
}
