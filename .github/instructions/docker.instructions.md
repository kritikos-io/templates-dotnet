---
description: "Use when editing Dockerfile, compose files, or Docker-related configuration. Covers guardrails for the multi-stage build and runtime image selection."
applyTo: "docker/**,compose*.yaml"
---
# Docker Conventions

`docker/Dockerfile` is a multi-stage pipeline — stage names and purposes are visible in the file itself.

## Guardrails

- **Build context** is always the repo root, not `docker/`.
- **`COPY --link`** is used intentionally for layer cache — do not replace with plain `COPY`.
- **Cache mounts** (`--mount=type=cache,target=/root/.nuget/packages`) must stay on restore, build, test, and publish steps.
- **Stage dependency chain** must be preserved (e.g., `build` → `restore`, `test` → `build`, `publish` → `test`).
- New stages should follow the existing pattern: `FROM <parent> AS <name>`.
- **Profilers and other runtime agents** attach at deployment, as `sample-api-profiled` in `docker/compose.sample.yaml` does through a mounted volume. Do not add them to images.
- **The publish stage passes `/p:PublishAot=false`**, so projects that set `PublishAot` still produce managed images: the SDK image has no native toolchain. Keep it until a native build stage is agreed.
- **The test stage excludes integration tests** with the solution gate's `Category!=Integration` filter, because the build has no services or credentials.
- **The image pipeline's Compose files** (`docker/compose.sample.yaml` and a root `compose.yaml`) run only this repository's services and the one-shot steps they need, such as migrations or the profiler download. Do not add databases, telemetry backends, dashboards or agents to them; point services at existing endpoints through environment variables. Dev Container Compose files under `.devcontainer/` may add development-only services, such as a throwaway database.

## Build Args

- `DOTNET_VERSION`: the applications' framework version (default `10.0`). It selects the runtime images and the SDK image that builds and tests the whole solution, so it changes only together with the applications' target framework, as the [target framework policy](msbuild.instructions.md#target-frameworks) describes.
- `RUNTIME_BASE`: `web` (ASP.NET), `app` (console), or `self-contained`. If a use case does not match `web`, `app`, or `self-contained`, do not invent a new `RUNTIME_BASE` value — flag this to the user and ask which existing value best fits their scenario.
- `CONFIGURATION`: `Release` (default) or `Debug`
- `PUBLISHED_PROJECT`: Project name to publish (without path or extension)
- `DATABASE_PROJECT`: EF Core project for migration bundles
- `DBCONTEXT`: DbContext name for migrations; may be omitted only when `DATABASE_PROJECT` contains exactly one DbContext. Otherwise, require the user to supply it before building. When omitted, the migration bundle step must not pass `--context`; EF Core auto-discovers the single DbContext.

## Image Selection

| Use Case | `RUNTIME_BASE` | Base Image |
| --- | --- | --- |
| ASP.NET web apps | `web` | `aspnet:*-alpine-composite-extra` |
| Console / worker | `app` | `runtime:*-alpine-extra` |
| Self-contained | `self-contained` | `runtime-deps:*-alpine-extra` |
