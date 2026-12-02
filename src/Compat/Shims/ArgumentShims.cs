namespace System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
// Static members added to BCL types after .NET Framework 4.8.1. They keep the call sites
// identical on every target (e.g. ArgumentNullException.ThrowIfNull(x)).
internal static class ArgumentShims
{
    extension(ArgumentNullException)
    {
        public static void ThrowIfNull([NotNull] object? argument, [CallerArgumentExpression(nameof(argument))] string? paramName = null)
        {
            if (argument is null)
            {
                throw new ArgumentNullException(paramName);
            }
        }
    }
}
