---
description: "Use when editing MSBuild files (.csproj, .props, .targets). Covers central package management, target frameworks, artifacts layout, and property inheritance."
applyTo: "**/*.{csproj,props,targets}"
---
# MSBuild Conventions

## Central Package Management

All package versions are declared in `Directory.Packages.props` at the repo root. In `Directory.Packages.props`, ensure the last child element of the root `<Project>` tag is `<Import Project="Directory.Packages.template.props" />`. `Directory.Packages.template.props` is **READ ONLY**, never edit it. The template provides default `<PackageVersion>` entries; any entry with the same `Include` declared earlier in `Directory.Packages.props` takes precedence over the template default: MSBuild keeps both items and NuGet restore uses the first, which is why the import must stay last.

In `.csproj` files:

```xml
<!-- Correct -->
<PackageReference Include="Newtonsoft.Json" />

<!-- Wrong — never specify Version -->
<PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
```

To add or update a version, edit `Directory.Packages.props`:

```xml
<PackageVersion Include="Newtonsoft.Json" Version="13.0.3" />
```

If the package does not exist in the template, simply add a new `<PackageVersion>` entry in `Directory.Packages.props`. No override logic is needed; the entry will be the sole definition.

## Target Frameworks

Verify support dates against the [.NET support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core) when choosing targets. Do not treat an unreleased framework as available or remove a supported target incidentally.

