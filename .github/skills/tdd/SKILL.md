---
name: tdd
description: 'Implement a requested feature or regression fix test-first using red-green-refactor. Use when: the user requests TDD, test-first development or failing-test-first regression coverage. Follow repository test conventions.'
---

# Test-Driven Development

Build one observable behavior at a time: demonstrate the failure, make the smallest correct change, then improve the design while tests stay green.

## Authorities and Boundaries

- Follow the [test conventions](../../instructions/testing.instructions.md), [C# conventions](../../instructions/csharp.instructions.md) and [MSBuild conventions](../../instructions/msbuild.instructions.md). Reuse TUnit, NSubstitute and existing fixtures; keep package versions central. The [test platform](../dotnet-test-platform/SKILL.md) owns test-project setup and commands, and [scripting-tests](../scripting-tests/SKILL.md) owns tests for repository scripts.
- Identify the requested contract, its callers and the nearest useful existing tests before adding files or abstractions. Prefer behavior visible to callers over assertions about private structure.
- An implementation request authorizes the scoped test/code changes, not unrelated refactoring, live integration calls, database changes, new tooling, commits or publication. A request to review a test plan remains read-only.
- Select the smallest boundary that can detect the actual requirement. Reuse an established boundary without asking again; ask only when the choice changes scope, cost, public behavior or required infrastructure.

## Procedure

For a test-plan review, inspect the baseline and propose coverage in steps 1-2, then report using step 8 without entering the edit cycle. For an implementation request, follow the full procedure. Required validation still follows the Verification section.

1. **Establish the baseline.** Inspect the working tree and the relevant implementation, call site and tests. Run the nearest existing check when available. Record existing failures, missing SDKs and unavailable services rather than treating them as new regressions.
2. **Propose the behavior set.** Include a happy path, documented boundaries/edge cases and expected exceptions as required by the test conventions. Identify the first small behavior and what its test can and cannot prove. This is a coverage plan, not an instruction to write all tests before learning from implementation.
3. **Red.** Add one focused test using the existing project and fixtures. Derive its expected result independently from the requirement, a worked example or a known-good fixture. Run it and verify that it fails for the intended missing or incorrect behavior, not a syntax error, failed restore, invalid configuration or broken setup. When the test needs a member that does not exist yet, first add a minimal declaration that compiles, such as one throwing `NotImplementedException`; a compile error is not a red test. If it already passes, check whether the behavior exists or the test misses it before changing production code; do not manufacture a failure.
4. **Green.** Make the smallest production change that correctly satisfies that behavior. Run the same focused test immediately. If it still fails, repair this slice before adding the next test or widening the change.
5. **Refactor while green.** Remove meaningful duplication or clarify the touched design without changing its contract. Keep the existing public API unless a change is part of the agreed task. Re-run the affected tests after refactoring; do not defer all design work to a later review or invent interfaces for hypothetical consumers.
6. **Repeat vertically.** Choose the next behavior from the coverage plan, adjusted by evidence from the previous cycle. Keep each cycle independently verifiable. Avoid a large batch of speculative failing tests followed by a large implementation batch.
7. **Verify the completed change.** Run affected neighboring tests and the required solution gates below. Check the original caller or workflow when the unit-level boundary cannot establish the complete contract. Update affected READMEs and examples alongside public API or configuration changes.
8. **Report evidence.** Name the behaviors covered, the observed red/green outcomes, test counts and checks not executed. Distinguish a passing focused test from compatibility across providers, target frameworks or deployment environments.

## Test Design

- Keep assertions about the contract. Renaming a private helper should not invalidate a behavior test.
- Use independent expected values. Repeating the production algorithm in the assertion can reproduce the same bug and is not an independent oracle.
- Substitute external boundaries, clocks, randomness and failure conditions when needed for isolation. Existing internal substitutions can also be appropriate when they expose the contract under test; avoid a blanket ban or a wholesale mocking rewrite.
- Assert call counts or ordering when they are part of the behavior: mutation replay, resource disposal, transaction boundaries or a documented sequencing requirement. Distinguish these from checking incidental helper calls.
- Prefer deterministic gates, isolated fixtures and controlled time over sleeps or live services. A fake proves local behavior, not provider compatibility or production readiness.
- Cover meaningful branches and expected failures rather than enforcing one assertion per test. Group assertions that describe one coherent result; split independent behaviors.

## Worked Scenario

A reservation client must not repeat a mutation when the response is lost after the server accepted it.

1. In the existing client tests, use a fake transport that records the mutation and then simulates a lost response. Assert one side effect and the documented uncertain-outcome result.
2. Run the test through the actual retry configuration. Confirm that the current behavior violates the requirement; a fake that bypasses the resilience pipeline is not a valid red test.
3. Correct only the mutation replay behavior. Re-run the test, then neighboring read-retry and cancellation tests.
4. Refactor the touched policy wiring if needed while these checks stay green. Do not send a real reservation to establish the result.

| Acceptance case | Expected result |
| --- | --- |
| Failure comes from test setup or restore | Fix or report the setup blocker; do not claim a behavioral red |
| New test already passes | Establish whether coverage is sufficient or the test misses the requirement; do not claim an observed red |
| Request is only to review a test plan | Inspect and propose coverage without adding tests, implementation or refactoring |
| Assertion recomputes the production algorithm | Replace it with an independent expected result |
| Retry count is part of the mutation contract | Assert attempts/side effects, not only the final response |
| Internal structure changes without behavior change | Contract tests remain useful without rewriting implementation assertions |
| No executable test project exists | Create one as the test platform's repository setup describes when the request covers it, otherwise ask; do not claim coverage or add dummy tests |

## Verification

For implementation, run the focused test after each substantive edit. In either mode, run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root without changing source to repair unrelated failures.

Inspect executed test counts. An empty suite, zero-match filter, cached command or failure before discovery is not evidence that the behavior passed. Use the [test platform's](../dotnet-test-platform/SKILL.md#commands) syntax for narrowing a run, checking installed help instead of assuming VSTest switches. For changed customizations, also follow the [skill validation workflow](../README.md#validation); its metadata/link checks do not execute these scenarios.
