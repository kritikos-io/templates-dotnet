#if !NET6_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Identifies arguments passed to an interpolated-string handler constructor.</summary>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class InterpolatedStringHandlerArgumentAttribute : Attribute
{
  /// <summary>Initializes a new instance of the <see cref="InterpolatedStringHandlerArgumentAttribute"/> class.</summary>
  /// <param name="argument">The handler argument name.</param>
  [Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1019", Justification = "The compiler contract exposes the Arguments array for both constructor overloads.")]
  public InterpolatedStringHandlerArgumentAttribute(string argument) => Arguments = [argument];

  /// <summary>Initializes a new instance of the <see cref="InterpolatedStringHandlerArgumentAttribute"/> class.</summary>
  /// <param name="arguments">The handler argument names.</param>
  public InterpolatedStringHandlerArgumentAttribute(params string[] arguments) => Arguments = arguments;

  /// <summary>Gets the handler argument names.</summary>
  public string[] Arguments { get; }
}
#endif
