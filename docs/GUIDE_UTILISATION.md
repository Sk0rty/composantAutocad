# Guide d'Utilisation - Extensions AutoCAD

## Installation

### Prérequis
- AutoCAD 2020 ou version ultérieure
- .NET Framework 4.8
- Visual Studio 2019 ou plus récent (pour la compilation)

### Compilation
1. Ouvrez `AutoCADExtensions.sln` dans Visual Studio
2. Vérifiez que les chemins des DLL AutoCAD dans le fichier `.csproj` correspondent à votre installation
3. Compilez le projet en mode Release
4. La DLL sera générée dans `bin/Release/AutoCADExtensions.dll`

### Chargement dans AutoCAD
1. Démarrez AutoCAD
2. Tapez la commande `NETLOAD`
3. Sélectionnez le fichier `AutoCADExtensions.dll`
4. L'extension est maintenant chargée et prête à l'emploi

Pour un chargement automatique au démarrage d'AutoCAD, ajoutez la DLL dans le fichier `acad.lsp`.

---

## Module Bâtiment 🏗️

### Création de Murs

#### Commande: `MURSOUSOL`
Crée un mur de sous-sol avec les propriétés suivantes :
- **Largeur par défaut** : 25 cm
- **Hauteur par défaut** : 2.50 m
- **Calque** : MURS_SOUS_SOL
- **Couleur** : Cyan

**Utilisation** :
1. Tapez `MURSOUSOL`
2. Cliquez sur le point de départ
3. Cliquez sur les points suivants pour définir le tracé
4. Appuyez sur Entrée pour terminer
5. Choisissez "Oui" pour fermer automatiquement le contour

#### Commande: `MURRDC`
Crée un mur de rez-de-chaussée :
- **Largeur par défaut** : 20 cm
- **Hauteur par défaut** : 2.50 m
- **Calque** : MURS_RDC
- **Couleur** : Rouge

**Utilisation** : Identique à `MURSOUSOL`

#### Commande: `CLOISON`
Crée une cloison intérieure :
- **Largeur par défaut** : 10 cm
- **Hauteur par défaut** : 2.50 m
- **Calque** : CLOISONS
- **Couleur** : Vert

**Utilisation** : Identique à `MURSOUSOL`

#### Commande: `MURCONFIG`
Configure les propriétés par défaut des murs.

**Utilisation** :
1. Tapez `MURCONFIG`
2. Entrez la largeur par défaut en cm
3. Entrez la hauteur par défaut en m
4. Les nouvelles valeurs sont enregistrées

### Fonctionnalités Avancées

#### Fermeture Automatique
Lors de la création d'un mur, après avoir placé au moins 2 points, appuyez sur Entrée. Le système vous proposera de fermer automatiquement le contour en reliant le dernier point au premier.

#### Composants Dynamiques
Les murs créés stockent leurs propriétés (type, largeur, hauteur) dans des données étendues (XData). Ces propriétés peuvent être modifiées après création en utilisant les commandes AutoCAD standards de modification de propriétés.

---

## Module Canalisations 🚰

### Création de Canalisations

#### Commande: `CANALISATION`
Crée une canalisation avec emboîtement automatique.

**Utilisation** :
1. Tapez `CANALISATION`
2. Choisissez le type :
   - **EauxPluviales** (Ø 100 mm) - Bleu
   - **EauxUsees** (Ø 110 mm) - Gris foncé
   - **EauPotable** (Ø 32 mm) - Cyan
   - **Reseau** (Ø 160 mm) - Magenta
3. Entrez le diamètre en mm (ou validez pour le diamètre par défaut)
4. Cliquez sur les points pour définir le tracé
5. Appuyez sur Entrée pour terminer

**Emboîtement Automatique** :
Si le raccordement automatique est activé (voir `CANALCONFIG`), le système détectera automatiquement les angles et créera des raccords aux changements de direction.

#### Commande: `CULOTTE`
Place une culotte de branchement (té oblique).

**Utilisation** :
1. Tapez `CULOTTE`
2. Entrez l'angle de la culotte (15°, 30°, 45°, 67.5°, 87.5°, 90°)
3. Cliquez sur le point d'insertion
4. Définissez l'orientation en cliquant un second point
5. Utilisez `RACCORDER` pour connecter les canalisations

#### Commande: `RACCORDER`
Raccorde automatiquement deux canalisations.

**Utilisation** :
1. Tapez `RACCORDER`
2. Sélectionnez la première canalisation
3. Sélectionnez la seconde canalisation
4. Les canalisations sont automatiquement connectées

Le système trouve automatiquement les extrémités les plus proches et crée le raccordement.

#### Commande: `CANALCONFIG`
Configure les options de canalisations.

**Options** :
- **Raccordement automatique** : Active/désactive la création automatique de raccords
- **Distance de détection** : Distance maximale pour détecter les raccords automatiques (en m)

