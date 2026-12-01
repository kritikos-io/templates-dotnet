#if !NET11_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Exposes the value held by a union.</summary>
[Microsoft.CodeAnalysis.Embedded]
internal interface IUnion
{
  /// <summary>Gets the current union value.</summary>
  object? Value { get; }
}
#endif
