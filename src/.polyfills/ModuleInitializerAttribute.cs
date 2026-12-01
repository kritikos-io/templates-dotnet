#if !NET5_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Marks a method to run when its module is initialized.</summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class ModuleInitializerAttribute : Attribute;
#endif
