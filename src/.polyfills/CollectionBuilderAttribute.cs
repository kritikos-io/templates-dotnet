#if !NET8_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Identifies the factory used to construct a collection expression.</summary>
/// <param name="builderType">The type declaring the factory.</param>
/// <param name="methodName">The factory method name.</param>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class CollectionBuilderAttribute(Type builderType, string methodName) : Attribute
{
  /// <summary>Gets the type declaring the collection factory.</summary>
  public Type BuilderType { get; } = builderType;

  /// <summary>Gets the collection factory method name.</summary>
  public string MethodName { get; } = methodName;
}
#endif
