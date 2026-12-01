#if !NET5_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that named members are non-null for a specified return value.</summary>
/// <param name="returnValue">The return value implying non-null members.</param>
/// <param name="members">The member names.</param>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class MemberNotNullWhenAttribute(bool returnValue, params string[] members) : Attribute
{
  /// <summary>Initializes a new instance of the <see cref="MemberNotNullWhenAttribute"/> class.</summary>
  /// <param name="returnValue">The return value implying non-null members.</param>
  /// <param name="member">The member name.</param>
  [SuppressMessage("Design", "CA1019", Justification = "The compiler contract exposes the Members array for both constructor overloads.")]
  public MemberNotNullWhenAttribute(bool returnValue, string member)
    : this(returnValue, [member])
  {
  }

  /// <summary>Gets a value indicating whether the named members must be non-null.</summary>
  public bool ReturnValue { get; } = returnValue;

  /// <summary>Gets the member names.</summary>
  public string[] Members { get; } = members;
}
#endif
