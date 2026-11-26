---
name: docker-build
description: 'Build, test, publish, or pack .NET projects using the multi-stage Docker pipeline. Use when: building Docker images, running containerized tests, creating migration bundles, publishing to containers, profiling containers with Pyroscope, or troubleshooting Dockerfile stages.'
argument-hint: 'Describe what to build or publish, for example: publish WebApplication1 as a web app'
---
# Docker Build Skill

## When to Use

- Build and run a .NET project in Docker
- Run tests inside a container
- Create a NuGet package via Docker
- Create an EF Core migration bundle
- Profile a running container with Pyroscope
- Troubleshoot multi-stage Docker build issues

## Prerequisites

- Docker Desktop or Docker Engine running
- Repository root as build context
- The commands below use POSIX shell syntax; run them in bash, WSL, Git Bash or a Dev Container. In PowerShell, join `\`-continued lines or end them with a backtick; the package export has its own PowerShell variant.
- Read the [Docker conventions](../../instructions/docker.instructions.md) before changing the pipeline. Preserve its existing stages and runtime selection rather than replacing it with a generic Dockerfile.
- Building an image does not authorize running it against a database, pushing it to a registry, publishing packages to a feed, or deploying it.
- Follow the target requirements and missing-argument actions in the table below; each required project must match `src/<ProjectName>/<ProjectName>.csproj`, otherwise stop and list the available `.csproj` files in the repository instead of building or running.

| Target | `PUBLISHED_PROJECT` | `DATABASE_PROJECT` | Action when missing |
| --- | --- | --- | --- |
| `publish`, `final` (including Compose application builds or runs) | Required | Not required | Ask the user which project to publish before proceeding. |
| `migration-bundle`, `migrations` | Required (startup project) | Required (EF project) | Ask the user for each missing project before proceeding. |
| `test`, `openapi-lint`, `pack` | Not required | Not required | Proceed without these arguments. |

## Common Workflows

### Build and run a web application

`docker/compose.sample.yaml` is a reference: never edit it. Projects wired by [dotnet-new-project](../dotnet-new-project/SKILL.md) have a service in the root `compose.yaml`; build and run that one. To try the sample, pass the project with `--build-arg` as below, or put overrides in `docker/compose.override.yaml`, which `.gitignore` excludes, and add `-f docker/compose.override.yaml` after the sample file. Validate the whole model with `docker compose -f docker/compose.sample.yaml config --quiet`, and its startup and EF projects using the prerequisite table.

Do not start migration services unless the user explicitly requests database changes. `up` without service names, or with `sample-api-self-contained`, first runs `sample-api-migrate-database` through `depends_on`; name the service and add `--no-deps` when that is not wanted.

```shell
docker compose -f docker/compose.sample.yaml build sample-api \
  --build-arg PUBLISHED_PROJECT=<ProjectName>
```

Run the following command only after confirming that `docker/compose.sample.yaml` and any environment variables point only to local or in-memory dependencies, or after obtaining explicit user approval to use the configured shared database or external service:

```shell
docker compose -f docker/compose.sample.yaml up sample-api
```

### Build self-contained application

```shell
docker build -f docker/Dockerfile \
  --target final \
  --build-arg RUNTIME_BASE=self-contained \
  --build-arg PUBLISHED_PROJECT=<ProjectName> \
  -t myapp .
```

Valid `RUNTIME_BASE` values are `web`, `app`, and `self-contained`. The Dockerfile defaults to `web`, but accept an omitted argument only when the requested use case clearly maps to `web`. Otherwise, ask the user which existing value best fits before building and pass it explicitly.

### Run tests in container

```shell
docker build -f docker/Dockerfile --target test .
```

### Lint OpenAPI documents

```shell
docker build -f docker/Dockerfile --target openapi-lint .
```

### Pack NuGet packages

The `pack` stage contains the SDK filesystem as well as packages. Do not use a local `--output` exporter on that stage to collect packages; it exports the whole stage. Create `artifacts/nuget/` first, then copy only the package output from a stopped container:

```shell
mkdir -p artifacts/nuget &&
  docker build -f docker/Dockerfile --target pack -t template-pack . &&
  container_id=$(docker create template-pack) &&
  { docker cp "${container_id}:/app/publish/." artifacts/nuget/; copied=$?; docker rm "${container_id}"; [ "${copied}" -eq 0 ]; }
