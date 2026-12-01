#if !NETSTANDARD2_1_OR_GREATER && !NETCOREAPP3_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that a parameter may be null for a specified return value.</summary>
/// <param name="returnValue">The return value permitting a null parameter.</param>
[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class MaybeNullWhenAttribute(bool returnValue) : Attribute
{
  /// <summary>Gets a value indicating whether a null parameter is permitted.</summary>
  public bool ReturnValue { get; } = returnValue;
}
#endif
