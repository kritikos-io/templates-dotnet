#if !NETSTANDARD2_1_OR_GREATER && !NETCOREAPP3_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that a parameter is non-null for a specified return value.</summary>
/// <param name="returnValue">The return value implying a non-null parameter.</param>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class NotNullWhenAttribute(bool returnValue) : Attribute
{
  /// <summary>Gets a value indicating whether the parameter must be non-null.</summary>
  public bool ReturnValue { get; } = returnValue;
}
#endif
