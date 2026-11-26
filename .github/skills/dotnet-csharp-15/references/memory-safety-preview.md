# Memory Safety Preview

The memory safety model is the first step of a multi-release redesign: `unsafe` moves from marking code that mentions pointers to marking code that accesses unmanaged memory, and an `unsafe` member becomes a contract that its callers must uphold. Use the updated rules only when the user explicitly opts in for a named project. The preview changes between SDK releases, so reverify against the sources below before relying on any detail.

## Repository Settings

- The root `Directory.Build.props` already sets `LangVersion=preview` for every project, which enables the new syntax and the pointer relaxations everywhere. Do not add it again.
- With agreement, add these to the opted-in project file only, never to shared props:

  ```xml
  <PropertyGroup>
    <MemorySafetyRulesVersion>2</MemorySafetyRulesVersion>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  </PropertyGroup>
  ```

- `MemorySafetyRulesVersion=2` selects the updated rules, and the compiler records them as `[module: MemorySafetyRules(2)]`. `AllowUnsafeBlocks` is independent of it: with the updated rules but without it, calls to requires-unsafe APIs fail. Some documents and diagnostics call the preview language version C# 16.
- Only compilers newer than SDK 11.0.100 read the property; this was verified with compiler 5.15.0-1.26574.117. SDK 11.0.100 and SDK 10.0.404 ignore it without any diagnostic, leaving the rules off, and a build that passes there proves nothing about them. Check by calling an `unsafe` member from safe code: CS9362 proves the rules are on. The newer compilers deprecate the older `updated-memory-safety-rules` feature flag with CS9402, so do not use it; Microsoft Learn still names the planned property `MemorySafetyRules`.
- The examples below compiled and ran on `net11.0` with that compiler. On `net10.0` the rules work too, but the .NET 10 `LibraryImport` generator declares the containing class `unsafe`, which the updated rules reject with CS9377. Projects that use `LibraryImport` under the updated rules therefore need `net11.0`, which in this repository means moving the whole solution to .NET 11, as the [main skill](../SKILL.md#repository-constraints) describes.

## Documentation and Comments

The [C# conventions](../../../instructions/csharp.instructions.md) forbid comments inside member bodies, so do not add `// SAFETY:` comments to `unsafe` blocks. Instead:

- Describe what callers of a requires-unsafe member must guarantee in a `<safety>` element of its XML documentation, which an analyzer can require.
- Put a discharging member's soundness argument in its `<remarks>`.
- When one block needs its own argument, extract it into a private requires-unsafe method and document that method.

## What Needs an `unsafe` Context

| Operation | Original model | Preview model |
| --- | --- | --- |
| Declare a pointer type, take `&x` | unsafe | safe |
| `fixed` statement | unsafe | safe |
| `stackalloc` converted to a pointer | unsafe | safe |
| `sizeof(T)` for any unmanaged `T` | unsafe | safe |
| `*p`, `p->m`, `p[i]` | unsafe | unsafe |
| Function pointer invocation | unsafe | unsafe |
| Fixed-size buffer element access | unsafe | unsafe |
| Calling a member with pointer parameters | unsafe | unsafe (CS9363) |
| Calling a member marked `unsafe` | no caller requirement | caller needs `unsafe` under the updated rules |
| `stackalloc` to `Span<T>` without an initializer in a `[SkipLocalsInit]` member | safe | unsafe under the updated rules |

The first four rows apply with `LangVersion=preview` even without the updated rules, so they already hold throughout this repository.

## Requires-Unsafe Members

Under the updated rules, `unsafe` on a member's signature makes it requires-unsafe: every caller must be in an `unsafe` context, or the call is CS9362. It no longer creates an unsafe context for the body, so wrap the dereference in an inner `unsafe` block.

```csharp
/// <summary>Reads a 32-bit integer from unmanaged memory.</summary>
/// <safety>The caller guarantees that <paramref name="source"/> points to at least four readable bytes.</safety>
public static unsafe int ReadInt32(byte* source)
{
    unsafe
    {
        return *(int*)source;
    }
}
```

A caller takes on the audit with `unsafe { int value = ReadInt32(start); }`. A member either marks itself `unsafe` and propagates the obligation, or validates its inputs, uses an inner `unsafe` block and keeps a safe signature, discharging the obligation as an unsafe boundary:

```csharp
/// <summary>Sums the bytes of an array.</summary>
/// <remarks>The null check and the array length bound every read to the pinned array, so callers need no unsafe context.</remarks>
public static int SumBytes(byte[] source)
{
    ArgumentNullException.ThrowIfNull(source);
    fixed (byte* first = source)
    {
        unsafe
        {
            int total = 0;
            for (int i = 0; i < source.Length; i++)
            {
                total += first[i];
            }

            return total;
        }
    }
}
```

- Under the updated rules, `unsafe` is an error on a type declaration, static constructor, finalizer, delegate or lambda, and when added to an override or implementation of a member that is not requires-unsafe. Converting a requires-unsafe method to a delegate outside an unsafe context is also an error.
- An `unsafe` constructor gets an unsafe context in its `: base(...)` or `: this(...)` initializer.
- A type whose parameterless constructor is `unsafe` does not satisfy a `new()` or `struct` constraint in declarations such as base types, field types and aliases (CS9376). In expressions it satisfies them only inside an unsafe context.
- Local functions and lambdas do not inherit `unsafe` or `safe` from the containing member. Mark a local function `unsafe` explicitly; lambdas cannot be `unsafe`.
- Both parts of a `partial` member must agree on `unsafe` or `safe`.
- Put `unsafe` or `safe` on a property or on individual accessors, not both, and not the same modifier on every accessor. Event accessors cannot be marked individually.
- An `unsafe` field forces every write into an unsafe context. Use one when the field type cannot express an invariant, such as a `byte*` with a length; `readonly unsafe` adds a write-once guarantee. Marking a property or event `unsafe` does not affect its backing field.

## The `safe` Keyword

`safe` attests that a declaration is sound. Under the updated rules, ordinary declarations are safe by default, so use it only where those rules require a choice: on every `extern` method, including `LibraryImport` partials, and on every instance field of a type with `LayoutKind.Explicit`, `[ExtendedLayout]` or a nonzero `Pack` or `Size`. For a backing field, annotate the auto-property or field-like event; static and const fields are exempt.

```csharp
[LibraryImport("libc")]
internal static safe partial int getpid();

[LibraryImport("libc", StringMarshalling = StringMarshalling.Utf8)]
internal static unsafe partial nint strlen(byte* str);
```

`getpid` takes no pointers, so it is attested `safe`; `strlen` dereferences its argument, so it propagates `unsafe`. `safe` and `unsafe` cannot both appear on one declaration, and there is no `safe { }` block. Without `AllowUnsafeBlocks`, SDK 11.0.100 accepts `safe` and reports CS0227 for `unsafe`, while newer compilers report CS9401 for either declaration modifier, even on an ordinary method. Always pair them with `AllowUnsafeBlocks`.

## `unsafe(expression)`

`unsafe(expression)` creates an unsafe context for exactly one expression, ending at its closing parenthesis. Use it where a block cannot appear, such as field initializers, constructor initializers and `catch (...) when (...)` filters, or to keep the unsafe scope minimal:

```csharp
public static readonly int Signature = unsafe(ReadSignature());
```

`return await unsafe(ReadSignatureCoreAsync());` makes only the call unsafe, not the `await`, and `unsafe(c[null])` calls an indexer with a pointer parameter, which is otherwise CS9363. It requires `AllowUnsafeBlocks` and the preview language version.

## Async and Cross-Assembly Behavior

`await` is now allowed inside `unsafe` blocks, but not inside a `fixed` statement, and pointers kept alive across an `await` are the code's responsibility. An opted-in assembly gets `[module: MemorySafetyRules(...)]`, and its requires-unsafe members get `[RequiresUnsafe]`; neither attribute can be applied by hand.

| Caller | Callee | Result |
| --- | --- | --- |
| Updated rules | Updated rules | `unsafe` markers flow through metadata, and calls need an unsafe context |
| Updated rules | Original rules | Compatibility mode treats any callee member with a pointer or function pointer in its signature as requires-unsafe |
| Original rules | Updated rules | The original pointer rules apply, so a requires-unsafe member without pointers in its signature is callable from safe code |

## Sources

- [Unsafe code and the updated memory safety model](https://learn.microsoft.com/dotnet/csharp/language-reference/unsafe-code)
- [Memory safety specification](https://learn.microsoft.com/dotnet/csharp/language-reference/proposals/unsafe-evolution)
- [Enabling the updated memory safety rules](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-options/language#enable-the-updated-memory-safety-rules)
- [Unsafe code errors and warnings, including CS9401](https://learn.microsoft.com/dotnet/csharp/language-reference/compiler-messages/unsafe-code-errors)
- [Compiler breaking changes since C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/breaking-changes/compiler%20breaking%20changes%20-%20dotnet%2011)
