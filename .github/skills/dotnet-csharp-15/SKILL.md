---
name: dotnet-csharp-15
description: 'Write, review or modernize C# 15 code within the SDKs, target frameworks and analyzers of this repository. Use when: adding or reviewing collection expression arguments, union types or custom unions, closed class hierarchies, extension indexers, labeled break or continue, static interface helpers for netstandard2.0, or the memory safety preview; replacing marker interfaces, OneOf-style results, goto or flag loop exits and capacity or comparer boilerplate; or diagnosing CS0518 or CS0656 for union and closed-type attributes, CS8121, CS8509, CS8510, CS8655, CS9355, CS9357, CS9327, CS9370, CS9380, CS9382, CS9383, CS9362, CS9363, CS9401 or CS9402.'
---

# C# 15

Use C# 15 where the SDKs, target frameworks and analyzers of this repository support it, and keep each change inside the requested code.

C# 15 ships with the .NET 11 SDK and is the default language version for `net11.0`. Every project here already compiles with `LangVersion=preview`, so whether a feature works depends on the SDK doing the build and on the runtime types the target framework provides:

| Feature | Syntax | On `net10.0` in this repository |
| --- | --- | --- |
| Collection expression arguments | `[with(args), e1, e2]` | Compiles |
| Union types | `union U(A, B);`, `[Union]` | Compiles through the template polyfills for `UnionAttribute` and `IUnion`; CS0518 and CS0656 mean the project disabled them |
| Closed hierarchies | `closed class`, `closed record class` | Compiles through the template polyfill for `IsClosedTypeAttribute`; CS0656 means the project disabled it |
| Extension indexers | `this[...]` inside `extension(T x) { }` | Compiles |
| Labeled `break` and `continue` | `rows: for (...) { break rows; }` | Compiles |
| Non-virtual static interface members on older runtimes | `static` helpers in interfaces | Always allowed on `net10.0`; also compiles for `netstandard2.0` |
| Memory safety model (preview) | `unsafe(expr)`, `safe`, requires-unsafe members | Pointer relaxations already active; the updated rules need an opt-in and a compiler newer than SDK 11.0.100 |

This column was probed in November 2026 with SDK 10.0.404 from the Docker `sdk:10.0` image and with SDK 11.0.100; every feature compiled on `net11.0`, and unions and closed hierarchies also compiled with the template polyfills on `netstandard2.0` and `netstandard2.1`. The compiler in the SDK doing the build decides what compiles, so confirm by building rather than assuming.

## Authorities and Boundaries

