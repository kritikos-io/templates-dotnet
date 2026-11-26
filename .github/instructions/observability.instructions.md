---
description: "Use when adding tracing, metrics, or feature flags: ActivitySource/Meter setup, IMeterFactory, semantic-convention instrument names and tags, OTLP exporter config, OpenFeature client usage and flag-key naming."
---
# Observability & Feature Flags

## OpenTelemetry

- One **`ActivitySource`** per logical component, named `Kritikos.<Project>.<Component>`. Declare as `static readonly` on a dedicated `Telemetry` static class within the component (avoid scattering sources across every type).
- One **`Meter`** per component, named `Kritikos.<Project>.<Component>` like its `ActivitySource`. Create it from the injected `IMeterFactory` in a metrics class registered as a singleton, and keep only its instruments as fields. The factory owns the meter's lifetime and isolates meters per DI container, so parallel tests do not observe each other's measurements. Use a `static` meter only in code without a DI container.
- Always wrap `StartActivity(...)` in a `using` — leaked activities skew downstream timings.
- **Activity names**:
  - When [OpenTelemetry semantic conventions](https://opentelemetry.io/docs/specs/semconv/) cover the operation (HTTP, DB, messaging, RPC), follow semconv exactly (`HTTP GET`, `db.query`, `messaging.process`).
  - For custom operations not covered by semconv: `<Verb><Object>` in PascalCase (`ProcessOrder`, `LoadConfiguration`). Avoid generic verbs like `Handle` or `Execute`.
- **Tags / attributes**: lowercase dotted, follow semantic conventions where they exist (`http.request.method`, `db.system`, `messaging.destination.name`). Project-specific tags use the `kritikos.<area>.<name>` namespace.
- **Metric instruments**: follow semantic conventions where they cover the measurement (`http.server.request.duration`). Name custom instruments in lowercase dotted form under `kritikos.<area>`, with snake_case words inside a segment, per the [semantic-convention naming rules](https://opentelemetry.io/docs/specs/semconv/general/naming/#metrics) (`kritikos.checkout.orders`, `kritikos.checkout.duration`). Keep units out of names and never append `_total`; Prometheus exporters add those suffixes themselves. Always set `unit` and `description` at creation, using UCUM units: `s` for durations recorded as `double`, a curly-brace annotation such as `{order}` for counts and `1` for ratios.
- **Resource attributes**: when a shared registration helper is added, it should populate `service.name` from `AssemblyName` and `service.version` from the GitVersion-computed `InformationalVersion`. Do not set them manually at call sites.
- **Exporter**: OTLP over gRPC, endpoint via `OTEL_EXPORTER_OTLP_ENDPOINT`. Do not register console exporters in `Release` builds.
- **Sampling**: parent-based with `TraceIdRatioBased` (1.0 in dev, configurable in prod). Do not set custom samplers without justification.

## OpenFeature

- Resolve flags through the configured OpenFeature client (obtained via DI, or `Api.Instance.GetClient()` if no DI integration is wired). Never call provider SDKs directly.
- **Flag keys**: `kebab-case`, prefixed by domain (`orders-allow-partial-fulfilment`, `auth-require-mfa`). Keys are stable contracts — treat renames like API breaking changes.
- Always pass `defaultValue:` — `client.GetBooleanValue("flag", defaultValue: false, context)`.
- **Evaluation context** is built once per request via the configured context provider — do not assemble ad-hoc contexts inline.
- Long-lived flags (kill switches, licensing) live in code; short-lived flags (rollouts, experiments) must have a removal date in their description and a tracking issue.
