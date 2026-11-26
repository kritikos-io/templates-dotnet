---
name: ef-migration
description: 'Add, remove, or apply Entity Framework Core migrations against a project under src/. Use when: creating a new migration, reverting the last migration, generating a migration bundle, applying migrations to a database.'
argument-hint: 'Describe the schema change (e.g., "add audit columns to Orders") and the target DbContext if multiple exist'
---

# EF Core Migration

## Prerequisites

- The EF project (containing the `DbContext`) is referenced by — or is itself — a runnable startup project.
- Read the [MSBuild conventions](../../instructions/msbuild.instructions.md) and identify the actual EF runtime, provider, design package and tool versions. Verify compatibility rather than installing the newest tool blindly.
- Prefer `dotnet tool restore` when a tool manifest exists. Otherwise agree on a compatible version and tool scope before installing; do not silently change a global tool. Use the [EF CLI reference](https://learn.microsoft.com/en-us/ef/core/cli/dotnet) for the installed version's options.
- Inspect design-time context creation and startup first. EF tooling executes application code, which can read secrets, start services or access a database even when generating an artifact.
- Resolve the EF project, startup project and context from the repository before running commands; ask for missing or ambiguous selections, and stop if the selected project files do not exist. For multi-targeted projects, select a compatible runnable TFM and pass `--framework <TFM>` to each EF command.

## Safety Boundary

A request to generate migration code does not authorize connecting to a shared database, applying migrations, rolling back data or running a migration bundle. Confirm the exact environment and operation before database access; never print connection strings or resolved secrets. Review [Microsoft's deployment guidance](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying) before producing deployment artifacts.

## Conventions

- **Migration name**: `PascalCase`, third-person action, ≤ 60 chars (e.g., `AddsOrderAuditColumns`, not `audit_changes` or `Migration1`).
- **Output folder**: default `Migrations/` inside the EF project. Do not relocate.
- **One DbContext per command** — pass `--context` whenever the project has more than one.
- **Never edit a migration after it has been applied to a shared environment.** Add a corrective migration instead.
- **Commit migrations together with the model change** that produced them.

## Procedure

The **EF project** contains the `DbContext`; the **startup project** is the runnable project EF executes against (usually a web/worker referencing the EF project).

Choose only the requested operation: adding uses steps 1-2, removing an incorrect last migration uses step 3, script generation uses the SQL section, and applying or reverting uses the database section. Do not scaffold a new migration merely to script or apply existing migrations.

1. **Add the migration:**

   ```bash
   dotnet ef migrations add <PascalCaseName> \
     --project src/<EFProject> \
     --startup-project src/<StartupProject> \
     --context <DbContextName>
   ```

2. **Inspect** the migration, designer and model snapshot for unintended changes. Review generated SQL for data loss, rename-versus-drop mistakes, defaults, locks and compatibility with old application instances. Plan backfills and application rollback separately from schema rollback when relevant.
3. **If wrong, remove only an unapplied migration.** This command can connect to the configured database; establish the safe target and authorization first. Do not use `--force` to bypass that boundary:

   ```bash
   dotnet ef migrations remove --project src/<EFProject> --startup-project src/<StartupProject> --context <DbContextName>
   ```

For a deployable migration binary, use the [docker-build](../docker-build/SKILL.md) skill's `migrations` target.

## Generating an SQL Script

Create the output directory first. Select and verify both migration endpoints and the provider used to generate the artifact. The example creates a state-specific script; add `--idempotent` only for forward deployment across differing migration states when the provider supports it (SQLite does not). That option does not make destructive SQL safe.

```bash
dotnet ef migrations script <FromMigration> <ToMigration> \
  --project src/<EFProject> \
  --startup-project src/<StartupProject> \
  --context <DbContextName> \
  --output artifacts/migrations.sql
```

For a forward script, `<FromMigration>` is the database's current migration; take it from the user or deployment records, and list migration IDs with `dotnet ef migrations list --no-connect --project src/<EFProject> --startup-project src/<StartupProject> --context <DbContextName>`, because without that option the command queries the configured database. For an idempotent script, it must cover the earliest supported state. Use `0` for a forward script covering all migrations. A rollback script has a newer `<FromMigration>` than `<ToMigration>` and requires separate review of data loss and restore options.

## Applying or Reverting a Database

For an explicitly requested local update or rollback, confirm the database identity without exposing credentials, its current migration and the exact desired target. Review the corresponding SQL first. A rollback additionally requires agreement on data loss and backup/restore arrangements. Only then run:

```bash
dotnet ef database update <TargetMigration> \
  --project src/<EFProject> \
  --startup-project src/<StartupProject> \
  --context <DbContextName>
```

Use the approved application configuration to supply the connection securely. A target older than the current state executes every intervening `Down` migration; `0` reverts all migrations and must never be selected by default. Verify the resulting migration history. For shared or production databases, prepare the reviewed script or bundle and deployment instructions instead of treating this local workflow as authorization to execute it.

## Verification

1. For EF Core 8+, run `dotnet ef migrations has-pending-model-changes --project src/<EFProject> --startup-project src/<StartupProject> --context <DbContextName>` after scaffolding, with the non-secret design-time configuration described under Troubleshooting.
2. Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root. Confirm tests execute, not merely that the commands succeed.
3. Where provider semantics matter, verify fresh initialization and upgrade of existing data using an authorized, isolated instance of the production database engine. InMemory or another provider is not proof of SQL compatibility.
4. Report migration/context, reviewed operations, test results and outstanding deployment or backfill steps. Do not claim production safety from a successful build alone.

## Troubleshooting

- **"Unable to create a 'DbContext'…"** — rerun with `--verbose`. Check that the startup project references `Microsoft.EntityFrameworkCore.Design` and that the context is registered in DI or has an `IDesignTimeDbContextFactory<TContext>`. `migrations add`, `migrations script` and `has-pending-model-changes` open no database connection, so prefer a non-secret placeholder in a command-scoped environment variable that the existing configuration reads. A design-time factory must read the same configuration key and fall back to a placeholder only when it is unset, because EF also uses the factory for `database update`, `migrations remove` and bundles. If startup still needs secrets or live services, stop and ask.
- **Multiple DbContexts found** — pass `--context <Name>`.
