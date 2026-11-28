# Extensions AutoCAD - Outils de Construction

Extension AutoCAD complète pour accélérer le dessin de projets de bâtiment, canalisations et VRD.

## Vue d'ensemble

**[`docs/FONCTIONNALITES.md`](docs/FONCTIONNALITES.md)** — ce que l'extension fait, ce qu'elle
fait mal, ce qu'elle ne fait pas encore, les 27 calques du gabarit, les agents et skills de
l'écosystème, et la liste de contrôle pour ajouter une commande.
Même contenu en page autonome : [`docs/fonctionnalites.html`](docs/fonctionnalites.html).

**Banc de test** : `dotnet run --project tools/Tests/Tests.csproj` — 399 vérifications des
règles du module, sans AutoCAD. Lancé par la CI à chaque poussée.

## Modules

### 🏗️ Module Bâtiment
Outils pour la création assistée d'éléments de bâtiment :
- **Murs** : Sous-sol, RDC, cloisons
- **Fermeture automatique** des contours de murs
- **Dimensions ajustables** : largeur et hauteur configurables
- **Composants dynamiques** pour adaptation rapide
- Éléments pour cave, jardin, rez-de-chaussée

### 🚰 Module Canalisations
Outils pour les réseaux de canalisations :
- **Création et génération** automatique d'éléments
- **Emboîtement automatique** ou préférentiel
- **Raccordements intelligents** (culottes, tés, coudes)
- Support pour :
  - Eaux pluviales
  - Eaux usées
  - Eau potable
  - Réseaux de parkings et sous-sols

### 🛣️ Module VRD (Voirie et Réseaux Divers)
Outils complets pour projets de voirie :
- Création rapide de tracés de voirie
- Réseaux divers
- Outils d'aménagement

### 🕳️ Module Assainissement
Pose des éléments du gabarit AROD avec leur étiquette, à la charte du plan
(calque `A600-ELEMENT ASSAINISSEMENT`) — voir
[`Modules/Assainissement/README.md`](AutoCADExtensions/Modules/Assainissement/README.md) :
- **Colonnes de chute** : bloc `C00`…`C04` à la bonne taille selon le Ø, variante hachurée,
  étiquette matériau (`EP FØ100`) justifiée selon le côté où se trouve le symbole
- **Ouvrages carrés** : regards de visite et grilles avaloirs, taille découverte dans le
  dessin, repère auto-incrémenté et modifiable
- **Caniveaux** : posés selon une direction, sans mise à l'échelle

## Installation

### 1. Quelle version d'AutoCAD ?

**C'est la question qui décide de tout.** AutoCAD a changé de socle .NET en cours de route, et
un plugin compilé pour le mauvais socle **ne se charge pas** — `NETLOAD` semble réussir et
aucune commande n'apparaît.

Dans AutoCAD, tape sur la ligne de commande :

```
(getvar "ACADVER")
```

| `ACADVER` | AutoCAD | Socle | DLL à charger |
|---|---|---|---|
| `24.0` → `24.3` | 2021 → 2024 | .NET Framework 4.8 | `bin\Release\net48\` |
| `25.0` | **2025** | .NET 8 | `bin\Release\net8.0-windows\` |
| `25.1` | **2026** | .NET 8 | `bin\Release\net8.0-windows\` |
| `26.0` | **2027** | .NET 10 | `bin\Release\net10.0-windows\` |

⚠ Les numéros de série ne suivent pas l'année : **AutoCAD 2026 est `25.1`**, et c'est **2027** qui
est `26.0`. Les artefacts de la CI portent l'année : `AutoCADExtensions-AutoCAD-2021-2024-net48`,
`…-2025-2026-net8`, `…-2027-net10`.

Réserve honnête sur 2025/2026 : une mise à jour récente fait passer ces versions à **.NET 10**
(Autodesk a republié ses paquets `25.0.2` et `25.1.1` en `net10.0`, .NET 8 arrivant en fin de
support en novembre 2026). Si la DLL .NET 8 ne se charge pas sur ton 2025/2026, prends celle de
`net10.0-windows`.

### 2. Débloquer la DLL si elle vient d'un téléchargement

Windows marque tout fichier venu d'Internet, et **.NET refuse de charger un assembly marqué**.
Une DLL extraite d'un ZIP téléchargé se charge donc dans le vide.

Clic droit sur le `.dll` → *Propriétés* → cocher **Débloquer** → *OK*. En PowerShell :

```powershell
Get-ChildItem -Recurse *.dll | Unblock-File
```

### 3. Compiler (facultatif si tu prends l'artefact)

`build.cmd` à la racine compile les trois cibles d'un coup et rappelle les chemins.
Sinon `dotnet build AutoCADExtensions\AutoCADExtensions.csproj -c Release`, ou
`AutoCADExtensions.sln` dans Visual Studio.

AutoCAD n'est **pas** requis pour compiler : le projet utilise les assemblies de référence
publiées par Autodesk sur NuGet. Pour compiler contre une installation locale à la place :
`build.cmd Release "D:\Autodesk\AutoCAD 2024\"`.

