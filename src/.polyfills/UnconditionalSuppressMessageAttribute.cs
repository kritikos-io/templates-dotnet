#if !NET5_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Preserves an analyzer suppression in assembly metadata.</summary>
/// <param name="category">The diagnostic category.</param>
/// <param name="checkId">The diagnostic identifier.</param>
[AttributeUsage(AttributeTargets.All, AllowMultiple = true, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class UnconditionalSuppressMessageAttribute(string category, string checkId) : Attribute
{
  /// <summary>Gets the diagnostic category.</summary>
  public string Category { get; } = category;

  /// <summary>Gets the diagnostic identifier.</summary>
  public string CheckId { get; } = checkId;

  /// <summary>Gets or sets the suppressed message identifier.</summary>
  public string? MessageId { get; set; }

  /// <summary>Gets or sets the reason for suppression.</summary>
  public string? Justification { get; set; }

  /// <summary>Gets or sets the suppression scope.</summary>
  public string? Scope { get; set; }

  /// <summary>Gets or sets the suppression target.</summary>
  public string? Target { get; set; }
}
#endif
