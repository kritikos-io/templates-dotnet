#if !NET7_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Identifies the syntax of a string, so editors can highlight and validate it.</summary>
/// <remarks>Omits the C#, F# and Visual Basic identifiers added in .NET 11, which a net10.0 build of the same library lacks.</remarks>
[AttributeUsage(AttributeTargets.Parameter | AttributeTargets.Field | AttributeTargets.Property, Inherited = false)]
[Microsoft.CodeAnalysis.Embedded]
internal sealed class StringSyntaxAttribute : Attribute
{
  /// <summary>Identifies composite format strings.</summary>
  public const string CompositeFormat = nameof(CompositeFormat);

  /// <summary>Identifies date format specifiers.</summary>
  public const string DateOnlyFormat = nameof(DateOnlyFormat);

  /// <summary>Identifies date and time format specifiers.</summary>
  public const string DateTimeFormat = nameof(DateTimeFormat);

  /// <summary>Identifies <see cref="Enum"/> format specifiers.</summary>
  public const string EnumFormat = nameof(EnumFormat);

  /// <summary>Identifies <see cref="Guid"/> format specifiers.</summary>
  public const string GuidFormat = nameof(GuidFormat);

  /// <summary>Identifies JSON.</summary>
  public const string Json = nameof(Json);

  /// <summary>Identifies numeric format specifiers.</summary>
  public const string NumericFormat = nameof(NumericFormat);

  /// <summary>Identifies regular expressions.</summary>
  public const string Regex = nameof(Regex);

  /// <summary>Identifies time format specifiers.</summary>
  public const string TimeOnlyFormat = nameof(TimeOnlyFormat);

  /// <summary>Identifies <see cref="TimeSpan"/> format specifiers.</summary>
  public const string TimeSpanFormat = nameof(TimeSpanFormat);

  /// <summary>Identifies URIs.</summary>
  public const string Uri = nameof(Uri);

  /// <summary>Identifies XML.</summary>
  public const string Xml = nameof(Xml);

  /// <summary>Initializes a new instance of the <see cref="StringSyntaxAttribute"/> class.</summary>
  /// <param name="syntax">The syntax identifier.</param>
  public StringSyntaxAttribute(string syntax)
  {
    Syntax = syntax;
    Arguments = [];
  }

  /// <summary>Initializes a new instance of the <see cref="StringSyntaxAttribute"/> class.</summary>
  /// <param name="syntax">The syntax identifier.</param>
  /// <param name="arguments">Arguments specific to the syntax.</param>
  public StringSyntaxAttribute(string syntax, params object?[] arguments)
  {
    Syntax = syntax;
    Arguments = arguments;
  }

  /// <summary>Gets the syntax identifier.</summary>
  public string Syntax { get; }

  /// <summary>Gets the arguments specific to the syntax.</summary>
  public object?[] Arguments { get; }
}
#endif
