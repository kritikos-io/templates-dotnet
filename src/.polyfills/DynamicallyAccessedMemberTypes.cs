#if !NET5_0_OR_GREATER
namespace System.Diagnostics.CodeAnalysis;

/// <summary>Identifies members preserved by trimming analysis.</summary>
[Flags]
[Microsoft.CodeAnalysis.Embedded]
internal enum DynamicallyAccessedMemberTypes
{
  /// <summary>Preserves no members.</summary>
  None = 0,

  /// <summary>Preserves the public parameterless constructor.</summary>
  PublicParameterlessConstructor = 1,

  /// <summary>Preserves public constructors.</summary>
  PublicConstructors = 3,

  /// <summary>Preserves non-public constructors.</summary>
  NonPublicConstructors = 4,

  /// <summary>Preserves public methods.</summary>
  PublicMethods = 8,

  /// <summary>Preserves non-public methods.</summary>
  NonPublicMethods = 16,

  /// <summary>Preserves public fields.</summary>
  PublicFields = 32,

  /// <summary>Preserves non-public fields.</summary>
  NonPublicFields = 64,

  /// <summary>Preserves public nested types.</summary>
  PublicNestedTypes = 128,

  /// <summary>Preserves non-public nested types.</summary>
  NonPublicNestedTypes = 256,

  /// <summary>Preserves public properties.</summary>
  PublicProperties = 512,

  /// <summary>Preserves non-public properties.</summary>
  NonPublicProperties = 1024,

  /// <summary>Preserves public events.</summary>
  PublicEvents = 2048,

  /// <summary>Preserves non-public events.</summary>
  NonPublicEvents = 4096,

  /// <summary>Preserves implemented interfaces.</summary>
  Interfaces = 8192,

  /// <summary>Preserves all members.</summary>
  All = -1,
}
#endif
