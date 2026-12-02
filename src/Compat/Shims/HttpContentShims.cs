namespace System.Net.Http;
// HttpContent overloads that accept a CancellationToken were added after .NET Framework 4.8.1.
internal static class HttpContentShims
{
    extension(HttpContent content)
    {
        public Task<Stream> ReadAsStreamAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return content.ReadAsStreamAsync();
        }
    }
}
