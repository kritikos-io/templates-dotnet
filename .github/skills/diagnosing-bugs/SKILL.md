---
name: diagnosing-bugs
description: 'Diagnose bugs and performance regressions using local evidence and falsifiable checks. Use when: investigating an exception, incorrect result, flaky test, hang, regression or slow code; distinguishing root causes before a scoped fix and regression test.'
---

# Diagnosing Bugs

Turn the reported symptom into a discriminating check, test a local explanation and verify the original behavior after the fix.

## Authorities and Boundaries

- Follow the [C# conventions](../../instructions/csharp.instructions.md) for logging and code changes and the [test conventions](../../instructions/testing.instructions.md) for regression tests. Use [TDD](../tdd/SKILL.md) when a failing behavior can be captured in an executable test.
- A request to diagnose or review is evidence-only: inspect source, diagnostics and existing safe checks without editing files. An explicit request to fix authorizes the scoped implementation, regression tests and necessary reversible local probes, not unrelated changes.
- Work only in the current workspace. Preserve unrelated edits and user instrumentation. Checkout changes, bisection, live workers and shared-database access need separate explicit authorization. Do not access or instrument production hosts; ask for redacted evidence the user can collect instead.
- Redact secrets and private identifiers before displaying commands, outputs or artifacts. Use established secure configuration without printing resolved credentials. Request only the minimum redacted sample needed to discriminate the current explanation.

## Procedure

Apply the selected mode throughout: evidence-only diagnosis uses existing safe checks and reports proposed changes; new tests, saved reproductions, instrumentation, repairs and cleanup edits are fix-mode work. If diagnosis needs one of those edits to proceed, report the proposed check and request that specific scope before doing it.

1. **Anchor the symptom.** Record expected versus observed behavior and the exact error, input or timing condition supplied. Start from the named file, failing test, command or call site. Check relevant repository instructions and known ADR constraints without mapping unrelated parts of the system.
2. **Choose the cheapest useful check.** Prefer an existing failing test, fixture-driven CLI call, isolated HTTP/browser check or controlled performance measurement that reaches the reported path. Confirm what it actually tests; a successful process exit does not establish correct output, and a setup failure is not the reported bug.
3. **Form one local hypothesis.** Use nearby source, types, diagnostics and runtime evidence to state a cause and a prediction: what observation or small controlled change would disprove it? Prefer the explanation with the cheapest discriminating check. Add alternatives only when current evidence cannot separate them, not an arbitrary quota of theories.
4. **Probe the controlling path.** Inspect the abstraction that computes or mutates the behavior rather than stopping at a forwarding layer. Change or inspect one meaningful variable at a time. In evidence-only mode, use existing checks and report a proposed probe if it requires edits. In fix mode, make the smallest grounded change once the hypothesis and check are clear, then run that check immediately.
5. **Interpret the result.** If the result exposes a local defect consistent with the hypothesis, repair that slice in fix mode and rerun the same check; in evidence-only mode, report the defect and proposed correction. If it falsifies the hypothesis, move one nearby step to the code that more directly controls the behavior. For an ambiguous result, take one targeted observation that distinguishes the alternatives before expanding scope.
6. **Minimize when useful.** Reduce irrelevant inputs, setup and concurrency while preserving the original failure. A minimized test is useful only if it still represents the actual caller pattern. For flaky failures, record baseline and post-change reproduction rates under the same conditions; use controlled clocks, seeds and synchronization rather than adding sleeps to production code.
7. **Verify the fix.** Retain pre-change evidence and check the regression at the boundary that reaches the real failure. If a red result was not observed before the fix, report that gap instead of undoing user edits or manufacturing a failure. Rerun the original non-minimized scenario, relevant neighboring tests and required solution gates. A helper test that omits the failing interaction chain is not proof of repair.
8. **Clean up and report.** Remove only probes and throwaway artifacts introduced for this task, unless retaining them was agreed. Preserve user changes. State the supported cause, change, original-symptom result, regression coverage and remaining uncertainty. In evidence-only mode, report findings and proposed next actions without applying the fix.

## Difficult Cases

| Situation | Approach |
| --- | --- |
| No runnable reproduction is available | Use source, diagnostics, a redacted trace or a neighboring contract to narrow the cause. Label the hypothesis unconfirmed; request the smallest missing evidence rather than declaring success or editing speculatively. |
| A command cannot run as documented | Check working directory, installed tool, selected SDK, configuration and prerequisite state before blaming application logic. |
| Instrumentation is necessary | Prefer a debugger, existing counters or approved tracing. When logging is needed, follow the C# conventions: use source-generated `LoggerMessage` methods, and if the type is not already `partial`, present their options, making it `partial` or adding a separate logging type, and wait for the user's choice. Never fall back to inline logging calls. |
| Performance regressed | Establish representative baseline measurements, then compare the same workload after a scoped change. Report variance and environment; do not infer a speedup from compilation. |
| Failure involves schema, HTTP policy or DI ownership | Read the applicable [EF](../ef-migration/SKILL.md), [HTTP](../dotnet-http-integrations/SKILL.md) or [DI](../dotnet-dependency-injection/SKILL.md) workflow rather than bypassing its safety and contract checks. |

## Worked Scenario

A singleton worker cannot resolve a scoped handler. The exception names the lifetime mismatch, but the worker's entrypoint only forwards to shared registration code.

1. Read the worker registration and constructor dependency chain. Predict that resolving the worker in an isolated provider with scope validation will expose the same mismatch.
2. Writing that isolated check adds a test, so in diagnosis-only mode propose it and request that scope first. With it, use safe substitutes for external dependencies and confirm that the failure comes from the lifetime contract, not missing credentials or an unrelated missing registration.
3. For an authorized fix, create and await a per-operation scope instead of retaining the scoped handler in the singleton. Validate the same composition and the handler's success/failure disposal behavior.
4. For diagnosis only, report the cause, that change and its verification plan without editing the registrations or adding tests beyond the agreed probe.

| Acceptance case | Expected result |
| --- | --- |
| Exception is raised by setup, not the reported path | Separate the setup blocker from the application hypothesis |
| First probe contradicts the proposed cause | Revise the explanation using the result, not a series of unmeasured patches |
| Diagnosis requires a new fixture or logging change | Propose the discriminating check and obtain edit scope before proceeding |
| A minimized fixture omits the multi-caller failure | Retain or restore the interaction needed to detect the original bug |
| Reproduction requires live credentials or a production host | Request redacted evidence or a safe local fixture; do not collect secrets or access the host |
| Only compilation succeeds after a change | Report behavior as unverified, not fixed |

## Verification

After the scoped checks, run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root. In evidence-only mode, report failures without editing files to repair them.

Report actual executed test counts and existing failures. No projects, an invalid solution configuration, a zero-match filter or an unavailable dependency cannot establish a passing regression suite. In fix mode, update affected documentation with verified behavior; for customization changes, also use the [skill checks](../README.md#validation). Existing failures outside the requested slice remain reported blockers, not permission for unrelated repairs.
