# Repository Agent Skills

Task-specific agent workflows for this .NET template. Keep durable coding rules in the existing instruction files; skills own procedures and link to those authorities. Skills are agent customizations rather than solution items, so the [solution conventions](../instructions/solution.instructions.md) keep them out of `Solution.slnx`.

## Getting Started

For VS Code, open the repository and use **Chat: Open Customizations** to check discovery with the intended harness. For other agents, verify their supported skill locations and resource-loading behavior. Invoke a skill through `/` when supported, or describe a matching task. Discovery alone does not prove automatic selection; verify invocation and resource loading in a fresh chat after changes.

Example requests: `/docs-readme audit README.md`, `/dotnet-dependency-injection diagnose <Service>` and `/dotnet-http-integrations apply <Client>`. Audit and diagnosis are read-only; implementation modes change only the requested surface. The worked scenarios and acceptance tables in these three skills are review and test-design aids, not executable suites or proof of invocation.

For project and release work, try `/dotnet-new-project library for <purpose>`, `/docker-build publish <Project> as a web app`, `/ef-migration <schema change>`, `/dotnet-upgrade audit <framework or package family>`, `/dotnet-release <commit> <release kind>` or `/new-adr <decision>`. Scaffolding, image builds and migration code generation do not authorize database access, registry pushes, package publication or deployment. An upgrade stays an audit unless implementation is explicitly requested, each release step such as tagging, pushing or publishing needs its own authorization, and reviewing an ADR changes nothing.

For the engineering workflows, try `/tdd implement <behavior>`, `/diagnosing-bugs diagnose <failure>`, `/writing-for-agents audit <instruction path>` or `/grill-with-docs interview <design>`. Explicitly request a fix to authorize debugging edits; for design interviews, agree whether glossary or ADR edits are included. An interview does not authorize implementation.

These four engineering workflows use only standard `name`/`description` frontmatter and relative Markdown references. They require no vendor-specific invocation flags, plugin setup, dedicated Skill tool or mandatory subagents. Their worked scenarios describe acceptance checks, not executable tests or proven runtime behavior.

For platform and AI workloads, try `/dotnet-aot assess <Project>`, `/dotnet-maui troubleshoot <failure>`, `/ai-rag design <feature>` or `/ai-edge-inference audit <runtime>`. Assessment, audit and design report without editing, and troubleshooting changes nothing until a fix is requested. Installing workloads or SDKs, loading models, processing real documents, running inference or benchmarks, signing, publishing and device operations each need separate authorization. For remote edge hosts, the agent supplies commands for the user to run. These skills follow the same frontmatter and reference constraints, and their worked scenarios are likewise review aids rather than executed checks.

For architecture work, try `/patterns-architecture-review assess <container>`, `/patterns-modular-monolith design <role>` or `/patterns-ports-and-adapters audit <integration>`. Assessment, design and audit change nothing. Realignment moves code only after its phased plan is approved, and none of these workflows commits, deploys or runs live workers on its own.

