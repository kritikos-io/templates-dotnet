#if !NET5_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Declares which members of a type must survive trimming.</summary>
/// <param name="memberTypes">The members to preserve.</param>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.ReturnValue | AttributeTargets.GenericParameter | AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.Method | AttributeTargets.Class | AttributeTargets.Interface | AttributeTargets.Struct, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class DynamicallyAccessedMembersAttribute(DynamicallyAccessedMemberTypes memberTypes) : Attribute
{
  /// <summary>Gets the members that must be preserved.</summary>
  public DynamicallyAccessedMemberTypes MemberTypes { get; } = memberTypes;
}
#endif
