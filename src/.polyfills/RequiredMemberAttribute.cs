#if !NET7_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Marks a type or member as having a required initialization contract.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class RequiredMemberAttribute : Attribute;
#endif
