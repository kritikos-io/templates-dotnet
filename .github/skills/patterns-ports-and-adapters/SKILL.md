---
name: patterns-ports-and-adapters
description: 'Design, implement, audit or troubleshoot ports and adapters (hexagonal architecture) in .NET: application-owned contracts, inbound and outbound adapters, provider substitution, anti-corruption mapping and shared contract tests. Use when: isolating an external system, adding or replacing a provider, extracting a seam for testing, or judging whether an abstraction earns its cost; not for mandatory project splitting or one interface per class.'
---

# Ports and Adapters

Put policy on the application side of a deliberate contract and keep technology-specific behavior in its adapter. Add a boundary only where it buys real substitution, isolation or testability.

## Authorities and Boundaries

- [Modular monolith](../patterns-modular-monolith/SKILL.md) owns module layout, runtime roles and project boundaries. This skill owns behavior across one integration seam, which needs neither a monolith, several projects nor separate deployments. [Architecture review](../patterns-architecture-review/SKILL.md) owns codebase-wide smells, including speculative abstraction.
- Use [dependency injection](../dotnet-dependency-injection/SKILL.md) for provider selection and lifetimes, [HTTP integrations](../dotnet-http-integrations/SKILL.md) for transport adapters, [EF migrations](../ef-migration/SKILL.md) for persistence schema and [new-adr](../new-adr/SKILL.md) when a seam needs a durable decision. Follow the [C#](../../instructions/csharp.instructions.md) and [test](../../instructions/testing.instructions.md) conventions. The official [architecture guidance](https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures) explains inward dependencies; its project layout is not mandatory.
- `design` and `audit` report evidence and options without edits. `apply` implements the requested seam and nothing more. `troubleshoot` traces one failing seam, such as a provider outcome mapped to the wrong result or a fake that diverges from its adapter, to its owning code, and changes it only when a fix is requested. Extracting a seam does not authorize live external calls, destructive provider tests, packages outside central package management or commits.

## Reuse Before Defining a Port

Many framework abstractions already are well-specified ports. When one carries the required semantics, inject it instead of wrapping it:

| Capability | Existing abstraction |
| --- | --- |
| Outbound HTTP | Typed clients from `IHttpClientFactory` |
| Time and timers | `TimeProvider` |
| Configuration | `IOptions<T>` with validation |
| Caching | `HybridCache` or `IDistributedCache` |
| Files | `IFileProvider` |
| Chat and embedding models | `IChatClient` and `IEmbeddingGenerator` |
| Device and OS services in MAUI | Essentials interfaces, per the [MAUI workflow](../dotnet-maui/SKILL.md#reuse-essentials) |
| Persistence unit of work | EF Core `DbContext`; a generic repository wrapper adds nothing unless a use case needs a narrower contract |

Wrapping such an abstraction only to rename it, or to make mockable what already is, is speculative abstraction. Define a port when the application needs a capability expressed in its own terms, such as a document lookup, and no existing contract carries the required semantics.

## Workflow

1. **Trace the use case** from input through application policy to external effect before extracting anything.
2. **Name the reason for the seam:** existing alternate providers, a test substitute the current design prevents, an external contract, or technology coupling that blocks the requested change. Do not add an interface per class or a generic repository or plugin framework.
3. **Name the capability and its owner.** Separate inbound adapters, such as Minimal API endpoints, workers and message handlers that invoke use cases, from the outbound ports a use case needs. Inspect actual references and public signatures, not folder or interface names.
4. **Define the semantics before choosing adapter APIs**, and ask about material trade-offs:

   | Concern | Contract question |
   | --- | --- |
   | Authority | Who owns the source of truth, and can results be stale? |
   | Validation and authorization | What trusted caller context is required, and who checks it? |
   | Absence | Is not-found an expected typed result, distinct from dependency failure? |
   | Mutation | What are the commit point, idempotency scope and ambiguous-outcome behavior? |
   | Concurrency | Is there a revision or precondition, and what counts as a conflict? |
   | Cancellation | Does cancellation stop the work or only the wait, and could an effect already exist? |
   | Resources | Who owns returned streams or leases, and when are they released? |
   | Limits | What bounds payload size, paging, duration and parallelism? |

5. **Map at the adapter.** Keep application DTOs as records independent of SDK, EF and transport types, and never return entities, `IQueryable`, provider models or provider status strings across the port. Map only recognized provider outcomes and let unexpected failures follow the application's exception policy; catching everything and returning `null` or `false` hides faults. An anti-corruption mapping translates concepts and preserves distinctions such as pending versus completed or conflict versus unavailable.
6. **Compare providers honestly.** Expose capability-specific contracts or reject unsupported operations explicitly; never emulate success or reduce every provider to an unusable lowest common denominator.
7. **Wire at the composition root.** Place the contract beside its application service or in an existing contracts assembly rather than a new project for one interface. Select adapters through existing mechanisms such as keyed services or validated options, so application code holds no SDK construction, provider switch or service locator. Per-request selection needs a trusted selection contract and authorization; never let an untrusted string choose a type, endpoint or credential.
8. **Update every consumer together:** mappers, configuration, test fakes, contract documentation and READMEs. A narrow seam inside one assembly can be enough; avoid unrelated restructuring.

## Shared Contract Tests

- Write the contract cases once in an abstract TUnit test class, and run them against each adapter and fake through a derived class marked `[InheritsTests]` that supplies the subject. Name tests `MethodName_Condition_ExpectedResult`.
- Cover required success, absence, recognized errors, cancellation, duplicate requests, unsupported operations and tenant or data isolation. Keep provider-specific conformance, such as serialization, SQL, locking or quotas, in separate adapter tests.
- Use a hand-written fake whose documented behavior matches the contract for the shared cases, and NSubstitute for interaction checks in application unit tests. An in-memory fake with immediate visibility cannot prove an eventually consistent provider's guarantees, and fake success is not provider compatibility.
- Test HTTP adapters with scripted handlers as the HTTP workflow describes. Mark derived classes that run against a real provider with `[Category("Integration")]` and skip them with `Skip.Unless` when their isolated resource is not configured, so the [solution gates](../dotnet-test-platform/SKILL.md#commands) exclude them by default; run them only against isolated resources the user authorizes.
- Verify dependency direction separately: an interface with a mock proves that a seam exists, not that the boundary is sound.

## Worked Scenario

An application needs a tenant-scoped document lookup served by an upstream HTTP service, and its tests need a substitute.

1. Define `IDocumentLookup.FindAsync(DocumentLookupRequest, CancellationToken)` in the application. It returns a `DocumentSummary` record, or `null` only for an authorized missing document, and the request carries a trusted tenant scope and key rather than a URL or SDK object.
2. Implement the HTTP adapter with a typed client: map upstream not-found to `null`, success to a validated summary and other outcomes to the existing error contract. Do not add a `SaveAsync` for a hypothetical writer.
3. Register the adapter at the composition root, write the shared contract suite, and run it against the adapter with a scripted handler and against the fake.

| Acceptance case | Expected result |
| --- | --- |
| Authorized existing document | Required fields and revision returned |
| Missing document | `null`, never fabricated content |
| Same key in another tenant | No cross-tenant result |
| Cancellation before the lookup | Cancellation observed |
| Upstream unavailable | Explicit failure, never `null` |
| Invalid upstream fields | Validation failure, not a partial summary |
| Application code references the HTTP SDK | Rejected; only the adapter and host see it |

## Verification

- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root and report executed test counts, distinguishing mapping and handler tests, provider-backed tests and live conformance.
- Report the seam's purpose, contract owner, allowed dependency direction, provider differences, tests executed and limitations. Do not claim the application is hexagonal because an interface exists, and follow the [skill validation workflow](../README.md#validation) for changes to this skill.
