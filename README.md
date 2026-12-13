# Yatt.Templates

**Français** | [English](README.en.md)

[![CI](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/ci.yml)
[![Package NuGet](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/template-package.yml/badge.svg?branch=main)](https://github.com/YattuX-Pro/dotnet-architecture-templates/actions/workflows/template-package.yml)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Des templates `dotnet new` prêts pour la production, pour démarrer un service .NET 10 dans le style d'architecture de votre choix. Un seul package NuGet, un template par architecture.

```bash
dotnet new install Yatt.Templates
dotnet new list yatt
```

## Templates

| Template | Nom court | Pour quoi | Documentation |
| --- | --- | --- | --- |
| Clean Architecture | `yatt-clean` | API dont le domaine doit rester isolé de l'infrastructure, en couches (Domain, Application, Infrastructure, Api) avec un projet Identity dédié (ASP.NET Core Identity + JWT) et une règle de dépendance vérifiée par les tests | [templates/yatt-clean](templates/yatt-clean/README.md) |
| Vertical Slice Architecture | `yatt-vsa` | API organisée par cas d'utilisation : chaque slice regroupe dans son dossier endpoint, message, validateur et handler, un fichier par type, accède directement à EF Core et ne dépend d'aucune autre slice ; sécurité JWT indépendante du fournisseur d'identité | [templates/yatt-vsa](templates/yatt-vsa/README.md) |
| Monolithe modulaire | `yatt-modulith` | Application découpée en modules indépendants (un projet, un schéma PostgreSQL et des contrats publics par module) dans un seul déploiement, avec des vertical slices dans chaque module (un fichier par type), des événements entre modules (outbox, inbox) et une sécurité JWT indépendante du fournisseur d'identité | [templates/yatt-modulith](templates/yatt-modulith/README.md) |

## Quel template choisir ?

- **`yatt-vsa`** pour la plupart des API : une équipe, des cas d'utilisation indépendants, livrer vite. C'est le point de départ conseillé dans le doute.
- **`yatt-clean`** quand les règles métier sont riches et doivent durer plus longtemps que les frameworks, ou quand l'API gère elle-même ses comptes utilisateurs.
- **`yatt-modulith`** quand le produit couvre plusieurs domaines métier, que plusieurs équipes y travaillent, ou que vous pensez extraire des services plus tard.

Le guide [Choisir une architecture](docs/choosing-an-architecture.md) détaille les critères (taille de l'équipe et du projet, compromis, erreurs fréquentes) et explique comment passer d'un template à l'autre quand le projet évolue.

## Ce que chaque template fournit

- Une solution .NET 10 complète et compilable, avec un exemple de bout en bout à remplacer par votre premier cas d'utilisation.
- Trois suites de tests : unitaires, d'architecture (les règles du style choisi échouent au build si elles sont violées) et d'intégration contre un vrai PostgreSQL (Testcontainers).
- Un contrat d'erreur uniforme en `ProblemDetails` (RFC 9457).
- Un socle d'ingénierie : Central Package Management, types référence nullables, avertissements traités comme erreurs, derniers analyseurs.
- La livraison : Dockerfile multi-étapes, Docker Compose, workflow GitHub Actions et Dependabot.
- Une documentation de référence en français et en anglais, livrée dans la solution générée.

## Démarrage rapide

**Prérequis :** [SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) et Docker (pour PostgreSQL et les tests d'intégration).

```bash
dotnet new install Yatt.Templates
dotnet new yatt-clean -o Contoso.Orders
cd Contoso.Orders
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

Le nom passé à `-n` (ou à `-o` si `-n` est absent) remplace le préfixe `Lab.` dans la solution, les projets, les dossiers et les namespaces.

| Commande | Rôle |
| --- | --- |
| `dotnet new list yatt` | Liste les templates du package installés |
| `dotnet new update` | Met à jour les templates installés vers leur dernière version publiée |
| `dotnet new uninstall Yatt.Templates` | Désinstalle le package |

## Structure du dépôt

```
├── templates/
│   ├── yatt-clean/                 Template Clean Architecture : une solution complète, sa doc et sa CI
│   │   └── .template.config/       Définition du template pour dotnet new
│   ├── yatt-vsa/                   Template Vertical Slice Architecture
│   └── yatt-modulith/              Template monolithe modulaire
├── pack/
│   ├── Yatt.Templates.csproj       Projet de packaging : emballe tous les dossiers de templates/
│   └── README.md                   README affiché sur nuget.org
├── docs/                           Guide de choix d'architecture, documentation des mainteneurs (packaging, publication), ADR du package
└── .github/workflows/
    ├── ci.yml                      Build et tests des sources de chaque template
    └── template-package.yml        Package, test de fumée de chaque template, publication sur nuget.org
```

Chaque dossier de `templates/` est une solution autonome : on peut l'ouvrir, la compiler et la tester directement, sous le nom générique `Lab`.

## Intégration continue

| Workflow | Déclencheur | Rôle |
| --- | --- | --- |
| [CI](.github/workflows/ci.yml) | Push sur `main`/`develop`, pull requests | Pour chaque template : restore, build (Release), tous les tests avec couverture, build des images Docker |
| [Package NuGet](.github/workflows/template-package.yml) | Push, pull requests, tags `v*.*.*` | Package `Yatt.Templates`, génère une solution avec chaque template, vérifie le renommage, la compile et la teste, publie sur nuget.org sur les tags |

Un nouveau dossier dans `templates/` est pris en compte automatiquement par les deux workflows et par Dependabot.

## Documentation

| Sujet | Description |
| --- | --- |
| [Choisir une architecture](docs/choosing-an-architecture.md) | Pourquoi et quand choisir `yatt-vsa`, `yatt-clean` ou `yatt-modulith`, compromis, taille d'équipe, passage de l'un à l'autre |
| [Packaging et publication](docs/template-packaging.md) | Structure du package, ajout d'un template, test local, CI, publication sur nuget.org |
| [Architecture decision records](docs/adr/README.md) | Décisions qui concernent le package (en anglais) |
| [Clean Architecture](templates/yatt-clean/docs/README.md) | Documentation de référence du template `yatt-clean` |
| [Vertical Slice Architecture](templates/yatt-vsa/docs/README.md) | Documentation de référence du template `yatt-vsa` |
| [Monolithe modulaire](templates/yatt-modulith/docs/README.md) | Documentation de référence du template `yatt-modulith` |

## Contribuer

Les contributions sont les bienvenues. Lisez [CONTRIBUTING.md](CONTRIBUTING.md) pour le modèle de branches, les conventions de commit et les vérifications qu'une pull request doit passer.

En participant au projet, vous acceptez de respecter le [code de conduite](CODE_OF_CONDUCT.md) (Contributor Covenant 2.1).

## Sécurité

Ne signalez jamais une faille de sécurité dans une issue publique. Utilisez le signalement privé de GitHub (onglet **Security**, puis **Report a vulnerability**). Les versions prises en charge et le déroulement d'un signalement sont décrits dans [SECURITY.md](SECURITY.md).

## Licence

Publié sous [licence MIT](LICENSE).
