# Observability

[Français](../observability.md) | **English**

The API emits **traces**, **metrics** and **logs** using the [OpenTelemetry](https://opentelemetry.io/) standard, and exposes two **health probes**. The goal: know what happens in production without logging into a server.

## OpenTelemetry

[`ObservabilityExtensions.AddObservability`](../../src/Lab.Api/Observability/ObservabilityExtensions.cs) wires up:

| Signal | Sources | What you see |
| --- | --- | --- |
| Traces | ASP.NET Core, `HttpClient`, Npgsql | Each HTTP request with its SQL queries, their duration and outcome |
| Metrics | ASP.NET Core, `HttpClient`, .NET runtime | Throughput, latency, status codes, memory, GC, threads |
| Logs | `ILogger` | Application logs, linked to the trace of the request that produced them |

Export uses the **OTLP** protocol, understood by most tools (Grafana, Jaeger, Datadog, Honeycomb, Azure Monitor, Elastic...). It is enabled only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set: without it, nothing is sent and the application behaves the same.

| Variable | Example | Purpose |
| --- | --- | --- |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `http://otel-collector:4317` | Collector address. Enables export. |
| `OTEL_SERVICE_NAME` | `contoso-orders` | Service name in the tool. Default: the assembly name. |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `grpc` or `http/protobuf` | Export protocol (default: `grpc`) |
| `OTEL_RESOURCE_ATTRIBUTES` | `deployment.environment=prod` | Attributes added to every signal |

Calls to the `/health/*` probes are excluded from traces: an orchestrator calls them every few seconds.

**Events between modules.** Each event delivered by the outbox opens a `deliver <Event>` activity (source [`IntegrationEventDiagnostics`](../../src/Lab.Shared/Events/IntegrationEventDiagnostics.cs)), under which the handler's SQL queries appear. SQL commands run outside any activity, such as reading the outbox every second, are not traced: without this filter (`ConfigureCommandFilter` in [`ModuleDatabaseExtensions`](../../src/Lab.Shared/Persistence/ModuleDatabaseExtensions.cs)), the tool would fill up with orphan traces.

### Locally

Docker Compose starts the [Aspire dashboard](https://learn.microsoft.com/dotnet/aspire/fundamentals/dashboard/standalone), an OTLP receiver with a web UI:

```bash
docker compose -f deploy/docker-compose.yml up --build
# Dashboard: http://localhost:18888
```

For the API started with `dotnet run`, start the dashboard and point the API at it:

```bash
docker compose -f deploy/docker-compose.yml up -d db dashboard
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 dotnet run --project src/Lab.Api
```

### Adding your own signals

```csharp
// A business trace: declare an ActivitySource and add it in AddObservability (.AddSource("Lab.Api")).
private static readonly ActivitySource Source = new("Lab.Api");
using var activity = Source.StartActivity("ImportCatalog");

// A business metric: a Meter and a counter, added with .AddMeter("Lab.Api").
private static readonly Meter Meter = new("Lab.Api");
private static readonly Counter<long> ItemsCreated = Meter.CreateCounter<long>("lab.items.created");
ItemsCreated.Add(1);
```

## Structured logs

| Environment | Console format |
| --- | --- |
| Development | `simple`: easy to read |
| Others | `json`: one JSON line per log, with a UTC timestamp and scopes (including `TraceId`, `SpanId`, `RequestPath`) |

The JSON format can be indexed directly by log platforms. The `traceId` in ProblemDetails error responses is the same as in the logs: a client who reports the `traceId` of an error lets you find every log of their request.

## Health probes

[`HealthEndpoints`](../../src/Lab.Api/Observability/HealthEndpoints.cs) exposes two probes, with no authentication and no rate limiting:

| Probe | Checks | Response | Orchestrator use |
| --- | --- | --- | --- |
| `/health/live` | Nothing: the process responds | 200 | *Liveness*: on failure, restart the container |
| `/health/ready` | Checks tagged `ready` (each module's database: `database-catalog`, `database-orders`) | 200 or 503 | *Readiness*: on failure, stop sending traffic, without restarting |

Keeping them separate prevents a database outage from restarting every API instance in a loop: they stay alive and take traffic again when the database is back.

To make a new dependency part of `/health/ready`, register its check with the `HealthTags.Ready` tag:

```csharp
services.AddHealthChecks().AddCheck<PaymentGatewayHealthCheck>("payments", tags: [HealthTags.Ready]);
```

Kubernetes example:

```yaml
livenessProbe:
  httpGet: { path: /health/live, port: 8080 }
readinessProbe:
  httpGet: { path: /health/ready, port: 8080 }
```