```

Let Docker generate an unused container name and use the returned container ID for both copying and removal, so only the container created for this export is removed. The container is never started. The chain stops at the first failure, so packages never come from an older `template-pack` image, and a failed copy still removes the container. In PowerShell, after the same `docker build` succeeds:

```powershell
New-Item -ItemType Directory -Force artifacts/nuget | Out-Null
$id = docker create template-pack
try { docker cp "${id}:/app/publish/." artifacts/nuget/ } finally { docker rm $id }
```

Every package from this stage gets the one repository-wide version from `VERSION_PROPS` and no `PackageReleaseNotes`, because the build stage has no `.git`. For a release, follow [dotnet-release](../dotnet-release/SKILL.md).

### Collect published output

The `publish` stage also contains the SDK filesystem, so never export it with `--output`. Use the `pack` commands above with `--target publish --build-arg PUBLISHED_PROJECT=<ProjectName>`, plus `--build-arg RUNTIME_BASE=self-contained` for a self-contained build, a tag such as `template-publish`, and `artifacts/upload/<ProjectName>/` as the destination, matching the local `PublishDir` layout. The output targets `RUNTIME_ID`, `linux-musl-x64` by default. The stage builds on `test`, so a failing test stops the export.

### Create EF Core migration bundle

```shell
docker build -f docker/Dockerfile --target migrations \
  --build-arg PUBLISHED_PROJECT=<StartupProject> \
  --build-arg DATABASE_PROJECT=<EFProject> \
  --build-arg DBCONTEXT=<OptionalContextName> \
  -t migrations .
```

Omit the `--build-arg DBCONTEXT` line only when `DATABASE_PROJECT` contains exactly one DbContext. Otherwise, require the user to supply the context to bundle and replace `<OptionalContextName>` with that value before building.

### Profile with Pyroscope

The Dockerfile contains no profiler; it attaches when the container is deployed. In `docker/compose.sample.yaml`, `pyroscope-dotnet` downloads the Pyroscope .NET profiler into a named volume and checks its SHA-256, and `sample-api-profiled` mounts that volume read-only and loads the profiler through its `CORECLR_*`, `LD_PRELOAD` and `PYROSCOPE_*` variables. It records CPU, allocation, lock contention and exception profiles.

The sample runs no Pyroscope server. `PYROSCOPE_SERVER_ADDRESS` points at one on the Docker host. To use the user's server, set it under `services.sample-api-profiled.environment` in `docker/compose.override.yaml`, which `.gitignore` already excludes, and add `-f docker/compose.override.yaml` after `-f docker/compose.sample.yaml`. Do not use a root `compose.override.yaml`: Compose merges it into any root `compose.yaml` automatically. On Linux engines, `host.docker.internal` resolves only with `extra_hosts: ["host.docker.internal:host-gateway"]`.

```shell
docker compose -f docker/compose.sample.yaml up -d sample-api-profiled
```

- The sample pins profiler 1.6.1 for `linux-musl-x64`, the default `RUNTIME_ID`. To change the version, architecture or libc, update the release tag, archive name and digest (listed on the GitHub release asset) together, then point `LD_PRELOAD` at the API wrapper inside the new archive.
- The profiler logs to `/var/log/pyroscope/` by default, which the image's non-root user cannot write; keep `PYROSCOPE_PROFILING_LOG_DIR` on a writable path.
- In Kubernetes, an init container copies the profiler into an `emptyDir` volume instead.

Verify that the server lists `PYROSCOPE_APPLICATION_NAME` as a `service_name`. If it does not, read the profiler log under `/tmp/pyroscope` in the container.

```shell
curl -fsS -H "Content-Type: application/json" \
  -d "{\"name\":\"service_name\",\"start\":$(( $(date +%s) - 3600 ))000,\"end\":$(date +%s)000}" \
  <pyroscope-url>/querier.v1.QuerierService/LabelValues
