---
name: patterns-architecture-review
description: 'Assess application architecture for evidence-backed smells and plan a proportionate realignment of code to an agreed component view. Use when: a codebase is convoluted or hard to change, checking dependency cycles, inverted dependencies, hub components, leaky boundaries, shared data ownership or speculative abstraction, or rearranging folders, projects, namespaces and visibility to match a component view.'
---

# Architecture Review

Find where an application's structure costs its maintainers time, and propose the smallest change that removes that cost. Report a smell only when its cost to this codebase can be stated; departing from an idealized style is not a finding.

## Authorities and Boundaries

- Use [modular monolith](../patterns-modular-monolith/SKILL.md) for module boundaries, dependency direction and runtime roles, [ports and adapters](../patterns-ports-and-adapters/SKILL.md) for application-owned contracts and provider substitution, and [dependency injection](../dotnet-dependency-injection/SKILL.md) for composition-root and lifetime changes. Settle disputed boundaries with [grill-with-docs](../grill-with-docs/SKILL.md) and record a target architecture with [new-adr](../new-adr/SKILL.md) under the [ADR rules](../../instructions/adr.instructions.md).
- Follow the [C#](../../instructions/csharp.instructions.md), [MSBuild](../../instructions/msbuild.instructions.md), [solution](../../instructions/solution.instructions.md), [test](../../instructions/testing.instructions.md) and [documentation](../../instructions/documentation.instructions.md) conventions for moves, project files, boundary tests and diagrams.
- `assess` produces a findings report and changes nothing. `realign` plans moves toward an agreed target view and executes them only after the plan is approved. Neither mode changes behavior: realignment moves files, aligns namespaces, narrows visibility and reverses references; logic changes that a finding suggests are separate work.
- Keep findings and derived views in the conversation unless the user asks for repository documents. Posting to issues or pull requests needs confirmation. Realignment does not authorize commits, pushes, new packages or deployment; required build and test gates still apply.

## Views and Code Map

The review is only as good as its views. Treat existing diagrams, READMEs and ADRs as hypotheses and verify every element against source. When views are missing or stale, derive them read-only, top down:

1. **System context:** the system as one box, its actors and the external systems it exchanges data with.
2. **Containers:** separately running processes and owned data stores. Roles of one image count as separate containers only when deployed separately. Pause here so the user can correct boundaries before components are drawn.
3. **Components:** for each non-trivial container, five to twelve cohesive responsibilities named by the ports they provide and require, never by class. Derive them from registration groups, module or feature folders, namespaces, endpoint groups and recurring file-name prefixes in flat folders.
4. **Code map:** the table that makes a view actionable.

   | Component | Responsibility | Code location | Provides | Requires |
   | --- | --- | --- | --- | --- |
   | Name in the view | One sentence | Folders, namespaces or file patterns | Public interfaces or endpoints | Ports of other components or external systems |

Draw views as Mermaid `flowchart` diagrams following the documentation conventions. A target view that differs from current code belongs in a proposed ADR, not in documentation that describes the current system.

## Assess

1. **Obtain the views** as described above.
2. **Measure rather than estimate.** Derive from source and manifests: project and package references (`dotnet list <Project> reference`, `dotnet list <Project> package --include-transitive --no-restore`, because a restore can rewrite lock files; without restored assets, report package edges as unmeasured), namespace imports between component folders, constructor dependencies of each component's main types, file counts and sizes, partial-class spread, interface-to-implementation counts and their test substitutes, tables, cache keys or files written by several components, and change coupling from `git log` when history exists.
3. **Match smells** from the catalogue below. For each candidate, record the evidence, where it shows in the views and the concrete cost it causes or risks. Check its "not a smell when" condition before reporting.
4. **Rate each finding.** Severity reflects cost, and confidence from 1 to 10 reflects evidence quality. Report a finding below confidence 5 only as an open question.

   | Severity | Meaning |
   | --- | --- |
   | High | Blocks independent change or deployment, or creates a correctness or security risk |
   | Medium | Makes common changes slower, riskier or harder to review |
   | Low | Hinders understanding; fix when the area is next touched |

5. **Recommend proportionately.** Offer the smallest effective change with its expected benefit and cost. "Leave as is and record the decision" is valid, and often right for stable code nobody needs to change.
6. **Report.** Lead with a summary table (`#`, severity, smell, where, evidence, confidence), then one section per finding. Close with what was checked and found healthy, and with the measurements that would change a rating.

## Smell Catalogue

| Smell | Shows as | Evidence | Not a smell when | Smallest response |
| --- | --- | --- | --- | --- |
| Hidden components | Components exist only as file-name prefixes inside technical-layer folders | Files per prefix; typical changes touch one prefix across several layer folders | The container is small, roughly under thirty types, or each layer folder holds one component | Move files into component folders, then narrow visibility |
| Scattered component | One responsibility spread across many folders or projects | Locations per component; change coupling | The split follows a deliberate publication boundary, such as a contracts package | Consolidate, keeping only published contracts apart |
| Hub component | Far more edges than peers, a long constructor, many partial files or a very large type | Edge counts, constructor parameters, lines and partials per type, commits from unrelated features | A thin orchestrator or composition root with no logic of its own | Group members by the dependencies they use and extract the largest group into its own type; add a port only with a stated benefit |
| Dependency cycle | Edges both ways between components or projects | Project references; namespace imports | Never between projects; within one component it is ordinary | Move the shared type to its owner or introduce a port owned by one side |
| Inverted dependency | Core code references a host, UI, adapter, test project or provider SDK | Outward references; contracts defined in a consumer | The referenced unit holds only genuinely shared contracts and moving them would add a project for no other benefit; record that decision | Move the contracts to a project the core owns and reverse the reference |
| Leaky boundary | Components use another component's internals, or SDK and persistence types cross a port | Cross-component types missing from the code map's Provides column; public types used by one component | Immutable value objects that are part of the published model | Narrow visibility, then add the missing port or mapping |
| Shared data ownership | Several components write the same tables, keys or files | Entity, table and cache-key usage per component; migrations touched by several features | One writer while others read through its projection, or one owning component writes from several roles of one image; distinct components writing the same data remain a finding even in one image | Name one writing owner and route other writes through its port |
| Distributed monolith | Separately deployed services share a schema, logic library or release cadence | Shared logic packages, coordinated deployments, synchronous chains for one request | The services are documented roles of one modular monolith image | Merge into one deployable with configured roles unless independent scaling or release is a measured need |
| Chatty interaction | Calls across a network boundary inside loops, or long synchronous chains | Call sites in loops; request traces | Volumes are small and bounded and measured latency is acceptable | Batch, move the data closer or hand off asynchronously |
| Hidden coupling | Coordination through shared literals, configuration keys, cache-key conventions, reflection or registration order | Identical literals across components; order dependencies; service-locator calls | The shared key is one constant owned by one component | Make the dependency explicit as a typed option, constant or port owned by one side |
| Speculative abstraction | Ports with one implementation, no test substitute and no plausible second provider; pass-through layers | Interface-to-implementation counts; test usage; forwarding methods | The port isolates an external system behind application-owned types, enables a needed test substitute or is a published contract; a wrapper that only renames an SDK's types and calls isolates nothing | Inline it; never recommend a new port without a stated benefit |
| Orphan component | No incoming edge from any entry point | No registration, route or caller; flags never enabled | It is wired through a configured role or discovery the views missed; correct the view instead | Delete it |
| Unmappable structure | No components view under about fifteen boxes without arbitrary grouping, or everything connects to everything | The groupings attempted while drawing and why each failed | The container is genuinely simple | Agree a target view, then realign one component at a time, starting with the most frequently changed |

## Realign

Use realignment when the user asks to make the code resemble a view, for example "rearrange the classes to match the components view".

1. **Fix the target.** Agree the target components view and code map. When it differs from the current structure, offer to record it as a proposed ADR through [new-adr](../new-adr/SKILL.md), and write one only if the user agrees. Documentation keeps describing current code until the move lands, and accepting the ADR remains the user's decision.
2. **Diff the maps.** For each component, list files whose location differs from the target, types crossing component boundaries and references pointing the wrong way.
3. **Plan phases that each keep the build green**, lowest risk first:
   1. Move files into component folders with `git mv`, without changing namespaces or code.
   2. Align namespaces with the new folders beneath the inherited `Kritikos.<Project>` root namespace.
   3. Narrow visibility: make types `internal` when no other component uses them, and route remaining use through the component's ports. The root targets already grant `InternalsVisibleTo` to `<AssemblyName>.Tests` while the project declares none of its own; a project that declares any must add `<InternalsVisibleToSuffix Include=".Tests" />` as well. Never add `InternalsVisibleTo` between modules to bypass a boundary. In packable projects, public types and their namespaces are published API: keep them, or list each break and agree a major version before steps 2 and 3.
   4. Break wrong-direction references by moving the shared contract to its owner or introducing a port owned by the consumer.
   5. Split into projects only for a measured need, such as independent release, enforced isolation or build time. A component project that only the solution's applications use sets `<IsPackable>false</IsPackable>`, targets the applications' framework as a host-internal project under the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks), keeps package versions central, is registered in `Solution.slnx` under the [solution conventions](../../instructions/solution.instructions.md) and gets its own `<Project>.Tests` project. A reusable library follows [dotnet-new-project](../dotnet-new-project/SKILL.md).
   6. Pin the new boundaries with TUnit tests in the existing test projects, such as allowed project references or namespace dependencies. Adding an architecture-testing package needs agreement and a central version.
