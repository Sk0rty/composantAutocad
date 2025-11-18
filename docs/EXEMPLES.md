# Exemples d'Utilisation

Ce document présente des exemples concrets d'utilisation des extensions AutoCAD.

---

## Exemple 1 : Création d'un Plan de Maison Simple

### Objectif
Créer le plan d'une maison simple avec sous-sol et RDC.

### Étapes

#### 1. Créer les murs du sous-sol
```
Commande: MURSOUSOL
Point de départ: 0,0
Point suivant: 10,0
Point suivant: 10,8
Point suivant: 0,8
Point suivant: (Entrée)
Fermer automatiquement? [Oui/Non]: Oui
✓ 4 mur(s) créé(s) avec succès!
```

#### 2. Créer les murs du RDC
```
Commande: MURRDC
Point de départ: 0,0
Point suivant: 10,0
Point suivant: 10,8
Point suivant: 0,8
Point suivant: (Entrée)
Fermer automatiquement? [Oui/Non]: Oui
✓ 4 mur(s) créé(s) avec succès!
```

#### 3. Ajouter des cloisons intérieures
```
Commande: CLOISON
Point de départ: 5,0
Point suivant: 5,8
Point suivant: (Entrée)
✓ 1 mur(s) créé(s) avec succès!
```

### Résultat
Un plan de maison simple de 10m x 8m avec une cloison centrale séparant deux pièces.

---

## Exemple 2 : Réseau d'Assainissement

### Objectif
Créer un réseau d'évacuation des eaux usées avec raccordements.

### Étapes

#### 1. Créer la canalisation principale
```
Commande: CANALISATION
Type de canalisation [EauxPluviales/EauxUsees/EauPotable/Reseau]: EauxUsees
Diamètre de la canalisation [mm]: 110
Point de départ: 0,0
Point suivant: 10,0
Point suivant: 10,10
Point suivant: (Entrée)
✓ Canalisation créée avec succès!
```

#### 2. Placer une culotte pour un branchement
```
Commande: CULOTTE
Angle de la culotte [degrés]: 45
Point d'insertion de la culotte: 10,5
Orientation de la culotte: (cliquer pour définir)
✓ Culotte de 45° placée avec succès!
```

#### 3. Créer la canalisation de branchement
```
Commande: CANALISATION
Type de canalisation: EauxUsees
Diamètre de la canalisation [mm]: 110
Point de départ: (près de la culotte)
Point suivant: 15,5
Point suivant: (Entrée)
```

#### 4. Raccorder la canalisation
```
Commande: RACCORDER
Sélectionnez la première canalisation: (sélectionner la principale)
Sélectionnez la seconde canalisation: (sélectionner le branchement)
✓ Canalisations raccordées avec succès!
```

### Résultat
Un réseau d'eaux usées avec un branchement à 45° correctement raccordé.

---

## Exemple 3 : Projet de Lotissement

### Objectif
Créer le plan VRD d'un lotissement avec voiries et réseaux.

### Étapes

#### 1. Créer la route principale
```
Commande: VOIRIE
Type de voie [Route/Rue/Chemin/Parking]: Route
Largeur de la voie [m]: 7
Point de départ de l'axe: 0,0
Point suivant: 50,0
Point suivant: 50,30
Point suivant: (Entrée)
✓ Voirie créée avec succès!
```

#### 2. Créer les rues secondaires
```
Commande: VOIRIE
Type de voie: Rue
Largeur de la voie [m]: 5
Point de départ de l'axe: 20,0
Point suivant: 20,20
Point suivant: (Entrée)
✓ Voirie créée avec succès!
```

#### 3. Ajouter le réseau électrique
```
Commande: RESEAU
Type de réseau [Electrique/Gaz/Telecom/EclairagePublic]: Electrique
Point de départ: 0,1
Point suivant: 50,1
Point suivant: 50,29
Point suivant: (Entrée)
✓ Réseau créé avec succès!
```

#### 4. Ajouter l'éclairage public
```
Commande: RESEAU
Type de réseau: EclairagePublic
Point de départ: 0,2
Point suivant: 50,2
Point suivant: (Entrée)
✓ Réseau créé avec succès!
```

### Résultat
Un plan de lotissement avec route principale, rues secondaires et réseaux électrique et éclairage public.