- Follow the [C#](../../instructions/csharp.instructions.md), [MSBuild](../../instructions/msbuild.instructions.md) and [analyzer](../../instructions/analyzers.instructions.md) conventions. Examples here follow the repository naming and brace rules but omit the XML documentation that public members in `src/` need. Their comments only explain results; they do not license comments inside member bodies.
- Use [dotnet-upgrade](../dotnet-upgrade/SKILL.md) for SDK, `DOTNET_VERSION` or target framework changes, [docker-build](../docker-build/SKILL.md) for the image pipeline and [dotnet-new-project](../dotnet-new-project/SKILL.md) when feature choices shape a new project.
- The Microsoft Learn language reference describes shipped behavior and wins over the feature specifications when they disagree. Reverify version-sensitive claims, especially for the memory safety preview, which changes between SDK releases.
- Review and audit requests report findings without editing. Write and modernize requests change only the requested code and the README that documents a changed public type, and modernizing does not rewrite unrelated working code. No request changes target frameworks, `LangVersion`, `DOTNET_VERSION`, analyzer configuration, `MemorySafetyRulesVersion` or `AllowUnsafeBlocks` as a side effect; each needs its own agreement.

## Repository Constraints

- **Language version.** The root `Directory.Build.props` sets `LangVersion=preview` for every project. Do not override it per project or switch to `latest`, which varies by machine. Microsoft does not support language versions newer than a target's default; the repository accepts that centrally, so raise concerns with the user instead of changing it.
- **Two SDKs.** Local builds use the newest installed SDK, because `global.json` pins no version and allows prereleases. The Docker pipeline builds with `sdk:${DOTNET_VERSION}`, currently 10.0. Code must compile with both, so after adding C# 15 syntax also run `docker build -f docker/Dockerfile --target build .`.
- **Target frameworks.** Every target follows the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks): the applications and `DOTNET_VERSION` share one framework, currently `net10.0`, and no library targets a newer one. The [template polyfills](../../instructions/msbuild.instructions.md#polyfills) declare `UnionAttribute`, `IUnion` and `IsClosedTypeAttribute` as embedded `internal` types on every target before .NET 11, so unions and closed hierarchies compile on `net10.0` and `netstandard2.0`. That is still a language version newer than the target's default, which Microsoft does not support, and it matters for public APIs:
  - Projects in this repository, which all compile the polyfills, get union conversions, exhaustiveness and closed-class protection from a library's types, including through `InternalsVisibleTo`, and cannot derive from its closed classes (CS9382).
  - Consumers on C# 14, the `net10.0` default outside this repository, see a union as a plain struct with constructors and `Value`, get CS8509 on switches over a closed class and still cannot derive from it. Keep unions and closed classes out of the public API of packable libraries unless the user accepts that. An abstract base record with nested sealed cases and a discard arm throwing `UnreachableException` stays compatible but loses compile-time exhaustiveness.
  - Using the runtime's own types means moving the solution to `net11.0`: the applications, `DOTNET_VERSION`, the Compose build arguments and the test projects move together, an STS adoption agreed through dotnet-upgrade.
- **Several targets.** Syntax-only features compile for each target, including `netstandard2.0`, but generated calls must resolve on every one: `netstandard2.0` has no `HashSet<T>(int)` constructor, so `[with(capacity: n), ...]` for a `HashSet<T>` fails there with CS1739. Code needing .NET 11 types cannot compile for older targets; do not split a public API by target to use it without agreement.
- **Analyzers.** `AnalysisLevel=latest`, `AnalysisMode=All` and `EnforceCodeStyleInBuild=true` apply CA and IDE rules in builds at their configured severities, including IDE0410 for labeled jumps. Keep `AnalysisLevelStyle=preview` and `WarningLevel=9999` beside them: without the first, SDK 10 and 11 leave IDE rules at their defaults, and without the second, `netstandard` targets lose the compiler's warning waves. Do not return to `AnalysisLevel=preview`: SDK 11 ships no CA rule config for its preview level and silently reports only the CA rules that are on by default. Fix new diagnostics in code; changing a severity or an option such as `csharp_style_prefer_labeled_jump_statements` needs permission under the analyzer conventions.

## Procedure

1. **Find the build context.** For each touched project, record its target frameworks, whether it is an application or a library, the local SDK (`dotnet --version` in the repository root) and `DOTNET_VERSION` in `docker/Dockerfile`. In write and modernize requests, to see the compiler and language version a build uses, temporarily add `#error version` and read CS8304, then remove it; review and audit requests do not make this edit.
2. **Choose features per target.** Use the table above. Before a union or closed class enters the public API of a packable library, present the consumer trade-off under Repository Constraints. When a feature needs other .NET 11 types on an older target, stop and present the options instead of retargeting or adding polyfills unasked. The updated memory safety rules are a separate opt-in, described below.
3. **Apply the feature rules** in the sections below, and check the [compiler breaking changes](#compiler-breaking-changes) before moving to a newer SDK. Review requests report each finding with its location, the rule it breaks and the fix, without editing.
4. **Build and test.** Run the [solution gates](../dotnet-test-platform/SKILL.md#commands), plus `docker build -f docker/Dockerfile --target build .` when C# 15 syntax was added. Treat new CS8509, CS8510 and CS8655 diagnostics as design feedback. Test default-valued unions and nullable inputs, because the compiler cannot flag every null-contents path.
5. **Report** the features used per target, the builds that ran, README updates and any decision left with the user.

## Collection Expression Arguments

A `with(...)` element passes arguments to the target collection's constructor or builder method. It must be the first element.

```csharp
string[] values = ["one", "two", "three"];

List<string> names = [with(capacity: values.Length * 2), .. values];
HashSet<string> set = [with(StringComparer.OrdinalIgnoreCase), "Hello", "HELLO", "hello"]; // one element
IList<int> numbers = [with(capacity: 100), 1, 2, 3]; // constructs List<int>(100)
List<int> copy = [with([1, 2]), 3]; // List<T>(IEnumerable<T>): 1, 2, 3
```

| Target type | What `with(args)` binds to |
| --- | --- |
| Class or struct implementing `IEnumerable`, without `[CollectionBuilder]` and not a type parameter | Accessible instance constructors; named arguments and expanded `params` work |
| Type with `[CollectionBuilder(typeof(B), "Create")]` | `Create` overloads, ignoring their final `ReadOnlySpan<T>` parameter, which must be last |
| `IEnumerable<T>`, `IReadOnlyCollection<T>`, `IReadOnlyList<T>` | Only an empty `with()`; arguments give CS9357 |
| `ICollection<T>`, `IList<T>` | `with()` or `with(int capacity)`; the compiler constructs a `List<T>` |
| Arrays, `Span<T>`, `ReadOnlySpan<T>` and other targets | CS9355, even for an empty `with()` |

Builder methods can take configuration parameters before the element span, and a type can have several `Create` overloads. Keep configuration parameters first and the span last; `with(...)` cannot bind to a span-first method with optional parameters after it.

```csharp
[CollectionBuilder(typeof(MySetBuilder), nameof(MySetBuilder.Create))]
public sealed class MySet<T> : IEnumerable<T>
{
    private readonly HashSet<T> items;

    internal MySet(ReadOnlySpan<T> source, IEqualityComparer<T>? comparer = null)
    {
        items = new HashSet<T>(comparer);
        foreach (var item in source)
        {
            items.Add(item);
        }
    }

    public IEnumerator<T> GetEnumerator() => items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public static class MySetBuilder
{
    public static MySet<T> Create<T>(ReadOnlySpan<T> items) => new(items);

    public static MySet<T> Create<T>(IEqualityComparer<T> comparer, ReadOnlySpan<T> items) => new(items, comparer);
}
```

`MySet<string> letters = [with(StringComparer.OrdinalIgnoreCase), "A", "a", "B"];` holds two elements, and `[with(), "x"]` calls `Create(ReadOnlySpan<T>)`. A type whose constructors all take arguments is also a valid target, but only with `with(...)`: given `public class NamedValues(string name) : List<int>`, `NamedValues readings = [with("temperature"), 18, 21, 24];` compiles and `[18, 21, 24]` does not.

- Arguments are evaluated first, then elements, left to right and once each. A spread `.. GetItems()` calls `GetItems()` in position, but enumeration can happen after later elements are evaluated.
- Only the presence of `with(...)` affects conversion to a candidate type; its arguments count only after the target type is fixed. With overloads `Print(List<string>)` and `Print(HashSet<string>)`, `Print([with(StringComparer.OrdinalIgnoreCase), "one"])` is ambiguous (CS0121), so assign to a typed variable first. For `Use<T>(List<T>)`, `Use([with(10)])` cannot infer `T` (CS0411), while `Use<int>([with(10)])` compiles.
- Do not pass `dynamic` arguments or `__arglist`. `[with(default)]` on `List<int>` is ambiguous between constructors; name the argument, as in `with(capacity: n)`.
- Dictionary targets with comparer arguments and `key: value` elements belong to the separate dictionary expressions proposal, which is not part of C# 15.
- Classic initializers such as `new List<T>(capacity) { ... }` are unchanged. Good refactors: `new List<T>(n)` followed by `AddRange(source)` becomes `[with(n), .. source]`, and `new HashSet<T>(comparer) { a, b }` becomes `[with(comparer), a, b]`.

## Union Types

A union value is exactly one of a fixed set of case types. The compiler adds an implicit conversion from each case type, exhaustive `switch` checking and null-state tracking. Unions combine types rather than tagging them, so declare fresh records as the cases of a discriminated union.

```csharp
public record class Cat(string Name);
public record class Dog(string Name, string Breed);
public record class Bird(string Name);

public union Pet(Cat, Dog, Bird);
```

```csharp
Pet pet = new Dog("Rex", "Labrador");

string name = pet switch
{
    Dog d => d.Name,
    Cat c => c.Name,
    Bird b => b.Name,
};
```

Use a union for result-or-error returns that callers must handle completely, for dispatch over a fixed set of messages or commands where a new case should warn at every unhandled switch, to replace marker interfaces or base classes that exist only for pattern matching, and to combine types you do not own, such as `union IntOrString(int, string)`. Prefer a closed hierarchy when you own the cases and they share members, state or reference semantics.

### Union Declarations

- Case types are any types convertible to `object`, including structs, interfaces, type parameters, nullable types and other unions. Cases may overlap.
- A union lowers to a plain `struct` with `[Union]`, `IUnion`, a `public object? Value { get; }` and one public constructor per case. Value-type cases are boxed into `Value`. Unions get no equality members, cloning or deconstruction.
- The body may declare methods, computed properties, operators and interfaces, but not instance fields, auto-properties, field-like events or a public single-parameter constructor. Other constructors must chain through `this(...)` to a generated one, and members must not conflict with generated ones.
- Inside the body, `this switch` matches the contents.

```csharp
public record class Meters(double Value);
public record class Feet(double Value);

public union Length(Meters, Feet)
{
    public double TotalMeters => this switch
    {
        Meters m => m.Value,
        Feet f => f.Value * 0.3048,
        null => throw new InvalidOperationException("The Length has no value."),
    };

    public Length Add(Length other) => new Meters(TotalMeters + other.TotalMeters);
}

public sealed record class Ok<T>(T Value);
public sealed record class Error(string Message);
public union Result<T>(Ok<T>, Error);
```

A method returning `Result<int>` can `return new Ok<int>(number);` or `return new Error(message);` through the union conversions.

### Union Conversions

- An implicit union conversion exists from `E` when `E` has a standard implicit conversion to a case type, and for a struct union `U` also to `U?`. Two equally applicable cases make it ambiguous.
- A user-defined `implicit` operator beats the union conversion; a user-defined `explicit` operator wins only with a cast.
- Union conversions are not standard conversions, so they do not chain with user-defined or other union conversions. There are no explicit or lifted union conversions: with case `int`, an `int?` does not convert, so make `int?` the case type instead.

### Union Patterns

Type-based patterns look inside the union; untyped recursive patterns look at the union instance.

| Pattern on a union | Tests |
| --- | --- |
| Type or declaration pattern: `Dog`, `Dog d` | The contents |
| Typed property or positional pattern: `Dog { Breed: "Labrador" }` | The contents' type, then the nested patterns on that case value |
| Untyped property or positional pattern: `{ Name: "Rex" }` | The union instance's own members or `Deconstruct` |
| List pattern `[...]` | The union instance's count and indexer |
| `var x`, `_` | The union instance, without unwrapping |
| Constant or relational pattern, including `null` | The contents; `null` also matches a null class union or an empty `Nullable<U>` |

With `Pet` declaring `public string Name => this switch { Cat c => c.Name, Dog d => d.Name, Bird b => b.Name, null => "" };` and `Pet pet = new Cat("Rex");`, `pet is Dog { Breed: "Labrador" }` is false, `pet is { Name: "Rex" }` is true and `pet is not null` is true. For `Pet empty = default;`, `empty is { }` is true, because a struct union instance always matches `{ }`, while `empty is not null` is false.

- `pet is Pet` is CS8121, because `Pet` is not one of its own cases. Test for contents with `is not null` and capture the union with `var`.
- Logical patterns keep these distinctions: `var p and not null` captures the union and checks for contents, while in `Dog and { Breed: "Lab" }` the property pattern receives the unwrapped `Dog`.
- Avoid recursive unions such as `union Pet(Cat, Dog, Pet)`, where `pet is Pet` tests for a contained `Pet`. A type parameter constrained to a union type is never treated as a union.
- Switch on the union itself, not on `.Value`, to get exhaustiveness.

### Exhaustiveness and Null

- A `switch` expression covering every case is exhaustive while the contents are considered non-null.
- Prefer a `null` arm to `_` or `var`. A discard silently absorbs a newly added case; with a `null` arm the compiler still reports CS8509 for it.
- When a case type is nullable, as in `union NullablePet(Cat?, Dog, Bird)`, a parameter or field of the union is maybe-null and a switch without a `null` arm gives CS8655. A union created from a value copies that value's null state, so a local initialized from a non-null case does not warn.
- **Trap:** `default(Pet)`, default fields and default array elements hold null contents, yet with non-nullable cases the compiler tracks the contents as not null and does not warn. A switch without a `null` arm then throws `SwitchExpressionException` at run time. Add a `null` arm wherever default values can arrive; it compiles without warnings.
- On a nullable union such as `Pet?`, a `null` arm matches both an empty `Pet?` and a `Pet` whose contents are null. A `true` result from `HasValue` or `TryGetValue` makes the contents not null on that branch.

### Hand-Written Unions

Before writing a union by hand, to adapt an existing type, avoid boxing, give reference semantics or control layout, read [custom unions](references/custom-unions.md). It covers the required members, the non-boxing access pattern, member providers and the well-formedness contract that the compiler trusts without checking.

### Union Mistakes

- Instance fields or auto-properties in a union body; data belongs in the case types.
- `_ =>` arms added to be safe; use `null =>` so that new cases still warn.
- Assuming generated unions are allocation-free: value-type cases box. Hand-write a non-boxing union for hot paths.
- `x is MyUnion` to test for contents; use `is not null`, and remember that `{ }` always matches a struct union.
- Struct union members that read `this` more than once can see torn values when the variable is reassigned concurrently; copy `this` into a local first when that matters.

## Closed Hierarchies

`closed` on a class allows direct subclasses only in its declaring assembly and module, so a `switch` expression covering every direct subclass is exhaustive without a default arm, also in consuming assemblies.

```csharp
public closed record class JobStatus;
public sealed record class Queued : JobStatus;
public sealed record class Running(int PercentComplete) : JobStatus;
public sealed record class Completed(TimeSpan Elapsed) : JobStatus;
public sealed record class Failed(string Error) : JobStatus;

public static string Describe(JobStatus status) => status switch
{
    Queued => "waiting to start",
    Running(var percent) => $"{percent}% complete",
    Completed(var elapsed) => $"finished in {elapsed.TotalSeconds:F1}s",
    Failed(var error) => $"failed: {error}",
};
```

A `record class Paused : JobStatus` declared in another assembly is CS9382, even when that assembly compiles with C# 14.

### Closed Declarations

- Only classes and record classes can be closed, not structs or interfaces. A closed class is implicitly abstract, and combining `closed` with `sealed`, `static` or `abstract` is an error.
- Closure is not transitive: a subclass that is not itself closed can be extended from other assemblies. Seal the leaves or mark intermediate levels `closed`.
- A generic class deriving directly from a closed class must use every type parameter in its base type:

```csharp
public closed record class Tree<T>;
public sealed record class Leaf<T>(T Value) : Tree<T>;
public sealed record class Branch<T>(Tree<T> Left, Tree<T> Right) : Tree<T>;
public sealed record class Constant<U>(U Value) : Tree<int>; // CS9383: U is not used in the base type
```

### Closed Exhaustiveness

- Only direct descendants count; indirect ones are covered by their parent's arm. A more derived arm must precede its base, and an arm for the closed base after all direct descendants is unreachable (CS8510).
- An inaccessible direct descendant, such as an `internal` subtype seen from another assembly, makes the switch non-exhaustive (CS8509). Make every direct subtype as accessible as the base, or add an arm.
- A switch over `JobStatus?` also needs a `null` arm (CS8655). A switch over a type parameter constrained to a closed class is exhaustive on the same terms as one over the class.
- For a generic closed base, only subtypes that can produce the given construction are required. Subtype constraints do not rule cases out, and a non-speakable generic subtype makes the switch non-exhaustive; add a base-type arm there.
- A closed class with no subtypes is not exhausted by an empty switch.

### Other Effects

- When every class in the hierarchy is sealed or closed, an explicit cast to an interface that none of them implements is a compile error.
- The class gets `[IsClosedType]` and its constructors `[CompilerFeatureRequired("ClosedClasses")]`, so older compilers and Visual Basic cannot derive from it.
- Adding `closed` to a published class, or a direct subtype to a closed class, breaks consumers whose switches stop being exhaustive. Treat the subtype list as public API.

| Choose a union when | Choose a closed hierarchy when |
| --- | --- |
| The cases are existing or unrelated types, such as `int`, `string` or third-party types | You own every case type and they form one family |
| You want no inheritance or shared members | The cases share base members, state or virtual behavior |
| A lightweight struct wrapper suits you, accepting boxing | You want reference semantics and polymorphism |
| The same type can belong to several unions | A type belongs to exactly one family |

## Extension Indexers

Extension blocks can declare indexers. Indexers are instance members, so the block needs a named receiver.

```csharp
public static class SettingsExtensions
{
    extension(IDictionary<string, string> settings)
    {
        public string this[string section, string key]
        {
            get => settings[$"{section}:{key}"];
            set => settings[$"{section}:{key}"] = value;
        }
    }
}
```

With it, `settings["Logging", "Level"] = "Debug";` writes the `Logging:Level` entry.

- Extension indexers support what ordinary indexers do, including `get` and `set`, expression bodies, `ref` returns, `scoped` parameters, attributes and `params`. The extension member restrictions still forbid `abstract`, `virtual`, `override`, `new`, `sealed`, `partial`, `protected` and `init` accessors.
- Every type parameter of a generic extension block must appear in the receiver or the indexer parameters.
- `[IndexerName("X")]` renames the metadata property and its `get_X` and `set_X` methods, which default to `Item`. The implementation methods are static methods on the enclosing class with the receiver first, so `SettingsExtensions.get_Item(settings, "Logging", "Level")` disambiguates.
- Lookup takes the first applicable tier: instance indexers, then implicit `Index` and `Range` support from instance members, then extension indexers, then implicit `Index` and `Range` support from extension members. An extension never hijacks an instance indexer. Within each scope, `Length` is tried before `Count`.
- Type inference uses only the receiver and index arguments, never the assigned value.
- Null-conditional access (`x?[i]`), index assignments in object initializers, list patterns and spread patterns resolve the same way.

An extension `Count` or `Length`, an extension `this[int]` and a `Slice(int, int)` make a type indexable from the end, sliceable and matchable with list patterns:

```csharp
public sealed class Readings(int[] values)
{
    public int[] Values { get; } = values;
}

public static class ReadingExtensions
{
    extension(Readings readings)
    {
        public int Count => readings.Values.Length;

        public int this[int index] => readings.Values[index];

        public Readings Slice(int start, int length) => new(readings.Values.AsSpan(start, length).ToArray());
    }
}
```

For `Readings r = new([10, 20, 30, 40]);`, `r[^1]` is 40, `r[1..3][0]` is 20 and `r is [10, .., 40]` is true.

Extension indexers are never used for arrays or `string`, on `base[...]` access or when the receiver is a type. They cannot appear in expression trees, so keep them out of `IQueryable` lambdas such as EF Core queries. Extension `Length` and `Count` do not presize collection-expression spreads.

## Labeled Break and Continue

Put a label directly on a loop or `switch` statement and name it from an inner jump.

```csharp
rows: for (int row = 0; row < grid.Height; row++)
{
    for (int column = 0; column < grid.Width; column++)
    {
        if (grid[row, column].IsBlocked)
        {
            continue rows;
        }

        if (grid[row, column].IsGoal)
        {
            break rows;
        }
    }
}

dispatch: switch (command.Kind)
{
    case CommandKind.Batch:
        foreach (var step in command.Steps)
        {
            if (step.IsAbort)
            {
                break dispatch;
            }

            Run(step);
        }

        break;
    default:
        Run(command);
        break;
}
```

- `break label;` targets the nearest enclosing `for`, `foreach`, `while`, `do` or `switch` statement with that label; a `switch` expression is not a target. `continue label;` targets only loops.
- Only the statement immediately after a label is labeled: in `a: b: while (...)`, `break a;` does not target the loop.
- Unlabeled jumps behave as before. Neither form can leave a `finally` block; jumps across `try` blocks run their `finally` blocks innermost first. The target must enclose the jump in the same function, so a lambda or local function cannot jump to an outer loop.
- Labels follow `goto` scoping: a label's scope is its whole block, including nested blocks, and overlapping labels cannot share a name. Give each labeled loop a distinct name, such as `rows` and `columns`.
- One label serves both `break` and `continue`, replacing the old pair of `goto` labels.

IDE0410 flags Boolean flags re-checked at each loop level, a `goto` to a label just after the loops and a `goto` to an empty label at the end of the body, and offers a labeled jump instead. Its option, `csharp_style_prefer_labeled_jump_statements`, defaults to `true`. Extracting a method is still often cleaner; prefer a labeled jump when the loops share many locals or extraction would need tuples or `out` parameters.

## Static Interface Members on Older Runtimes

C# 15 allows non-virtual static interface members on runtimes without default interface methods, such as .NET Framework and `netstandard2.0`, which helps the `netstandard2.0` libraries this repository prefers:

```csharp
public interface IMeasurement
{
    public static double ToMeters(double centimeters) => centimeters / 100;
}
```

Call it on the interface, as in `IMeasurement.ToMeters(250)`. Instance default implementations, `static abstract` and `static virtual` members and `protected`, `protected internal` or `private protected` interface members still need runtime support; an instance default implementation fails on `netstandard2.0` with CS8701.

## Memory Safety Preview

Because every project compiles with `LangVersion=preview`, the pointer relaxations are already active with both SDKs: declaring pointer types, taking an address with `&`, `fixed` and `sizeof` compile outside an `unsafe` context and without `AllowUnsafeBlocks`. Dereferencing, `->`, pointer element access, fixed-size buffer element access, function pointer calls and calls to members with pointer parameters (CS9363) still need an `unsafe` context.

The updated rules, under which an `unsafe` member obliges its callers, are enabled per project with `MemorySafetyRulesVersion=2` and `AllowUnsafeBlocks`. Only compilers newer than SDK 11.0.100 read that property; SDK 11.0.100 and the Docker SDK 10.0.404 ignore it without a diagnostic, so the rules stay off until the building SDKs move on. `unsafe(expression)` needs `AllowUnsafeBlocks` (CS0227), and the newer compilers also require it for `safe` and `unsafe` declaration modifiers (CS9401). Enable them only when the user explicitly opts in for a named project, and read the [memory safety reference](references/memory-safety-preview.md) before editing. It covers the settings, caller obligations, documentation that fits the repository comment rules and the target limits.

## Compiler Breaking Changes

Every project compiles with `LangVersion=preview`, so these changes apply wherever the building SDK includes them, whatever the target framework:

- `[with(x, y), z]` now passes collection arguments instead of calling a method named `with`; write `@with(x, y)` to call the method.
- `union` followed by a type name in a declaration can parse as a union declaration (CS9370); escape the identifier as `@union`.
- A type or alias named `closed` needs `@closed` (CS9380), and a field of that type can now produce CS1519.
- Under preview, `safe` is a modifier on member declarations, so a type named `safe` needs `@safe` there.
- A `Span<T>` or `ReadOnlySpan<T>` collection expression now has declaration-block safe-context, so assigning a loop-local `Span<int> items = [x];` to an outer `scoped` span is an error. Use an array or hoist the span.
- `nameof(this.P)` or `nameof(base.P)` inside an attribute is an error, already from SDK 10.0.200; write `nameof(P)`.
- `(X.Y) when` in a switch-expression arm now parses as the constant pattern `(X.Y)` followed by a `when` clause, not as a cast.
- `x && y` or `x || y`, with `x` statically an interface type and `y` `dynamic`, is CS7083. Cast `x` to a concrete type or to `dynamic`.
- Synthesized `ref readonly`-returning delegates and `ref readonly` local functions need `System.Runtime.InteropServices.InAttribute` (CS0518 if it is missing).
- Under preview, pointer types are legal in safe contexts, so lambdas can bind to delegates with pointer parameters and overloads can become ambiguous (CS0121). Give the lambda explicit parameter types, as in `M((int x) => { })`.
- Under preview, members with pointer parameters, such as an indexer taking `int*`, need an `unsafe` context at the call site (CS9363); `unsafe(c[null])` is the narrowest fix, but it needs `AllowUnsafeBlocks`, so agree that setting for the project first.

## Diagnostics

| Diagnostic | Meaning for C# 15 |
| --- | --- |
| CS0518, CS0656 | `IUnion`, `UnionAttribute` or `IsClosedTypeAttribute` is missing: the project sets `EnablePolyfills` to `false` on a target before .NET 11 |
| CS0121, CS0411 | `with(...)` arguments neither pick an overload nor infer type arguments |
| CS1739 | No constructor of the target type has the named `with(...)` argument on this target framework |
| CS8121 | A type pattern is incompatible with every union case, as in `pet is Pet` |
| CS8509 | A union case or closed-hierarchy subtype is unhandled, including a subtype that is inaccessible at the switch |
| CS8510 | Unreachable arm, such as a closed base after all its subtypes |
| CS8655 | Maybe-null union contents or nullable closed-hierarchy input without a `null` arm |
| CS8701 | Instance default interface member on a target without runtime support |
| CS9355 | `with(...)` on an array, span or other unsupported target |
| CS9357 | Non-empty `with(...)` for a read-only interface target |
| CS9370, CS9380, CS1519 | `union` or `closed` used as an identifier; escape it with `@` |
| CS9382 | A class in another assembly derives from a closed class |
| CS9327, CS8652 | A project on C# 14 uses a union conversion; SDK 10.0 reports CS8652 because it treats unions as a preview feature |
| CS9383 | A generic subtype of a closed class leaves a type parameter out of its base type |
| CS9362 | A requires-unsafe member used outside an `unsafe` context under the updated rules |
| CS9401 | A `safe` or `unsafe` declaration modifier without `AllowUnsafeBlocks`, from compilers newer than SDK 11.0.100 |
| CS9402 | The deprecated `updated-memory-safety-rules` feature flag is set; use `MemorySafetyRulesVersion=2` instead |
| CS9377 | An `unsafe` modifier that the updated rules reject, such as on a type; the .NET 10 `LibraryImport` generator emits one |
| CS9363 | A member with pointer parameters used outside an `unsafe` context under preview |
| CS8304 | Output of a temporary `#error version` directive, showing compiler and language versions |
| `SwitchExpressionException` | Run time: a default union with null contents reached a switch without a `null` arm |

## Worked Acceptance Cases

These cases are review and test-design inputs, not proof of agent invocation.

| Case | Expected result |
| --- | --- |
| Add a union to the public API of a packable `net10.0` library | It compiles through the polyfills; explain what C# 14 consumers see and keep it out of the public API until the user accepts that |
| A union is needed only inside a library | Declare it `internal`; no consumer decision is needed |
| Review finds `_ =>` in a union switch | Report it and recommend a `null` arm so that new cases still produce CS8509 |
| Modernize capacity boilerplate in a `netstandard2.0` library | Use `with(...)` only with constructors that `netstandard2.0` provides, then build |
| Nested loops exit through a Boolean flag | Replace it with a labeled `break`, or extract the loops into a method that returns; leave IDE0410 settings alone |
| Memory safety request without an explicit opt-in | Ask; add no `MemorySafetyRulesVersion` or `AllowUnsafeBlocks` settings |
| Local build passes but the Docker build was not run | Report the Docker build as unverified rather than claiming compatibility |

## Sources

- [What's new in C# 15](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-15) and [C# language versioning](https://learn.microsoft.com/dotnet/csharp/language-reference/configure-language-version)
- [Collection expression arguments](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/collection-expressions#collection-expression-arguments) and their [specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-15.0/collection-expression-arguments)
- [Union types](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union) and their [specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-15.0/unions)
- [The `closed` modifier](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/closed), [patterns](https://learn.microsoft.com/dotnet/csharp/language-reference/operators/patterns) and the [closed hierarchies specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-15.0/closed-hierarchies)
- [Extension indexers](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/extension#extension-indexers) and their [specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-15.0/extension-indexers)
- [Jump statements](https://learn.microsoft.com/dotnet/csharp/language-reference/statements/jump-statements), the [labeled jump specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/csharp-15.0/labeled-break-continue) and [IDE0410](https://learn.microsoft.com/dotnet/fundamentals/code-analysis/style-rules/ide0410)
- [Static interface members and runtime support](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/interface#static-interface-members-and-runtime-support)
- [Compiler breaking changes since C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/breaking-changes/compiler%20breaking%20changes%20-%20dotnet%2011)
- [Roslyn language feature status](https://github.com/dotnet/roslyn/blob/main/docs/Language%20Feature%20Status.md)