4. **Confirm before executing.** Present the phases with their file counts and risks and wait for approval. Keep each phase a separate reviewable change: after it builds and tests green, stop and list its changed files, and start the next phase only when the user confirms. Commit only when asked. If a phase fails, stop, report the failure and the files it touched, and do not revert with Git unless the user asks.
5. **Keep coupled files in step.** Update `Solution.slnx` entries, `ProjectReference` paths and affected READMEs with each move, as the solution conventions require. After the final phase, update the views and code map.

## Worked Scenario

A Minimal API project keeps about 120 types in flat `Endpoints/`, `Services/` and `Models/` folders, and the user asks to rearrange them to match an agreed components view.

1. Derive the views and code map; recurring `Billing`, `Catalog` and `Shipping` prefixes across the layer folders confirm hidden components.
2. Measure: `BillingService` takes fourteen constructor dependencies and changes in most feature commits, while `IShippingRateProvider` has one implementation, reading an in-process rate table, and no test substitute.
3. Report hidden components (Medium), a hub component (Medium) and speculative abstraction (Low, recommending inlining), each with evidence and confidence.
4. On request, offer a proposed ADR for the target, write it only if the user agrees, and present phases: moves, namespaces, visibility, then a TUnit namespace-dependency test. Execute only after approval, running the build and tests after each phase.

