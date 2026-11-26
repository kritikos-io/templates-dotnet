---
name: dotnet-http-integrations
description: 'Implement, audit or diagnose outbound .NET HTTP integrations. Use when: configuring IHttpClientFactory, typed/named clients, authentication handlers, token refresh, retries, idempotency, timeouts, streaming, pagination or fake-handler tests. Not for inbound API routing or gRPC.'
argument-hint: '[apply|audit|diagnose] [client or external integration]'
---

# .NET HTTP Integrations

Give each external API an explicit transport, failure and replay contract instead of scattering HTTP calls or retrying every failure.

## Authorities and Boundaries

- Follow the [C# conventions](../../instructions/csharp.instructions.md), [MSBuild conventions](../../instructions/msbuild.instructions.md), [test conventions](../../instructions/testing.instructions.md) and applicable [observability conventions](../../instructions/observability.instructions.md). Preserve source-generated logging, central package versions and TUnit/NSubstitute conventions.
- Use [dependency injection](../dotnet-dependency-injection/SKILL.md) for scopes and ownership. Inbound endpoints belong to the [API conventions](../../instructions/aspnet-api.instructions.md), not this workflow.
- Verify behavior against the installed versions and official [HTTP client factory](https://learn.microsoft.com/en-us/dotnet/core/extensions/httpclient-factory), [client lifetime guidance](https://learn.microsoft.com/en-us/dotnet/fundamentals/networking/http/httpclient-guidelines) and [HTTP resilience](https://learn.microsoft.com/en-us/dotnet/core/resilience/http-resilience) documentation. Use existing transport helpers before adding a new dependency.
- `audit` and `diagnose` report without edits. `apply` implements the requested integration or fix; ask if the intended operation is ambiguous. Changing mutation replay, externally visible deadlines or partial-success semantics requires agreement unless already explicit in the request.
- Implementing a client does not authorize live calls, credentials collection, load tests, deployment, commits or publication. Use isolated fake transports for validation. Never send private payloads, endpoints or identifiers to public research tools.

## Procedure

1. **Establish the contract.** Trace registrations, helpers, callers and tests. Record configured base address, allowed destinations, authentication/token lifecycle, operations, request/response limits, pagination, quotas and upstream error meanings. Consult the provider's current official contract when access policy or replay safety matters.
2. **Choose client lifetime.** Reuse typed clients for cohesive short-lived API surfaces or named clients created per operation for long-lived consumers. Do not separately re-register a typed client and replace its configured factory registration. Preserve an intentional long-lived client with configured connection lifetime rather than mechanically replacing it. Handler DI scopes are separate from request scopes; do not cache caller-specific credentials or request state in pooled handlers. Cookie-based sessions require an explicit isolation/lifetime design rather than a shared pooled cookie container.
3. **Bound execution.** Define caller cancellation, an overall operation deadline, per-attempt timeout, concurrency/rate limits and maximum attempts. Include retry delays, pagination and body consumption in the operation budget. With `ResponseHeadersRead`, returning headers does not bound subsequent stream reads; propagate cancellation and apply body-size/time limits through consumption. Do not copy illustrative timeout or pool values as workload requirements.
4. **Make replay deliberate.** Inspect global defaults, delegating handlers and caller retries before adding one intentional resilience pipeline. The standard resilience handler retries all methods by default; disable retries for unsafe methods unless the upstream contract, replayable content and the user's agreed semantics establish safety. Idempotent method names or an arbitrary idempotency header alone are not proof. Hedging also replays requests and requires the same scrutiny. Keep attempts within the agreed deadline and respect supported `Retry-After` behavior.
5. **Handle identity safely.** Attach per-call authorization without mutating shared default headers with caller-specific values. Bound token refresh and any 401 replay; coordinate refresh per credential/tenant so concurrent callers do not start an unbounded refresh loop or share the wrong identity. Validate configurable destinations and redirect behavior when input can influence URLs; do not disable certificate validation to make a connection succeed.
6. **Preserve error and ownership contracts.** Dispose owned request/response/content/stream resources, including failed attempts. If returning a stream, define who owns the response and how disposal/cancellation reaches it. Bound deserialization and pagination, detect repeated continuation tokens and distinguish absence, upstream failure and incomplete results. Do not turn authentication, transport or malformed-payload failures into empty collections or success.
7. **Connect implementation and documentation.** Update callers, DI, selected-provider validation, configuration examples and tests together. Keep application policy out of generic transport helpers. Redact authorization, cookies, signed URLs, payloads and private identifiers from logs/traces; inspect automatic client logging as well as custom messages. Update affected READMEs with the actual configuration and retry/error contract.
8. **Validate and report.** Use the cases below and existing fixtures. Report request/replay behavior, deadline and attempt budgets, error mapping, resource ownership, checks performed and upstream assumptions that isolated tests cannot prove.

## Worked Scenario

A catalogue client performs paged reads and creates reservations. The hypothetical provider permits one retry for transient read failures but supplies no reservation-idempotency guarantee. These are scenario inputs, not default production budgets.

1. Configure separate read and mutation behavior within the existing client design: a read has at most two attempts; a reservation POST is sent once. Inspect global resilience so it cannot silently add POST retries.
2. Use a scripted `HttpMessageHandler` in existing TUnit fixtures, with a reserved synthetic address such as `https://catalogue.example/`. Assert the method, path and relevant non-secret headers; the handler must never fall back to a real network call.
3. For reads, script 503 then valid 200 and count both attempts. For reservations, simulate a lost response after the fake records a side effect: surface an uncertain outcome rather than blindly submitting again.
4. Control delay/time using the installed pipeline's supported test facilities or gates, not wall-clock sleeps. Verify the total budget includes delays and body reading, not only receipt of response headers.

| Acceptance case | Expected result |
| --- | --- |
| Read receives 503 then valid 200 | Exactly two attempts and a valid result within the approved budget |
| Read has a permanent failure or malformed JSON | Contractual error, not empty success or unbounded retry |
| Reservation response is lost after the fake records creation | One attempt/side effect; uncertainty is preserved for reconciliation |
| Caller cancels or the operation budget expires | Pending retries, pagination and body consumption stop and resources are released |
| Concurrent callers need token refresh | Refresh is bounded and credentials do not cross caller/tenant boundaries |
| Pagination repeats a continuation token or exceeds a limit | Bounded failure or explicitly agreed partial result, not an infinite loop |
| Response body exceeds the allowed size | Reading stops at the enforced limit, including when Content-Length is absent |

## Verification

- Test through the actual registered client and resilience pipeline with a fake primary handler, not a helper that bypasses the policy under test. Cover exact attempts/side effects, status/error mapping, cancellation, timeout budgets, replayable content, refresh races, pagination and disposal. Reuse existing fixtures and do not add a competing test framework.
- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root. Report executed tests and blockers; no tests discovered is not a passing behavioral suite. In read-only modes, do not edit files to make the suite pass.
- A fake handler proves local behavior, not provider conformance, network reachability or deployed identity. Live reads require separate authorization; live writes, load and soak tests require their own explicit scope.
- Check affected documentation with [README authoring](../docs-readme/SKILL.md). When editing these customizations, follow the [skill validation workflow](../README.md#validation) and report untested discovery/invocation separately from metadata and link checks.
