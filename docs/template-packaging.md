# Packaging du template

**Français** | [English](en/template-packaging.md)

Ce dépôt est à la fois une solution fonctionnelle et la source du package NuGet `Yatt.Templates`. Cette page s'adresse aux mainteneurs du template ; elle ne concerne pas les solutions générées.

## Fichiers concernés

| Fichier | Rôle | Copié dans les solutions générées |
| --- | --- | --- |
| [`.template.config/template.json`](../.template.config/template.json) | Définition du template pour `dotnet new` | Non |
| [`pack/Yatt.Templates.csproj`](../pack/Yatt.Templates.csproj) | Projet de packaging ; produit `Yatt.Templates.<version>.nupkg` | Non |
| [`pack/README.md`](../pack/README.md) | README affiché sur nuget.org | Non |
| [`.github/workflows/template-package.yml`](../.github/workflows/template-package.yml) | Packaging, test de fumée et publication | Non |
| [`scripts/rename.sh`](../scripts/rename.sh) | Renommage des dépôts créés avec **Use this template** | Non |
| `templates/` (facultatif) | Templates supplémentaires dans le même package | Non |

## Définition du template

| Réglage | Valeur |
| --- | --- |
| `identity` | `Yatt.Templates.CleanArchitecture` |
| `shortName` | `yatt-clean` |
| Symbole du nom | `solutionPrefix`, dérivé de `name`, remplace et renomme `Lab.` |
| `preferNameDirectory` | `true` ; le dossier de sortie porte le nom de la solution |

Le symbole `solutionPrefix` applique deux transformations au nom donné avec `-n`/`-o` : les caractères hors de `[A-Za-z0-9_.]` deviennent `_`, puis un `.` est ajouté à la fin. Remplacer `Lab.` (avec le point) plutôt que `Lab` évite de modifier des mots sans rapport.

À cause de ce remplacement, le code et les tests ne doivent pas écrire en dur le namespace `Lab.` là où la valeur générée compte. C'est pour cela que les tests d'architecture calculent les namespaces à partir des types (par exemple `typeof(DependencyInjection).Namespace`).

La liste `sources.exclude` de `template.json` et la liste `Content Exclude` du projet de packaging doivent rester alignées. Les deux excluent les sorties de build, `.git`, `pack/`, `templates/`, `.template.config/`, `scripts/rename.sh` et `template-package.yml`.

## Contenu du package

```
Yatt.Templates.<version>.nupkg
└── content/
    ├── yatt-clean/              la racine du dépôt
    └── <nom-court>/             un dossier par entrée de templates/
```

Pour livrer un autre template dans le même package (par exemple `yatt-modulith`), ajoutez `templates/yatt-modulith/` avec son propre `.template.config/template.json`, une `identity` et un `shortName` distincts. Il est emballé automatiquement.

## Tester en local

```bash
dotnet pack pack/Yatt.Templates.csproj -c Release -o artifacts
dotnet new uninstall Yatt.Templates                  # si une version est déjà installée
dotnet new install artifacts/Yatt.Templates.1.0.0.nupkg

dotnet new yatt-clean -o /tmp/Contoso.Orders
cd /tmp/Contoso.Orders
dotnet build Contoso.Orders.slnx
dotnet test --solution Contoso.Orders.slnx
```

Vérifiez qu'il ne reste aucun identifiant `Lab.` dans le résultat (`grep -r "Lab\." .`) et que les fichiers exclus sont absents.

## Intégration continue

Le workflow **Package NuGet** tourne sur les push vers `main` et `develop`, sur les pull requests et sur les tags `v*.*.*` :

1. Emballe le template. Sur un tag, la version du package est celle du tag sans le `v` ; sinon, c'est la `<Version>` du projet.
2. Installe le package, génère `SmokeTest`, le compile en Release et lance ses tests unitaires et d'architecture.
3. Publie le `.nupkg` dans l'artefact `nupkg`.
4. Sur les tags uniquement, pousse le package sur nuget.org avec `--skip-duplicate`, via Trusted Publishing (aucune clé API stockée).

## Publier une version

La publication utilise le [Trusted Publishing](https://learn.microsoft.com/nuget/nuget-org/trusted-publishing) de nuget.org : GitHub Actions obtient une clé API temporaire (valable 1 heure) par OIDC, sans clé stockée dans le dépôt.

Prérequis (à faire une fois) :

- Sur nuget.org, menu de votre profil, **Trusted Publishing**, ajoutez une politique : propriétaire du dépôt `YattuX-Pro`, dépôt `dotnet-clean-architecture-template`, fichier de workflow `template-package.yml`, environnement vide.
- Dans GitHub, **Settings > Secrets and variables > Actions**, créez le secret `NUGET_USER` avec votre nom de profil nuget.org (pas votre adresse e-mail).

1. Mergez `develop` dans `main` via une pull request.
2. Taguez la version sur `main` avec un numéro SemVer et poussez le tag :

   ```bash
   git tag v1.1.0
   git push origin v1.1.0
   ```

3. Vérifiez l'exécution du workflow et la nouvelle version sur nuget.org. Les utilisateurs la récupèrent avec `dotnet new update`.

Utilisez une version majeure pour les changements qui cassent la structure générée, une version mineure pour les nouvelles capacités, et une version de correctif pour les corrections et mises à jour de dépendances.
