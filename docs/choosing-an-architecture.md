# Choisir une architecture

**Français** | [English](en/choosing-an-architecture.md)

Le package propose trois templates. Ils partagent le même socle (médiateur maison, FluentValidation, EF Core et PostgreSQL, `ProblemDetails`, tests unitaires, d'architecture et d'intégration, Docker, CI) : ce qui change, c'est **la façon de ranger le code et l'endroit où passent les frontières**. Ce guide explique pourquoi chaque style existe, quand le choisir, ce qu'il coûte, et comment passer de l'un à l'autre si le projet change.

## En une phrase

| Template | L'idée | Choisissez-le si... |
| --- | --- | --- |
| [`yatt-vsa`](../templates/yatt-vsa/README.md) | Le code est rangé **par cas d'utilisation** : un dossier par slice, de la route HTTP à la base | ...vous voulez livrer vite une API dont la plupart des cas d'utilisation sont indépendants les uns des autres |
| [`yatt-clean`](../templates/yatt-clean/README.md) | Le code est rangé **par couche** : le domaine au centre, l'infrastructure à l'extérieur, les dépendances pointent vers l'intérieur | ...les règles métier sont riches, doivent durer plus longtemps que les frameworks, et l'API gère elle-même ses comptes utilisateurs |
| [`yatt-modulith`](../templates/yatt-modulith/README.md) | L'application est découpée **en modules métier** qui possèdent leurs données et ne se parlent que par des contrats, dans un seul déploiement | ...le produit couvre plusieurs domaines métier, plusieurs équipes y travaillent, ou vous pensez extraire un jour des services |

Dans le doute, commencez par **`yatt-vsa`** : c'est le plus simple à lire, et c'est aussi l'organisation qu'on retrouve dans chaque module de `yatt-modulith`, ce qui rend le passage de l'un à l'autre progressif (voir [Faire évoluer l'architecture](#faire-évoluer-larchitecture)).

## Arbre de décision

```mermaid
flowchart TD
    start(["Nouveau service .NET"]) --> q1{"Plusieurs domaines métier distincts<br/>(catalogue, commandes, facturation...)<br/>ou plusieurs équipes ?"}
    q1 -- Oui --> modulith["yatt-modulith"]
    q1 -- Non --> q2{"Règles métier riches et durables,<br/>à protéger des frameworks ?"}
    q2 -- Oui --> clean["yatt-clean"]
    q2 -- Non --> q3{"L'API doit gérer elle-même<br/>ses comptes (inscription, mot de passe) ?"}
    q3 -- Oui --> clean
    q3 -- Non --> vsa["yatt-vsa"]
```

Cet arbre donne un point de départ, pas une règle. Les sections suivantes détaillent les critères.

## Comparaison

| Critère | `yatt-vsa` | `yatt-clean` | `yatt-modulith` |
| --- | --- | --- | --- |
| Unité d'organisation | Le cas d'utilisation (slice) | La couche technique | Le module métier, puis la slice à l'intérieur |
| Projets dans `src/` | 1 (`Lab.Api`) | 5 (Domain, Application, Infrastructure, Identity, Api) | 2 + 2 par module (hôte, noyau partagé, module et ses Contracts) |
| Ajouter un cas d'utilisation | Un nouveau dossier dans `Features/`, sans toucher au reste | Des fichiers dans Application, souvent aussi Domain, Infrastructure (dépôt) et Api (endpoint) | Un nouveau dossier dans `Features/` du module concerné |
| Accès aux données | `AppDbContext` directement dans le handler | Dépôts et Unit of Work déclarés dans le Domain, implémentés dans l'Infrastructure | Un `DbContext` et un schéma PostgreSQL par module, utilisés directement dans le handler |
| Frontières vérifiées par | Les dossiers et les tests d'architecture (aucune slice ne dépend d'une autre) | Les références entre projets et les tests d'architecture (règle de dépendance) | Les références entre projets, la visibilité `internal` et les tests d'architecture (un module ne voit que les Contracts des autres) |
| Communication interne | Pas de communication entre slices : elles partagent le domaine et `Common/` | Appels directs entre couches | Appels synchrones via les Contracts, événements d'intégration asynchrones (outbox, inbox) |
| Authentification | Valide les JWT d'un serveur externe (Keycloak, Entra ID, Auth0...), permissions par configuration | Émet ses propres JWT avec ASP.NET Core Identity (`/auth/register`, `/auth/login`) | Valide les JWT d'un serveur externe, chaque module déclare ses permissions |
| Socle de production | Limitation de débit, OpenTelemetry, sondes liveness et readiness, CORS | Erreurs, santé, Docker, CI | Comme `yatt-vsa`, plus l'outbox des événements |
| Prise en main | Rapide : tout est dans un dossier | Moyenne : il faut connaître les couches et l'inversion de dépendance | Plus longue : modules, contrats, événements, schémas |
| Coût de structure | Faible | Moyen (indirections, mapping) | Le plus élevé (projets, contrats, cohérence à terme) |

## Vertical Slice Architecture (`yatt-vsa`)

**Pourquoi.** Dans une API, la plupart des changements concernent un cas d'utilisation précis : « créer une commande », « lister les articles ». Ranger le code par couche oblige à ouvrir quatre ou cinq dossiers pour un seul changement. Une slice regroupe tout ce qui sert à ce cas d'utilisation (message, validateur, handler, endpoint, DTO) dans un seul dossier, un type par fichier. On ajoute une fonctionnalité en ajoutant un dossier, et on la supprime en le supprimant.

**Quand le choisir.**

- API métier de taille petite à moyenne, une équipe (1 à 8 personnes environ).
- Les cas d'utilisation sont surtout indépendants : beaucoup de lectures et d'écritures simples, peu de règles partagées.
- Vous voulez livrer vite et garder un code facile à lire pour quelqu'un qui arrive.
- L'authentification est confiée à un serveur externe.

**Quand l'éviter.**

- Beaucoup de règles métier sont partagées par de nombreux cas d'utilisation : sans discipline, elles finissent copiées d'une slice à l'autre. Mettez-les dans `Domain/` (les entités et leurs invariants), et passez à `yatt-clean` si le domaine devient le cœur du projet.
- Plusieurs domaines métier cohabitent et grossissent : un seul projet et un seul `DbContext` deviennent difficiles à tenir. Pensez à `yatt-modulith`.

**Compromis.** Il y a peu d'abstractions, ce qui va vite, mais le handler dépend directement d'EF Core. C'est un choix assumé : les tests d'intégration contre un vrai PostgreSQL vérifient le comportement réel, plutôt que des dépôts simulés.

## Clean Architecture (`yatt-clean`)

**Pourquoi.** Certaines applications valent surtout par leurs règles métier : calculs, états, invariants. La Clean Architecture met ces règles au centre (`Lab.Domain`, sans aucun framework) et fait pointer toutes les dépendances vers lui. L'infrastructure (EF Core, Identity, HTTP) se branche par des interfaces. On peut tester le domaine sans base ni HTTP, et changer de framework sans toucher aux règles.

**Quand le choisir.**

- Domaine riche : entités avec des invariants, règles qui évoluent souvent et qu'on veut tester isolément.
- Application prévue pour durer plusieurs années, où les frameworks changeront avant les règles.
- Équipe qui connaît ou veut apprendre l'inversion de dépendance (taille d'équipe moyenne, 3 à 10 personnes).
- L'API doit gérer ses propres comptes (inscription, connexion, mots de passe) : le template fournit ASP.NET Core Identity dans un projet dédié.

