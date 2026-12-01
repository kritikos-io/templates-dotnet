#if !NET11_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Identifies a union type for compiler conversions and pattern matching.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class UnionAttribute : Attribute;
#endif
