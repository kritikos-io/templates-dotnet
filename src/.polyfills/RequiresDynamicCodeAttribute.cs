#if !NET7_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Marks code that requires runtime code generation.</summary>
/// <param name="message">The dynamic-code warning message.</param>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Class, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class RequiresDynamicCodeAttribute(string message) : Attribute
{
  /// <summary>Gets the dynamic-code warning message.</summary>
  public string Message { get; } = message;

  /// <summary>Gets or sets a URL describing the limitation.</summary>
  public string? Url { get; set; }
}
#endif
