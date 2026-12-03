namespace System.Runtime.CompilerServices;
// Lets the compiler mark members that need a language feature (e.g. `required`) on .NET Framework.
[AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
internal sealed class CompilerFeatureRequiredAttribute(string featureName) : Attribute
{
    public const string RefStructs = nameof(RefStructs);
    public const string RequiredMembers = nameof(RequiredMembers);
    public string FeatureName { get; } = featureName;
    public bool IsOptional { get; init; }
}
