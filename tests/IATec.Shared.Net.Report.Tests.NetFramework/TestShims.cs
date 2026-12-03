namespace IATec.Shared.Net.Report.Tests;
// BCL members that tests use and .NET Framework lacks. They live in the shared parent namespace of both test projects (Tests.NetCore and Tests.NetFramework) on purpose:
// extension lookup reaches enclosing namespaces before imported ones, so these win over the internal
// shims that Core and QuestPdf expose to this assembly through InternalsVisibleTo (which would otherwise
// be ambiguous with each other).
using System.Runtime.CompilerServices;
internal static class TestShims
{
    extension(ArgumentNullException)
    {
        public static void ThrowIfNull(object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
            if (argument is null)
            {
                throw new ArgumentNullException(paramName);
            }
        }
    }
    extension(string value)
    {
        public bool StartsWith(char c) => value.Length > 0 && value[0] == c;
        public bool EndsWith(char c) => value.Length > 0 && value[value.Length - 1] == c;
        public bool Contains(char c) => value.IndexOf(c) >= 0;
        public bool Contains(string other, StringComparison comparison) => value.IndexOf(other, comparison) >= 0;
    }
    extension(string)
    {
        public static string Join(char separator, IEnumerable<string> values) => string.Join(separator.ToString(), values);
    }
    extension(char)
    {
        public static bool IsAsciiLetterOrDigit(char c) => (c is >= 'a' and <= 'z') || (c is >= 'A' and <= 'Z') || (c is >= '0' and <= '9');
    }
    extension(Enum)
    {
        public static TEnum[] GetValues<TEnum>()
            where TEnum : struct, Enum => (TEnum[])Enum.GetValues(typeof(TEnum));
    }
    extension(CancellationTokenSource source)
    {
        public Task CancelAsync()
        {
            source.Cancel();
            return Task.CompletedTask;
        }
    }
    extension(File)
    {
        public static Task WriteAllBytesAsync(string path, byte[] bytes, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            File.WriteAllBytes(path, bytes);
            return Task.CompletedTask;
        }
    }
    extension(Stream stream)
    {
        public void Write(ReadOnlySpan<byte> buffer) => stream.Write(buffer.ToArray(), 0, buffer.Length);
        public Task WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken) =>
            stream.WriteAsync(buffer.ToArray(), 0, buffer.Length, cancellationToken);
    }
}
