# Templates - Dotnet

A starting point for new .NET projects, based on opinionated rules.

## Getting started

1. In order to be able to update your repository with the latest changes, you can use the following command **after creating** your repo:

   ```bash
   git remote add template https://github.com/kritikos-io/templates-dotnet
   git fetch --all
   git merge template/main --allow-unrelated-histories
   ```

1. Do this as soon as possible, as the unrelated histories flag will lead to a few conflicts that you will need to resolve manually.
1. Afterwards, you can pull future changes using

   ```bash
   git pull template main
   ```

1. Rename the solution and project files, replacing 'Solution' to match your project name.
   1. Solution.slnx
   1. Solution.sln.DotSettings
   1. Solution.code-workspace

## Features

Apart from a robust configuration, this template specifically includes:

- Git history to semantic versioning integration using GitVersion
- Artifacts layout, to avoid bin/obj folders all over the place. These are placed in the `artifacts` folder at the solution level, and are further organized by project and configuration. Can also be overridden either at the project level or by a Directory.Build.props above the repository root to redirect them to a different location.
- Native AOT warnings in every application build: executables other than tests, WPF, Windows Forms and MAUI run the AOT, trim and single-file analyzers, and Web SDK projects add the Minimal API request delegate generator. Publishing native binaries stays a per-project `PublishAot` opt-in.
- Local, conditionally compiled polyfills from `src/.polyfills`, linked into C# projects without a polyfill package. They support compiler, analyzer and editor attributes, records and `init`, required members, unions and closed hierarchies, and the standard argument throw helpers.
- Central package management, to avoid version conflicts and make it easier to update dependencies.
- C# style checks through DotNetAnalyzers' [StyleCop.Analyzers], configured in `stylecop.json`.
- Additional targets that enable change log generated from git history, and SBOM generation.

## Agent Skills

Repository-local agent skills cover scaffolding, EF migrations, Docker builds, architectural decisions, architecture reviews, modular monoliths, ports and adapters, Dev Containers, test platform configuration, script tests, releases, .NET upgrades, C# 15 language features, Native AOT, .NET MAUI apps, README authoring, dependency injection, outbound HTTP integrations, OpenTelemetry, retrieval-augmented generation, edge model inference, TDD, bug diagnosis, agent guidance and documented design interviews, as well as Terraform and OpenTofu infrastructure, UniFi networks, Argo CD GitOps repositories and Dependabot configuration. See the [skill catalogue and validation commands](./.github/skills/README.md) for usage and maintenance. These workflows preserve the template's Minimal APIs, TUnit, central package management and GitVersion conventions.

## Docker

A multi-stage Dockerfile is provided in `docker/` with multiple targets for different use cases. Sample usage is provided in [`compose.sample.yaml`](./docker/compose.sample.yaml).

The `RUNTIME_BASE` build arg controls the final image base:

| Value | Base image | Use case |
| --- | --- | --- |
| `web` (default) | `aspnet` | ASP.NET web applications |
| `app` | `runtime` | Console applications |
| `self-contained` | `runtime-deps` | Self-contained deployments |

The `DOTNET_VERSION` build arg (default `10.0`) is the applications' .NET version. It selects both the SDK image that builds and tests the whole solution and the runtime image, so change it together with the applications' target framework. The `test` target skips tests in the `Integration` category, because the build has no services or credentials.

### OpenAPI Linting

OpenAPI documents generated at build time are validated using [Spectral]. Configure rules in `.spectral.yaml` at the repository root.

### Profiling

Images contain no profiler. `sample-api-profiled` in the sample Compose file attaches the [Pyroscope] .NET profiler at deployment: `pyroscope-dotnet` downloads it into a volume that the service mounts read-only, and environment variables enable it. Profiles go to the server in `PYROSCOPE_SERVER_ADDRESS`; the sample does not run one.

```shell
docker compose -f docker/compose.sample.yaml up -d sample-api-profiled
```

## Recommendations

### Target Compatibility

> [!NOTE]
> Local polyfills are internal and marked as embedded to avoid conflicts across assemblies. Set `<EnablePolyfills>false</EnablePolyfills>` to opt out, including when a dependency already supplies the same compatibility types. Compiler support is still required. Runtime types such as `Index`, `Range`, `System.Threading.Lock` and `TimeProvider` are not polyfilled; use them only on targets that provide them. Custom collection builders and interpolated-string handlers still need their own implementations and any required span support.

### Central Package Management

> [!IMPORTANT]
> Keep in mind that until the dotnet toolset handles generating new projects correctly, you will need to edit new *proj files and remove Version attributes from PackageReference entries. For more details consult [Central Package Management].

### Compiled Models

> [!NOTE]
> Provided props files allow compiled models with EF Core 9+, to use them install `Microsoft.EntityFrameworkCore.Tasks` on all projects containing DbContext classes. (Not yet suited for production use, consult [Entity Framework Core MSBuild integration]).

[Central Package Management]: https://learn.microsoft.com/en-us/nuget/consume-packages/central-package-management
[Entity Framework Core MSBuild integration]: https://learn.microsoft.com/en-us/ef/core/cli/msbuild
[Pyroscope]: https://grafana.com/docs/pyroscope/latest/
[Spectral]: https://github.com/stoplightio/spectral
[StyleCop.Analyzers]: https://github.com/DotNetAnalyzers/StyleCopAnalyzers
