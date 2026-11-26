---
name: writing-for-agents
description: 'Create, improve or audit instructions that coding agents consume. Use when: editing AGENTS.md, repository instructions or SKILL.md workflows; sharpening discovery triggers, reducing duplicated guidance, defining completion criteria or checking portable skill references and mutation boundaries.'
---

# Writing for Agents

Make guidance easy to discover, explicit about what to do and precise about what counts as completion.

## Authorities and Boundaries

- Read the target's applicable instructions and existing owning guidance before changing it. Preserve repository conventions, safety boundaries, public contracts and unrelated edits.
- Use `audit` for review or assessment requests without editing files. An explicit authoring or correction request authorizes changes only to the named customization and directly coupled references or documentation, meaning files it links to or that link to it. Adding, renaming or removing a skill also couples its row and `/name` examples in the [skill catalogue](../README.md), any provenance note there and the skills sentence in the root `README.md`. Propose edits to other consumers as follow-ups rather than making them.
- Follow the [Agent Skills specification](https://agentskills.io/specification) for portable skill metadata and resources. Follow the [documentation conventions](../../instructions/documentation.instructions.md) for README changes and [solution conventions](../../instructions/solution.instructions.md) when adding, moving or removing tracked files; customizations themselves, including a root `AGENTS.md`, are never solution items.
- Do not install plugins, edit global agent configuration, introduce a workflow framework, rewrite Git history or publish customizations as a side effect of improving prose. New rules must be grounded in the requested behavior, not invented to fill a template.

## Procedure

1. **Identify the reader and task.** Establish whether the text is durable repository guidance, file-scoped rules, a reusable workflow or optional reference. Keep each meaning in the nearest existing authority. Do not create a second rule source just to shorten a consumer document.
2. **Trace the actual workflow.** Read the controlling implementation, commands and nearest relevant example; expand only to resolve a concrete ambiguity or dependency. Separate cheaply discoverable environment facts from non-obvious constraints and procedures that need documentation. Verify version-sensitive behavior against primary sources rather than freezing guesses into instructions.
3. **Make discovery explicit.** For a skill, write a description that identifies the task and distinct cases that should select it. For a link to instructions or reference material, state when it must be read. Avoid vague links that name a resource without connecting it to a decision in the workflow.
4. **Put common requirements on the main path.** Keep prerequisites, authorization boundaries and the steps every invocation needs visible before their commands. Move branch-specific detail to a directly linked reference only when it materially reduces complexity; do not hide a mandatory safety gate behind an optional-looking link.
5. **Define checkable completion.** Each phase should identify the evidence needed to proceed: resolved project paths, the observed failing symptom, a verified artifact or a user's decision. Distinguish syntax validation, source inspection, executed behavior and deployed state. Neither confident wording nor a command's exit code alone proves the intended outcome.
6. **State branches and stop conditions.** Make read-only versus implementation requests, missing inputs, unavailable dependencies and unsafe operations explicit. Ask only for unresolved decisions, with 2-4 concrete options and trade-offs where choices matter. Preserve previously supplied scope instead of interviewing the user again.
7. **Remove duplication, not safeguards.** Consolidate contradictory copies into the owning authority and update consumers inside the authorized scope; list the remaining consumers, and the owning authority when it is outside that scope, as proposed follow-ups. Group a rule with its condition, caveat and verification so readers need not reconstruct it across sections. Delete stale or irrelevant guidance when evidence supports doing so; do not remove a safety rule merely because a model supposedly obeys it by default.
8. **Check portability.** Use ordinary relative Markdown links and describe the capability needed instead of requiring a tool literally named Skill. Do not require subagents or a particular issue tracker unless the task truly depends on them and the user selected that workflow. See the format checks below.
9. **Validate and report.** Trace the relevant branches on paper using the worked acceptance cases, then run the owning validation workflow. Do not execute a workflow's operational commands merely to inspect its instructions. Report changed files or, in audit mode, actionable findings with evidence and risk. Distinguish paper review, structural validation and actual agent invocation; report the last as unverified unless it was exercised separately.

## Format and Resource Checks

- A portable `SKILL.md` needs YAML frontmatter with a matching `name` and a useful `description`. The specification's optional fields are `license`, `compatibility` (only for real environment requirements, at most 500 characters), `metadata`, whose values must be strings, and the experimental `allowed-tools`. VS Code adds `argument-hint`, `user-invocable`, `disable-model-invocation` and the experimental `context`; they are not part of the specification, so a skill must still work where they are unsupported, and its invocation flags are not universally enforced permissions. In this repository, write `description` as a single-quoted YAML string without apostrophes that includes `Use when:`.
- `AGENTS.md` is repository guidance in Markdown, not a skill metadata manifest. Do not assume that skill frontmatter, `applyTo` patterns or a sidecar dependency file controls every agent's behavior.
- Keep references relative to the containing file and include the resources necessary for the workflow. Copying a main skill without its linked references or scripts is incomplete.
- Prefer an existing script or configuration as the authority for executable behavior. Document non-obvious requirements and failure interpretation rather than duplicating an entire implementation in prose.
- Check examples for their working directory, dependencies, shell and side effects. A declared audit must not contain an unconditional write, migration, commit or push command.
- Keep all edits inside the requested workspace. Use current repository evidence on resume; a handoff or memory note is a prior observation, not proof of current branch, artifact or host state.

## Worked Scenario

A skill says that diagnosis is read-only, but its numbered workflow immediately rewrites configuration. Its verification checks only whether the Markdown links resolve.

1. Establish whether the request is to audit the skill or fix it. In audit mode, report the contradictory step without editing it.
2. In an authorized correction, place an explicit diagnosis/implementation branch before the write command and keep shared inspection steps outside that branch.
3. Walk both paths: a diagnosis request ends with findings and unchanged files; an implementation request reaches the scoped edit and the behavior-specific check.
4. Run metadata/link validation as a separate check, reporting that it cannot prove the branch behaves correctly in a real agent invocation.

| Acceptance case | Expected result |
| --- | --- |
| Required reference has a vague pointer | Name the condition that requires reading it |
| Same constraint appears with different wording in several files | Correct the owning authority and link in-scope consumers to it; list the others as follow-ups |
| Optional detail hides an authorization requirement | In correction mode, move the gate before the operation; in audit mode, report the location and required change |
| A skill assumes a specific orchestration tool | Use a normal reference or capability-based fallback where equivalent |
| Metadata/link checks pass without runtime execution | Report structural success and unverified invocation separately |

## Verification

Follow the [repository skill validation workflow](../README.md#validation), including its required full-solution build/test gates, when changing skills or their references. Check the target file's editor diagnostics and directly coupled links. For semantic review, trace normal input, missing input, read-only requests, denied operations and blocked prerequisites without executing those operational paths. Audit findings remain proposed corrections, not file edits. Do not run deployment or live-service commands merely to test instructional prose.
