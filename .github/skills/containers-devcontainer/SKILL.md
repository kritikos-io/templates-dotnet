---
name: containers-devcontainer
description: 'Create, update, audit or troubleshoot Dev Containers for this .NET template: an image and Features matching the SDK that global.json selects, PowerShell for repository scripts, opt-in Docker access for the image pipeline, lifecycle scripts, mounts and credentials, VS Code extension parity and failed starts. Use when: adding or changing .devcontainer files, adding tooling contributors run locally, or diagnosing a container that fails to build or start.'
---

# Dev Container

Give contributors a reproducible environment for what they actually run in this repository, not a universal workstation image. Start from the smallest official image, add only tools with local execution evidence, and keep every consumer of a version in step.

## Authorities and Boundaries

- Use [Docker builds](../docker-build/SKILL.md) for the multi-stage image pipeline, [upgrades](../dotnet-upgrade/SKILL.md) for SDK and target framework changes, [test platform](../dotnet-test-platform/SKILL.md) and [script tests](../scripting-tests/SKILL.md) for running tests inside the container, and the [MSBuild conventions](../../instructions/msbuild.instructions.md) for build behavior. Take option names from the [Dev Container JSON reference](https://containers.dev/implementors/json_reference/) and each Feature's own documentation.
- `add` creates the smallest useful configuration. `update` applies a requested change while preserving the current model. `upgrade` moves images, Features or tool versions after checking release notes and consumers. `reconcile` adds safe capabilities that new repository evidence requires. `audit` reports drift and unperformed dynamic checks without edits. `troubleshoot` diagnoses a failed build or start from logs, and changes tracked files only when a fix is requested.
- Building, rebuilding or starting a container, pulling images and running commands inside it need authorization. Host Docker socket access, Docker-in-Docker, privileged mode, added capabilities and credential mounts each need explicit approval: socket access is effectively root on the host.
- Never commit credentials, hostnames, user names or user-specific absolute paths; use Dev Container variables such as `${localEnv:HOME}${localEnv:USERPROFILE}`, which resolves on Linux, macOS and Windows hosts. `.devcontainer/` files are development tooling, not solution items, so never add them to `Solution.slnx`.

## Repository Evidence

Collect these before editing:

| Surface | What it decides |
| --- | --- |
| `global.json` | Whether an `sdk.version` pin exists. Without one, the newest installed SDK runs, so the container's SDK decides; `allowPrerelease` permits a preview but never chooses one |
| `docker/Dockerfile` `DOTNET_VERSION` | The applications' framework, which also selects the SDK the image pipeline uses; it can differ from the local SDK |
| `.vscode/extensions.json` | The canonical extension recommendations to mirror into the container |
| `.github/scripts/*.ps1` and the skill validation workflow | PowerShell 7.4 or newer and the pinned `powershell-yaml` module |
| `nuget.config` | Package sources, including any that need credentials |
| `.gitignore` | Whether generated output such as `artifacts/` stays untracked |

Build behavior also changes inside the container. Only the workspace is mounted, so machine-level overrides such as a `Directory.Build.props` above the repository root or an `ArtifactsPath` environment variable are absent, and outputs land in the ignored `artifacts/` folder. GitVersion runs during builds and needs the repository's Git metadata.

## Procedure

1. **Establish scope.** Inspect `.devcontainer/`, the evidence above and the branch diff, and record every place that pins a version the container must match. Do not scan unrelated clones.
2. **Choose the model.** Use exactly one of `image`, `build` or Docker Compose, choosing the simplest that works: an official image plus Features by default, a Dockerfile only for native packages, and Compose only for development services such as a database. Install each tool through one path, and keep the non-root user.
   - **.NET SDK:** without a pin, default to the released SDK matching the Dockerfile's `DOTNET_VERSION` and confirm it with the user. Use the official .NET image for a released SDK, or a base image with the [.NET Feature](https://github.com/devcontainers/features/tree/main/src/dotnet) when `global.json` pins a preview or the user chooses one. Its `version` option accepts `X.Y`, `X.Y.Z`, a feature band such as `X.Y.Zxx` and `X.Y-preview`. Install workloads through its `workloads` option only when a project needs them.
   - **PowerShell:** add the [PowerShell Feature](https://github.com/devcontainers/features/tree/main/src/powershell) when contributors run repository scripts, pinning modules through its `modules` option, such as `powershell-yaml==0.4.12` to match the skill validator.
   - **Docker:** add Docker access only when contributors run the image pipeline from inside the container. Docker-outside-of-Docker reuses the host socket and resolves bind-mount paths on the host; Docker-in-Docker needs privileged mode. Either needs approval.
3. **Author `devcontainer.json`.** Set a role-based `name`, reference Features by major version, pin tool versions that scripts treat as authoritative, and keep editor behavior in `.editorconfig`. Keep colon-containing defaults out of `${localEnv:VAR:default}` interpolation, because the Dev Container CLI has been observed to truncate them at the colon; split an image reference into separate repository and tag values instead. Prefer `devcontainer.json` customizations over a `devcontainer.metadata` label in a local Dockerfile, which the CLI has been observed to overwrite when it appends its own build stage.
4. **Mirror extensions.** Treat `.vscode/extensions.json` as canonical and mirror it in `customizations.vscode.extensions`, comparing IDs case-insensitively. `ms-vscode-remote.remote-containers` runs on the host and is a documented host-only exception. Validate each ID against the Marketplace, and do not list extensions that another one already installs, such as the C# extension under `ms-dotnettools.csdevkit`.
5. **Handle mounts and credentials.** Prefer the default workspace mount. Mount nothing credential-bearing by default; when approved, mount the narrowest files read-only and never copy credentials into images or tracked files. A private NuGet feed needs an approved credential mechanism, not secrets in `nuget.config`.
6. **Design lifecycle scripts.** Keep behavior in scripts under `.devcontainer/` rather than long JSON strings. Hooks run in the order `initializeCommand` (on the host), `onCreateCommand`, `updateContentCommand`, `postCreateCommand`, `postStartCommand` and `postAttachCommand`. Restore dependencies once after creation without `--locked-mode`, as a local build would, because the root props lock restores only in CI builds; leave any lock-file update it makes for the contributor to review. Print tool versions, and keep `postStartCommand` fast and idempotent. Apart from that restore's package feeds and lock-file updates, never authenticate, contact remote systems, install Git hooks or modify tracked files from hooks.
7. **Synchronize consumers.** Search for an old image, Feature or tool version before changing it, and update every authoritative copy in the same change. When the container SDK, `global.json` and the Dockerfile `DOTNET_VERSION` intentionally differ, document which file owns each.
8. **Locking and updates.** Never hand-edit `devcontainer-lock.json`, and do not introduce one incidentally. The repository has no Dependabot configuration; propose a `devcontainers` updater only if the user wants automated updates.
9. **Validate.** Run static checks first: parse the JSON with comments, resolve referenced scripts and files, compare extension sets, and inspect the resolved configuration with `devcontainer read-configuration --workspace-folder .`. With approval, build and start the container and, inside it, run `dotnet --version` from the repository root, `pwsh --version`, the solution gates and the skill validator. Report every dynamic check not performed; a parse alone proves nothing about a build.

## Troubleshooting

When a configuration works on one machine but not another, suspect the host before the repository, and gather evidence before editing tracked files.

1. Read the newest Dev Containers log (**Dev Containers: Show Container Log**) and search for `Error response from daemon`, `Command failed` and `Exit code`.
2. Compare the logged `docker run` arguments with the configuration. The extension adds its own mounts, such as the WSLg socket and the Git credential helper; a failing mount the repository does not declare points to host or extension settings.
3. With approval, and explicit approval when the mount carries credentials such as the Git credential helper, reproduce a failing mount alone in a throwaway container, such as `docker run --rm --mount <FailingMount> alpine:3 true`, then remove any image pulled only for the test.
4. Check `docker version`, `docker context ls` and, on Windows, `wsl -l -v` and the Docker Desktop WSL integration. Fix host causes in host or user settings, and ask before changing a setting that affects every container.

| Symptom | Check first |
| --- | --- |
| `dotnet` reports an unexpected SDK | `global.json`, the image tag or Feature `version`, and `dotnet --version` from the repository root |
| GitVersion fails with a Git dubious-ownership error | Mark only the workspace folder as a safe directory in a lifecycle script, never `*` |
| Restore fails on a private feed | The credential provider or token; never commit credentials |
| Build output appears in an unexpected place | Host-only `ArtifactsPath` overrides do not exist in the container |
| Docker commands fail inside the container | Whether Docker access was approved and configured, and host socket support |
| Bind mounts from Docker commands fail | Docker-outside-of-Docker resolves paths on the host; use `${localWorkspaceFolder}` or Docker-in-Docker |
| File access is slow on Windows | A Windows bind mount; clone into the WSL file system or a container volume |
| A Feature fails after a base image upgrade | Distribution support and Feature options |
| Startup modifies tracked files | Generation or update commands in `postStartCommand` |
| Host and container offer different extensions | Both lists and their documented exceptions |
| Files become root-owned | The non-root `remoteUser` and any `sudo` in scripts |

## Worked Scenario

A contributor asks for a Dev Container while `global.json` pins a preview SDK.

1. Collect evidence: a preview SDK band, PowerShell 7.4 scripts with the pinned `powershell-yaml`, six recommended extensions and no Docker usage from inside the container.
2. Propose a base image with the .NET Feature at the matching `X.Y-preview` version, the PowerShell Feature with `powershell-yaml==0.4.12`, mirrored extensions minus the host-only Dev Containers extension, and a post-create script that restores the solution and prints tool versions.
3. Ask whether contributors will run the image pipeline inside the container before adding any Docker access.
4. With approval, build the container, confirm the SDK, PowerShell and module versions, run the solution gates and the skill validator, and report the results.

| Acceptance case | Expected result |
| --- | --- |
| A tool is needed only in CI | No Feature added |
| Docker access is requested | Explicit approval before socket or privileged access |
| An image default contains a colon inside `${localEnv:...}` | Split into repository and tag values and verified with `read-configuration` |
| A new extension is recommended | Added to both lists in the same change |
| The container SDK differs from `global.json` | Resolved, or the owning file documented |
| A container build was not authorized | Dynamic checks reported as not performed |

## Verification

- Complete the static checks and, when authorized, the container build and in-container checks above, reporting the tool versions observed inside the container.
- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root, inside the container as well when its build is authorized. Follow the [skill validation workflow](../README.md#validation) for changes to this skill.
