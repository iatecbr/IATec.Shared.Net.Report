namespace System.Diagnostics.CodeAnalysis;
// Companion of RequiredMemberAttribute for constructors that initialize every required member.
[AttributeUsage(AttributeTargets.Constructor, AllowMultiple = false, Inherited = false)]
internal sealed class SetsRequiredMembersAttribute : Attribute
{
}
