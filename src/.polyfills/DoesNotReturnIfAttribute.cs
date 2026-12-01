#if !NETSTANDARD2_1_OR_GREATER && !NETCOREAPP3_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that a method cannot return for a specified argument value.</summary>
/// <param name="parameterValue">The argument value preventing normal return.</param>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class DoesNotReturnIfAttribute(bool parameterValue) : Attribute
{
  /// <summary>Gets a value indicating whether the argument prevents normal return.</summary>
  public bool ParameterValue { get; } = parameterValue;
}
#endif
