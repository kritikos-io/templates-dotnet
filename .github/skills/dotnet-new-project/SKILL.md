---
name: dotnet-new-project
description: 'Scaffold a new .NET project under src/: a reusable library, a Minimal API or a worker service, with its TUnit test project, solution entry and README, plus launch settings and Docker Compose wiring for APIs and workers. Use when: creating a library or NuGet package, adding a web API or worker service, setting up a new project under src/.'
argument-hint: 'Project type and purpose (e.g., "library for hashing utilities", "REST API for user management", "worker for email processing")'
---

# New .NET Project

## Authorities

Read the [MSBuild conventions](../../instructions/msbuild.instructions.md) for central packages and target frameworks, the [solution conventions](../../instructions/solution.instructions.md) for project naming and registration, and the [C# conventions](../../instructions/csharp.instructions.md) and [test conventions](../../instructions/testing.instructions.md) before scaffolding. For APIs and workers, also read the [API conventions](../../instructions/aspnet-api.instructions.md) and [Docker conventions](../../instructions/docker.instructions.md). Reuse inherited configuration rather than copying it into generated projects, and preserve Minimal APIs and TUnit.

## When to Use

- Creating a reusable, packable library under `src/`, such as a component meant for NuGet distribution
- Creating an ASP.NET Core web API or a worker service under `src/`, usually deployed with Docker

MAUI apps use [dotnet-maui](../dotnet-maui/SKILL.md). [dotnet-test-platform](../dotnet-test-platform/SKILL.md) owns test-project setup, commands and troubleshooting, for the test project created here and for existing code.

| Type | SDK | Target frameworks | Packaging |
| --- | --- | --- | --- |
| Library | `Microsoft.NET.Sdk` | Library policy in the MSBuild conventions | Packable |
| API | `Microsoft.NET.Sdk.Web` | The applications' framework, normally the current LTS | Not packable |
| Worker | `Microsoft.NET.Sdk.Worker` | The applications' framework, normally the current LTS | Not packable |

## Procedure

1. Establish the project's type, purpose and name from the request; ask only for missing selections. Name libraries per the solution conventions. When a library request names no public type or member, propose two or three concrete API sketches and implement, test and document only the one the user chooses. Check that the project path is unused and do not overwrite an existing project.
2. Resolve target frameworks from the MSBuild conventions and verify that a compatible SDK is available. Scaffolding does not authorize SDK installation, prerelease adoption or raising `DOTNET_VERSION`.
3. Create the project under `src/{ProjectName}/` with the SDK from the table. Do **not** specify `Version` on `PackageReference`; add versions to `Directory.Packages.props`, never to the read-only `Directory.Packages.template.props`.
4. For APIs, create `Properties/launchSettings.json` from the template below with `http` and `https` profiles. `.gitignore` excludes launch settings, so the file stays local to this machine:
   - Pick ports that **do not conflict** with other launch profiles in this clone or with listeners already running on this machine, such as those `Get-NetTCPConnection -State Listen` or `ss -ltn` reports.
   - Set `launchBrowser: false`.
   - Set `ASPNETCORE_ENVIRONMENT: Development`.

   For workers without an HTTP listener, use one profile without `applicationUrl` that sets `DOTNET_ENVIRONMENT: Development`, because the generic host reads `DOTNET_ENVIRONMENT`, not `ASPNETCORE_ENVIRONMENT`.
5. For APIs, use **Minimal APIs**, reference `Microsoft.AspNetCore.OpenApi`, and register document generation with `AddOpenApi()`. Map the document endpoint with `MapOpenApi()` in Development unless another exposure policy is requested. The root targets add the build-time generation package and copy generated documents to `artifacts/OpenApi/`; Spectral runs in Docker's `openapi-lint` target, not in an ordinary local build. Build-time generation executes application startup, so keep that path free of database migrations and live-service calls. Follow the [OpenAPI guidance](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/aspnetcore-openapi) for the selected framework.
6. Create a matching TUnit test project under `tests/{ProjectName}.Tests/`, set up as the [test platform's repository setup](../dotnet-test-platform/SKILL.md#repository-setup) describes, with the single test framework from the MSBuild conventions and a `ProjectReference` to the new project. Do not invent placeholder features to populate tests.
   - **Libraries:** cover meaningful public behavior, boundaries and expected failures; a `netstandard2.0` library runs on the test framework's runtime.
   - **APIs:** verify actual status codes, response bodies, authorization and Problem Details, plus generated OpenAPI metadata for the implemented routes.
   - **Workers:** verify cancellation, shutdown and failure handling without contacting live integrations.
7. Add both projects and any required configuration or asset entries to `Solution.slnx` using the solution conventions.
8. For APIs and workers, add a service to the repository-root `compose.yaml`, or another non-sample Compose file the user names; never edit `docker/compose.sample.yaml`. If no root Compose file exists, create `compose.yaml` using only the relevant service from the sample, not its unrelated services or migration dependencies:
   - Set `RUNTIME_BASE: web` for APIs and for workers that use ASP.NET Core, such as for health endpoints, and `RUNTIME_BASE: app` for other workers.
   - Set `PUBLISHED_PROJECT` to the project name.
   - Build context is the repo root with `dockerfile: docker/Dockerfile`.
   - Resolve relative paths from the Compose file's directory and validate the whole model with `docker compose -f <ComposeFile> config --quiet`.
9. Add a project README. For libraries, write it for consumers: supported targets, dependencies and a verified public usage example. For APIs and workers, document the actual configuration, Compose service, container ports and commands; launch profiles are local and untracked, so do not document their ports as fixed. Update the existing repository catalogue if one exists.
10. Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root. Confirm the new test project is discovered and tests execute; a successful command with no tests is not coverage. For APIs, inspect freshly generated `artifacts/OpenApi/<ProjectName>_*.json` for the implemented routes; missing documents are a failed generation check, not successful linting. For container and Spectral validation, follow [docker-build](../docker-build/SKILL.md). For libraries and workers without an HTTP listener, report HTTP/OpenAPI checks as not applicable.
11. Report created projects, target frameworks, test counts, generated OpenAPI checks and any blocked checks. Scaffolding does not authorize publishing packages, creating a release, deployment, database changes or calls to live services.

## Launch Settings Template

```json
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "http://localhost:{HTTP_PORT}",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "https://localhost:{HTTPS_PORT};http://localhost:{HTTP_PORT}",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```