---

## Exemple 4 : Parking Souterrain avec Réseaux

### Objectif
Créer un parking souterrain avec canalisations d'évacuation.

### Étapes

#### 1. Créer les murs du sous-sol
```
Commande: MURSOUSOL
(Créer le contour du parking - ex: 20m x 15m)
```

#### 2. Créer la zone de parking
```
Commande: VOIRIE
Type de voie: Parking
Largeur de la voie [m]: 5
(Définir les allées de circulation)
```

#### 3. Ajouter le réseau d'eaux pluviales
```
Commande: CANALISATION
Type de canalisation: EauxPluviales
Diamètre de la canalisation [mm]: 160
(Créer le réseau d'évacuation avec pente)
```

#### 4. Configurer les options
```
Commande: CANALCONFIG
Raccordement automatique [Oui]: Oui
Distance de détection [m]: 0.5
```

### Résultat
Un parking souterrain complet avec circulation et système d'évacuation des eaux.

---

## Exemple 5 : Configuration Personnalisée

### Objectif
Adapter les paramètres pour un projet spécifique.

### Configuration des Murs
```
Commande: MURCONFIG
Largeur par défaut du mur [cm]: 30
Hauteur par défaut du mur [m]: 3.0
✓ Configuration enregistrée
```

### Configuration des Canalisations
```
Commande: CANALCONFIG
Raccordement automatique [Oui]: Oui
Distance de détection [m]: 1.0
✓ Configuration enregistrée
```

### Configuration VRD
```
Commande: VRDCONFIG
Ajouter surface de chaussée [Oui]: Oui
Ajouter marquage au sol [Oui]: Oui
Ajouter symboles réseau [Oui]: Oui
✓ Configuration enregistrée
```

---

## Conseils Pratiques

### Utilisation des Accrochages AutoCAD
Pour une précision maximale, utilisez les accrochages AutoCAD :
- `F3` : Activer/désactiver les accrochages
- `OSNAP` : Configurer les accrochages permanents
- Accrochages recommandés : Extrémité, Milieu, Intersection, Perpendiculaire

### Organisation du Travail
1. **Planifier** : Définir l'organisation des calques avant de commencer
2. **Structurer** : Créer d'abord les éléments principaux (murs porteurs, voies principales)
3. **Détailler** : Ajouter ensuite les éléments secondaires (cloisons, branchements)
4. **Vérifier** : Contrôler les distances et alignements

### Modification des Éléments
Les éléments créés peuvent être modifiés avec les commandes standard :
```
PEDIT      - Modifier les polylignes
PROPERTIES - Modifier les propriétés
STRETCH    - Étirer les éléments
TRIM       - Ajuster les intersections
EXTEND     - Prolonger les lignes
```

### Gestion des Calques
```
LAYER      - Gestionnaire de calques
LAYON/LAYOFF - Activer/désactiver des calques
LAYISO     - Isoler un calque
LAYMRG     - Fusionner des calques
```

---

## Raccourcis Utiles

| Commande | Raccourci | Description |
|----------|-----------|-------------|
| AIDE | - | Afficher l'aide des commandes |
| MURCONFIG | - | Configuration des murs |
| CANALCONFIG | - | Configuration des canalisations |
| VRDCONFIG | - | Configuration VRD |

---

## Flux de Travail Recommandé

### Projet Bâtiment
1. Configuration initiale (`MURCONFIG`)
2. Murs de sous-sol (`MURSOUSOL`)
3. Murs de RDC (`MURRDC`)
4. Cloisons (`CLOISON`)
5. Canalisations (`CANALISATION`)

### Projet VRD
1. Configuration initiale (`VRDCONFIG`)
2. Voies principales (`VOIRIE` - Route)
3. Voies secondaires (`VOIRIE` - Rue/Chemin)
4. Parkings (`VOIRIE` - Parking)
5. Réseaux (`RESEAU`)

### Projet Complet
1. Voiries (VRD)
2. Réseaux (VRD)
3. Bâtiments
4. Canalisations
5. Vérifications et ajustements

---

**Note** : Ces exemples peuvent être adaptés selon vos besoins spécifiques. N'hésitez pas à expérimenter avec les différentes options et configurations disponibles.