---

## Module VRD 🛣️

### Création de Voirie

#### Commande: `VOIRIE`
Crée une voirie avec bords et surface.

**Utilisation** :
1. Tapez `VOIRIE`
2. Choisissez le type de voie :
   - **Route** (largeur 7 m) - Rouge
   - **Rue** (largeur 5 m) - Vert
   - **Chemin** (largeur 3 m) - Magenta
   - **Parking** (largeur 5 m) - Cyan
3. Entrez la largeur en m (ou validez pour la largeur par défaut)
4. Cliquez sur les points pour définir l'axe de la voie
5. Appuyez sur Entrée pour terminer

**Éléments créés** :
- **Axe de voie** : Ligne centrale (calque AXES_VOIRIE)
- **Bords de voie** : Lignes de rive gauche et droite
- **Surface** : Hachure représentant la chaussée (si activé)
- **Marquage au sol** : Ligne centrale pointillée (si activé pour routes/rues)

#### Commande: `RESEAU`
Crée un réseau divers (électricité, gaz, télécom, éclairage).

**Utilisation** :
1. Tapez `RESEAU`
2. Choisissez le type de réseau :
   - **Electrique** - Rouge, ligne trait-point
   - **Gaz** - Orange, ligne tiretée
   - **Telecom** - Bleu, ligne pointillée
   - **EclairagePublic** - Jaune, ligne continue
3. Cliquez sur les points pour définir le tracé
4. Appuyez sur Entrée pour terminer

**Symboles automatiques** :
Si l'option est activée, des symboles (cercles) sont automatiquement placés aux points de connexion.

#### Commande: `VRDCONFIG`
Configure les options du module VRD.

**Options** :
- **Surface de chaussée** : Active/désactive la création de hachures pour la surface
- **Marquage au sol** : Active/désactive le marquage central
- **Symboles réseau** : Active/désactive les symboles aux points de connexion

---

## Standards et Normes

### Standards de Voirie Française

Le module VRD respecte les standards français de voirie :

#### Largeurs Minimales Réglementaires
- Route : 6 m minimum
- Rue : 4 m minimum
- Chemin : 2.5 m minimum

#### Rayons de Courbure Minimaux
- Route : 50 m
- Rue : 15 m
- Chemin : 10 m

#### Pentes Maximales
- Route : 5% maximum
- Rue : 8% maximum
- Chemin : 12% maximum

---

## Conseils et Astuces

### Organisation des Calques
L'extension crée automatiquement des calques organisés par type :
- **Bâtiment** : MURS_SOUS_SOL, MURS_RDC, CLOISONS
- **Canalisations** : EAUX_PLUVIALES, EAUX_USEES, EAU_POTABLE, RESEAU, RACCORDS
- **VRD** : ROUTES, RUES, CHEMINS, PARKINGS, AXES_VOIRIE, MARQUAGE_SOL
- **Réseaux** : RESEAU_ELECTRIQUE, RESEAU_GAZ, RESEAU_TELECOM, ECLAIRAGE_PUBLIC

### Modification après Création
Tous les éléments créés sont des objets AutoCAD standards (polylignes, cercles, hachures) qui peuvent être modifiés avec les outils AutoCAD habituels :
- `PEDIT` pour modifier les polylignes
- `PROPERTIES` pour changer les propriétés
- `STRETCH` pour étirer les éléments
- `OFFSET` pour créer des décalages

### Workflow Recommandé

#### Pour un Projet de Bâtiment
1. Créer les murs de sous-sol avec `MURSOUSOL`
2. Créer les murs de RDC avec `MURRDC`
3. Ajouter les cloisons avec `CLOISON`
4. Ajouter les canalisations avec `CANALISATION`

#### Pour un Projet VRD
1. Créer les voies principales avec `VOIRIE` (type Route)
2. Ajouter les rues secondaires avec `VOIRIE` (type Rue)
3. Créer les réseaux avec `RESEAU`
4. Ajuster la configuration avec `VRDCONFIG`

---

## Dépannage

### La commande ne fonctionne pas
- Vérifiez que l'extension est chargée avec `NETLOAD`
- Tapez `AIDE` pour voir les commandes disponibles

### Les calques ne sont pas créés
- Vérifiez les permissions du dessin
- Assurez-vous que le dessin n'est pas en lecture seule

### Les raccordements automatiques ne fonctionnent pas
- Vérifiez la configuration avec `CANALCONFIG`
- Augmentez la distance de détection si nécessaire

### La compilation échoue
- Vérifiez que les chemins des DLL AutoCAD dans le `.csproj` sont corrects
- Assurez-vous que .NET Framework 4.8 est installé

---

## Support et Contributions

Pour signaler des bugs ou suggérer des améliorations, contactez l'équipe de développement.

**Version** : 1.0.0
**Date** : 2025
