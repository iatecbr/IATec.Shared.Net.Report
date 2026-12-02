namespace IATec.Shared.Net.Report.Core.Generation;
internal sealed partial class NonDisposingWriteStream
{
    public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken) =>
        Inner.WriteAsync(buffer, cancellationToken);
}
