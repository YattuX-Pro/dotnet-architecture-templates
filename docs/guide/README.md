# Guide pas à pas

Ce dossier accueille la documentation pédagogique du lab : un fichier par concept, dans l'ordre où on le découvre.

Plan conseillé :

1. `01-le-probleme.md` : le problème métier et pourquoi l'architecture choisie y répond.
2. `02-le-domaine.md` : les entités, les règles et leurs tests.
3. `03-les-cas-d-utilisation.md` : la couche Application et ses ports.
4. `04-l-infrastructure.md` : EF Core, la configuration et les migrations.
5. `05-l-api.md` : les endpoints, la validation et ProblemDetails.
6. `06-les-tests.md` : la stratégie de tests et ce que chaque niveau prouve.

Déjà disponible :

- [`unit-of-work.md`](unit-of-work.md) : le Unit of Work, pourquoi les dépôts n'enregistrent plus eux-mêmes.
- [`pipeline-behaviors.md`](pipeline-behaviors.md) : commandes, requêtes, handlers et le pipeline qui journalise chaque message.
- [`features.md`](features.md) : ranger l'Application par feature et par cas d'utilisation (vertical slices), sans configuration Mapster.
- [`gestion-des-erreurs.md`](gestion-des-erreurs.md) : des erreurs typées (404, 409, 500) et un format unique, ProblemDetails avec un traceId.

Chaque fichier se termine par un exercice et un lien vers la documentation officielle.
