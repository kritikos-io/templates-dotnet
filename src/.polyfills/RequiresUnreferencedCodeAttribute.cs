#if !NET5_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Marks code whose dependencies cannot be analyzed safely for trimming.</summary>
/// <param name="message">The trimming warning message.</param>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Class, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class RequiresUnreferencedCodeAttribute(string message) : Attribute
{
  /// <summary>Gets the trimming warning message.</summary>
  public string Message { get; } = message;

  /// <summary>Gets or sets a URL describing the limitation.</summary>
  public string? Url { get; set; }
}
#endif
