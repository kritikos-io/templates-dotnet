---
name: dotnet-dependency-injection
description: 'Design, implement, audit or diagnose .NET dependency injection. Use when: fixing registration or resolution failures, captive dependencies, singleton/scoped/transient lifetimes, keyed providers, shared-instance aliases, hosted-service scopes, disposal or composition tests.'
argument-hint: '[design|apply|audit|diagnose] [service or composition root]'
---

# .NET Dependency Injection

Make construction, lifetime and ownership explicit using the existing container and composition boundaries.

## Authorities and Boundaries

- Follow the [C# conventions](../../instructions/csharp.instructions.md), [MSBuild conventions](../../instructions/msbuild.instructions.md) and [test conventions](../../instructions/testing.instructions.md). Keep package versions central and use TUnit and existing NSubstitute helpers for tests.
- Use the official [DI guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines) for framework behavior. Verify APIs against the project's actual framework and package versions.
- For HTTP client/handler lifetimes, use [outbound HTTP](../dotnet-http-integrations/SKILL.md); for `DbContext` model or schema changes that need a migration, use [EF migrations](../ef-migration/SKILL.md), while `DbContext` registration and lifetime stay in this workflow. Load the [observability conventions](../../instructions/observability.instructions.md) when changing telemetry or flag registration.
- `audit` and `diagnose` report evidence without edits; `design` proposes a composition without implementing it; `apply` changes only the requested registrations and consumers. Infer an explicitly requested fix as `apply`; ask only if the intended operation is ambiguous.
- Do not replace the container, invent an interface/factory for every class, or change public contracts as an incidental wiring fix. Graph inspection does not authorize constructing live integrations, database access, deployment, commits or pushes.

## Procedure

1. **Trace actual resolution.** Inspect the composition root, extension methods, assembly scans, conditional registrations, keyed/named selection, hosted services and callers. Record effective registration order and how single-service resolution differs from `IEnumerable<T>`. Do not stop at the first registration matching a type name.
2. **Record the graph.** For each affected service, identify implementation, lifetime, dependencies, mutable state, consumers, construction owner and disposal owner. A singleton is one instance per root provider, not a distributed singleton. Look for accidental extra providers before adding registrations.
3. **Choose lifetimes from requirements.** Keep request/unit-of-work state scoped. A singleton requires appropriate shared ownership and thread safety throughout its captured dependencies. Do not capture a DbContext, scoped options snapshot or ordinary factory-managed typed HTTP client in a singleton. A transient captured by a singleton is effectively retained; its mutable state and disposal still require review.
4. **Keep factories at composition boundaries.** Reuse existing registration helpers. Do not call `BuildServiceProvider` inside registration code to resolve dependencies, hide a service locator in business logic, or block on asynchronous initialization in a DI factory. Use explicit async startup or operation methods instead. Independently scoped work must be awaited inside its scope, using async scope disposal when required.
5. **Define selection behavior.** Establish startup-only versus per-operation selection, valid keys, defaults, unknown/missing values and reload support. Invalid configuration must not silently select a different provider. Validate the selected composition without requiring credentials for inactive integrations unless the application's contract explicitly requires them.
6. **Check identity and ownership.** Register shared state once and make aliases resolve that instance rather than independently constructing each interface implementation. Caller-supplied instances remain caller-owned; container-created services follow container ownership. Factory aliases of disposable instances can be tracked more than once: do not assume reference identity guarantees a single disposal. Use an existing single-owner pattern or non-owning facade as appropriate, and verify disposal behavior explicitly.
7. **Apply the complete local change.** Update affected registrations, consumers, test substitutions, options validation and configuration examples together. Preserve unrelated registrations and documented selection behavior. Update the project's README when its setup, provider choices or public registration method changes.
8. **Validate and report.** Follow the checks below. Report the effective graph and identity/lifetime changes, behavior preserved or intentionally changed, tests executed and remaining concurrency or external-integration assumptions.

## Worked Scenario

A singleton hosted worker consumes a process-local broker through two interfaces and handles each job with a scoped handler backed by a DbContext.

1. Trace both interface registrations. If they independently construct brokers, they do not share the queue; select one broker instance per root provider and aliases for its views.
2. Keep the job handler and DbContext out of the singleton's constructor. Create an async scope per job, resolve the handler there and await processing before disposing the scope.
3. Substitute database/external integrations in composition tests. Resolve every supported provider branch explicitly; container validation cannot inspect arbitrary factory bodies.
4. If the broker is disposable, establish one effective disposal owner and test the alias registrations. Do not treat successful resolution or shared identity as proof of correct cleanup.

| Acceptance case | Expected result |
| --- | --- |
| Resolve broker views from one root | Both refer to the intended shared broker |
| Process two separately scoped jobs | Each receives its own handler/context and releases them after completion |
| Processing fails or is cancelled | Scope disposal completes and no job task escapes its scope |
| Singleton directly captures a scoped handler | Scope validation rejects the composition |
| Provider key is unknown or required registration is absent | Clear configuration/resolution failure, not silent fallback |
| External instance or disposable alias is registered | Cleanup follows the documented ownership contract without unintended duplicate disposal |

## Verification

- Use existing TUnit tests and fixtures first. Enable `ValidateScopes` and `ValidateOnBuild` in an isolated test provider where supported, then resolve the affected closed-generic/keyed/factory branches using safe substitutes. Validation alone does not cover open generics, factory bodies, thread safety or real integration behavior.
- Cover shared identity, per-scope isolation, unsupported selection, missing dependencies and disposal on success, failure and cancellation. Use async disposal for async-only resources; never dispose an injected dependency merely because its consumer is finishing.
- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root and report actual test counts. In read-only modes, keep files unchanged; tests that need unavailable live dependencies are blocked, not passing.
- Update affected consumer documentation and follow the [skill checks](../README.md#validation) when editing customizations. Do not claim production concurrency safety from a passing graph-resolution test.
