# Observabilité

**Français** | [English](en/observability.md)

L'API émet des **traces**, des **métriques** et des **logs** au standard [OpenTelemetry](https://opentelemetry.io/), et expose deux **sondes de santé**. Le but : savoir ce qui se passe en production sans se connecter au serveur.

## OpenTelemetry

[`ObservabilityExtensions.AddObservability`](../src/Lab.Api/Observability/ObservabilityExtensions.cs) branche :

| Signal | Sources | Ce qu'on y voit |
| --- | --- | --- |
| Traces | ASP.NET Core, `HttpClient`, Npgsql | Chaque requête HTTP avec ses requêtes SQL, leur durée et leur résultat |
| Métriques | ASP.NET Core, `HttpClient`, runtime .NET | Débit, latence, codes de réponse, mémoire, GC, threads |
| Logs | `ILogger` | Les logs de l'application, reliés à la trace de la requête qui les a produits |

L'export utilise le protocole **OTLP**, compris par la plupart des outils (Grafana, Jaeger, Datadog, Honeycomb, Azure Monitor, Elastic...). Il ne s'active que si `OTEL_EXPORTER_OTLP_ENDPOINT` est défini : sans cette variable, rien n'est envoyé et l'application fonctionne pareil.

| Variable | Exemple | Rôle |
| --- | --- | --- |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | `http://otel-collector:4317` | Adresse du collecteur. Active l'export. |
| `OTEL_SERVICE_NAME` | `contoso-orders` | Nom du service dans l'outil. Par défaut : le nom de l'assembly. |
| `OTEL_EXPORTER_OTLP_PROTOCOL` | `grpc` ou `http/protobuf` | Protocole d'export (défaut : `grpc`) |
| `OTEL_RESOURCE_ATTRIBUTES` | `deployment.environment=prod` | Attributs ajoutés à tous les signaux |

Les appels aux sondes `/health/*` sont exclus des traces : un orchestrateur les appelle toutes les quelques secondes.

**Événements entre modules.** Chaque événement livré par l'outbox ouvre une activité `deliver <Événement>` (source [`IntegrationEventDiagnostics`](../src/Lab.Shared/Events/IntegrationEventDiagnostics.cs)), sous laquelle apparaissent les requêtes SQL du handler. Les requêtes SQL exécutées hors de toute activité, comme la lecture de l'outbox chaque seconde, ne sont pas tracées : sans ce filtre (`ConfigureCommandFilter` dans [`ModuleDatabaseExtensions`](../src/Lab.Shared/Persistence/ModuleDatabaseExtensions.cs)), l'outil serait rempli de traces orphelines.

### En local

Docker Compose lance le [tableau de bord Aspire](https://learn.microsoft.com/dotnet/aspire/fundamentals/dashboard/standalone), un récepteur OTLP avec interface web :

```bash
docker compose -f deploy/docker-compose.yml up --build
# Tableau de bord : http://localhost:18888
```

Pour l'API lancée avec `dotnet run`, démarrez le tableau de bord et pointez l'API dessus :

```bash
docker compose -f deploy/docker-compose.yml up -d db dashboard
OTEL_EXPORTER_OTLP_ENDPOINT=http://localhost:4317 dotnet run --project src/Lab.Api
```

### Ajouter vos propres signaux

```csharp
// Une trace métier : déclarez une ActivitySource et ajoutez-la dans AddObservability (.AddSource("Lab.Api")).
private static readonly ActivitySource Source = new("Lab.Api");
using var activity = Source.StartActivity("ImportCatalog");

// Une métrique métier : un Meter et un compteur, ajoutés avec .AddMeter("Lab.Api").
private static readonly Meter Meter = new("Lab.Api");
private static readonly Counter<long> ItemsCreated = Meter.CreateCounter<long>("lab.items.created");
ItemsCreated.Add(1);
```

## Logs structurés

| Environnement | Format console |
| --- | --- |
| Development | `simple` : lisible à l'œil |
| Autres | `json` : une ligne JSON par log, avec horodatage UTC et scopes (dont `TraceId`, `SpanId`, `RequestPath`) |

Le format JSON est directement indexable par les plateformes de logs. Le `traceId` des réponses d'erreur ProblemDetails est le même que celui des logs : un client qui transmet le `traceId` d'une erreur permet de retrouver tous les logs de sa requête.

## Sondes de santé

[`HealthEndpoints`](../src/Lab.Api/Observability/HealthEndpoints.cs) expose deux sondes, sans authentification ni limitation de débit :

| Sonde | Vérifie | Réponse | Usage par l'orchestrateur |
| --- | --- | --- | --- |
| `/health/live` | Rien : le processus répond | 200 | *Liveness* : en cas d'échec, redémarrer le conteneur |
| `/health/ready` | Les vérifications marquées `ready` (la base de chaque module : `database-catalog`, `database-orders`) | 200 ou 503 | *Readiness* : en cas d'échec, ne plus envoyer de trafic, sans redémarrer |

Les séparer évite qu'une panne de la base fasse redémarrer en boucle toutes les instances de l'API : elles restent vivantes et reprennent le trafic quand la base revient.

Pour qu'une nouvelle dépendance conditionne `/health/ready`, enregistrez sa vérification avec l'étiquette `HealthTags.Ready` :

```csharp
services.AddHealthChecks().AddCheck<PaymentGatewayHealthCheck>("payments", tags: [HealthTags.Ready]);
```

Exemple Kubernetes :

```yaml
livenessProbe:
  httpGet: { path: /health/live, port: 8080 }
readinessProbe:
  httpGet: { path: /health/ready, port: 8080 }
```
