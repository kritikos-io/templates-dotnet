---
name: dotnet-release
description: 'Cut a new release: tag the appropriate commit, generate the changelog, and produce build artifacts. Use when: releasing a new version, tagging a release, publishing NuGet packages, preparing release artifacts.'
argument-hint: 'Branch or commit to release from (default: current main) and the kind of release (stable, prerelease, hotfix)'
---

# .NET Release

Versioning is **GitVersion-driven** (`GitVersion.yml`). Do not hand-pick versions — let GitVersion compute them from branch and tag history.

## Versioning

The root `GitVersion.yml` uses the `TrunkBased/preview1` workflow. Its `Mainline` strategy is what makes stable branches increment per commit rather than holding one version until the next tag.

| Branch | Label | Resulting version |
| --- | --- | --- |
| `main`, `release/*` | — | `MAJOR.MINOR.PATCH` (stable; **patch increments on every commit**) |
| `feature/*` | branch name | `…-<branch>.N` (pre-release; merging bumps **minor**) |
| `hotfix/*` | branch name | `…-<branch>.N` (pre-release; merging bumps **patch**) |

- Tags use the prefix `v` (regex `[vV]?` also accepts `V` or none).
- Each `src/*` project is versioned **independently**: changes under that project's own directory, its transitive `ProjectReference` dependencies, `Directory.Packages.props`, or `GitVersion.yml` count toward its version (see `GenerateProjectGitVersionConfig` in [src/Directory.Build.props](../../../src/Directory.Build.props), which renders the root `GitVersion.yml` into a per-project copy). An unrelated sibling does not bump its version.
- Projects share one tag namespace, so a tag rebases every project's `MAJOR.MINOR` at once. Only the patch/pre-release counters diverge per project. Inventory actual packable projects; this template need not contain any packages yet.
- Increments are suppressed on already-tagged commits, so the tagged commit builds exactly the tagged version.

## Changelog

Release notes are generated at pack time and embedded as `PackageReleaseNotes`. The `GenerateChangelogFromGit` target writes `git log` subjects to `$(ChangeLogPath)`, and `CreateReleaseNotesFromFile` reads that file into the nuspec. Both run before `GenerateNuspec`, and generation is skipped when the repository root has no `.git` directory.

The commit range is resolved in this order, first match wins:

1. `$(ChangeLogFromRef)..HEAD` — when `ChangeLogFromRef` is set.
2. `<tag>..HEAD` — from `git describe --tags --abbrev=0`.
3. `<sha>..HEAD` — the last first-parent merge whose subject matches `$(ChangeLogUpstreamMergePattern)`.
4. `<sha>..HEAD` — the last first-parent merge.
5. No range; the log is capped at `$(ChangeLogCommitLimit)` commits.

Commits are filtered with `--no-merges` and scoped to the project's own directory. The root target can include direct `ProjectReference` directories, but `src/Directory.Build.props` sets `ChangeLogIncludeReferences=false` so dependency commits are not attributed to the consuming package. Version scoping includes transitive dependencies; changelog scoping intentionally differs.

| Property | Default | Purpose |
| --- | --- | --- |
| `ChangeLogFromRef` | *(empty)* | Explicit range start; overrides the fallback chain |
| `ChangeLogPath` | `$(BaseIntermediateOutputPath)changes.log` | Where the log is written and read from |
| `ChangeLogCommitLimit` | `100` | Cap used only when no range resolves |
| `ChangeLogUpstreamMergePattern` | `from .*/` | Subject matcher for the upstream-merge fallback |
| `ChangeLogIncludeReferences` | `true` in root; `false` under `src/` | Include direct `ProjectReference` directories in scoping |
| `GenerateChangelogFromGit` | *(unset)* | Set to `false` to skip generation entirely |

> [!IMPORTANT]
> Step 2 uses the **nearest reachable** tag, not the newest. Packing from the tagged commit itself produces an empty `<tag>..HEAD` range. The target does not overwrite an existing log when there are no matching commits, so a generation message alone does not prove that the file contains current notes. Inspect the file and pass `ChangeLogFromRef` to select the intended prior release boundary:
>
> ```shell
> dotnet pack -c Release -p:ChangeLogFromRef=v4.0.0
> ```

