# Custom Unions

Read this before writing a union type by hand. Do so only to adapt an existing type, to store cases without boxing, to give a union reference semantics or to control layout for interop; a `union` declaration covers everything else.

The [repository constraints](../SKILL.md#repository-constraints) still apply: `UnionAttribute` and `IUnion` ship with .NET 11, and the template polyfills provide them on older targets. The examples compiled without warnings and matched as described with SDK 11.0.100 on `net11.0`.

## Basic Pattern

The compiler treats a type as a union when it has, all public:

1. `[System.Runtime.CompilerServices.Union]` on the type.
2. One or more constructors taking exactly one by-value or `in` parameter. Each parameter type defines a case type.
3. A `Value` property of type `object?` or `object` with a `get` accessor.

Implementing `IUnion` (`object? Value { get; }`) is recommended. Generated unions implement it, and it allows run-time checks such as `x is IUnion { Value: null }`.

```csharp
using System.Runtime.CompilerServices;

[Union]
public struct Shape : IUnion
{
    private readonly object? contents;

    public Shape(Circle value) => contents = value;

    public Shape(Rectangle value) => contents = value;

    public object? Value => contents;
}
```

## Non-Boxing Access

Add `public bool HasValue { get; }` and one `public bool TryGetValue(out C value)` per case type. The compiler then calls `TryGetValue` for type patterns and `HasValue` for `null` patterns instead of boxing through `Value`. Each member is independently optional, and neither is a fallback for the other. For a nullable value case such as `int?`, the `out` parameter is the underlying `int`. The compiler picks a `TryGetValue` only through identity, implicit reference or boxing conversions.

```csharp
[Union]
public struct IntOrBool : IUnion
{
    private readonly int intValue;
    private readonly bool boolValue;
    private readonly byte tag;

    public IntOrBool(int? value)
    {
        if (value.HasValue)
        {
            intValue = value.Value;
            tag = 1;
        }
    }

    public IntOrBool(bool? value)
    {
        if (value.HasValue)
        {
            boolValue = value.Value;
            tag = 2;
        }
    }

    public object? Value => tag switch { 1 => intValue, 2 => boolValue, _ => null };

    public bool HasValue => tag != 0;

    public bool TryGetValue(out int value)
    {
        value = intValue;
        return tag == 1;
    }

    public bool TryGetValue(out bool value)
    {
        value = boolValue;
        return tag == 2;
    }
}
```

`new IntOrBool((int?)42) switch { int i => $"int: {i}", bool b => $"bool: {b}" }` yields `int: 42` without boxing. Its cases are nullable, so a parameter or field of this type needs a `null` arm as well.

## Member Providers

Use a provider when the constructors must be private, when creation needs a factory, or when the union is a `record class`. Nest a public interface named `IUnionMembers` in the union type and implement it. The compiler then looks for union members only on that interface, including inherited members, and never on the type itself. The interface declares:

- a static `Create(C value)` method per case type, returning a type identity-convertible to the union,
- `Value`,
- optionally `TryGetValue` and `HasValue`.

Annotate `TryGetValue` outputs with `[MaybeNullWhen(false)]` or `[NotNullWhen(true)]` rather than assigning `default!`, because the C# conventions rule out the null-forgiving operator.

```csharp
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

[Union]
public struct Outcome<T> : Outcome<T>.IUnionMembers
{
    private readonly object? contents;

    private Outcome(object? value) => contents = value;

    public interface IUnionMembers
    {
        static Outcome<T> Create(T? value) => new(value);

        static Outcome<T> Create(Exception? value) => new(value);

        object? Value { get; }

        bool TryGetValue([MaybeNullWhen(false)] out T value);

        bool TryGetValue([NotNullWhen(true)] out Exception? value);
    }

    object? IUnionMembers.Value => contents;

    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        if (contents is T result)
        {
            value = result;
            return true;
        }

        value = default;
        return false;
    }

    public bool TryGetValue([NotNullWhen(true)] out Exception? value)
    {
        value = contents as Exception;
        return value is not null;
    }
}
```

`Outcome<string> success = "done";` and `Outcome<string> failure = new InvalidOperationException("boom");` convert through the provider, and a switch with `string`, `Exception` and `null` arms handles both plus `default`.

## Class-Based Unions

`[Union]` also works on a class, where `null` matches both a null reference and a null `Value`. Seal class-based unions: a derived class picks up `IUnion` but has its own constructor set, which makes union matching confusing.

## Well-Formedness Contract

The compiler trusts these rules without checking them, so a type that breaks them gets wrong matching behavior. Cover each with tests:

- **Soundness:** `Value` is always null or an instance of a case type, including for `default`.
- **Stability:** a union created from case `C` reports `C`, or null when the input was null.
- **Creation equivalence:** when a value converts to two case types, both constructors behave the same for it.
- **Consistency:** `HasValue` and `TryGetValue` agree with `Value`.

## Sources

- [Union types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union)
- [Unions specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-15.0/unions)