- **Applications** (APIs, workers and other executables) target only the current generally available LTS. MAUI apps add the platform variants of that version. Moving applications to a newer STS is an explicit upgrade decision through [dotnet-upgrade](../skills/dotnet-upgrade/SKILL.md).
- **Libraries** target only `netstandard2.0` when it is enough, whatever the domain prefix: every dependency ships a `netstandard2.0` asset and the library needs no API it lacks. Current ASP.NET Core and EF Core releases ship .NET-only assets, so `AspNetCore.*` and `EntityFrameworkCore.*` libraries usually need .NET targets; check their dependencies rather than assume. Target only `netstandard2.1` instead when the library needs APIs it adds and has no .NET Framework consumers.
- **Libraries that must work in Native AOT applications** also target the applications' framework next to `netstandard2.0`, such as `netstandard2.0;net10.0`, and set `<IsAotCompatible Condition="$([MSBuild]::IsTargetFrameworkCompatible('$(TargetFramework)', 'net8.0'))">true</IsAotCompatible>`, because the AOT analyzers cannot run on `netstandard2.0`.
- **Libraries that need .NET targets** target the two most recent supported, generally available LTS versions when both remain in support; otherwise the sole supported LTS. Optionally add one supported, generally available STS version newer than the latest LTS, but only once the applications target it.
- **Host-internal projects**, unpackable libraries that only the solution's applications reference, such as application modules or shared service defaults, target the applications' framework only.
- **Test projects** target a single framework, written as a literal TFM such as `net10.0`: the applications' framework, so the Docker `test` stage can run them. Tests exercise a `netstandard2.0` library through that runtime and a multi-targeted library through that target only.
- **`ARG DOTNET_VERSION`** in `docker/Dockerfile` is the applications' framework version. It selects the runtime images that run the applications and the SDK image that builds and tests the whole solution, so nothing targets a newer framework. Change it only together with the applications' target, every `DOTNET_VERSION` build argument in Compose files and the test projects, as one upgrade. `DOTNET_VERSION` stays a Docker build argument; never reference it from MSBuild files.
- The [polyfills](#polyfills) let `netstandard2.0` code use records, `init` accessors, `required` members, nullable, trimming and other compiler attributes, the C# 15 union and closed types, and the throw helpers that analyzers suggest. Features that need runtime support cannot be polyfilled.

| Scenario | Library targets when `netstandard2.0` is not enough | Tests | Rationale |
| --- | --- | --- | --- |
| .NET 10 is current LTS and .NET 8 remains supported | `net8.0;net10.0` | `net10.0` | Both LTS versions remain supported; older STS is not part of this policy |
| .NET 11 (STS) is generally available and .NET 8 is out of support | `net10.0`, plus `net11.0` only once applications target it | `net10.0`, or `net11.0` after applications move | Do not retain an EOL target merely to have two LTS targets |
| .NET 12 (LTS) is generally available and .NET 10 remains supported | `net10.0`, plus `net12.0` once applications target it | `net10.0`, or `net12.0` after applications move | The newer LTS supersedes STS for library targeting |

## Polyfills

The root `Directory.Build.targets` links loose `src/.polyfills/*.cs` files into every C# project, unless `<EnablePolyfills>false</EnablePolyfills>` is set. The leading dot keeps the folder from reading as a project and out of the SDK's default file globs; keep the path lowercase, because Linux paths are case-sensitive. Preprocessor guards select definitions by framework; this is not a source generator and does not inspect referenced packages. Opt out when a dependency supplies competing types. No polyfill or runtime support packages are added.

- Types are internal and marked `[Microsoft.CodeAnalysis.Embedded]`, so consuming assemblies, including friend test assemblies, do not import duplicate definitions. Each project compiles its own copy. Keep `EmbeddedAttribute` `partial`: Microsoft.Testing.Platform, which TUnit uses, and Roslyn's generator helper add their own partial declarations, so a non-partial one fails with CS0260.
- Every polyfill file starts with `// <auto-generated/>` and `#nullable enable`. The comment makes analyzers (CA, IDE and StyleCop) skip the file, so polyfills can mirror framework API shapes without suppressions; compiler warnings still apply. Generated code defaults to a disabled nullable context, so the directive keeps nullable annotations and flow analysis as in the rest of the project. Start new polyfills with both lines.
- `IsExternalInit` is defined on older targets and forwarded to the runtime on .NET 5+, preserving init-setter signatures across multi-targeted builds.
- Compiler compatibility covers required members, unions and closed hierarchies, caller argument expressions, module initializers, custom interpolated-string handlers and collection builders, nullable flow attributes and trimming, AOT and single-file annotations. Consumers in other assemblies honor these attributes. `StringSyntax` hints serve only editors, for highlighting and validation, and leave out the C#, F# and Visual Basic identifiers that only .NET 11 has. Attributes do not supply runtime capabilities, handler implementations or span types.
- Static extension members supply the `ArgumentNullException`, `ArgumentException` and `ArgumentOutOfRangeException` throw helpers before .NET 8. Before generic math, zero/sign helpers accept comparable value types whose default represents numeric zero; use numeric types, not arbitrary structs. `ThrowIfNegative` does not flag decimal negative zero. Messages are not resource-localized copies of the runtime messages. The unsafe pointer overload of `ArgumentNullException.ThrowIfNull` is not supplied.
- Do not polyfill runtime types or helpers whose behavior or identity must match the framework: `Index`/`Range`, `System.Threading.Lock`, `TimeProvider`/`ITimer`/`PeriodicTimer` and `ObjectDisposedException.ThrowIf` are intentionally absent. Internal copies cannot be exchanged with public types from callers, tests or packages, and earlier copies diverged from the runtime. Use these APIs only on targets that provide them. Leave out attributes that the runtime checks by type, such as `StackTraceHiddenAttribute`, too: they compile but have no effect.

## Properties Set Centrally (Do Not Override)

These are configured in the root `Directory.Build.props` — do **not** set them in individual projects:

`LangVersion`, `Nullable`, `ImplicitUsings`.

## Native AOT Analysis

The root `Directory.Build.targets` turns on the AOT, trim and single-file analyzers for executables, meaning any `OutputType` of `Exe` or `WinExe`. It skips test projects and WPF, Windows Forms and MAUI apps, because the SDK disables trimming for WPF and Windows Forms and MAUI has its own AOT model. Web SDK projects also get the request delegate generator; without it, every Minimal API endpoint reports reflection warnings. The analyzers change no runtime behavior, but the generator replaces runtime-built endpoint delegates with generated code in every build, so endpoint tests exercise it. A project opts out by setting the property to `false`. Libraries get AOT analysis only through a .NET target, as the target framework policy describes.

Do not default `PublishAot` centrally. It also applies roughly 30 runtime feature switches to ordinary builds, including disabling reflection-based JSON serialization, so `dotnet run` and the managed Docker images would behave differently. It also adds the ILCompiler package to lock files. Set it per project through the [Native AOT workflow](../skills/dotnet-aot/SKILL.md).

## InternalsVisibleTo

The root `Directory.Build.targets` grants `InternalsVisibleTo` to `<AssemblyName>.Tests`, but only when the project declares no `InternalsVisibleTo` or `InternalsVisibleToSuffix` items of its own. A project that adds custom visibility must keep the test project's access explicitly:

```xml
<ItemGroup>
  <InternalsVisibleTo Include="MyProject.IntegrationTests" />
  <InternalsVisibleToSuffix Include=".Tests" />
</ItemGroup>
```

Each suffix becomes `<AssemblyName><Suffix>`; do not duplicate an entry the project already declares.
