#if !NET5_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Indicates that named members are non-null after a method returns.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class MemberNotNullAttribute : Attribute
{
  /// <summary>Initializes a new instance of the <see cref="MemberNotNullAttribute"/> class.</summary>
  /// <param name="member">The member name.</param>
  [SuppressMessage("Design", "CA1019", Justification = "The compiler contract exposes the Members array for both constructor overloads.")]
  public MemberNotNullAttribute(string member) => Members = [member];

  /// <summary>Initializes a new instance of the <see cref="MemberNotNullAttribute"/> class.</summary>
  /// <param name="members">The member names.</param>
  public MemberNotNullAttribute(params string[] members) => Members = members;

  /// <summary>Gets the member names.</summary>
  public string[] Members { get; }
}
#endif