**Quand l'éviter.**

- API surtout CRUD : les couches, les dépôts et le mapping ajoutent des fichiers sans apporter de protection utile.
- Petit projet ou prototype : le coût de structure se paie avant d'avoir de la valeur.

**Compromis.** La règle de dépendance protège le domaine, au prix de plus de fichiers et d'indirections par fonctionnalité. Les cas d'utilisation restent rangés en vertical slices dans la couche Application, ce qui garde une partie des avantages de `yatt-vsa`.

## Monolithe modulaire (`yatt-modulith`)

**Pourquoi.** Quand un produit couvre plusieurs domaines métier (catalogue, commandes, facturation...), le risque principal n'est plus l'organisation d'un cas d'utilisation, mais le **couplage entre domaines** : une table partagée, un appel direct à une classe d'un autre domaine, et tout devient lié. Le monolithe modulaire découpe l'application en modules qui possèdent leurs données (un schéma PostgreSQL chacun) et ne s'exposent que par des contrats publics. On garde la simplicité d'un seul déploiement, d'une seule base et d'un seul pipeline, avec les frontières qu'on aurait avec des microservices.

**Quand le choisir.**

- Plusieurs domaines métier identifiés, chacun avec son vocabulaire et ses données.
- Plusieurs équipes ou sous-équipes (à partir de 2 équipes, ou plus de 8 à 10 développeurs) : chaque équipe peut posséder un ou plusieurs modules.
- Vous pensez extraire un jour certains domaines en services séparés, mais pas aujourd'hui.
- Vous voulez éviter les microservices trop tôt : réseau, déploiements multiples, observabilité distribuée.

**Quand l'éviter.**

- Un seul domaine métier : les modules, les Contracts et les événements ajoutent de la cérémonie sans bénéfice. Prenez `yatt-vsa`.
- Vous avez besoin de déployer ou de faire monter en charge un domaine indépendamment des autres **dès maintenant** : il faut alors de vrais services.

**Compromis.** Les échanges asynchrones entre modules passent par des événements d'intégration (outbox transactionnelle, inbox idempotente) : ils sont fiables, mais cohérents **à terme**, pas immédiatement. Il faut aussi bien choisir les frontières : un mauvais découpage coûte cher à corriger. Commencez avec peu de modules, larges, et découpez quand le besoin est clair.

## Taille de l'équipe et du projet

