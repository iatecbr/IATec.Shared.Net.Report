namespace System.Runtime.CompilerServices;
// Lets the compiler emit `required` members on .NET Framework.
[AttributeUsage(
    AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property,
    AllowMultiple = false,
    Inherited = false)]
internal sealed class RequiredMemberAttribute : Attribute
{
}
