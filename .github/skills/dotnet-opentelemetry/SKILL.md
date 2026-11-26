---
name: dotnet-opentelemetry
description: 'Instrument, wire, verify or troubleshoot OpenTelemetry in .NET libraries and hosts: ActivitySource spans, IMeterFactory metrics, semantic-convention names, host registration from the Aspire ServiceDefaults template, OTLP export, sampling, telemetry tests and a local dashboard. Use when: adding traces or metrics to a component, setting up telemetry for a host, or diagnosing missing, duplicated, renamed or unexported telemetry.'
---

# .NET OpenTelemetry

Components emit telemetry through the .NET diagnostics APIs, and one registration per host collects and exports it over OTLP. Wire that registration once, keep component names inside its subscription patterns, and prove both with tests before trusting a dashboard.

## Authorities and Boundaries

- The [observability conventions](../../instructions/observability.instructions.md) own source, meter, instrument, attribute, resource, exporter and sampling rules. Apply them; do not restate or relax them. The [C# conventions](../../instructions/csharp.instructions.md) own logging and documentation, and the [test conventions](../../instructions/testing.instructions.md) own test structure. Examples here omit the XML documentation that members in `src/` need; add it when adapting them.
- Use [dependency injection](../dotnet-dependency-injection/SKILL.md) for lifetimes, [HTTP integrations](../dotnet-http-integrations/SKILL.md) before changing client resilience, the [test platform](../dotnet-test-platform/SKILL.md) for running tests, [dotnet-new-project](../dotnet-new-project/SKILL.md) for a new reusable library or host, [Docker builds](../docker-build/SKILL.md) for images and [Native AOT](../dotnet-aot/SKILL.md) when a host publishes natively.
- `instrument` adds spans and metrics to one component, with tests. `wire` adds or changes a host's registration and export configuration. `verify` proves export against a local receiver. `troubleshoot` explains missing, duplicated or renamed telemetry from evidence and changes nothing until a fix is requested.
- Installing project templates or global tools, starting containers and pointing an application at a shared collector each need explicit authorization. Never change deployed collectors, backends, retention or sampling; supply the commands for their owner instead.
- Telemetry must not carry secrets, credentials, personal data, query strings, payloads or request paths that embed identifiers. Exemplars are off by default; if they are enabled, attributes dropped by a view still survive on exemplars, so a view is not redaction.

## Instrument a Component

1. **Choose names.** Reuse the component's existing `Kritikos.<Project>.<Component>` source and meter when they exist. Name instruments and attributes per the conventions, preferring semantic-convention definitions. For HTTP, database and messaging calls, rely on instrumentation packages rather than wrapping them in custom spans.
2. **Add spans.** Declare the source on the component's static `Telemetry` class and wrap meaningful units of work in a `using`, not every method:

   ```csharp
   internal static class Telemetry
   {
       public const string Name = "Kritikos.Shop.Checkout";

       public static readonly ActivitySource Source = new(Name);
   }
   ```

   `StartActivity` returns `null` when nothing listens or the span is not sampled, so always use `activity?.`. On failure, call `SetStatus(ActivityStatusCode.Error, description)` and `AddException(exception)`. Check `IsAllDataRequested` before computing expensive attributes. Keep the default `Internal` kind unless the span is a real client, server, producer or consumer boundary.
3. **Add metrics.** Create the meter from `IMeterFactory` in a metrics class that exposes intention-revealing methods, and register it with `AddSingleton`:

   ```csharp
   internal sealed class CheckoutMetrics
   {
       private readonly Counter<long> orders;
       private readonly Histogram<double> duration;

       public CheckoutMetrics(IMeterFactory meterFactory)
       {
           var meter = meterFactory.Create(Telemetry.Name);
           orders = meter.CreateCounter<long>("kritikos.checkout.orders", "{order}", "Orders placed through checkout.");
           duration = meter.CreateHistogram<double>(
               "kritikos.checkout.duration",
               "s",
               "Duration of a checkout.",
               advice: new InstrumentAdvice<double> { HistogramBucketBoundaries = [0.005, 0.01, 0.025, 0.05, 0.1, 0.25, 0.5, 1, 2.5, 5, 10] });
       }

       public void OrderPlaced(string paymentMethod) =>
           orders.Add(1, new KeyValuePair<string, object?>("kritikos.checkout.payment_method", paymentMethod));

       public void CheckoutCompleted(TimeSpan elapsed) => duration.Record(elapsed.TotalSeconds);
   }
   ```

   Give every seconds histogram bucket advice sized to its expected range, because the SDK's default boundaries assume milliseconds; `InstrumentAdvice` needs .NET 9 or the `System.Diagnostics.DiagnosticSource` 9 package. Keep attribute values bounded, and pass a `TagList` beyond three attributes to avoid allocations. Libraries emit through `System.Diagnostics.DiagnosticSource` without referencing the OpenTelemetry SDK, and list their source and meter names in their README.
4. **Correlate logs.** Log through `LoggerMessage` methods; exported logs pick up the current trace and span automatically. Keep span events for a few milestones and use logs for anything larger.
5. **Confirm subscription.** Hosts subscribe with `Kritikos.*` patterns, so new components need no registration change. If a host lists names explicitly, add the new ones: an unsubscribed source or meter is dropped silently.
6. **Test emission.** Bind each collector to the test's own container or trace, because parallel TUnit tests share the process:

   ```csharp
   [Test]
   public async Task OrderPlaced_CardPayment_RecordsOneOrder()
   {
       using var services = new ServiceCollection()
           .AddMetrics()
           .AddSingleton<CheckoutMetrics>()
           .BuildServiceProvider();
       using var collector = new MetricCollector<long>(
           services.GetRequiredService<IMeterFactory>(), Telemetry.Name, "kritikos.checkout.orders");

       services.GetRequiredService<CheckoutMetrics>().OrderPlaced("card");

       var measurement = collector.GetMeasurementSnapshot().Single();
       await Assert.That(measurement.Value).IsEqualTo(1);
       await Assert.That(measurement.Tags["kritikos.checkout.payment_method"]).IsEqualTo("card");
   }
   ```

   `MetricCollector<T>` comes from `Microsoft.Extensions.Diagnostics.Testing`. For spans, register an `ActivityListener` for the component source that samples `AllDataAndRecorded`, adds stopped activities to a concurrent collection and is disposed when the test ends. Start a test-owned parent with `new Activity("test").Start()` and assert only on activities sharing its `TraceId`, because listeners see every test in the process. Use `[NotInParallel]` only when neither form of isolation is possible. These tests prove emission, not that a host exports it.

## Wire a Host

1. **Inventory first.** Search for `AddOpenTelemetry`, `ConfigureOpenTelemetry`, `AddServiceDefaults`, `UseOtlpExporter`, `AddOtlpExporter` and logging-provider changes, and extend the single existing registration. `UseOtlpExporter` may be called only once and cannot be combined with signal-specific `AddOtlpExporter`; either mistake throws `NotSupportedException`.
2. **Reuse the ServiceDefaults template.** [Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/diagnostics/observability-with-otel#reuse-service-defaults-project-without-aspire-orchestration) describes the Aspire ServiceDefaults project as the easiest way to configure OpenTelemetry for ASP.NET Core, even without Aspire orchestration, so adapt it rather than hand-writing a helper. With authorization to install templates, run `dotnet new install Aspire.ProjectTemplates` and `dotnet new aspire-servicedefaults --output src/AspNetCore.ServiceDefaults`; without it, report `wire` as blocked and ask whether to hand-write an equivalent `ConfigureOpenTelemetry` extension instead. It is a host-only project that is never packed, so set `<IsPackable>false</IsPackable>` in it; the root props mark only Web and Worker SDK projects as unpackable. For the rest: target the applications' framework, as the [target framework policy](../../instructions/msbuild.instructions.md#target-frameworks) gives host-internal projects; remove the template's `Nullable` and `ImplicitUsings` properties, which the root props already set; move its package versions into `Directory.Packages.props` because versioned references fail under central package management; restore to create the lock file; add a README and register the project in `Solution.slnx` under the [solution conventions](../../instructions/solution.instructions.md). The host-level test in step 6 covers it, so it needs no test project of its own.
3. **Adapt `ConfigureOpenTelemetry` to the conventions.**
   - Subscribe with `AddSource("Kritikos.*")` and `AddMeter("Kritikos.*")`. The template's `builder.Environment.ApplicationName` source already falls inside that pattern.
   - Set the resource once with `ConfigureResource(r => r.AddService(name, serviceVersion: version))`, taking both values from the host assembly that `Assembly.Load(new AssemblyName(builder.Environment.ApplicationName))` returns: `name` is its assembly name and `version` its `AssemblyInformationalVersionAttribute`, which GitVersion populates. Do not use `Assembly.GetEntryAssembly()`, which is the test project under host-level tests.
   - Keep the template's rule of calling `UseOtlpExporter()` only when `OTEL_EXPORTER_OTLP_ENDPOINT` is configured; its default protocol is the conventional gRPC. Never add a console exporter to `Release` builds.
   - Do not call `SetSampler` unless the user agrees to a justification, as the conventions require: it overrides `OTEL_TRACES_SAMPLER`. The default parent-based, always-on sampler records everything in development, and deployments set `OTEL_TRACES_SAMPLER=parentbased_traceidratio` with `OTEL_TRACES_SAMPLER_ARG=<ratio>`.
   - The template exports logs with `IncludeScopes`, and the ASP.NET Core hosting scope adds the raw request path to every record; turn scopes off where paths can carry identifiers. Server spans also record `url.path`, so for those routes replace it with the matched route template in the instrumentation's `EnrichWithHttpResponse` callback. Keep its filter that excludes health endpoints from traces.
4. **Call it from each host** with `builder.ConfigureOpenTelemetry()` before `Build()`. Adopt `AddServiceDefaults()` only deliberately: it also adds the standard resilience handler to every `HttpClient`, whose retries can replay non-idempotent requests, so review that with the HTTP integrations workflow first. Its service discovery is inert without Aspire, and `MapDefaultEndpoints` maps health endpoints only in Development.
5. **Configure per environment.** The SDK reads the `OTEL_*` keys through `IConfiguration`, so launch profiles, Compose environment entries and app settings all work. A development launch profile may point `OTEL_EXPORTER_OTLP_ENDPOINT` at the local dashboard, `http://localhost:4317` or the free port chosen under Verify Locally; failed exports appear in self-diagnostics, not in application logs. Inside a container, `localhost` is the container itself: use `http://host.docker.internal:4317` for a receiver on the host, mapped with `extra_hosts: ["host.docker.internal:host-gateway"]` on Linux engines, or the address of an existing receiver. Keep credentials for `OTEL_EXPORTER_OTLP_HEADERS` in secret storage, never in tracked files.
6. **Prove registration.** In a host-level test, append the test-only in-memory exporter from `OpenTelemetry.Exporter.InMemory` with `ConfigureOpenTelemetryTracerProvider(t => t.AddInMemoryExporter(spans))` inside `ConfigureTestServices`. Exercise an endpoint, call `ForceFlush()` on the resolved `TracerProvider` and require `true`, then assert spans from `Kritikos.*` sources and the expected service name and version on the provider resource. TUnit's `TestWebApplicationFactory<T>` adds its own ASP.NET Core and HttpClient instrumentation, so disable its `AutoConfigureOpenTelemetry` option in this test to avoid masking gaps in the host registration.
7. **Finish.** Check native publishing with the AOT workflow when a host uses it, and document the endpoint variables and local verification steps in the host README.

## Verify Locally

1. With authorization to start containers, run the [standalone Aspire dashboard](https://aspire.dev/dashboard/standalone/) as a local OTLP receiver and read its login token. Reuse an `aspire-dashboard` container that is already running. If a host port below is taken, never stop its owner; publish a free port instead, such as `-p 14317:18889`, and use it wherever 4317 appears below:

   ```powershell
   docker run --rm -it -p 18888:18888 -p 4317:18889 -p 4318:18890 -d --name aspire-dashboard mcr.microsoft.com/aspire/dashboard:latest
   docker container logs aspire-dashboard | Select-String "login\?t="
   ```

   Open `http://localhost:18888` with that token. Do not enable anonymous access outside a private development machine. Telemetry stays in memory and is lost when the container stops. If the dashboard does not start, report `verify` as not run.
2. Run the host with `OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317`, and set `OTEL_METRIC_EXPORT_INTERVAL=5000` to see metrics sooner than the 60-second default. Under Compose, keep the dashboard out of the Compose files. Set the service's `OTEL_EXPORTER_OTLP_ENDPOINT` to `http://host.docker.internal:4317`, the port the command above publishes, plus `extra_hosts: ["host.docker.internal:host-gateway"]` on Linux engines, in `docker/compose.override.yaml`, which `.gitignore` excludes, and add `-f docker/compose.override.yaml` after the base file.
3. Exercise the changed path, then record what the dashboard shows: the service name and version, custom spans nested under the request span with the expected names, status and attributes, instruments with the expected names, units and bounded attributes, and logs carrying trace identifiers.
4. Without containers, watch metrics alone with `dotnet-counters monitor -n Kritikos.<Project> --counters Kritikos.<Project>.<Component>` after an authorized `dotnet tool update -g dotnet-counters`.
5. If this run started the dashboard, stop it with `docker stop aspire-dashboard`; leave a container that was already running to its owner. Where Prometheus stores metrics, names gain unit and `_total` suffixes and dots become underscores. Before writing queries, ask the backend's owner for the exported names, supplying `curl -fsS <prometheus-url>/api/v1/label/__name__/values`, rather than querying it yourself.

## Troubleshooting

Work from the registration code, the effective configuration and self-diagnostics output. Recent SDKs enable self-diagnostics with `OTEL_DOTNET_SELF_DIAGNOSTICS_SINKS=stdout` or `OTEL_DOTNET_SELF_DIAGNOSTICS_LOG_DIRECTORY=<directory>`, with `OTEL_LOG_LEVEL=debug` while investigating; older versions read an `OTEL_DIAGNOSTICS.json` file instead, so check the [troubleshooting guide](https://github.com/open-telemetry/opentelemetry-dotnet/blob/main/docs/troubleshooting/README.md) against the referenced SDK version. The log file preamble lists every `OTEL_*` variable that is set, which exposes misspelled names. Review the output before sharing it: values are redacted by default, but messages can still contain endpoints.

| Symptom | Check first |
| --- | --- |
| Custom spans missing while framework spans appear | Source names against the `AddSource` patterns, which are case-insensitive and support `*` |
| Neither request spans nor custom spans in an ASP.NET Core host | Missing ASP.NET Core instrumentation: the unrecorded hosting activity becomes the parent, and the default parent-based sampler drops its children |
| `NullReferenceException` around `StartActivity` | A missing `?.`: the call returns `null` without a listener or when the span is sampled out |
| Custom metrics missing | Meter names against the `AddMeter` patterns, or the 60-second export interval |
| Nothing exported | `OTEL_EXPORTER_OTLP_ENDPOINT` unset, so no exporter was added; a gRPC or HTTP port mismatch (4317 versus 4318); `localhost` inside a container; or an HTTP endpoint set in code without its `/v1/<signal>` path |
| `NotSupportedException` at startup | `UseOtlpExporter` called twice, or combined with `AddOtlpExporter` |
| Fewer traces than requests | The `OTEL_TRACES_SAMPLER` settings, an unsampled upstream parent, or a `SetSampler` call overriding the variables |
| A dashboard or alert shows no data for a metric | Prometheus name translation: unit and `_total` suffixes, and underscores for dots |
| Exported logs lack trace context | Work logged outside the request's activity, such as in background tasks, or logging not routed through the OpenTelemetry provider |
| A test sees another test's measurements or spans | A static meter, a collector not bound to the test's `IMeterFactory`, or a listener without a per-test trace filter |
| Metric series overflow or memory grows | Identifiers, raw paths or other unbounded attribute values exceeding the per-metric cardinality limit |

## Worked Scenario

A checkout component in a new Minimal API host needs an order counter, a duration histogram and a span, and the host has no telemetry yet.

1. In `instrument` mode, add `Telemetry` with the `Kritikos.Shop.Checkout` source, the `CheckoutMetrics` class above and a `ProcessOrder` span that records failures. Test the counter with a `MetricCollector<long>` and the span with a trace-filtered listener.
2. In `wire` mode, find no existing registration, generate the ServiceDefaults project with authorization, subscribe `Kritikos.*`, set the resource and keep the conditional OTLP exporter. Add a host test with the in-memory exporter.
3. In `verify` mode, with container authorization, start the dashboard, run the host against port 4317 and record the observed spans, metrics and correlated logs.

| Acceptance case | Expected result |
| --- | --- |
| A component proposes a static `Meter` in DI-aware code | Replaced by a singleton metrics class created from `IMeterFactory` |
| An instrument is named `orders_processed_total` | Renamed per the conventions, with the unit in metadata |
| An attribute carries an order identifier | Removed or replaced with a bounded value |
| `SetSampler` is added only to reduce volume | Removed in favour of the sampler variables |
| `OTEL_EXPORTER_OTLP_ENDPOINT` is unset in development | No exporter is added and the host still runs |
| Two tests record the same instrument in parallel | Each collector sees only its own measurements |
| A host test uses TUnit's web application factory | Its automatic instrumentation is disabled, so only the host registration can pass the test |
| The user asks why spans are missing | `troubleshoot` reports evidence and changes nothing |

## Verification

- Run the [solution gates](../dotnet-test-platform/SKILL.md#commands) from the repository root, and report executed, passed, failed and skipped counts, naming the emission and registration tests that ran.
- A dashboard observation proves export for one local run only; it says nothing about deployed collectors, sampling or retention. Report unauthorized `verify` steps as not run.
- Follow the [skill validation workflow](../README.md#validation) for changes to this skill.
