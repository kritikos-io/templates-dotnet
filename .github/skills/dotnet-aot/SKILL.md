---
name: dotnet-aot
description: 'Assess, implement or validate .NET Native AOT for libraries, CLIs, workers and Minimal APIs. Use when: reviewing PublishAot, trimming or source-generation compatibility; investigating native publish warnings; choosing toolchains or verifying a native artifact on its target platform.'
---

# .NET Native AOT

Treat Native AOT as an explicitly selected deployment mode, with compatibility established for a concrete workload and target rather than the repository as a whole.

## Authorities and Boundaries

- Follow the [MSBuild](../../instructions/msbuild.instructions.md), [C#](../../instructions/csharp.instructions.md) and [test conventions](../../instructions/testing.instructions.md). Preserve central package versions, inherited properties, TUnit and existing test helpers.
- Use [upgrades](../dotnet-upgrade/SKILL.md) for SDK/TFM changes, [Docker builds](../docker-build/SKILL.md) for the existing pipeline, and [API conventions](../../instructions/aspnet-api.instructions.md) for routes, authorization and Problem Details. Do not introduce a controller-first policy or replace the Docker pipeline with an upstream template.
- Consult the selected release's [Native AOT guidance](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/), [cross-compilation rules](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/cross-compile) and [ASP.NET feature matrix](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/native-aot). Reverify version-sensitive claims on each use.
- Assessment and design requests report without editing. An explicit implementation request authorizes only the agreed application, AOT settings and compatibility changes. SDK/toolchain installation, native publishing or benchmarks not included in that request, deployment, live-service calls, commits and package publication need separate authorization. Required repository build/test gates still apply.
- Keep a managed path for incompatible workloads. Do not set `PublishAot` repository-wide, drop a retained library target or change persistence, authentication or globalization merely to make a native publish succeed.

## Procedure

1. **Select the workload.** Identify the actual executable, roles, selected SDK/TFM, Release dependency graph, approved RIDs, native dependencies and deployment base. Inspect conditional package references, serializers, configuration binding, DI discovery, authentication and data-access paths. For libraries, record retained targets and actual consuming executables.
2. **Assess compatibility.** Trace the candidates in the table below against reachable code and exact dependency versions. Lexical searches are useful triage only: comments can produce false positives, and aliases, wrappers or transitive dependencies can hide risks. A clean search is not AOT proof.
3. **Present the decision.** Report managed, AOT candidate or blocked for each workload, with evidence, required changes, target/toolchain constraints and the checks still needed. Ask only about unresolved trade-offs; an upgrade request alone does not select AOT.
4. **Apply the agreed settings.** Set `PublishAot` and related AOT properties in the selected executable's project file, as Microsoft recommends, never in root properties or targets or in a publish profile, because `*.pubxml` files are gitignored. Beyond enabling native publish, `PublishAot` applies runtime feature switches to ordinary builds, such as disabling reflection-based JSON, and adds the ILCompiler package to the project's `packages.lock.json`; commit that lock-file change with it. The root targets already run the AOT analyzers for executables other than tests, WPF, Windows Forms and MAUI apps, plus the request delegate generator for the Web SDK, unless a project sets them to `false`; for those projects, native publish diagnostics are the first evidence. The Docker `publish` stage passes `PublishAot=false`, so its images stay managed. A reusable library that must work in Native AOT applications follows the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks): it adds the applications' framework next to `netstandard2.0` and sets `IsAotCompatible` only for `net8.0`-compatible targets, because the analyzers cannot run on `netstandard2.0`, where the property only raises NETSDK1210. The [polyfills](../../instructions/msbuild.instructions.md#polyfills) declare the trimming, AOT and single-file attributes for `netstandard2.0`, so annotated code compiles for both targets without `#if`; only the .NET target's build analyzes them. This is not a request to publish it as a native binary. Intentional native shared-library exports are a separate interop contract covered by [native library guidance](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/libraries).
5. **Prove generated behavior.** Cover actual JSON root types, collections, polymorphic subtypes and converters with generated metadata. Check configuration binding and options validation independently, including file/environment overrides and values that might silently remain at defaults. Reuse existing source generators and registrations; preserve the C# rules for logging and explicit approval before changing a type to partial.
6. **Publish deliberately.** Use matching TFM, RID, AOT settings and dependency settings for restore and publish. Do not reuse an unrelated restore with `--no-restore`. Review all trimming/AOT diagnostics in the complete application closure; annotations must describe real data-flow guarantees, not conceal unbounded reflection. Do not blanket-suppress IL2xxx/IL3xxx warnings or adopt experimental provider tooling implicitly.
7. **Run the actual artifact.** Test the native executable on each approved architecture and runtime base with isolated dependencies. Verify configuration, serialization, authorization, endpoints or worker behavior, cancellation and shutdown. Check required native libraries, libc, ICU/time-zone data, non-root permissions and entrypoint names. Managed development tests cannot establish native deployment correctness.
8. **Measure and report.** Compare managed and AOT using the same hardware, configuration and representative workload: startup to readiness, memory, artifact/image size, throughput/latency and build time. Keep measurements separate from upstream claims. Report `candidate`, `blocked` or `validated for <TFM/RID/workload>` with exact evidence and outstanding checks, not fleet-wide readiness.

