# Packaging et publication

**Français** | [English](en/template-packaging.md)

Ce dépôt est la source du package NuGet `Yatt.Templates`, qui contient plusieurs templates `dotnet new`. Cette page s'adresse aux mainteneurs ; elle ne concerne pas les solutions générées.

## Fichiers concernés

| Fichier | Rôle |
| --- | --- |
| `templates/<nom court>/` | Un template : une solution complète, sa documentation et sa CI, copiée telle quelle dans les solutions générées |
| `templates/<nom court>/.template.config/template.json` | Définition du template pour `dotnet new` (non copiée) |
| [`pack/Yatt.Templates.csproj`](../pack/Yatt.Templates.csproj) | Projet de packaging ; produit `Yatt.Templates.<version>.nupkg` avec tous les templates |
| [`pack/README.md`](../pack/README.md) | README affiché sur nuget.org |
| [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) | Build et tests des sources de chaque template |
| [`.github/workflows/template-package.yml`](../.github/workflows/template-package.yml) | Packaging, test de fumée de chaque template et publication |

## Contenu du package

```
Yatt.Templates.<version>.nupkg
└── content/
    ├── yatt-clean/          templates/yatt-clean/
    └── <nom court>/         un dossier par entrée de templates/
```

Le projet de packaging emballe tout le contenu de `templates/`, sauf les sorties de build (`bin/`, `obj/`, `TestResults/`) et les fichiers d'IDE.

## Conventions d'un template

Chaque dossier `templates/<nom court>/` respecte les mêmes règles, sur lesquelles s'appuient les workflows :

| Règle | Raison |
| --- | --- |
| Le nom du dossier est le `shortName` du template, préfixé par `yatt-` | Un nom court lisible et cohérent dans `dotnet new list yatt` |
| `identity` unique, de la forme `Yatt.Templates.<Style>` | `dotnet new` identifie les templates par leur `identity` |
| Une solution `Lab.slnx` à la racine, des projets préfixés par `Lab.` | Le symbole `solutionPrefix` remplace `Lab.` par le nom choisi ; la CI compile `Lab.slnx` |
| Ses propres `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, `.gitignore` | Une solution générée doit être autonome |
| Sa propre CI dans `.github/workflows/ci.yml` et `.github/dependabot.yml` | Livrées dans la solution générée ; GitHub n'exécute pas les workflows hors de la racine du dépôt |
| Les Dockerfile sous `src/` | La CI du dépôt construit chaque Dockerfile trouvé sous `src/` |
| Une documentation FR (par défaut) et EN dans `README.md`, `README.en.md` et `docs/` | Livrée dans la solution générée |

Le symbole `solutionPrefix` applique deux transformations au nom donné avec `-n`/`-o` : les caractères hors de `[A-Za-z0-9_.]` deviennent `_`, puis un `.` est ajouté à la fin. Remplacer `Lab.` (avec le point) plutôt que `Lab` évite de modifier des mots sans rapport. Le code et les tests ne doivent donc pas écrire en dur le namespace `Lab.` là où la valeur générée compte : les tests d'architecture calculent les namespaces à partir des types.

## Ajouter un template

1. Créez `templates/yatt-<style>/` avec une solution `Lab.slnx` qui compile et dont les tests passent.
2. Copiez `.template.config/template.json` d'un template existant, puis changez `identity`, `groupIdentity`, `name`, `shortName`, `description` et `classifications`.
3. Ajoutez une ligne au tableau des templates dans [`README.md`](../README.md), [`README.en.md`](../README.en.md) et [`pack/README.md`](../pack/README.md).
4. Décrivez quand choisir ce template, ses compromis et le passage depuis ou vers les autres dans [Choisir une architecture](choosing-an-architecture.md) et sa version anglaise, et ajoutez un lien vers ce guide dans le README du template.

Les deux workflows et Dependabot découvrent le nouveau dossier sans autre modification.

## Tester en local

```bash
dotnet pack pack/Yatt.Templates.csproj -c Release -o artifacts
dotnet new uninstall Yatt.Templates                  # si une version est déjà installée
dotnet new install artifacts/Yatt.Templates.1.0.0.nupkg
dotnet new list yatt

dotnet new yatt-clean -o /tmp/Contoso.Orders
cd /tmp/Contoso.Orders
grep -rIl "Lab\." .                                  # ne doit rien afficher
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

## Intégration continue

Le workflow **CI** compile et teste chaque dossier de `templates/` tel qu'il est dans le dépôt, puis construit ses images Docker.

Le workflow **Package NuGet** tourne sur les push vers `main` et `develop`, sur les pull requests et sur les tags `v*.*.*` :

1. Emballe tous les templates. Sur un tag, la version du package est celle du tag sans le `v` ; sinon, c'est la `<Version>` du projet.
2. Pour chaque template : installe le package, génère `SmokeTest`, vérifie qu'il ne reste aucune référence `Lab.`, compile en Release et lance tous les tests.
3. Publie le `.nupkg` dans l'artefact `nupkg`.
4. Sur les tags uniquement, et si tous les tests de fumée passent, pousse le package sur nuget.org avec `--skip-duplicate`, via Trusted Publishing (aucune clé API stockée).

## Publier une version

La publication utilise le [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) de nuget.org : GitHub Actions obtient une clé API temporaire (valable 1 heure) par OIDC, sans clé stockée dans le dépôt.

Prérequis (à faire une fois) :

- Sur nuget.org, menu de votre profil, **Trusted Publishing**, ajoutez une politique : propriétaire du dépôt `YattuX-Pro`, dépôt `dotnet-architecture-templates`, fichier de workflow `template-package.yml`, environnement vide.
- Dans GitHub, **Settings > Secrets and variables > Actions**, créez le secret `NUGET_USER` avec votre nom de profil nuget.org (pas votre adresse e-mail).

1. Mergez `develop` dans `main` via une pull request.
2. Taguez la version sur `main` avec un numéro SemVer et poussez le tag :

   ```bash
   git tag v1.1.0
   git push origin v1.1.0
   ```

3. Vérifiez l'exécution du workflow et la nouvelle version sur nuget.org. Les utilisateurs la récupèrent avec `dotnet new update`.

Tous les templates partagent la version du package. Utilisez une version majeure quand un template change sa structure générée de façon incompatible ou qu'un template est retiré, une version mineure pour un nouveau template ou une nouvelle capacité, et une version de correctif pour les corrections et mises à jour de dépendances.
