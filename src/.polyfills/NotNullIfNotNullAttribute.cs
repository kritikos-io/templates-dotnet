#if !NETSTANDARD2_1_OR_GREATER && !NETCOREAPP3_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that an output is non-null when the named input is non-null.</summary>
/// <param name="parameterName">The input parameter controlling nullability.</param>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Property | AttributeTargets.ReturnValue, AllowMultiple = true, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class NotNullIfNotNullAttribute(string parameterName) : Attribute
{
  /// <summary>Gets the input parameter controlling output nullability.</summary>
  public string ParameterName { get; } = parameterName;
}
#endif