To ship hand-written notes instead, disable generation and point `ChangeLogPath` at your own file by absolute path. Generation must be disabled, otherwise the target overwrites it, and a relative path resolves against each project's folder, where a missing file silently leaves the notes empty:

```shell
dotnet pack -c Release -p:GenerateChangelogFromGit=false -p:ChangeLogPath="$PWD/notes.md"
```

Confirm the resolved range in the build output before publishing:

```text
Generated changelog at <path> using range v4.0.0..HEAD.
```

## Procedure

1. **Establish scope and sync.** Identify the intended commit, packable projects, feed and GitHub release target. Fetch refs with `git fetch --all --tags`, then inspect `git status` and upstream divergence without silently merging or rebasing. Require a clean worktree with `HEAD` at the intended commit before building release artifacts; otherwise ask how to prepare the checkout instead of switching commits or creating a branch unasked. Preparing artifacts does not authorize tagging, pushing or publishing.
2. **Verify and compute.** Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root with `-c Release` added to both commands; confirm actual test counts. For each package and retained TFM, use `dotnet build src/<Project>/<Project>.csproj -c Release -f <TFM> -t:Build -getProperty:Version,PackageVersion` to read properties after build-time GitVersion execution, not just evaluation. There is no single repo-wide version. Stop on failures or unexpected versions. If selected package versions differ, obtain an explicit shared-tag strategy before tagging; do not arbitrarily choose one package's version for the whole repository.
3. **Pack and inspect.** Run `dotnet pack Solution.slnx -c Release`. Use the [docker-build](../docker-build/SKILL.md) `pack` target only if its repository-wide `VERSION_PROPS` overrides match the expected per-project package versions and the release needs no notes: its build stage has no `.git`, so its packages get no `PackageReleaseNotes`. Otherwise pack locally. Local packing uses the configured `PackageOutputPath`, normally `artifacts/nuget/`; the Docker workflow copies packages to that folder. Record the exact newly produced files belonging to the selected release and verify their nuspec IDs, versions, dependencies, README inclusion and release notes. Do not include stale artifacts or unrelated packages. Check both the logged changelog range and actual contents, passing `ChangeLogFromRef` when needed. Stop when no packable projects exist.
4. **Create a local tag only if requested.** Use the agreed GitVersion-derived version and explicit commit: `git tag -a v<version> <ReleaseCommit> -m "Release v<version>"`. Check that the tag does not already exist. Since tagging changes GitVersion and changelog inputs, repeat version computation and packing at that commit, using the approved prior-release range, and inspect the resulting packages again. Stop on unexpected differences; do not force versions or move a tag to conceal them.
5. **Push the tag only if requested.** `git push origin refs/tags/v<version>`. Verify that the remote tag resolves to the intended commit.
6. **Publish only if requested.** Send only the exact inspected package files to the approved feed and verify the published IDs and versions. Do not use a directory-wide wildcard that could publish stale or unrelated artifacts.
7. **Create the GitHub release only if requested.** Link it to the verified remote tag and use the reviewed notes. Verify the resulting release URL. If no remote tag was authorized, report that prerequisite instead of creating or pushing one implicitly.

Each of steps 4-7 requires authorization for that specific action; a local-tag request does not authorize a push or publication. Distinguish prepared artifacts from published results. Never print feed credentials.

For hotfixes: identify the appropriate stable tag from the intended release line, not merely the newest tag. Create a branch (`git switch -c hotfix/<name> v<release-line-tag>`) and merge back into `main` only when those Git changes are explicitly requested. Builds on `hotfix/*` are pre-release; before tagging a stable hotfix, report the computed version and ask which version and commit to tag, then follow steps 4-7. There is no `develop` branch to reconcile with; this repo is trunk-based.

## Guardrails

- **Tags are immutable** once pushed; never move or delete them.
- **Fix forward** — correct a bad release with a new GitVersion-derived version, never by reusing or replacing a released one. Gaps between released patch numbers are expected, because every commit on `main` increments the patch.
- **Do not edit `GitVersion.yml` or a generated `src/*/GitVersion.yml` to force a version.** Address the underlying cause (missing tag, branch base, path filter, commit messages). Generated per-project files are gitignored build artifacts, re-derived from the root `GitVersion.yml` on every build — never hand-edit them.
