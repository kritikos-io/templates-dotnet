#if !NET7_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that a constructor initializes every required member.</summary>
[AttributeUsage(AttributeTargets.Constructor, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class SetsRequiredMembersAttribute : Attribute;
#endif