For environments and tests, try `/containers-devcontainer audit`, `/dotnet-test-platform troubleshoot <failure>` or `/scripting-tests write <script>`. Building or starting containers, downloading test tooling and running integration or live tests each need separate authorization; the required [solution gates](dotnet-test-platform/SKILL.md#commands) still run as usual and exclude integration tests unless those are authorized.

For language features, try `/dotnet-csharp-15 review <path>` or `/dotnet-csharp-15 modernize <path>`. Review reports without editing, and changes to target frameworks, SDK versions, analyzer configuration or unsafe-code settings each need separate agreement.

For telemetry, try `/dotnet-opentelemetry instrument <component>`, `/dotnet-opentelemetry wire <host>` or `/dotnet-opentelemetry troubleshoot <symptom>`. Installing project templates or tools and starting the local dashboard each need separate authorization, and deployed collectors and sampling stay with their owners.

For infrastructure and repository operations, try `/terraform-infrastructure audit <repository>`, `/network-unifi plan <change>`, `/gitops-repository-structure audit <repository>` or `/github-dependabot audit`. With approval, the agent runs read-only checks such as controller pages, saved plans and `kubectl` queries. For every live change it supplies the exact steps or commands with their rollback, and the user runs them: network, VPN and DNS changes, `apply` and `destroy`, cluster syncs and deletions, and pushes. The Terraform workflow also covers OpenTofu.

## Skills

| Skill | Purpose |
| --- | --- |
| [ai-edge-inference](./ai-edge-inference/SKILL.md) | Audit, tune and compare local model runtimes against measured memory, latency and quality budgets |
| [ai-rag](./ai-rag/SKILL.md) | Design, implement or audit retrieval with immutable embedding profiles, complete publication, tenant isolation and cited answers |
| [containers-devcontainer](./containers-devcontainer/SKILL.md) | Create, audit or troubleshoot Dev Containers that match the selected SDK, mirror extension recommendations and keep host access opt-in |
| [diagnosing-bugs](./diagnosing-bugs/SKILL.md) | Investigate failures with local hypotheses, discriminating checks and explicitly authorized fixes |
| [docker-build](./docker-build/SKILL.md) | Build, test and package using the existing multi-stage pipeline |
| [docs-readme](./docs-readme/SKILL.md) | Create, update or audit consumer documentation from implementation and packaging evidence |
| [dotnet-aot](./dotnet-aot/SKILL.md) | Assess, apply and validate Native AOT for a selected executable, target and toolchain |
| [dotnet-csharp-15](./dotnet-csharp-15/SKILL.md) | Write, review or modernize C# 15 code within the SDKs, target frameworks and analyzer rules of this repository |
| [dotnet-dependency-injection](./dotnet-dependency-injection/SKILL.md) | Trace and validate service lifetimes, provider selection, shared identity, scopes and disposal |
| [dotnet-http-integrations](./dotnet-http-integrations/SKILL.md) | Implement or review outbound clients with deliberate retry, deadline, authentication and ownership contracts |
| [dotnet-maui](./dotnet-maui/SKILL.md) | Set up, build and troubleshoot MAUI apps, reusing Essentials and its Linux GTK4 package before platform code and resolving conflicts with root props, central packages, lock files and the Docker pipeline |
| [dotnet-new-project](./dotnet-new-project/SKILL.md) | Scaffold libraries, Minimal APIs or workers with TUnit tests, solution registration, documentation and Docker wiring |
| [dotnet-opentelemetry](./dotnet-opentelemetry/SKILL.md) | Instrument components with spans and `IMeterFactory` metrics, wire hosts from the ServiceDefaults template and prove export with tests and a local dashboard |
| [dotnet-release](./dotnet-release/SKILL.md) | Prepare GitVersion-driven artifacts with separately authorized tagging, pushing and publication |
| [dotnet-test-platform](./dotnet-test-platform/SKILL.md) | Configure, run and troubleshoot TUnit tests on Microsoft.Testing.Platform, including tree-node filters, coverage and exit codes |
| [dotnet-upgrade](./dotnet-upgrade/SKILL.md) | Audit by default; implement SDK, framework and package upgrades when requested |
| [ef-migration](./ef-migration/SKILL.md) | Generate and review schema artifacts; apply or revert explicitly authorized local migrations |
| [github-dependabot](./github-dependabot/SKILL.md) | Match `dependabot.yml` ecosystems and directories to the manifests a repository actually owns |
| [gitops-repository-structure](./gitops-repository-structure/SKILL.md) | Create, audit or migrate Argo CD App-of-Apps repositories without changing PVC identity |
| [grill-with-docs](./grill-with-docs/SKILL.md) | Resolve design decisions through focused questions and approved glossary/ADR recording |
| [network-unifi](./network-unifi/SKILL.md) | Plan, verify and benchmark UniFi network and WireGuard changes that the user applies |
| [new-adr](./new-adr/SKILL.md) | Record evidence-backed MADR decisions; supersede predecessors only after acceptance |
| [patterns-architecture-review](./patterns-architecture-review/SKILL.md) | Report evidence-backed architecture smells and realign code to an agreed component view in approved, build-green phases |
| [patterns-modular-monolith](./patterns-modular-monolith/SKILL.md) | Compose one image into validated runtime roles with gated endpoints, supervised workers, finite jobs and role-aware health |
| [patterns-ports-and-adapters](./patterns-ports-and-adapters/SKILL.md) | Define application-owned contracts only where they earn substitution or isolation, reusing framework abstractions and shared contract tests |
| [scripting-tests](./scripting-tests/SKILL.md) | Test repository PowerShell scripts with a pinned Pester through their real interface, fakes and temporary workspaces |
| [tdd](./tdd/SKILL.md) | Implement one behavior at a time with observed red/green outcomes and refactoring while green |
| [terraform-infrastructure](./terraform-infrastructure/SKILL.md) | Structure Terraform or OpenTofu roots and modules, review saved plans and sequence user-run applies and retirements |
| [writing-for-agents](./writing-for-agents/SKILL.md) | Author or audit discoverable, portable agent guidance with checkable completion and clear boundaries |

## Validation

Use PowerShell 7.4 or newer. From the repository root, download the pinned YAML parser into ignored artifacts, then run the [validator](../scripts/Test-AgentSkills.ps1):

```powershell
Save-Module -Name powershell-yaml -RequiredVersion 0.4.12 -Repository PSGallery -Path ./artifacts/agent-tools -Force
./.github/scripts/Test-AgentSkills.ps1 -SelfTest
```

The validator also accepts an already installed `powershell-yaml` 0.4.12 module. It never downloads dependencies or executes skill commands itself. After setup, checks run offline using YAML parsing and PowerShell's bundled Markdown parser.

Checks cover YAML syntax, required names/descriptions, directory-name agreement, invocation-flag types, nonempty bodies, a repository budget of 500 lines per `SKILL.md`, and local Markdown link/image targets throughout the skill tree. Missing skill files and an empty collection fail. Reference-style links are included; code examples are excluded. External URLs, heading anchors, raw paths outside Markdown links, semantic correctness and actual agent discovery are not validated.

For semantic reviews, include both modified and newly added skills. Check their workflows against linked instructions, owning implementation and version-relevant official documentation. Exercise the decision paths on paper, including missing inputs, unsupported providers or targets, read-only requests, and separately authorized database or release actions; passing structural checks does not prove those paths are correct.

Run the [solution gates](dotnet-test-platform/SKILL.md#commands) separately. Report actual test execution counts. An empty template solution has no behavioral suite, even if a command succeeds; SDKs can also reject its solution configuration before discovery. Report that failure rather than adding dummy projects or claiming a passing suite. For skill changes, also inspect commands against the owning implementation and exercise safe discovery/invocation in the intended client; do not run database or publication commands as a documentation check.

## References

Follow the [Agent Skills specification] and [VS Code skill documentation] for format and discovery behavior.

These skills retain this repository's Minimal API, TUnit, central package management, GitVersion and immutable accepted-ADR conventions. Selected workflow improvements were informed by the [f2calv skill catalogue], the later [f2calv skills revision] and the [mattpocock skill collection] at the linked revisions, not installed as shared instruction packs. The TDD, debugging, agent-writing and design-interview workflows are local adaptations, not imports of upstream commit automation, tracker setup or ADR formats. The Native AOT, MAUI, RAG, edge inference, architecture-pattern, Dev Container, test platform and script testing workflows adapt the later revision to these conventions without importing its helper scripts, reference packs or shared build workflows; the architecture review derives its own views instead of depending on the upstream diagram skill, and the test platform workflow targets TUnit instead of the upstream xUnit v3 setup. The OpenTelemetry workflow has no upstream counterpart; it follows the OpenTelemetry .NET, Microsoft Learn, Aspire and TUnit documentation. The C# 15 workflow adapts a standalone C# 15 skill to the central preview language version, the target framework policy and the Docker SDK, with its repository-specific claims probed in SDK containers. The UniFi network, Terraform, Dependabot and GitOps structure workflows are imports of the later revision, with their references, examples and templates and the Terraform and Kubernetes GitOps instructions they rely on. They keep the upstream MIT license in each skill folder. Their examples and templates are unchanged; their Markdown is adapted to local paths and conventions, to read-only agent checks with user-run changes, and to OpenTofu as verified against its documentation. The upstream per-skill metadata files, the repository baseline and privacy skills that the Terraform workflow linked to, and the Helm upgrade skills that the GitOps workflow linked to were not imported. No Spec Kit, plugin distribution or per-skill versioning infrastructure is required.

[Agent Skills specification]: https://agentskills.io/specification
[VS Code skill documentation]: https://code.visualstudio.com/docs/agent-customization/agent-skills
[f2calv skill catalogue]: https://github.com/f2calv/.github/blob/cdd7e2600eb06f699e40c2e206f3fe6c34d72473/docs/skills.md
[f2calv skills revision]: https://github.com/f2calv/.github/tree/30d73f6b2d557262425d19d6f4fad92e373681b5/.github/skills
[mattpocock skill collection]: https://github.com/mattpocock/skills/tree/4ae2317ddb22b046e26455e4f9c9b3aaaf62212d/skills
