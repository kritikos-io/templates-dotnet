#if !NET7_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>Identifies a compiler feature required to consume a declaration.</summary>
/// <param name="featureName">The required compiler feature.</param>
[AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class CompilerFeatureRequiredAttribute(string featureName) : Attribute
{
  /// <summary>Names the ref-struct feature.</summary>
  public const string RefStructs = nameof(RefStructs);

  /// <summary>Names the required-member feature.</summary>
  public const string RequiredMembers = nameof(RequiredMembers);

  /// <summary>Gets the required feature name.</summary>
  public string FeatureName { get; } = featureName;

  /// <summary>Gets or initializes a value indicating whether older compilers may ignore this requirement.</summary>
  public bool IsOptional { get; init; }
}
#endif
