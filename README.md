# Extensions AutoCAD - Outils de Construction

Extension AutoCAD complète pour accélérer le dessin de projets de bâtiment, canalisations et VRD.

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

1. **Compiler** : `build.cmd` à la racine (ou `dotnet build AutoCADExtensions\AutoCADExtensions.csproj -c Release`,
   ou ouvrir `AutoCADExtensions.sln` dans Visual Studio).
   Le `.csproj` trouve seul l'installation d'AutoCAD (2021 → 2026) ; à défaut il compile
   contre les assemblies de référence NuGet d'Autodesk, donc **le build passe même sans
   AutoCAD sur la machine**. Installation hors chemin standard :
   `build.cmd Release "D:\Autodesk\AutoCAD 2024\"`.
2. Dans AutoCAD : commande **`NETLOAD`**, puis
   `AutoCADExtensions\bin\Release\net48\AutoCADExtensions.dll`.
   La DLL se charge depuis son dossier de compilation — inutile de la copier ailleurs.
3. Taper **`AIDE`** pour la liste des commandes.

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
- **Pour compiler** : le SDK .NET (n'importe quelle version récente) **ou** Visual Studio 2019+.
  AutoCAD n'est **pas** requis : sans installation locale, le projet compile contre les
  assemblies de référence NuGet `AutoCAD.NET` 24.3.0 (AutoCAD 2024).
- **Pour exécuter** : AutoCAD 2021 ou plus récent, 64 bits.
- .NET Framework 4.8 (fourni avec Windows 10 1903+).

## Licence

Copyright © 2025
