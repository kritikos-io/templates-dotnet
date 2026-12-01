#if !NET6_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Marks code that requires assembly files on disk, which single-file apps do not provide.</summary>
[AttributeUsage(AttributeTargets.Constructor | AttributeTargets.Event | AttributeTargets.Method | AttributeTargets.Property, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class RequiresAssemblyFilesAttribute : Attribute
{
  /// <summary>Initializes a new instance of the <see cref="RequiresAssemblyFilesAttribute"/> class.</summary>
  public RequiresAssemblyFilesAttribute()
  {
  }

  /// <summary>Initializes a new instance of the <see cref="RequiresAssemblyFilesAttribute"/> class.</summary>
  /// <param name="message">The single-file warning message.</param>
  public RequiresAssemblyFilesAttribute(string message) => Message = message;

  /// <summary>Gets the single-file warning message.</summary>
  public string? Message { get; }

  /// <summary>Gets or sets a URL describing the limitation.</summary>
  public string? Url { get; set; }
}
#endif
