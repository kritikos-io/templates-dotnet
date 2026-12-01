namespace Microsoft.CodeAnalysis;

/// <summary>Hides compatibility types from consuming assemblies, including friend assemblies.</summary>
/// <remarks>Partial, because Microsoft.Testing.Platform and Roslyn's generator helper add their own partial declarations.</remarks>
[System.AttributeUsage(System.AttributeTargets.All, Inherited = false)]
[Embedded]
internal sealed partial class EmbeddedAttribute : System.Attribute;