```

## Stage Reference

See [Dockerfile](../../../docker/Dockerfile) for the full multi-stage pipeline. Key stages and their targets:

| `--target` | Produces |
| --- | --- |
| `test` | Runs `dotnet test` with the solution gate's integration-test exclusion — exits non-zero on failure |
| `openapi-lint` | Spectral lint on generated OpenAPI JSON |
| `publish` | Published app in `/app/publish`, plus `/app/entrypoint.sh` for the project's evaluated `AssemblyName`; always managed, because the stage passes `PublishAot=false` |
| `pack` | NuGet `.nupkg` files in `/app/publish` |
| `nuget-push` | Entrypoint pushes every `.nupkg` from `pack` to `NUGET_SOURCE` with `--skip-duplicate`, so it cannot publish a selected subset. Run it only with explicit approval, passing `NUGET_API_KEY` from an environment file or the host environment (`--env NUGET_API_KEY`), never as a literal, and prefer publishing inspected files through [dotnet-release](../dotnet-release/SKILL.md) |
| `migration-bundle` | Standalone EF migration binary |
| `migrations` | Runnable image containing the binary from `migration-bundle` |
| `final` | Production runtime image |

## Verification

1. Check target names, build arguments and copied inputs against the actual Dockerfile and compose file before running a command.
2. When editing the Dockerfile, run `docker buildx build --check -f docker/Dockerfile .`, then build the affected target. Static checks do not prove a successful build or a runnable image. When stages, arguments or their behavior change, update the [Docker conventions](../../instructions/docker.instructions.md) and the root `README.md` Docker section in the same change.
3. For web application images, smoke-test the entrypoint, the configured listening port and published port mapping, the health endpoint at `/health` (or the endpoint documented in the project), and shutdown behavior on `SIGTERM`. The Dockerfile has no `EXPOSE` instruction; use application configuration and Compose mappings to identify ports. For console or worker images, verify their documented work and shutdown behavior instead of assuming HTTP endpoints. Use only local or in-memory dependencies for smoke tests; approval to run against shared services does not authorize using them for smoke tests. Migration images execute schema changes when started; do not smoke-run them against a shared database.
4. For the `test` target, inspect executed test counts and failures. A cached build or an empty test suite is not evidence that tests ran. If the test step is cached, rebuild with `--progress=plain --no-cache-filter test` before claiming execution. Also run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root.
5. For `openapi-lint`, confirm that the built stage contains `/openapi/*.json` (copied from `/source/artifacts/OpenApi/` in the build stage), inspecting a stopped container if needed, and that Spectral produced linting output. The host's `artifacts/OpenApi/` is not evidence of the image contents. If linting is cached, rebuild with `--progress=plain --no-cache-filter openapi-lint`. If no JSON documents exist or execution cannot be confirmed, report linting as not executed or unverified, not passed.
6. Report the exact target, runtime base, checks performed and any checks blocked by unavailable Docker, projects or services.

## Troubleshooting

- **Restore failures**: Check `nuget.config` package sources and ensure `packages.lock.json` files are committed.
- **GitVersion errors**: The `gitversion` stage needs `.git/` — ensure the build context includes it.
- **Publish fails at `test -f` or `test -x`**: The publish output has no `<AssemblyName>.dll`, or no executable of that name for `self-contained`. Check the project for `AssemblyName`, `TargetName` or `UseAppHost` overrides.
- **Missing OpenAPI docs**: The `openapi-lint` stage only runs Spectral if `*.json` files were generated in the build stage's `/source/artifacts/OpenApi/` and copied to `/openapi/`.
- **Profiler not loading**: Check that `CORECLR_PROFILER_PATH` and `LD_PRELOAD` name files in the mounted volume and that the archive matches the image's libc and architecture. Since .NET 8, `DOTNET_EnableDiagnostics=0` also disables profilers.