## Compatibility Candidates

| Surface | Evidence needed |
| --- | --- |
| Runtime loading, emit, proxies or expression compilation | Reachability, supported generation/interpretation behavior and actual package support |
| Reflection or runtime generic construction | Bounded types and correct preservation/generation metadata; reflection is not categorically forbidden |
| JSON and configuration | Generated metadata covers real inputs and populated options, not just default fixtures |
| Minimal API hosting | Version-specific endpoint, auth, middleware and OpenAPI support; `CreateSlimBuilder` is not a drop-in behavioral equivalent |
| EF/provider or RPC serializer | Exact supported version and query/serialization paths; a compiled model or framework category alone is insufficient |
| Library compatibility flags | Analyzer evidence across retained targets plus consumer native publish tests, not a property-only promise |

## Native Publish and Platform Checks

After approving the executable, AOT settings, TFM, RID and available toolchain, a native publish can use:

```shell
dotnet publish src/<Project>/<Project>.csproj -c Release -f <ApprovedTFM> -r <ApprovedRID> -o artifacts/aot/<Project>/<ApprovedTFM>/<ApprovedRID>
```

The root `PublishDir` is shared by every target framework, RID and mode, so give each publish its own `-o` folder, and publish the managed baseline with `-p:PublishAot=false`. That restore rewrites `packages.lock.json` without ILCompiler; return the file to its committed content afterwards rather than committing the rewrite. Cross-OS Native AOT compilation is not supported; use an approved builder running the target OS, such as an appropriate container or VM. Cross-architecture builds need the documented linker, libraries and sysroot; a RID or emulation alone is not proof of a compatible native toolchain. On Linux, match glibc versus musl and build against a distribution compatible with the deployment base. Check actual supported architectures rather than imposing an upstream amd64/arm64 rollout policy.

The Docker pipeline publishes for the default `RUNTIME_ID` (`linux-musl-x64`) from the glibc-based SDK image, which has no native toolchain, so its publish stage passes `PublishAot=false` and images stay managed even when a project sets it. A native image needs an agreed stage with a musl-compatible builder, such as an Alpine SDK image with `clang` and `build-base`. The publish stage points the entrypoint at the evaluated `AssemblyName`, which also names the native executable. Treat required pipeline changes as a separate agreed edit, following its existing stage and runtime-selection guardrails.

## Worked Acceptance Cases

These cases are review/test-design inputs, not evidence that a native artifact has already been built.

| Case | Expected result |
| --- | --- |
| A normal build passes but native publish emits warnings | Investigate or report a blocker; do not declare compatibility |
| Options bind in managed tests but a native override stays at its default | Test the actual generated binding path and correct it before validation |
| A `netstandard2.0` library must work in Native AOT applications | Keep `netstandard2.0`, add the applications' framework and set `IsAotCompatible` for that target only |
| Requested RID differs from the available builder OS | Report the missing target-OS builder, not an unsupported publish attempt |
| Provider AOT support is experimental or unverified | Keep managed deployment or obtain an explicit experimental scope |
| Native startup improves but workload latency regresses | Report both measurements and retain the agreed managed fallback |

## Verification

Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root. Report executed test counts and existing failures. Native publishing and actual target smoke checks are additional gates, not substitutes for these solution checks. Update affected project READMEs with supported deployment targets and verified limits. For changes to this skill, follow the [skill validation workflow](../README.md#validation); metadata/link validation does not execute native builds or these acceptance cases.
