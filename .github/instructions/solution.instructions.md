---
description: "Use when adding, removing, naming, or moving projects, or when editing the solution file or VS Code workspace."
applyTo: "*.slnx,*.sln,Solution.code-workspace"
---
# Solution Conventions

`Solution.slnx` (XML) is the canonical solution format. The legacy `.sln` is not used; do not regenerate it.

## Project Naming

Libraries use a `{Domain}.{Feature}` pattern. The `Kritikos.` root namespace prefix is applied automatically by `Directory.Build.props`. The prefix names a library's framework dependencies; it does not decide its target frameworks.

| Domain prefix | When to use | Example |
| --- | --- | --- |
| `AspNetCore.{Feature}` | Depends on `Microsoft.AspNetCore.App` | `AspNetCore.ProblemDetails` |
| `Extensions.{Feature}` | Not tied to ASP.NET Core or EF Core; depends only on `Microsoft.Extensions.*` | `Extensions.Hashing` |
| `EntityFrameworkCore.{Feature}` | Depends on EF Core | `EntityFrameworkCore.Auditing` |
| *(no prefix)* | Pure .NET with no framework dependency | `Primitives` |

When the user has not supplied a name, propose 2-4 options and allow a custom choice. Preserve an explicitly chosen name unless it conflicts with these conventions.

## Adding & Removing Entries

Any project, configuration, or asset file added to, removed from, or renamed in a tracked location **must** be reflected in `Solution.slnx` in the same commit. New top-level folders also require an entry in `Solution.code-workspace`.

Place entries in the virtual folder matching the on-disk location:

| On-disk location | Virtual folder |
| --- | --- |
| `src/**`, `samples/**`, `tests/**` (projects + their `Directory.Build.props`) | `/src/`, `/samples/`, `/tests/` |
| Repo-root config files (`.editorconfig`, `Directory.*.props`, `GitVersion.yml`, etc.) | `/Configuration/` |
| Repo-root assets (`README.md`, `LICENSE.md`, `icon.png`, logos) | `/Assets/` |

Only these locations are tracked. Agent customizations, meaning `AGENTS.md` files and, under `.github/`, instructions, prompts, skills and the scripts that validate them, and editor or container environment files (`.vscode/`, `.devcontainer/`) are not part of the solution's code: never add them to `Solution.slnx`.

Reserved virtual folder names must not be renamed.

## Renames

- Update the `.slnx` entry, the on-disk path, and any `ProjectReference` paths in dependent projects in the same commit.
- Never leave dangling `<File Path="…" />` or project entries.

After any `.slnx` change, run `dotnet build` to confirm all referenced projects load.
