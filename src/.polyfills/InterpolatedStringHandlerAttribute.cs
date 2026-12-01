#if !NET6_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Identifies a custom interpolated-string handler.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class InterpolatedStringHandlerAttribute : Attribute;
#endif
