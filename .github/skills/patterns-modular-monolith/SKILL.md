---
name: patterns-modular-monolith
description: 'Design, implement, audit or troubleshoot .NET modular monoliths in which one release image serves several configured runtime roles. Use when: defining module boundaries and dependency direction, selecting modules and workers per role, gating Minimal API endpoints and OpenAPI documents by role, running finite jobs such as migrations from the same artifact, or validating worker lifecycle, replica ownership and role-aware health checks.'
---

# Modular Monolith

Build one application artifact and compose its runtime responsibilities deliberately. The same image can serve an API, run selected workers, combine compatible responsibilities or execute a finite administrative task. A new purpose does not automatically need another project, Dockerfile, image or service.

## Authorities and Boundaries

- This skill owns module composition, runtime role contracts and module dependency direction. [Ports and adapters](../patterns-ports-and-adapters/SKILL.md) owns integration contracts and provider substitution, [dependency injection](../dotnet-dependency-injection/SKILL.md) owns lifetimes, factories and scopes, and [architecture review](../patterns-architecture-review/SKILL.md) owns codebase-wide smells and realignment.
- Use the [API conventions](../../instructions/aspnet-api.instructions.md) for routes, endpoint groups and Problem Details, [HTTP integrations](../dotnet-http-integrations/SKILL.md) for outbound clients, [EF migrations](../ef-migration/SKILL.md) and [Docker builds](../docker-build/SKILL.md) for schema changes and images, the [observability conventions](../../instructions/observability.instructions.md) for telemetry and flags, [dotnet-new-project](../dotnet-new-project/SKILL.md) for new hosts and [new-adr](../new-adr/SKILL.md) for consequential boundary decisions.
- `design` proposes module and role boundaries without edits. `apply` implements the requested module or role and documents its contract. `audit` reports composition, lifecycle and isolation findings without changes. `diagnose` traces one missing endpoint, dependency failure, duplicate worker, unexpected shutdown or readiness problem from role selection to its owning code, and fixes it only when asked.
- Preserve the existing module granularity and hosting mechanism unless changing them is in scope. One assembly and several module assemblies are both valid; a folder name alone does not enforce a boundary. A new module assembly sets `<IsPackable>false</IsPackable>`, targets the applications' framework as a host-internal project under the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks), keeps package versions central, is registered in `Solution.slnx` under the [solution conventions](../../instructions/solution.instructions.md) and gets its own `<Project>.Tests` project; dotnet-new-project covers only reusable libraries and hosts.
- Running live workers or jobs, applying schema changes, deploying, stopping replicas and changing shared-environment configuration each need explicit authorization. Required build and test gates still apply. No local skill covers distributed leadership, orchestrator manifests or a command-line framework; follow the application's existing mechanism and official documentation, and ask before introducing one.

## Workflow

### 1. Trace the Existing Host

1. Read the READMEs, ADRs and code. Trace the entry point, composition root, configuration binding and validation, role selection, module registration, hosted services, endpoint mapping, health checks and shutdown. Separate documented intent from executed code.
2. Trace the image. `docker/Dockerfile` publishes one `PUBLISHED_PROJECT` on a `RUNTIME_BASE`, and its generated entrypoint forwards container arguments to the application, so roles can be selected by environment or arguments without a rebuild. Schema changes have their own `migrations` target.
3. Inventory shared services, assembly scanning, endpoint groups, any controllers or hubs, workers, finite jobs and health registrations. Find what actually enforces each gate: registering a service or naming a module does not gate its endpoints.
4. Reuse existing hosting helpers before adding a dispatcher or selection abstraction, and record their empty, unknown, duplicate, completion, cancellation and exception semantics.
5. Map compile-time references and actual cross-module calls using Layered Boundaries below.

### 2. Define the Module and Role Matrix

For every affected role, record:

| Role | Selection | Required modules | Exposed surfaces | Work and ownership | Lifecycle | Health and resources |
| --- | --- | --- | --- | --- | --- | --- |

Keep three axes separate. A **module** is a capability with owned implementation, contracts and declared dependencies. A **role** is a supported composition of modules in one process from the shared image. **Replica ownership** says whether work runs on every replica, per queue partition or under a single owner. Enabling a worker in one process does not mean one execution across replicas, and processes sharing an image do not share in-memory channels, caches or locks.

Confirm ambiguous choices: default or empty selection, supported combinations, implicit prerequisites, run-once versus daemon behavior and required readiness. Bind the selection from `builder.Configuration` into a validated options type and check it before registering modules, treating it as an immutable startup snapshot; never build a service provider to read it. Role selection is not an OpenFeature flag: flags change behavior inside registered code but cannot add or remove registrations, hosted services or mapped endpoints after startup.

### 3. Compose Without Accidental Coupling

1. Keep `Program` wiring-only, with one registration and one mapping extension per module, such as `AddCatalogModule` and `MapCatalogEndpoints`. Register only active paths, register shared prerequisites once, and keep business logic out of the composition root.
2. Validate the selection and its prerequisites before launching work. Reject unknown or unsupported selections explicitly; a permissive default can turn a typo into a role that does nothing or everything. Do not require credentials or connections for inactive modules.
3. Gate every surface consistently. Map a module's endpoint group only for roles that select it. MVC controllers, if the application has them, also need application-part or feature-provider filtering, because conditional DI registration does not hide compiled controllers. Hubs and other surfaces need their own gates. A disabled route must be absent, not merely forbidden or hidden from OpenAPI, and enabled routes keep their authorization.
4. Decide what the OpenAPI documents describe. Build-time generation runs application startup inside `dotnet build` and the Docker build, so the documents in `artifacts/OpenApi/` reflect whichever roles that configuration selects. Select the documented roles explicitly in the configuration that build-time startup reads, keep that path free of credentials, connections and live calls, and verify the generated files.
5. Cross module boundaries only through the owning module's contract. Do not reach into another module's `DbContext`, internal types or private persistence, resolve services through a locator, or add interfaces, events or a plugin framework for speculative reuse.
6. Give each role only the external access and credentials it needs. Runtime gates are not a security or dependency-isolation boundary: an inactive module's code still ships in the image.

