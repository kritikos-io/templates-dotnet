---
name: docs-readme
description: 'Create, update or audit README.md files using implementation evidence. Use when: documenting a .NET library, API, worker, template or repository; checking installation, configuration, examples, package README contents or documentation drift.'
argument-hint: '[create|update|audit] [repository or project path]'
---

# README Authoring

Write for the consumer of the documented unit, using verified behavior rather than a fixed list of headings.

## Authorities and Boundaries

- Follow the [documentation conventions](../../instructions/documentation.instructions.md) for structure, links, diagrams and assets. This skill owns the authoring procedure, not a second style guide.
- Read the [MSBuild conventions](../../instructions/msbuild.instructions.md) for package/project facts and the [solution conventions](../../instructions/solution.instructions.md) when adding, moving or removing documentation.
- Work only within the current workspace and requested documentation scope. Preserve accurate content, unrelated edits and generator-owned sections.
- Documentation work does not authorize running application examples against external services, changing repository settings, installing tools, publishing artifacts, commits or pushes. Required local build/test gates still apply.
- Do not send private paths, identifiers, configuration or credentials to public research or link-checking services. Establish the audience before adding visibility-sensitive details; ask when it cannot be determined from the request and repository.

## Modes

| Mode | Outcome |
| --- | --- |
| `create` | Add missing READMEs for the requested units, without replacing existing files. |
| `update` | Correct or extend existing READMEs while preserving accurate content. |
| `audit` | Report concrete findings and evidence without editing files. |

Use `audit` for review or assessment requests. An explicit request to write or fix documentation selects `create` or `update`; ask only if the intended operation or scope remains ambiguous.

## Procedure

1. **Establish coverage.** Inspect the working tree and relevant instructions. Inventory requested root, project, package and documentation-index READMEs, excluding dependencies, vendored code and generated output. Account for each requested unit; do not expand a project request into a repository-wide rewrite.
2. **Trace the contract.** Use the evidence table below. Follow registration through resolution and startup before advertising a capability. Distinguish implemented behavior, source-declared tests, locally observed behavior and verified published availability.

   | Unit | Primary evidence |
   | --- | --- |
   | .NET library | Project/inherited metadata, actual package ID, retained TFMs, public APIs, DI registration and usage tests |
   | API or worker | Entrypoint, launch profiles, configuration definitions/validation, endpoints or work loop, cancellation and shutdown |
   | Container workflow | Dockerfile stages, Compose paths, arguments, ports, mounts, environment and health behavior |
   | Template or tooling | Tracked files, scripts, setup prerequisites, discovery rules and mutation boundaries |
   | Documentation index | Existing guides, intended reading order and actual navigation targets |

3. **Verify distribution.** Packability does not prove publication. Check the exact package ID and usable version in the intended registry before offering install commands. For unpublished code, document the verified source-reference path instead. Check that referenced assets are tracked and included in the documented delivery artifact, not merely present in ignored local output.
4. **Select the outline.** Apply only the relevant sections from the documentation conventions. A collection root explains the common purpose and catalogue; a project README explains that project's contract. A documentation index is navigation, not a product page. Do not invent features or extra documents to fill a template.
5. **Write from evidence.** Put a minimal useful starting path before internals. Identify example working directories, host context, required namespaces, configuration sources and prerequisites. Derive names, defaults, required values and limits from their definitions. Distinguish complete configurations from merge fragments and library defaults from host responsibilities.
6. **Check rendering and links.** Verify the destination renderer, not only the editor preview. A README packed for NuGet must comply with [NuGet's supported Markdown and image hosts](https://learn.microsoft.com/en-us/nuget/nuget-org/package-readme-on-nuget-org). Use verified absolute destinations where repository-relative paths will not work, and do not rely on Mermaid for essential package usage. Verify badge metrics and targets rather than adding speculative badges.
7. **Connect changes.** Update directly affected catalogues, cross-links, examples and package README inclusion together. Register newly added documentation in `Solution.slnx` only when it sits in a location the solution conventions track, such as a root document under `/Assets/`; a project's own README, files under `docs/` and agent customizations are never separate solution items. Do not hand-edit generator-owned blocks; use the existing pinned generator when available and report blocked generation otherwise.
8. **Verify and report.** Apply the checks below. In `audit`, report findings with file, evidence, impact and proposed correction, then stop without edits. In authoring modes, report files changed, intentional omissions and any unverified claims or examples.

## Worked Scenario

An unpublished library has a project-local README, an inherited `Kritikos.` package prefix and a tested registration method. Its root README still advertises an older type name.

1. Read the evaluated package identity and actual registration signature; do not infer them from the folder name.
2. Use the existing test/call site as the usage source. Label it source-verified unless it was actually executed in a safe host.
3. Document source consumption rather than inventing a NuGet install command. Correct the stale root reference in `update` mode; in `audit`, report it without modifying either file.
4. Inspect the package's README metadata and archive contents when a package is safely built. A local Markdown preview alone does not establish NuGet rendering or publication.

| Acceptance case | Expected result |
| --- | --- |
| Package has not been published | No speculative registry version, install command or published badge |
| Documented type differs from source | Correct the reference in authoring mode, or report its location in audit mode |
| Example needs a live database | Do not execute it as a documentation check; report execution as unverified |
| README image uses a local path | Check the target renderer; use a verified allowed destination for NuGet |
| Request covers several projects | Report completed, unchanged and blocked units, not only the first README |

## Verification

- Check commands from their stated working directory and compare configuration, API names, package IDs and TFMs with the owning source. A valid link is not proof that the linked command works.
- Check local links and anchors. Use read-only external checks only for non-sensitive destinations; retry a rejected `HEAD` with `GET` before declaring a public resource broken. Report inaccessible destinations instead of claiming validation.
- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root. Report actual executed test counts and existing failures. Do not run live examples or publish a package to validate documentation.
- For changed skills or their catalogue, also follow the [skill validation workflow](../README.md#validation). Report rendering and invocation checks that were not performed; structural checks do not prove semantic correctness.
