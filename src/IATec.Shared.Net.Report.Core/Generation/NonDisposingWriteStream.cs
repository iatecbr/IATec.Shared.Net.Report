namespace IATec.Shared.Net.Report.Core.Generation;

// The stream provided by the caller is not owned by the pipeline: it must
// remain open after rendering (success or failure). That is why the inner
// stream is intentionally not disposed here: this wrapper does not override
// Dispose, so disposing it never reaches the caller's stream.
internal sealed partial class NonDisposingWriteStream(Stream inner) : Stream
{
    // Exposed so the platform-specific partial (NonDisposingWriteStream.Modern.cs) can reach the wrapped stream.
    private Stream Inner => inner;
    public override bool CanRead => false;
    public override bool CanSeek => false;
    public override bool CanWrite => inner.CanWrite;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override void Flush() => inner.Flush();
    public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);
    public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);

    // Delegates the async write to the inner stream to avoid forcing synchronous I/O on
    // destinations that forbid it (e.g. Kestrel's HttpResponse.Body). The ReadOnlyMemory overload
    // is in NonDisposingWriteStream.Modern.cs (not available on .NET Framework).
    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        inner.WriteAsync(buffer, offset, count, cancellationToken);


    public override void WriteByte(byte value) => inner.WriteByte(value);
}
