---
name: dotnet-test-platform
description: 'Configure, run, migrate or troubleshoot .NET tests on Microsoft.Testing.Platform with TUnit: global.json runner selection, test projects under tests/, central packages, dotnet test commands, tree-node filters, categories, skips, coverage and TRX reports, exit codes, and Docker or editor test steps. Use when: adding a test project, changing how tests run, or diagnosing discovery, filter, coverage or zero-test failures.'
---

# .NET Test Platform

This repository runs tests on Microsoft.Testing.Platform (MTP) with TUnit. Configure projects and commands for that platform deliberately: VSTest-era packages, flags and habits either fail outright or silently run nothing.

## Authorities and Boundaries

- The [test conventions](../../instructions/testing.instructions.md) own the framework, naming and structure, and `tests/Directory.Build.props` owns shared test-project properties; do not restate them. Use [TDD](../tdd/SKILL.md) for test-first work, the [MSBuild conventions](../../instructions/msbuild.instructions.md) for packages and the single test target framework, [Docker builds](../docker-build/SKILL.md) for the image `test` stage, and [dotnet-new-project](../dotnet-new-project/SKILL.md) when scaffolding a test project together with its subject.
- `audit` reports runner, package and command drift without edits. `configure` adds or changes test projects and settings. `migrate` replaces VSTest-era setup. `troubleshoot` diagnoses one failure from command output, and changes configuration only when a fix is requested.
- The required solution gates run as usual, and the full gate below excludes integration tests. Tests that need credentials, live services or shared resources must not run without explicit authorization: drop the filter only when the user authorized them for this run, and report the exclusion otherwise. Do not list user secrets or environment variables to find out whether their configuration exists. Never write a resolved secret to test output.

## Repository Setup

- `global.json` selects MTP through `"test": { "runner": "Microsoft.Testing.Platform" }`. Keep it: without it, `dotnet test` falls back to VSTest and rejects MTP syntax.
- Test projects live in `tests/<ProjectUnderTest>.Tests/`, inherit `tests/Directory.Build.props` and are registered in `Solution.slnx` under `/tests/`, because the full gate runs only listed projects. The root targets grant `InternalsVisibleTo` to `<AssemblyName>.Tests` only when the subject declares no `InternalsVisibleTo` or `InternalsVisibleToSuffix` items; a subject that declares its own must also add `<InternalsVisibleToSuffix Include=".Tests" />`. The root targets also add the NSubstitute analyzers whenever NSubstitute is referenced.
- A TUnit project is an executable: set `<OutputType>Exe</OutputType>` and reference `TUnit`, plus `NSubstitute` when mocking, as versionless `PackageReference` items with versions in `Directory.Packages.props`. Do not add a `Main` method, because MTP generates the entry point. Give it one literal `TargetFramework`, the applications' framework under the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks), never the subject's `netstandard` or multi-target list, and a `ProjectReference` to the subject.
- Never add `Microsoft.NET.Test.Sdk`, VSTest adapters or Coverlet: they break TUnit discovery or only work with VSTest. The `TUnit` package already includes the Microsoft code coverage and TRX report extensions.
- The root props copy `testconfig.json` into every test project's output. Its `codeCoverage` section configures the coverage extension, and its source exclusions currently use Windows path separators, so check them before relying on coverage from Linux or Docker runs. `xunit.runner.json` is copied only for projects that reference xUnit and does not affect TUnit.

## Commands

Run from the repository root so `global.json` applies. On the .NET 10 SDK and later, pass platform and TUnit options directly, without a `--` separator. The solution gates are `dotnet build Solution.slnx` followed by the full gate; the [repository guidelines](../../copilot-instructions.md) require both.

| Purpose | Command or option |
| --- | --- |
| Build, the first gate | `dotnet build Solution.slnx` |
| Full gate | `dotnet test --solution Solution.slnx --treenode-filter "/*/*/*/*[Category!=Integration]"` |
| Full gate with authorized integration tests | `dotnet test --solution Solution.slnx` |
| One project | `dotnet test --project tests/<Project>.Tests/<Project>.Tests.csproj` |
| One class | `--treenode-filter "/*/*/<Class>/*"` |
| One test | `--treenode-filter "/*/*/<Class>/<Method>"` |
| One category | `--treenode-filter "/*/*/*/*[Category=Integration]"` |
| All but one category | `--treenode-filter "/*/*/*/*[Category!=Integration]"` |
| Preview a selection | `--list-tests` with the same filter |
| Require a minimum | `--minimum-expected-tests <Count>` |
| Coverage | `--coverage --coverage-output-format cobertura` |
| TRX report | `--report-trx --results-directory <Directory>` |

