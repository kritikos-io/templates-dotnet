#if !NET6_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Captures the source expression passed to another parameter.</summary>
/// <param name="parameterName">The parameter whose expression is captured.</param>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class CallerArgumentExpressionAttribute(string parameterName) : Attribute
{
  /// <summary>Gets the parameter whose expression is captured.</summary>
  public string ParameterName { get; } = parameterName;
}
#endif
