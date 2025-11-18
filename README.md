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

## Installation

1. Compiler le projet dans Visual Studio
2. Copier le fichier .dll dans le dossier AutoCAD
3. Charger l'extension avec la commande `NETLOAD`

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

## Développement

Projet développé en C# avec AutoCAD .NET API.

### Prérequis
- Visual Studio 2019 ou plus récent
- AutoCAD 2020 ou plus récent
- .NET Framework 4.8

## Licence

Copyright © 2025
