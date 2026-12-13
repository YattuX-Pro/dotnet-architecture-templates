# Documentation

**Français** | [English](en/README.md)

| Page | Contenu |
| --- | --- |
| [Démarrage](getting-started.md) | Prérequis, génération d'une solution, exécution locale, premières étapes |
| [Architecture](architecture.md) | Hôte, noyau partagé, modules, contrats, schémas, slices, règles vérifiées |
| [Ajouter une feature](adding-a-feature.md) | Nouvelle slice dans un module ; appel à un autre module ; nouveau module |
| [Persistance](persistence.md) | Un `DbContext` et un schéma par module, lectures, écritures, pagination, migrations par module |
| [Événements entre modules](integration-events.md) | Outbox transactionnel, inbox idempotent, cohérence à terme, échecs et nouvelles tentatives |
| [Sécurité](security.md) | Jetons JWT, permissions déclarées par module, changement de serveur d'authentification (Keycloak, Entra ID, Auth0...), limitation de débit, CORS, ordre des middlewares |
| [Observabilité](observability.md) | Traces, métriques et logs OpenTelemetry, logs JSON, sondes de santé |
| [Gestion des erreurs](error-handling.md) | Types d'exceptions, gestionnaires d'exceptions, contrat ProblemDetails |
| [Tests](testing.md) | Suites unitaires, d'architecture et d'intégration ; Testcontainers ; couverture |
| [Configuration](configuration.md) | Paramètres, environnements, ports, Docker, réglages de build, gestion des packages |
| [Conventions](conventions.md) | Organisation du code, nommage, style C#, branches, commits, versions |
| [Choisir une architecture](https://github.com/YattuX-Pro/dotnet-architecture-templates/blob/main/docs/choosing-an-architecture.md) | Quand préférer ce template à `yatt-clean`, `yatt-vsa` ou `yatt-modulith`, et comment passer de l'un à l'autre (guide du package) |
| [Architecture decision records](adr/README.md) | Décisions de conception documentées (en anglais) |
