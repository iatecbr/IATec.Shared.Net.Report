namespace System.Runtime.CompilerServices;
// Lets shims such as ArgumentNullException.ThrowIfNull capture the argument expression on .NET Framework.
[AttributeUsage(AttributeTargets.Parameter, AllowMultiple = false, Inherited = false)]
internal sealed class CallerArgumentExpressionAttribute(string parameterName) : Attribute
{
    public string ParameterName { get; } = parameterName;
}
