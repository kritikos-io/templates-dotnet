---
name: scripting-tests
description: 'Write, run and troubleshoot tests for repository PowerShell scripts with Pester 5: behavior tests through the real script interface, a pinned Pester saved under ignored artifacts, temporary workspaces, fake commands on PATH, exit codes and output, alongside existing self-test harnesses. Use when: adding or changing a .ps1 script or its tests; .NET test projects belong to dotnet-test-platform.'
---

# Script Tests

Test scripts through the interface their callers use: arguments in, exit code, output and files out. Repository scripts are tooling, so their tests must never reach real services, credentials or the working tree.

## Authorities and Boundaries

- [Test platform](../dotnet-test-platform/SKILL.md) owns .NET test projects, and [TDD](../tdd/SKILL.md) owns test-first sequencing. The [skill validation workflow](../README.md#validation) owns how the agent-skill validator is provisioned and run.
- `write` adds or changes tests for a script. `run` executes an existing suite. `troubleshoot` diagnoses a failing or empty run and changes tests or scripts only when a fix is requested.
- Downloading Pester, adding a test runner or wiring tests into a pipeline is a tooling change that needs agreement. Never point a test at real credentials, remote systems or the user profile.
- Existing harnesses stay authoritative: `.github/scripts/Test-AgentSkills.ps1 -SelfTest` runs the validator's built-in cases. Pester adds process-level coverage; it is not a mandated migration of an existing harness.

## Repository Setup

- Scripts require PowerShell 7.4 or newer. Provision Pester like the validator's YAML module, pinned and saved under the ignored `artifacts/agent-tools` folder:

  ```powershell
  Save-Module -Name Pester -RequiredVersion <PinnedVersion> -Repository PSGallery -Path ./artifacts/agent-tools -Force
  ```

- No Pester version is pinned yet. For the first suite, propose the newest stable 5.x release from PSGallery and, once agreed, record it in this skill in place of `<PinnedVersion>`; the `Save-Module`, `Import-Module` and `#Requires` lines must all use it.
- Import that exact version before invoking Pester. Windows PowerShell ships an old Pester that module autoloading can otherwise pick up.
- Place tests in `.github/scripts/tests/`, named `<Script>.Tests.ps1` and starting with `#Requires -Modules @{ ModuleName = 'Pester'; RequiredVersion = '<PinnedVersion>' }`. The repository's `tests/` folder belongs to .NET test projects.

## Writing Tests

1. **Run the real interface.** Invoke the script as a child process with `pwsh -NoProfile -File <Script> <Arguments>` and assert `$LASTEXITCODE`, output and changed files. An uncaught terminating error under `$ErrorActionPreference = 'Stop'` exits with code 1. Unit-test a helper directly only when it carries genuinely tricky logic, and dot-source a script only when it guards its main body against dot-sourcing; adding such a guard is a script change.
2. **Isolate each test.** Build fixtures under `$TestDrive` with paths from `Join-Path`, and pass them through parameters such as the validator's `-RepositoryRoot`. Never write to the repository working tree, the user profile or real configuration, and read from the working tree only the script under test and the pinned tools under `artifacts/agent-tools`.
3. **Fake external commands.** Place a small executable named like the real tool first on `PATH` so it records its arguments and simulates outcomes, or `Mock` PowerShell commands in-process. A child process inherits environment variables, so set `PATH` and `PSModulePath` for it explicitly.
4. **Cover every path:** success, each distinct error, the no-op path, `-WhatIf` where supported and an idempotent rerun. For scripts that write files, assert the exact changed surface and that a failure leaves no partial writes.
5. **Use synthetic data only**, such as `example.com` URLs and placeholder identifiers, and name each test for the behavior it proves.

Pitfalls: normalize line endings before comparing text, because Windows writes CRLF; data-driven `-ForEach` titles expand at run time, so a name filter can silently match nothing; and `pwsh -File` cannot pass an array argument.

## Running

```powershell
Import-Module ./artifacts/agent-tools/Pester/<PinnedVersion>/Pester.psd1
$configuration = New-PesterConfiguration
$configuration.Run.Path = './.github/scripts/tests'
$configuration.Run.PassThru = $true
$result = Invoke-Pester -Configuration $configuration
'{0}: {1} passed, {2} failed, {3} skipped, {4} failed containers, {5} failed blocks' -f $result.Result, $result.PassedCount, $result.FailedCount, $result.SkippedCount, $result.FailedContainersCount, $result.FailedBlocksCount
```

Treat a `Result` other than `Passed`, or zero executed tests, as a failure: a test file that fails discovery counts only as a failed container. No workflow currently runs script tests, so propose where they should run before wiring any.

## Other Languages

The repository's scripts are PowerShell. If Python or Bash scripts are added, apply the same principles with pytest or bats-core, and agree on the tooling and its pinning before introducing it.

## Worked Scenario

The skill validator needs process-level tests for its exit codes.

1. Create a skill tree under `$TestDrive` containing one valid `SKILL.md` and, for a second case, one with a missing description.
2. The validator looks for `powershell-yaml` under the given repository root before falling back to an installed module, so prepend the repository's `artifacts/agent-tools` folder to `PSModulePath` for the child process.
3. Run `pwsh -NoProfile -File .github/scripts/Test-AgentSkills.ps1 -RepositoryRoot <Fixture>` for each case. Assert exit code 0 with the validated-skills message, then exit code 1 with the validation failure.

| Acceptance case | Expected result |
| --- | --- |
| A test reads the real `.github/skills` tree | Rewritten to use a `$TestDrive` fixture |
| The pinned Pester is absent | Reported with the `Save-Module` command, not replaced by another version |
| A failing command exits 0 | Reported as a script defect and fixed only when requested; never relax the test |
| A suite reports zero executed tests | Treated as a failure |
| A script calls `gh` or `curl` | Faked on `PATH`, with no network access |

## Verification

Run the affected suite and report executed, passed, failed and skipped counts, plus `./.github/scripts/Test-AgentSkills.ps1 -SelfTest` when the validator changes. Then run the [solution gates](../dotnet-test-platform/SKILL.md#commands) as the repository gates, and follow the [skill validation workflow](../README.md#validation) for changes to this skill.