| Acceptance case | Expected result |
| --- | --- |
| A 25-type project uses layer folders | No hidden-components finding |
| A port has one in-process implementation, no substitute and no plausible second provider | Reported as speculative abstraction; no new port recommended |
| A single-implementation port maps an external API to application-owned types | Not reported as speculative abstraction |
| A single-implementation port only renames an external SDK's types and calls | Reported as speculative abstraction; the SDK types still cross the boundary |
| Two projects reference each other | High-severity cycle, resolved by moving the contract to its owner or a consumer-owned port |
| Two features write the same table | Shared data ownership with one named writer |
| Evidence supports only confidence 4 | Listed as an open question, not a finding |
| A realignment is requested | ADR offered and phased plan presented; no files move and no ADR is written before approval |
| A move phase also edits namespaces or logic | Split into separate phases |

## Verification

- `assess` leaves the working tree unchanged, and every finding cites reproducible evidence.
- During `realign`, run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root after each phase, report executed test counts and stop at a failure instead of continuing.
- Boundary tests must be able to fail: before relying on one, introduce a deliberate violation in the working tree, confirm that the test fails, then remove the violation; do not check out an earlier revision to test it. Confirm that views, code map, solution entries and READMEs match the final structure, and follow the [skill validation workflow](../README.md#validation) for changes to this skill.
