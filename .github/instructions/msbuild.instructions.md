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
- The [polyfills](#polyfills) let `netstandard2.0` code use records, `init` accessors, `required` members, `^` and `..`, nullable, trimming and other compiler attributes, the C# 15 union and closed types, and many newer APIs, such as the throw helpers that analyzers suggest. Features that need runtime support cannot be polyfilled.

| Scenario | Library targets when `netstandard2.0` is not enough | Tests | Rationale |
| --- | --- | --- | --- |
| .NET 10 is current LTS and .NET 8 remains supported | `net8.0;net10.0` | `net10.0` | Both LTS versions remain supported; older STS is not part of this policy |
| .NET 11 (STS) is generally available and .NET 8 is out of support | `net10.0`, plus `net11.0` only once applications target it | `net10.0`, or `net11.0` after applications move | Do not retain an EOL target merely to have two LTS targets |
| .NET 12 (LTS) is generally available and .NET 10 remains supported | `net10.0`, plus `net12.0` once applications target it | `net10.0`, or `net12.0` after applications move | The newer LTS supersedes STS for library targeting |

## Polyfills

The root `Directory.Build.targets` adds the [Meziantou.Polyfill](https://github.com/meziantou/Meziantou.Polyfill) source generator to every C# project; a project opts out with `<EnablePolyfills>false</EnablePolyfills>`. The generator looks each polyfill up in the compilation and emits only what the target framework and the project's references lack, as `internal` types and extension members marked `[Microsoft.CodeAnalysis.Embedded]`. That covers `IsExternalInit`, the `required` member and nullable attributes, the trimming and AOT annotations, `Index` and `Range`, the C# 15 `UnionAttribute`, `IUnion` and `IsClosedTypeAttribute`, `UnreachableException`, `System.Threading.Lock`, and newer APIs such as the throw helpers, `string` overloads and LINQ methods. Its [supported polyfills](https://github.com/meziantou/Meziantou.Polyfill#supported-polyfills) list is the reference; build to confirm.

- `Directory.Packages.template.props` pins the version, and a repository overrides it in `Directory.Packages.props`. A new version can add or change generated members, so after updating it build a `netstandard2.0` and a .NET target.
- `[Embedded]` hides the generated types from other assemblies, including test projects admitted by the automatic `InternalsVisibleTo`, which would otherwise see two definitions and fail with CS0433. Never define `MEZIANTOU_POLYFILL_SKIP_MICROSOFT_CODEANALYSIS_EMBEDDEDATTRIBUTE`.
- Because the generator checks the compilation, a referenced package that provides a type publicly, such as `Microsoft.Bcl.Memory` for `Index` and `Range`, takes the polyfill's place without conflicts.
- The generator does not forward `IsExternalInit`. `src/Polyfills/TypeForwards.cs`, which is not listed in `Solution.slnx`, is compiled into projects that also target `netstandard` and forwards it on their .NET targets. Without the forward, a `netstandard2.0` library compiled against another library's `init` setters throws `MissingMethodException` once an application loads that library's .NET build.
- With version 1.0.173 the generated code adds about 220 KB to a `netstandard2.0` assembly and 33 KB to a `net10.0` one, without a measurable build-time cost. To trim it, set `MeziantouPolyfill_ExcludedPolyfills` to prefixes of XML documentation IDs, such as `M:System.Linq.AsyncEnumerable.`. Do not use the `MeziantouPolyfill_IncludedPolyfills` allowlist: it omits polyfills that the selected ones depend on, such as `StackTraceHiddenAttribute`, and its prefixes also match related members, so builds break on some targets.
- Polyfills are internal, so a public API that takes or returns `Index`, `Range` or `IAsyncEnumerable<T>` needs the official package (`Microsoft.Bcl.Memory`, `Microsoft.Bcl.AsyncInterfaces`).
- Some features stay out of reach. Slicing an array with a range needs `RuntimeHelpers.GetSubArray`, so on `netstandard2.0` slice strings or spans instead. Span-based polyfills and collection builder methods need `ReadOnlySpan<T>`, which `netstandard2.0` has only through the `System.Memory` package. Default interface members, static abstract members, inline arrays and ref fields need runtime support and cannot be polyfilled.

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
