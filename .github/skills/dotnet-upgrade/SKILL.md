---
name: dotnet-upgrade
description: 'Assess or upgrade .NET SDKs, target frameworks and NuGet dependencies using verified release guidance. Use when: upgrading .NET, updating packages, reviewing breaking changes or deprecated APIs, assessing prerelease readiness, or finding worthwhile modernization opportunities.'
argument-hint: '[audit|upgrade] [target framework or package family]'
---

# .NET Upgrade

## Scope and Authorities

- `audit` researches and reports without editing. Use it by default for assessment or modernization-opportunity requests; enter `upgrade` only when implementation is explicitly requested. `upgrade` implements the requested migration and required compatibility fixes, not every optional modernization it enables.
- Work only in the current repository or explicitly named workspace roots. Preserve unrelated edits, supported consumers and package holds.
- Read the [MSBuild conventions](../../instructions/msbuild.instructions.md), [C# conventions](../../instructions/csharp.instructions.md) and [test conventions](../../instructions/testing.instructions.md). Load the [API conventions](../../instructions/aspnet-api.instructions.md), [Docker conventions](../../instructions/docker.instructions.md) and [analyzer conventions](../../instructions/analyzers.instructions.md) when those surfaces are affected.
- Preserve Minimal APIs, TUnit, Microsoft.Testing.Platform, central package overrides and GitVersion. Reuse [ef-migration](../ef-migration/SKILL.md), [docker-build](../docker-build/SKILL.md) and [dotnet-release](../dotnet-release/SKILL.md) rather than duplicating their procedures.
- An upgrade does not authorize SDK/workload installation, live database access, deployment, package publication, commits or pushes. Establish those operations separately.

## Procedure

1. **Establish the baseline.** Inspect the working tree, solution, project files and inherited properties. Record the selected SDK, all retained TFMs, package sources/versions, lock files, tools, analyzers, generators, runtime identifiers and deployment platforms. Distinguish application targets from library compatibility commitments. Run the existing full-solution build and tests before editing when possible; record existing failures rather than inventing a clean baseline.
2. **Verify the target.** Consult the [support policy](https://dotnet.microsoft.com/platform/support/policy/dotnet-core), [official release records](https://github.com/dotnet/core/tree/main/release-notes), [upgrade guidance](https://learn.microsoft.com/en-us/dotnet/core/install/upgrade) and [breaking-change index](https://learn.microsoft.com/en-us/dotnet/core/compatibility/). Record the check date, release status and support lifetime. Read every crossed major release, including relevant ASP.NET Core, EF Core, compiler and container changes. Treat preview adoption as an explicit choice, not a consequence of `allowPrerelease` in `global.json`.
3. **Check ecosystem compatibility.** Verify each package family's actual published versions and supported frameworks from its publisher and configured feed. EF providers, test frameworks, generators and tools have independent release schedules; do not align version numbers mechanically or infer an unpublished package exists.
4. **Present the decision.** Separate the four categories below and link each affected usage to a version-relevant official source. Offer required migration only, migration plus recommended improvements, or individually selected improvements. Do not re-ask a scope already supplied. Public API, wire-format, schema, authentication, supported-target and `DOTNET_VERSION` changes require explicit agreement. Moving the applications to a new framework also moves `DOTNET_VERSION` and the test projects, so present it as one option. In `audit` mode, report the assessment and stop here; steps 5-7 are for an authorized `upgrade`.

   | Category | Record |
   | --- | --- |
   | Required migration | Owning SDK/TFM/package settings, compatibility fixes and deployment prerequisites |
   | Automatic gains | Benefits requiring no source rewrite; distinguish upstream measurements from local evidence |
   | Optional modernization | Concrete usages, expected benefit, effort, risk and proposed validation |
   | Breaking changes and deprecations | Affected APIs or diagnostics, behavioral changes and supported replacements |

5. **Apply the agreed change.** Update owning settings rather than replacing version strings indiscriminately. Put package overrides in `Directory.Packages.props` and preserve its final template import; never edit `Directory.Packages.template.props`. Preserve inherited properties and the runner configuration in `global.json`. Do not pin an SDK, drop a library TFM, adopt AOT, change image distribution or suppress new diagnostics incidentally. `ARG DOTNET_VERSION` in `docker/Dockerfile` follows the applications' framework under the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks): when the applications move, change it, every `DOTNET_VERSION` build argument in Compose files and the test projects' single target in the same change. Never give a library a target newer than the applications' framework. Regenerate existing lock files through restore.
6. **Align dependent surfaces.** Check actual SDK/runtime image availability, CI inputs and deployment runtime support. Update affected READMEs and examples alongside implementation. Review applicable instructions, skills and their templates for obsolete version assumptions, CLI syntax, preview flags and retired workarounds. Correct the owning customization rather than copying rules into consumers.
7. **Validate and report.** Follow the checks below. Report source/target versions, required fixes, chosen and deferred improvements, exact outcomes and remaining blockers. Do not equate compilation with behavioral compatibility or claim performance gains without representative measurements.

## Verification

Run from the repository root and record `dotnet --version`. Unless `global.json` pins a version, that is the newest installed SDK, previews included. Run the [solution gates](../dotnet-test-platform/SKILL.md#commands). When the local SDK differs from the target or the upgrade changed `DOTNET_VERSION`, also run `docker build -f docker/Dockerfile --target test .`, which uses the committed `DOTNET_VERSION`; if that default still differs from the applications' target, report the Docker pipeline as not upgraded. After a `DOTNET_VERSION` change, also build each application's `final` image and any `migrations` image, and smoke-test the application images through the [docker-build](../docker-build/SKILL.md) workflow: a framework-dependent image without the matching runtime fails only at startup.

- Verify every retained TFM and relevant configuration. Run Debug and Release separately when their dependency graphs differ; serialize builds that share outputs.
- Confirm discovered/executed test counts. An empty template or zero-match filter is not a passing behavioral suite. Use the repository's [MTP command syntax](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test), not VSTest-specific switches.
- Add focused checks for touched behavior: HTTP/OpenAPI contracts, provider-generated SQL, serialization, cancellation, publish/trimming or container startup as applicable. Database and live-service checks require a safe, authorized environment.
- Validate changed customizations with the [skill checks](../README.md#validation). Report unavailable SDKs, tools, services and skipped checks as unverified. Do not create a tracked upgrade report unless requested.
