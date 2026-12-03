namespace System.IO;
using System.Runtime.InteropServices;
// Memory-based and cancellation-aware members that Stream gained after .NET Framework 4.8.1.
internal static class StreamShims
{
    extension(Stream stream)
    {
        public async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (MemoryMarshal.TryGetArray<byte>(buffer, out var segment) && segment.Array is not null)
            {
                return await stream.ReadAsync(segment.Array, segment.Offset, segment.Count, cancellationToken).ConfigureAwait(false);
            }
            var rented = new byte[buffer.Length];
            var read = await stream.ReadAsync(rented, 0, rented.Length, cancellationToken).ConfigureAwait(false);
            rented.AsMemory(0, read).CopyTo(buffer);
            return read;
        }
        public async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (MemoryMarshal.TryGetArray(buffer, out var segment) && segment.Array is not null)
            {
                await stream.WriteAsync(segment.Array, segment.Offset, segment.Count, cancellationToken).ConfigureAwait(false);
                return;
            }
            await stream.WriteAsync(buffer.ToArray(), 0, buffer.Length, cancellationToken).ConfigureAwait(false);
        }
        public Task CopyToAsync(Stream destination, CancellationToken cancellationToken) =>
            stream.CopyToAsync(destination, 81920, cancellationToken);
    }
}