### 4. Lifecycle and Operations

- **Supervision:** run each worker as a hosted service that propagates the host's cancellation token and awaits its cleanup; never fire and forget. Create a scope per unit of work for scoped dependencies, and bound channels, queues, retries and concurrency, because co-hosted roles share CPU, memory and external quotas.
- **Failure policy:** decide which faults stop the process and which are retried. Check `HostOptions.BackgroundServiceExceptionBehavior` and the actual exit-code path rather than assuming a stopped host exits with a failure code.
- **Finite jobs:** use an explicit mode, parsed before server startup, that builds only the dependencies it needs, starts no web listener and returns a meaningful exit code. Run schema changes through the EF migration bundle and the `migrations` image as an external step ordered before rollout. Never migrate from a worker in every replica or append a terminating job to a combined role, where stopping the host would also stop the API.
- **Replica ownership:** classify each worker as per replica, partitioned consumer, single owner or finite job. A singleton registration is not a distributed singleton; single-owner work needs an explicit leadership or partitioning mechanism, and standby replicas keep serving traffic and probes.
- **Health:** liveness asks whether the process can continue and must not fail on an optional dependency or leadership contention. Readiness asks whether the selected role can do its required work now: an idle consumer is healthy, and a dead required loop is not. Tag checks per role and map only the applicable ones. A worker-only role may expose probes but not the business API.
- **Deployment:** keep the application image digest identical across application roles, which differ only in arguments, environment, resources, probes and scaling; the EF `migrations` image is a separate artifact built from the same commit. In Compose, add role services to the root `compose.yaml`, never to `docker/compose.sample.yaml`, reusing the same build with role-specific environment rather than adding images.

### 5. Layered Boundaries

Logical presentation, application, domain and infrastructure layers can share one process and one image; a physical tier is an independently running boundary, not a namespace or project. A typical direction runs from endpoints to application, from application to domain and contracts, from adapters to the contracts they implement, and from the host to concrete registrations.

| Unit | May reference | Must not |
| --- | --- | --- |
| Module contracts | Nothing module-specific | Expose EF entities, `DbContext`, `IQueryable` or provider types |
| Module application | Its own contracts and other modules' contracts | Reference its adapters or another module's internals |
| Module adapters | The application contracts they implement | Hold business policy |
| Host | Module applications and adapters | Contain module logic beyond registration and mapping |

Prefer a synchronous in-process call when the caller needs an immediate outcome. Introduce events only for independent reactions with defined ordering, delivery and failure semantics; an in-process event does not reach independently deployed roles. Keep one writing owner per table or key family, with other modules reading through the owner's contract. Remove cycles at the real responsibility boundary, not by hiding them behind `IServiceProvider`, reflection or an indiscriminate shared project.

Enforce only what can be proven. Across assemblies, assert allowed project references and review public signatures for leaked types. Within one assembly, use namespace or type-level checks or explicit review, because project references cannot detect forbidden calls. Check assembly scanning and dynamic resolution separately.

### 6. Validate the Supported Compositions

1. Parse and validate valid, duplicate, empty, unknown and incompatible selections.
2. Build a service provider for each supported composition, including those with modules disabled, with scope and build validation and safe substitutes as the DI workflow describes.
3. Verify route and OpenAPI presence and absence per role with host-level TUnit tests. `WebApplicationFactory` needs `Microsoft.AspNetCore.Mvc.Testing`, added with a central version and agreement if the tests do not already use it.
4. Verify one launch per intended worker, combined startup, finite completion, faults, host cancellation, cleanup and exit codes.
5. Verify health per role, including idle workers and standby replicas.
6. Only with authorization, validate containers: the same application image digest in every application role, checking startup, progress and shutdown as well as health, against fake or isolated dependencies.

Report the implementation, supported roles, how each boundary is enforced, the checks executed and the live behavior left unverified. "One image builds" is not proof that every role works.

## Worked Scenario

One API image must also run an inventory consumer and apply schema migrations.

| Role | Active modules | Web exposure | Lifecycle |
| --- | --- | --- | --- |
| API | Catalog | Catalog routes and probes | Daemon scaled by HTTP load |
| Worker | Inventory consumer | Probes only | Daemon with partition ownership |
| Combined | Catalog and inventory | Catalog routes and probes | Daemon sharing one failure and resource budget |
| Migration | None; the `migrations` image runs the EF bundle | None | Finite step before rollout |

| Acceptance case | Expected result |
| --- | --- |
| Selection lists the same module twice in different case | One effective module and no duplicate registration |
| Selection contains an unknown name | Startup fails validation instead of running an idle container |
| Worker role starts | No catalog routes or OpenAPI operations, and no catalog credentials required |
| Inventory consumer throws | The defined failure policy applies and sibling work is cleaned up |
| Consumer has no messages | Ready and live; zero throughput is not a failure |
| Migration fails | Nonzero exit and rollout blocked |
| Combined role receives shutdown | Both lifecycles cancel and drain within the grace period |

## Verification

- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root and report executed test counts. Composition, route and lifecycle tests use substitutes rather than live dependencies.
- In `apply`, and in `diagnose` when a fix was requested, update the project README with the supported roles, their selection settings, exposed surfaces and operational contract; `design` and `audit` list it as a follow-up instead. Follow the [skill validation workflow](../README.md#validation) for changes to this skill.