| Situation | Recommandation |
| --- | --- |
| Prototype, preuve de concept, petit service interne | `yatt-vsa` |
| Une équipe, une API métier, des cas d'utilisation indépendants | `yatt-vsa` |
| Une équipe, un domaine riche et durable, comptes gérés par l'API | `yatt-clean` |
| Plusieurs domaines métier, ou plusieurs équipes sur le même produit | `yatt-modulith` |
| Produit qui devra peut-être devenir plusieurs services | `yatt-modulith` (extraire un module plus tard coûte moins cher que fusionner des services) |

Les chiffres d'équipe donnés plus haut sont des ordres de grandeur. Le vrai critère est le nombre de domaines métier et le nombre de personnes qui modifient le même code en même temps.

## Erreurs fréquentes

- **Choisir les microservices pour commencer.** Le découpage se fait avant de connaître les vraies frontières, et chaque erreur devient un contrat réseau à migrer. Le monolithe modulaire donne les mêmes frontières, déplaçables à moindre coût.
- **Choisir Clean Architecture pour une API CRUD.** Les couches existent pour protéger des règles métier. Sans règles, elles ne protègent rien.
- **Partager du code métier entre slices.** Une slice qui appelle une autre slice recrée le couplage qu'on voulait éviter (et les tests d'architecture l'interdisent). Le comportement partagé va dans le domaine (`Domain/`), le code technique dans `Common/`.
- **Partager des tables entre modules.** Un module lit les données d'un autre par ses Contracts (`ICatalogApi`) ou réagit à ses événements, jamais en interrogeant son schéma.

## Faire évoluer l'architecture

Le choix de départ n'est pas définitif. Les trois templates utilisent le même médiateur, les mêmes conventions de slices (un type par fichier) et le même contrat d'erreur : le code d'un cas d'utilisation se déplace sans être réécrit.

```mermaid
flowchart LR
    vsa["yatt-vsa"] -- "plusieurs domaines,<br/>plusieurs équipes" --> modulith["yatt-modulith"]
    vsa -- "le domaine devient<br/>le cœur du projet" --> clean["yatt-clean"]
    clean -- "plusieurs domaines" --> modulith
    modulith -- "un module doit être déployé<br/>ou monter en charge seul" --> services["Services séparés"]
```

### De `yatt-vsa` vers `yatt-modulith`

Le chemin le plus naturel : chaque module de `yatt-modulith` est organisé comme `yatt-vsa`.

1. Regroupez les features par domaine métier : `Features/Items` et `Features/Categories` deviennent par exemple le module Catalog.
2. Créez le projet du module et son projet Contracts, déplacez les dossiers de slices tels quels : seuls les namespaces changent.
3. Séparez `AppDbContext` en un `DbContext` par module, chacun avec son schéma, et générez une migration par module.
4. Remplacez chaque accès direct aux données d'un autre domaine par un appel à ses Contracts, ou par un événement d'intégration.
5. La sécurité ne change pas de principe : le mapping des claims reste dans l'hôte, les permissions sont déclarées par chaque module avec `AddPermissionPolicies`.

### De `yatt-vsa` vers `yatt-clean`

Quand les règles métier grossissent et sont partagées par beaucoup de slices :

1. Sortez `Domain/` dans un projet `Lab.Domain` sans dépendance.
2. Déclarez dans le domaine les interfaces de dépôt dont les handlers ont besoin, implémentez-les dans `Lab.Infrastructure`.
3. Déplacez les slices (message, validateur, handler, DTO) dans `Lab.Application`, et gardez les endpoints dans `Lab.Api`.

### De `yatt-clean` vers `yatt-modulith`

Quand l'application couvre plusieurs domaines, chaque domaine devient un module. À l'intérieur d'un module, vous pouvez garder une organisation en couches si son domaine est riche : les tests d'architecture du monolithe vérifient les frontières **entre** modules, pas l'organisation interne. L'authentification par ASP.NET Core Identity peut devenir un module à part, ou être confiée à un serveur externe (voir la documentation sécurité de `yatt-modulith`).

### De `yatt-modulith` vers des services séparés

Un module a déjà ce qu'il faut pour être extrait : ses données dans son propre schéma, une API publique (ses Contracts) et des échanges par événements.

1. Déplacez le module dans son propre hôte et sa propre base (son schéma et ses migrations partent avec lui).
2. Remplacez l'implémentation en mémoire de ses Contracts par un client HTTP ou gRPC.
3. Faites passer les événements de l'outbox par un broker (RabbitMQ, Azure Service Bus, Kafka...) au lieu du dispatch en mémoire : le format des événements et l'idempotence de l'inbox restent les mêmes.
4. Les autres modules ne changent pas : ils dépendaient déjà des Contracts, pas du code du module.

## Pour aller plus loin

- [ADR-0002 : plusieurs templates d'architecture dans un package](adr/0002-one-package-several-architecture-templates.md)
- Documentation de chaque template : [Clean Architecture](../templates/yatt-clean/docs/README.md), [Vertical Slice Architecture](../templates/yatt-vsa/docs/README.md), [Monolithe modulaire](../templates/yatt-modulith/docs/README.md)