- The filter path is `/<Assembly>/<Namespace>/<Class>/<Test>`, with `*` wildcards and one `[...]` property group per segment. VSTest `--filter`, `--collect` and `--logger` options are not supported.
- Quote every filter: PowerShell on Linux and macOS expands an unquoted `*` into file paths before the test runner sees it.
- Preview narrow or live selections with `--list-tests` before running them, and treat zero executed tests as a failure.
- One exception: a test project whose tests are all integration tests exits with code 8 under the full gate. Confirm with `--list-tests` that every test in it is an integration test and report the project as excluded, not passed. Ask before adding `--ignore-exit-code 8` anywhere, including the Docker `test` stage.

## Categories and Skips

- Mark tests that touch configuration, credentials or external services with `[Category("Integration")]`, and keep them read-only against shared services.
- Mark tests that must never run in the full gate, such as destructive or manually triggered checks, with `[Explicit]`; they run only when a filter selects them specifically.
- When required configuration is absent, skip with `Skip.When` or `Skip.Unless` and a clear reason, so contributors without access still get a clean run. Read configuration from test settings, user secrets locally and environment variables in CI; tracked files hold only synthetic values.

## Exit Codes

| Code | Meaning |
| --- | --- |
| `0` | Every selected test passed |
| `2` | At least one test failed |
| `5` | Invalid arguments, such as an option whose extension package is not referenced |
| `8` | No tests ran, or every selected test was skipped under the strict zero-tests policy |
| `9` | Fewer tests ran than `--minimum-expected-tests` requires |

Do not suppress codes with `--ignore-exit-code` to make a gate pass. The [platform troubleshooting guide](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-troubleshooting) lists the remaining codes.

## Troubleshooting

| Symptom | Check first |
| --- | --- |
| `dotnet test` rejects `--solution` or `--project` | The current directory lacks this `global.json`, so VSTest mode is active |
| Zero tests discovered | A test project missing from `Solution.slnx`, `Microsoft.NET.Test.Sdk` present, a missing `TUnit` reference, non-public or unmarked test methods, or a filter that matched nothing |
| `hostfxr` or entry-point errors | `OutputType` is not `Exe`, or a hand-written `Main` conflicts with the generated one (`CS8892`) |
| "No test projects were found" in the Docker `test` stage | Missing restore state: the stage needs the restore output and the same package cache |
| Coverage includes test or sample sources | `testconfig.json` exclusion patterns versus the path separators of the running OS |
| Inotify limits are exhausted on Linux | Pass `--environment DOTNET_USE_POLLING_FILE_WATCHER=1` instead of changing host limits |
| `The solution configuration '\|' is invalid` | The solution lists no projects: register any project you created, otherwise report the gate as blocked rather than adding a dummy project |

## Worked Scenario

A new library needs its first test project.

1. Create `tests/<Library>.Tests/` with `OutputType` set to `Exe`, the single test `TargetFramework`, a `ProjectReference` to the library and versionless `TUnit` and `NSubstitute` references, adding both versions to `Directory.Packages.props`, and register it in `Solution.slnx` under `/tests/`.
2. Write tests named `MethodName_Condition_ExpectedResult`, following Arrange, Act, Assert.
3. Run `dotnet test --project tests/<Library>.Tests/<Library>.Tests.csproj --list-tests`, then the full gate, and report executed, passed, failed and skipped counts.

| Acceptance case | Expected result |
| --- | --- |
| A test project references `Microsoft.NET.Test.Sdk` | The reference is removed and discovery verified |
| A command uses `--filter "Category=Integration"` | Rewritten as a quoted tree-node filter |
| An integration test lacks credentials | Skipped with a reason, not failed |
| A destructive check exists | Marked `[Explicit]` and excluded from the gate |
| A run reports zero tests | Treated as a failure and investigated |
| Coverage is requested from a Docker run | Exclusion patterns checked against Linux paths |

## Verification

Run the solution gates from the repository root, and report executed, passed, failed and skipped counts and any integration exclusion. A successful exit with zero tests, or a skipped integration test, is not evidence of the behavior it covers. Follow the [skill validation workflow](../README.md#validation) for changes to this skill.