### 4. Charger — ou mieux, ne plus avoir à le faire

**`installer-bundle.cmd`** compile les trois socles, assemble `AutoCADExtensions.bundle` et le
copie dans `%APPDATA%\Autodesk\ApplicationPlugins\`. AutoCAD le lit au démarrage, regarde son
propre numéro de série et charge **lui-même** la DLL du bon socle : plus de `NETLOAD` à refaire à
chaque session, et plus de DLL à choisir. `installer-bundle.cmd machine` installe pour tous les
comptes (droits administrateur). Pour désinstaller, supprimer le dossier copié.

La CI publie ce bundle prêt à copier : artefact `AutoCADExtensions-bundle-chargement-automatique`.

### 4 bis. Charger à la main (`NETLOAD`)

Dans AutoCAD : commande **`NETLOAD`**, puis la DLL de la ligne correspondant à ta version.
Elle se charge depuis son dossier — inutile de la copier ailleurs. Puis **`AIDE`**.

## Utilisation

### Commandes Bâtiment
- `MURSOUSOL` - Créer un mur de sous-sol
- `MURRDC` - Créer un mur de RDC
- `CLOISON` - Créer une cloison

### Commandes Canalisations
- `CANALISATION` - Créer une canalisation
- `CULOTTE` - Placer une culotte de branchement
- `RACCORDER` - Raccorder automatiquement des canalisations

### Commandes VRD
- `VOIRIE` - Outils de voirie
- `RESEAU` - Créer un réseau

### Commandes Assainissement
- `COLONNE` - Poser un élément de colonne (C00…C04) et son étiquette matériau
- `REGARD` - Poser un regard de visite carré et son étiquette
- `GRILLE` - Poser une grille avaloir carrée et son étiquette
- `CANIVEAU` - Poser un caniveau-grille orienté et son étiquette

### Outils
- `OFFSETAROD` - Dessiner un mur ou une canalisation parallèle (10 cm par défaut)
- `DEFAUT` - Annoter un défaut : au clic ou au métrage, plusieurs d'un coup

## Intégration continue

[`.github/workflows/build.yml`](.github/workflows/build.yml) recompile le projet à chaque
poussée et à chaque pull request, sur un runner Linux **sans AutoCAD** — c'est le repli
NuGet du `.csproj` qui le permet.

Le workflow fait deux choses que le seul fait de compiler ne fait pas :

- **Il inventorie les commandes** de la DLL produite et échoue si l'une d'elles a disparu.
  Un attribut `[CommandMethod]` supprimé par mégarde **compile parfaitement** : la commande
  n'existe simplement plus dans AutoCAD, et on ne s'en aperçoit qu'en tapant son nom.
  L'outil est dans [`tools/InventaireCommandes`](tools/InventaireCommandes) ; il lit les
  métadonnées sans charger la DLL (impossible hors AutoCAD, elle référence `acdbmgd`).
  **Nouvelle commande ⇒ ajouter son nom à la liste `--attendu` du workflow.**
- **Il publie la DLL compilée** en artefact du run : de quoi l'essayer dans AutoCAD via
  `NETLOAD` sans rien installer sur le poste — onglet *Actions*, dernier run, section
  *Artifacts*.

## Développement

Projet développé en C# avec AutoCAD .NET API.

### Prérequis
- **Pour compiler** : le SDK .NET 8 **et** le SDK .NET 10 (le projet vise les trois socles),
  ou Visual Studio 2022 à jour. AutoCAD n'est **pas** requis — le projet compile contre les
  assemblies de référence NuGet d'Autodesk (`AutoCAD.NET.Model` / `AutoCAD.NET.Core`, en
  24.3.0, 25.0.0 et 26.0.0 selon la cible).
- **Pour exécuter** : AutoCAD 2021 ou plus récent, 64 bits, avec **la DLL du bon socle**
  (voir le tableau ci-dessus).

## Licence

Copyright © 2025
