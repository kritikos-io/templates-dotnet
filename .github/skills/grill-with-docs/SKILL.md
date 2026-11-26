---
name: grill-with-docs
description: 'Stress-test a software plan or design through focused questions and implementation evidence, with explicitly authorized glossary and ADR updates. Use when: the user asks to grill a design, resolve ambiguous requirements, sharpen domain terminology or capture agreed architectural trade-offs before implementation.'
---

# Grill with Docs

Resolve the decisions that matter to the requested design and, when authorized, record the resulting terminology and architectural rationale in their existing homes.

## Authorities and Boundaries

- Read relevant implementation, existing domain documentation and applicable instructions before asking questions answered by the repository. Follow [writing for agents](../writing-for-agents/SKILL.md) when drafting agent-facing documentation and the [documentation conventions](../../instructions/documentation.instructions.md) for READMEs.
- Architectural records belong to [new-adr](../new-adr/SKILL.md) and the [ADR editing rules](../../instructions/adr.instructions.md). Use their MADR format and acceptance/supersession rules rather than inventing a shorter competing format.
- Establish whether this is an interview-only discussion or includes documentation edits. An explicit request to record or update named documents authorizes those edits; otherwise keep proposed wording in the conversation until the user approves the write scope. Confirm that scope once, not again for every agreed paragraph.
- A design interview never authorizes implementation, type renames, new dependencies, database changes, infrastructure access, issue creation, commits or publication. A question answered in the conversation is not automatically acceptance of an ADR or approval to build the design.
- Work only in the current workspace, preserve unrelated edits and keep private identifiers out of external research. Read normal references using the available tools; this workflow needs no plugin, issue-tracker setup or mandatory subagents.

## Procedure

1. **Anchor the discussion.** State the goal, the part of the system in scope, important supplied constraints and the decision the user needs to reach. Reuse earlier answers. If the request already identifies a decision, start there instead of asking for a complete project brief.
2. **Gather nearby evidence.** Inspect the current implementation, configuration, callers and relevant ADRs or glossary. Consult primary documentation for version-sensitive claims. Distinguish observed behavior, required behavior and proposed changes; when they conflict, surface the disagreement instead of silently choosing one as the truth.
3. **Map unresolved decisions.** Identify the choices that affect behavior, interfaces, ownership, failure recovery, security, cost or compatibility. Note their dependencies. Do not expand a bounded design question into an exhaustive review of unrelated future features.
4. **Ask a small independent round.** Ask at most four questions whose prerequisites are settled; ask just one when its answer controls the rest. Give 2-4 concrete options and a recommended choice with its trade-off where alternatives matter; allow a custom answer. Use the available structured-question tool when appropriate, otherwise ordinary numbered questions. Wait for answers before asking dependent questions. If no decisions remain open, proceed to closure rather than inventing more questions.
5. **Stress-test the answer.** Walk hypothetical normal, boundary and failure scenarios to expose ambiguity: cancellation, duplicates, partial success, retry, concurrency, restart and unavailable dependencies where relevant. Check whether the implementation can enforce the chosen contract and describe how a test would detect a violation; do not run the proposed system or inject failures as part of the interview. Do not invent a requirement merely because a scenario is possible.
6. **Resolve terminology.** Identify overloaded terms and propose precise definitions in the project's existing language. Ask when a domain meaning remains ambiguous. Separate a glossary definition from implementation mechanics, service configuration and an unimplemented product requirement.
7. **Record only approved conclusions.** Follow the rules below for authorized documentation edits. Capture agreed definitions or decisions once, with useful links, and leave open questions explicitly unresolved. Return to step 3 for the next in-scope round; once every decision is resolved, deferred or blocked, proceed to step 8.
8. **Close the bounded discussion.** Summarize decisions, accepted trade-offs, deferred questions, verification criteria and any remaining blockers. Ask for confirmation of the design when substantive choices changed. Name documents actually written versus wording merely proposed, and stop before implementation unless separately requested.

## Recording Rules

| Record | Rule |
| --- | --- |
| Existing glossary | Add or clarify only agreed domain definitions; preserve unrelated terms and avoid turning it into a spec or implementation diary. |
| No glossary exists | Propose an appropriate workspace location, such as a root `GLOSSARY.md`, only when a resolved term warrants it. Create it only within the approved documentation scope. |
| Significant architectural choice | Offer an ADR when alternatives and consequential trade-offs warrant a durable rationale. Use the existing ADR skill and template after the user agrees to record it. |
| Proposed replacement for an accepted ADR | Record the proposal in a new ADR; preserve the predecessor's decision content and status until the replacement is explicitly accepted. |
| Existing README | Update only facts directly coupled to the agreed change, following its existing structure and [README authoring](../docs-readme/SKILL.md). |
| Existing design guide or other document | Update only facts directly coupled to the agreed change, following the document's existing structure. |
| New tracked documentation | Register it in `Solution.slnx` only when it sits in a location the [solution conventions](../../instructions/solution.instructions.md) track, such as a root `GLOSSARY.md` under `/Assets/`; files under `docs/`, including ADRs, and agent customizations are never solution items. Update directly affected indexes and links. |

Documenting an accepted design is not proof that it is implemented or validated. Keep current behavior and intended behavior distinguishable; record delivery status outside accepted ADR decision content.

## Worked Scenario

The user says that a worker should retry failed deliveries, but the terms "accepted" and "delivered" are used interchangeably.

1. Trace the existing enqueue, persistence and delivery paths. Determine whether "accepted" currently means memory admission, durable persistence or successful downstream delivery.
2. Ask the user which guarantee callers need, giving the meaningful alternatives and their costs. Only then ask dependent questions about retries, duplicate handling and the response contract.
3. Walk a hypothetical crash after downstream success but before local acknowledgement. Establish what can be repeated and what the caller is told; do not inject a crash or promise exactly-once behavior from an in-memory queue.
4. In interview-only scope, propose the resulting definitions and ADR rationale without writes. In recording scope, update approved definitions and offer an ADR if the delivery guarantee is architecturally significant.

| Acceptance case | Expected result |
| --- | --- |
| User already selected a backend or constraint | Treat it as the primary design input; ask again only if new evidence exposes a real conflict |
| A question depends on an unanswered choice | Defer it to the next round instead of asking the user to guess |
| All in-scope decisions are settled, deferred or blocked | Summarize and close instead of continuing the interview |
| Repository facts answer the question | Gather them rather than interviewing the user about observable source state |
| User requests a design review only | No glossary, ADR, implementation or tracker changes |
| Proposed choice conflicts with an accepted ADR | Surface the conflict and use the accepted supersession process, not an inline rewrite |
| Important behavior cannot yet be verified | Record the assumption, discriminating test and blocker rather than declaring the design proven |

## Verification

Before closing, check that every in-scope decision is resolved, explicitly deferred or blocked, and that no approved constraint was silently replaced. Review any authorized document diff for accidental implementation claims, accepted-ADR edits or private information. For skill edits, follow the [skill validation workflow](../README.md#validation), including its solution gates and link checks, and open each new heading anchor yourself, because the validator does not check anchors. For glossary, ADR, README or instruction edits, run the same gates and open each new relative link and anchor yourself, because the validator checks only Markdown under `.github/skills`. Interview-only output does not establish runtime validation or authorize running the proposed system.
