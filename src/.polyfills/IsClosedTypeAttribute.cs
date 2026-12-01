#if !NET11_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Restricts direct inheritance to the declaring assembly.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class IsClosedTypeAttribute : Attribute;
#endif
