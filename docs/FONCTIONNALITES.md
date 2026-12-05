# Extension AutoCAD AROD — vue d'ensemble

> **À quoi sert ce document** : savoir d'un coup d'œil ce que l'extension fait, ce qu'elle
> fait mal, ce qu'elle ne fait pas encore, et où aller chercher pour le modifier.
> Dernière mise à jour : **2026-11-28** (défauts) (commit de référence : voir `git log`).

## En bref

L'extension expose **31 commandes** dans AutoCAD. Elle est un **sous-ensemble volontaire**
de l'application `arod-ecosystem` : l'app est la référence fonctionnelle (112 modules), et
l'extension porte au fil de l'eau ce qui a du sens à la ligne de commande AutoCAD.

Trois règles qui gouvernent tout le reste :

1. **Rien ne s'invente.** Un nom de bloc, un calque, une hauteur de texte se **relève** dans
   le gabarit réel (`app/ui-v2/data/_trame-arod-extrait.dxf`, versionné dans `arod-ecosystem`),
   pas dans la doc — qui se contredit sur plusieurs points, signalés plus bas.
2. **Tout dans les bons calques.** Le gabarit en définit **27**. Le banc de test refuse tout
   autre nom (voir *Les 27 calques*).
3. **Les décisions d'un côté, le dessin de l'autre.** Les fichiers `*Rules.cs` sont purs
   (aucun type AutoCAD) et donc testables hors AutoCAD ; les `*Commands.cs` dialoguent et
   dessinent. Le banc de test tient exactement cette frontière.

## Guide d'utilisation

Ce document sert deux lectures. Celle-ci est la première : **comment on s'en sert** — installer,
taper, répondre aux invites, lire ce qui revient. Les sections suivantes expliquent *pourquoi*
chaque règle est ce qu'elle est, et ce qu'elle refuse de faire.

> La page jumelle [`fonctionnalites.html`](fonctionnalites.html) porte le même guide **avec les
> quatorze symboles dessinés** et la transcription d'une séance. Les deux sont engendrés depuis le
> code par `tools/GuideSymboles` : ni l'un ni l'autre ne peut dériver de ce que l'extension fait.

### Installer : copier un dossier, redémarrer AutoCAD

Il n'y a **pas de `NETLOAD`**. Le dossier `AutoCADExtensions.bundle` se copie dans l'un de ces
deux emplacements, et AutoCAD le charge seul au démarrage suivant :

```
%APPDATA%\Autodesk\ApplicationPlugins\        (pour vous seul)
%PROGRAMDATA%\Autodesk\ApplicationPlugins\    (pour tous les comptes)
```

`PackageContents.xml` lit le numéro de série de la version qui démarre et ne charge **qu'un
seul** des trois composants : `net48` pour AutoCAD 2021 à 2024, `net8` pour 2025 et 2026,
`net10` pour 2027. Le script `installer-bundle.cmd` du dépôt compile puis fait cette copie.

**Le seul point incertain**, écrit dans le manifeste : une mise à jour récente fait passer
AutoCAD 2025/2026 à .NET 10. Si le composant « .NET 8 » ne se charge pas, remplacez `net8` par
`net10` dans *son* `ModuleName` — rien d'autre ne change.

### La grammaire : une commande, des invites, des mots-clés

- **Les majuscules d'un mot-clé sont son abréviation.** `SIPhon` s'obtient en tapant `SIP`,
  `ANTirefoulement` par `ANT`, `PREtraitement` par `PRE`. C'est pour cela que les mots-clés de
  `COTATION` sont écrits ainsi : trois lettres suffisent toujours, et aucune abréviation n'est
  ambiguë.
- **Ce qui est entre chevrons est la valeur par défaut** : `<Points>` à la fin d'une invite
  signifie qu'<kbd>Entrée</kbd> seul choisit `Points`.
- **Les options entre crochets pendant un tracé** se tapent sans interrompre la saisie : pendant
  `CANALISATION`, `D` change le diamètre et `U` annule le dernier point.
- **<kbd>Échap</kbd> annule** à n'importe quelle invite, et rien n'est écrit : chaque commande
  travaille dans une transaction, abandonnée en entier à la moindre erreur.

`AIDE` liste les 31 commandes et les 61 modes de `COTATION`, chacun avec sa phrase — la page
HTML reproduit ce texte intégralement, extrait du code de la commande.

### Les quatorze symboles de constat

Le gabarit n'avait **aucun symbole** pour les objets que ces constats interrogent. Ces onze
blocs sont une **décision de charte**, rassemblée dans un seul fichier pour rester discutable et
réversible — et non un fait du référentiel. Tous se posent par `COTATION SYMbole`, tous sur
`A600-ELEMENT ASSAINISSEMENT` : **aucun calque nouveau** n'a été créé pour eux.

<!-- Tableau ENGENDRE par tools/GuideSymboles. Ne pas editer a la main. -->

| Symbole | Mot-clé | Encombrement | Traits | Constat ouvert | Prix au classeur |
|---|---|---|---|---|---|
| `Separateur graisses` | `GRAisses` | 0.8 × 0.5 u | 1 polyl. fermee, 3 segments | `restaurant_graisses` | aucun |
| `Separateur fecules` | `FECules` | 0.6 × 0.4 u | 1 polyl. fermee, 1 segment | `restaurant_graisses` | aucun |
| `Separateur hydrocarbures` | `HYDrocarbures` | 1 × 0.5 u | 1 polyl. fermee, 1 cercle, 2 segments | `parking_hydrocarbures` | aucun |
| `Broyeur evier` | `BROyeur` | 0.3 × 0.3 u | 1 cercle, 3 segments | `broyeurs` | aucun |
| `wcsanibroyeur` | `SANibroyeur` | 0.25 × 0.4 u | 2 polyl. fermees | `broyeurs` | aucun |
| `Bassin natation` | `BASsin` | 1.2 × 0.6 u | 1 polyl. fermee, 2 segments | `vidange_piscine_bassin` | aucun |
| `Cuve avec retention` | `CUVe` | 0.7 × 0.7 u | 1 polyl. fermee, 1 cercle | `stockage_produits_liquides` | aucun |
| `Clapet anti-refoulement` | `CLApet` | 0.25 × 0.25 u | 1 polyl. fermee, 2 segments | `anti_refoulement_contrebas` | 220 EUR *(unité non renseignée)* |
| `Poste de relevage` | `RELevage` | 0.6 × 0.6 u | 1 cercle, 3 segments | `anti_refoulement_contrebas` | aucun |
| `Cuve sans retention` | `SSRetention` | 0.7 × 0.7 u | 1 cercle, 2 segments | `stockage_produits_liquides` | aucun |
| `Fourreau` | `FOUrreau` | 0.4 × 0.4 u | 2 cercles | `reseaux_publics_emprise_privee` | 2 EUR *(unité non renseignée)* |
| `Puits infiltration` | `PUIts` | 0.4 × 0.4 u | 1 cercle, 3 segments | `etude_sol_infiltration` | aucun |
| `Noue` | `NOUe` | 1 × 0.25 u | 1 polyl. fermee, 1 segment | `gestion_ep_parcelle` | aucun |
| `Bassin retention` | `RETention` | 0.9 × 0.6 u | 1 polyl. fermee, 3 segments | `gestion_ep_parcelle` | aucun |
Deux seulement portent un prix, et **aucun des deux n'a d'unité renseignée** au classeur. Les
quatorze ouvrent **neuf** constats ; ils ne rendent lisible ni l'activité qui exige l'ouvrage,
ni l'âge du bâtiment, ni l'entretien — et le bassin de rétention, lui, ne dit pas qu'on
infiltre.

### Six exemples

1. **Tracer une canalisation en changeant de Ø en route.** `CANALISATION`, puis les points ;
   pendant le tracé, `[D]iametre [M]ateriau [P]ente [A]rc [G]uides [U]ndo`. Chaque changement
   ouvre une **portion** : sa polyligne, sa flèche, son étiquette. Pour une canalisation **déjà
   tracée**, c'est `CANALMODIF`, pas un retracé.
2. **Caler les profondeurs, puis couper.** `FILEAU` propage les profondeurs depuis les ouvrages
   cotés ; `COUPE` en tire le profil en long, avec les niveaux déclarés par `ETAGE`. L'ordre
   compte : `COUPE` ne dessine que ce que `FILEAU` a établi.
3. **Coter une canalisation.** `COTATION` puis <kbd>Entrée</kbd> donne `Points`, une vraie cote
   AutoCAD associative. Le mode `Canalisation` écrit `L = 12.50 m  dH = -0.45 m  p = 2.0 %` —
   longueur **développée**, dénivelé, pente réelle, couronne contre couronne (fascicule 70).
4. **Contrôler tout le plan d'un coup.** `Diametres`, `Profondeurs` et `Pentes` ne demandent
   aucune sélection. Les modes de contrôle rendent un rapport et n'écrivent que ce qu'ils ont
   mesuré.
5. **Poser un symbole de constat.** `COTATION SYMbole`, un mot-clé, un point. Le mode annonce
   d'abord que les symboles sont une décision de charte, puis ce que celui-ci ouvre et ce qu'il
   coûte — la page HTML en donne la transcription exacte.
6. **Déclarer un tracé public.** `COTATION PUBlic` bascule une sélection sur
   `A590-CANA PUBLIC`. Ce calque n'a qu'**un** côté : un tracé qui n'y est pas n'est pas
   « privé », il est **non classé**.

**Ce que l'extension ne fera pas à votre place** : un tracé est public parce que *quelqu'un l'y
a mis*. La domanialité se lit à un acte, à une servitude ou au plan du concessionnaire, jamais à
un trait. Chaque mode énonce ses réserves à l'exécution — elles font partie du résultat.

## Les 31 commandes

| Commande | Module | Ce qu'elle pose | Calque | État |
|---|---|---|---|---|
| `AIDE` | — | la liste des commandes | — | ✅ |
| `MURSOUSOL` | Bâtiment | mur de sous-sol, largeur variable | `A220-MURS SSOL` | ✅ |
| `MURRDC` | Bâtiment | mur de RDC, largeur variable | `A210-MURS RDC` | ✅ |
| `CLOISON` | Bâtiment | cloison de cave, largeur variable | `A230-CLOISONS CAVES` | ✅ |
| `PORTE` | Bâtiment | perce un mur + pose une porte du gabarit | celui du mur percé | ✅ |
| `OUVERTURE` | Bâtiment | perce un mur (baie, sans bloc) | celui du mur percé | ✅ |
| `MURET` | Bâtiment | muret d'aménagement extérieur | `A800-AMENAGEMENT EXTERIEUR` | ✅ |
| `CLOTURE` | Aménagement | axe + poteaux tous les 2,5 m | `A800-AMENAGEMENT EXTERIEUR` | ✅ |
| `BORDURE` | Aménagement | axe + côté de chute + type | `A800-AMENAGEMENT EXTERIEUR` | ✅ |
| `MURCONFIG` | Bâtiment | réglages de mur | — | ✅ |
| `CANALISATION` | Canalisations | polyligne + flèche étiquetée | `A5x0` selon effluent/situation | ✅ |
| `CULOTTE` (alias `BRANCHEMENT`) | Canalisations | **branchement** relevé sur une canalisation | `A700-OBSERVATIONS` | ✅ **refondue** |
| `RACCORDER` | Canalisations | **fusionne** deux canalisations en une | celui de la première | ✅ **refondue** |
| `CANALMODIF` | Canalisations | change le Ø / matériau d'une canalisation **déjà tracée** | celui de l'origine | ✅ |
| `CANALCONFIG` | Canalisations | défauts de saisie | — | ✅ |
| `VOIRIE` | VRD | contour, chaussée, axe, marquage — **arcs et guides** | `A800-AMENAGEMENT EXTERIEUR` | ✅ **refondue** |
| `VRDCONFIG` | VRD | réglages VRD | — | ⚠ |
| `COLONNE` | Assainissement | `C00`…`C04` + étiquette matériau · `[O]ffset` : centre par deux axes décalés | `A600-ELEMENT ASSAINISSEMENT` | ✅ |
| `REGARD` | Assainissement | cadre carré ou rectangle, chambre ronde ou carrée en `CACHE` + étiquette · `[O]ffset` | `A600-ELEMENT ASSAINISSEMENT` | ✅ |
| `GRILLE` | Assainissement | `Grille NxN` + étiquette · `[O]ffset` | `A600-ELEMENT ASSAINISSEMENT` | ✅ |
| `CANIVEAU` | Assainissement | `G00caniveau` orienté | `A600-ELEMENT ASSAINISSEMENT` | ✅ |
| `TE` | Assainissement | té de visite / pied de chute · `[O]ffset` | calque de la canalisation | ✅ |
| `SIPHON` | Assainissement | siphon de sol / siphon té · `[O]ffset` | `A600-ELEMENT ASSAINISSEMENT` | ✅ |
| `FILEAU` | Assainissement | cale les profondeurs de tout le réseau | attribut `FILEAUREGARD` | ✅ |
| `COUPE` | Assainissement | **profil en long** d'une branche | `A002-LEGENDE` | ✅ |
| `ETAGE` | Bâtiment | niveaux du bâtiment et **altitudes NGF** | données du dessin (aucun calque) | ✅ |
| `FOSSE` | Assainissement | ancienne fosse (**constat**) ou bassin relevé | `A600` + `A700-OBSERVATIONS` | ✅ |
| `COTATION` | Outils | cote AutoCAD, `L` / `dH` / `p`, **étiquetage automatique des Ø**, **cotation automatique des profondeurs, pentes et dimensions**, **contrôle de l'espacement, des coudes, des ruptures de pente, de la couverture, du lit de pose, du grillage, de la largeur de tranchée, de l'enrobage, du remblai, du compactage, de l'évacuation, de la réfection de surface, de l'installation de chantier, du récolement, des essais de réception, du vocabulaire d'ITV, du curage, de l'ordre d'entretien, de la limite de propriété, du regard de branchement, du té de visite, du siphon de parcours, du siphon de sol, de la grille avaloir, de la grille caniveau, de la cunette des regards, du tampon, du pied de chute, de la boîte de branchement, du dispositif de raccordement de la matérialisation de la limite, du tracé du branchement, de l'équipement privatif de la modification de la partie publique des défauts sur le branchement et de l'étude jusqu'au branchement** | `A610` et calque d'origine | ✅ |
| `OFFSETAROD` | Outils | mur ou canalisation **parallèle** | celui de l'élément d'origine | ✅ |
| `DEFAUT` | Outils | ligne de repère annotant un défaut | `A700-OBSERVATIONS` | ✅ |

## Tracer un mur : les options en cours de saisie

`MURSOUSOL`, `MURRDC` et `CLOISON` gardent neuf options accessibles **sans quitter la
commande**, comme l'outil Mur de l'app :

| Touche | Effet |
|---|---|
| `T` | **Type** : cycle sous-sol → RDC → cloison — voir plus bas |
| `D` | **DeuxFaces** : l'épaisseur et le départ relevés sur un mur existant, avant le premier point — voir plus bas |
| `L` | **Largeur** : change la largeur pour les segments **suivants**, puis demande quelle face reste affleurante |
| `J` | **Justification** : cycle axe → face extérieure → face intérieure |
| `I` | **Inverser** : échange les deux faces |
| `A` | **Arc** : bascule en mode courbe — voir « Murs courbes » plus bas |
| `G` | **Guides** : aperçu dynamique et accrochages — voir « Lignes de guidage » plus bas |
| `F` | **Fermer** : referme le contour sur le premier point (à partir de 3 points) |
| `U` | **Undo** : retire le dernier point |

### `T` et `D` : les deux dernières touches du HUD de l'app

Le HUD de l'app annonce `[T]ype [W]largeur [F]2Faces [M]esurer [J]ustif [I]nverser [A]rc
[C]Fermer [Bksp] [G]uides [Entrée]`. Tout y est désormais porté.

#### `T` — le type, et ce qu'il emporte avec lui

Cycle **sous-sol → RDC → cloison**, l'ordre exact de `WALL_TYPE_ORDER`. Le **muret** n'y entre
pas : dans l'app c'est un `kind`, pas un `type`, et `cycleType` y sort sans rien changer. La
touche ne lui est donc pas offerte.

Ce que le type emporte : le **calque**, la **hauteur** et la **hachure** — et comme un mur est
**une seule entité sur un seul calque**, le changement vaut pour l'ouvrage **entier**, segments
déjà saisis compris. C'est exactement ce que fait l'app, qui n'a qu'une variable de type par
tracé.

La **largeur**, elle, se comporte en largeur : celle que le nouveau type avait **en mémoire**
s'applique aux segments suivants — `setType` de l'app écrit `width = getLastWidth(t)`, et
`WallConfig.GetWidth`/`SetWidth` tenaient déjà cette mémoire par type. Si elle change en cours
de tracé, la question de la face affleurante est posée, **comme pour `L`** : sans elle le
contour serait faux. L'app ne la pose pas parce qu'elle recalcule le contour depuis l'axe à
chaque image ; l'extension construit des tronçons de largeur constante, et doit savoir de quel
côté le changement se fait.

#### `D` — deux faces, parce que `F` était pris

> **Le `[F]` de l'app devient `[D]euxFaces`.** `F` est déjà `Fermer` dans cette commande, et
> AutoCAD refuse un mot-clé qui commence par un chiffre — `2Faces` est impossible tel quel.
> C'est la seule divergence, et elle est de syntaxe.

Le mode ne mesure pas seulement une épaisseur : il **pose le départ** du mur au milieu des deux
faces et **force la justification sur l'axe**. C'est pourquoi il n'est offert qu'**avant le
premier point** — `if (pts.length) return { ok:false, reason:'notEmpty' }` dans l'app, et la
touche disparaît de l'invite dès le premier point ici.

Et l'extension fait sur ce point **mieux que le canevas** : la première face se désigne par son
**arête**, pas par un point flottant. AutoCAD rend la courbe, sa tangente au point le plus
proche donne la direction de la face, et la largeur devient la distance **perpendiculaire** —
`widthBetweenFaces(p1, p2, faceDir)` de l'app, avec un `faceDir` qui vient d'un objet réel et
non d'un test de survol. Deux clics en biais donnent alors la même épaisseur qu'un clic droit.
Sans arête désignée, c'est la distance des deux points, et le mode **le dit** plutôt que de
laisser croire à une mesure perpendiculaire.

Le minimum est celui de l'app : `MIN_WIDTH = 0,01 m`, que `MurRules.LargeurMin` portait déjà.
En dessous, rien n'est posé.

> **Un déplacement au passage.** `enum WallType` vivait dans `WallConfig`, qui ouvre
> `Autodesk.AutoCAD.Colors` et n'est donc **pas compilable par le banc**. Le cycle de types
> étant une décision qui se mesure, l'énumération est descendue dans `MurRules`, la couche
> pure — même espace de noms, mêmes valeurs, mêmes ordinaux, et le banc peut enfin rejouer le
> cycle.

### Quatre défauts du tracé de mur, et ce qui les remplace

Relevés à l'essai, copies d'écran à l'appui. Les trois premiers ont la même conséquence
visible : un mur qui ne se referme pas proprement.

#### Le clic fantôme — `AcceptMouseUpAsPoint`

> « au départ quand je lance la fonction tu me sélectionnes le premier point alors que je n'ai
> encore cliqué nulle part, de plus des clics non voulus s'effectuent sans mon accord »

Le jig de saisie déclarait `UserInputControls.AcceptMouseUpAsPoint`, qui fait accepter un
**relâchement** de bouton comme un point. Deux conséquences, et les deux se voyaient :

- le bouton relâché après le clic qui lance la commande — depuis un menu, un ruban, une palette —
  tombe dans le jig et pose un sommet que personne n'a demandé ;
- le clic suivant est pris à l'**enfoncement** par le jig en cours, donc son relâchement est pris
  par le jig d'après : **un clic donne deux sommets**.

C'est ce qui fabriquait les éperons dans les angles — le pic visible en haut à droite du mur de
la copie d'écran est un segment parasite de quelques centimètres. Ce drapeau n'a de sens que pour
un jig de *glissement* (presser, traîner, relâcher) ; ici on acquiert un point, et seul un vrai
clic doit compter.

Ceinture et bretelles : le champ `Resultat` du jig vaut `Point` dès que la **souris a bougé** —
le `Sampler` le pose à chaque échantillon. Il ne dit donc pas qu'un clic a eu lieu. Ce qui le dit,
c'est le statut que `Drag` rend, et c'est lui qui tranche désormais.

#### L'aperçu ne montrait qu'une ligne

> « je souhaite, lorsque je dessine, avoir la vision du mur avec sa largeur »

L'aperçu dynamique dessinait l'**axe**. Il dessine maintenant le mur : ses deux faces, ses angles
en onglet, sa justification, et ses arcs — en passant par `DecouperTroncons` et les contours,
c'est-à-dire **le chemin exact du dessin final**. Un aperçu qui recalculerait l'épaisseur à sa
façon finirait par ne plus montrer le mur qu'on obtient. Tout échec y est silencieux : un aperçu
reste un aperçu, et il ne doit ni clignoter ni arrêter le tracé.

#### `[F]ermer` laissait une couture

`[F]ermer` ajoutait le premier point à la fin, puis le contour était construit **comme un tracé
ouvert**. Le sommet de la couture recevait donc deux **bouchons droits** au lieu d'un onglet :
sur le plan, une pointe émoussée avec une encoche, au point même où le mur aurait dû se refermer.

Un mur fermé entoure un vide : il n'a pas de bout. Il pose désormais **deux contours** —
l'extérieur et l'intérieur —, mitrés à tous leurs sommets, couture comprise. C'est ce que porte un
plan d'architecte : le nu extérieur, le nu intérieur, et la matière entre les deux. Le
remplissage reçoit l'anneau intérieur comme **trou**, sans quoi un solide noierait la pièce.

> Le banc épingle le défaut par la **forme**, pas par l'aire : sur un carré de 4 m, l'encoche de
> la couture ne change l'aire que de quelques millièmes. L'ancien contour portait les deux bouts
> de bouchon (0 ; 0,10) et (0,10 ; 0) **sans** le coin intérieur (0,10 ; 0,10) ; l'anneau porte le
> coin et aucun bouchon.

#### La fusion décidait sur des boîtes englobantes

> « tes fusions de mur ne sont pas bonnes »

La seule condition pour qu'un mur du dessin entre dans l'union était que sa **boîte englobante**
touche celle du mur posé. Or une boîte ne répond pas à la question « est-ce que ça se touche ? »,
elle répond à « est-ce impossible ? ». La boîte d'un pan en diagonale couvre tout un étage : la
fusion y attrapait des refends situés à dix mètres, les effaçait, et les reposait recollés.

La boîte reste le **pré-filtre** — bon marché, et elle élimine la plupart des couples. Ce qui
tranche désormais est la géométrie : une arête à moins d'un millimètre d'une arête, ou un sommet
de l'un dans l'autre. Les arcs sont tessellés avec une flèche au quart de la marge.

> Le banc a attrapé un bug de ce test pendant son écriture : la boîte était calculée sur les
> sommets **bruts**, donc elle ignorait le ventre d'un arc — un refend posé sur un mur courbe
> était écarté sans même être examiné. C'est le contour **tessellé** qui est encadré.

Un garde-fou s'ajoute : **autant de boucles que de contours ⇒ rien n'est uni.** L'union a
recopié ce qu'on lui a donné ; effacer les originaux pour les remplacer à l'identique ferait
perdre leurs XData — l'axe, que `PORTE` et `OUVERTURE` lisent — sans rien gagner.

#### Les murs fermés fusionnent, en soustrayant leur trou

> « lorsque je redessine des murs de même type ou cloison ils doivent fusionner »

Le temps d'une version, un mur fermé était **écarté** de l'union : son anneau intérieur est un
trou, et une union le comblerait — la pièce aurait disparu sous la matière. C'était vrai, et
c'était refuser de fusionner la moitié des murs d'un plan, puisque toute pièce fermée en est un.

Le trou est maintenant **reconnu et soustrait** avant l'union. La reconnaissance est
**géométrique**, pas déclarative : on calcule qui contient qui, et une profondeur d'emboîtement
**impaire** désigne un trou.

| profondeur | ce que c'est |
| --- | --- |
| 0 | un mur plein |
| 1 | la pièce qu'il entoure — un trou, soustrait |
| 2 | un mur dessiné **dans** cette pièce : plein de nouveau |
| 3 | la pièce de ce mur-là |

Reconnaître à la géométrie plutôt qu'aux XData a une raison précise : un mur **déjà fusionné** ne
porte plus d'axe, et une règle déclarative ne saurait plus rien de lui. La géométrie, elle, se
relit toujours.

Le remplissage suit la même règle : après une fusion, seuls les contours **pleins** sont
hachurés, chacun avec ses trous. Les hachurer tous séparément aurait rempli les pièces.

#### Le mur amené sur un autre disparaissait

> « j'ai un souci avec la fusion d'un mur ajouté sur un autre »

Un mur en U amené sous une pièce fermée, ses deux bouts arrivant sur le mur du bas : au lieu des
deux pièces attendues, le U disparaissait et laissait une **encoche** là où il arrivait, la pièce
du haut se remplissant au passage.

Deux fautes, dont la première est une conséquence directe de l'accrochage de jonction ajouté la
veille.

**Un chevauchement était pris pour un emboîtement.** Depuis la jonction par l'axe, un mur amené
sur un autre a son premier sommet **dans la matière** du mur rencontré — c'est le but. Or le test
d'emboîtement ne regardait qu'un sommet : il répondait « il est dedans », le U était classé
**trou**, et donc **soustrait** de l'union. Reproduit hors AutoCAD avant toute correction, le
relevé est sans appel :

```
aires : [2.8, 75.64, 68.44]
U       premier sommet (3.10, 0.00) -> parent = dehors
dehors  premier sommet (-0.10, -0.10) -> parent = aucun
dedans  premier sommet (0.10, 0.10) -> parent = dehors
```

Un contour niché ne **traverse** pas celui qui le contient. Deux conditions désormais, et les
deux sont nécessaires : aucune arête ne se croise, et un sommet est **strictement** dedans — à
plus d'un millimètre de toutes les arêtes de l'autre, parce qu'un sommet posé pile sur le bord ne
tranche rien.

**Et le garde-fou refusait la bonne fusion.** Il concluait « rien n'a été uni » dès que l'union
rendait autant de boucles qu'on lui avait donné de contours. Or unir un U à une pièce fermée rend
**trois** boucles — le pourtour et les deux pièces — pour **trois** contours donnés : compter,
c'était conclure que rien n'avait bougé alors que tout avait changé. Les boucles sont maintenant
**comparées** aux contours, sommet par sommet, indépendamment du point de départ et du sens de
parcours.

> **La limite du modèle, inscrite au banc pour qu'elle reste un choix.** Un contour entièrement
> contenu dans l'épaisseur d'un mur, sans en croiser les faces, est encore compté comme un trou
> par la règle de parité. C'est un mur plus court que l'épaisseur d'un autre et posé dedans : une
> faute de dessin plutôt qu'un ouvrage. Le jour où ce cas se présente vraiment, il faudra
> apparier les anneaux autrement qu'à la géométrie.

### Les hachures — et pourquoi elles sortaient en triangles

> « fais les hachures, motif solide par défaut »

Le motif **solide est déjà le défaut**, et ce n'est pas un choix : le gabarit porte, sur chacun
des trois calques `AH1` / `AH2` / `AH3`, exactement une hachure `SOLID`. `WallConfig` lit
désormais ce défaut dans les règles plutôt que de le redéclarer, pour qu'il n'y ait qu'une source.

Ce qui ne marchait pas, c'était la **construction** de la hachure. Elle était posée en lui passant
des listes de points et de bulges — le contour, puis le trou. Sur un motif `SOLID`, AutoCAD en
tirait par endroits une frontière **croisée** : d'où les coins blancs en triangle et la bande
diagonale en travers de la pièce, visibles sur la copie d'écran, alors que les contours
eux-mêmes étaient justes.

La hachure se construit maintenant **depuis les contours eux-mêmes**, par leurs identifiants :
c'est AutoCAD qui lit les courbes et détecte les îlots, ce qui est son métier. Trois conséquences,
chacune avec sa raison :

| | |
| --- | --- |
| la hachure est posée **après** son contour | elle a besoin de son identifiant, donc le contour doit déjà être dans la base |
| elle est renvoyée **au fond** par l'ordre d'affichage | sans cela, un solide posé en dernier masquerait le trait du mur, qui est justement ce qu'on regarde |
| elle n'est **pas associative** | un mur fusionné voit ses contours effacés et remplacés ; une hachure accrochée à un contour disparu est une hachure orpheline |

Deux défauts de la même famille partent avec :

- **après une fusion, seuls les contours pleins sont hachurés**, chacun avec ses trous. Les
  hachurer tous séparément remplissait les pièces ;
- **les hachures des murs absorbés sont effacées**. La fusion ne nettoyait que la boîte du mur
  qu'on venait de poser ; celles des murs qu'elle absorbait débordaient de cette boîte et
  survivaient à leur contour, si bien qu'on voyait deux remplissages l'un sur l'autre.

Le remplissage reste réglable par `MURCONFIG` — `Solide`, `Hachures` à 45°, ou `Aucun` —, et les
hachures à 45° gardent leur raison d'être : un solide **masque ce qui passe dessous**, et sur un
plan d'assainissement on a souvent besoin de voir une canalisation traverser un mur.

#### `CANALISATION` tuée par ses propres mots-clés

> `System.ArgumentException: Mismatched number of global and local keywords`

L'aperçu dynamique réglait l'invite du jig par `SetMessageAndKeywords`, qui prend **deux**
listes : le message avec ses mots-clés entre crochets, et la liste globale séparée par des
espaces. Cette méthode **relit** la première et exige qu'elle corresponde mot pour mot à la
seconde ; quand son analyse ne retrouve pas son compte, elle lève. `CANALISATION`, avec ses dix
mots-clés, tombait dessus et la commande mourait **avant le premier point**.

Les mots-clés passent maintenant par la **collection**, exactement comme dans l'invite simple :
c'est AutoCAD qui compose les crochets, et il n'y a plus deux listes à faire concorder.

Et le filet a été élargi : l'exception était une `ArgumentException` de .NET, pas une exception
d'AutoCAD — elle traversait donc le `catch` qui n'attrapait que les secondes, et emportait la
commande. Un aperçu qui échoue doit faire retomber sur l'invite simple, jamais arrêter le tracé.
Le message dit désormais pourquoi.

#### Une hachure à moitié construite restait dans le dessin

Quand la boucle du **trou** échouait, la boucle extérieure était déjà posée : il restait dans le
dessin une hachure qui couvrait **toute la pièce**, par-dessus le reste, puisque son renvoi au
fond n'avait pas eu lieu non plus. C'est ce qu'on voyait — une pièce noyée de solide.

Trois verrous : la hachure est **associative** (la recette qui tient quand les boucles sont
données par entités), son **nombre de boucles est vérifié** après évaluation, et à la moindre
défaillance elle est **effacée**. Pas de remplissage vaut mieux qu'une pièce noyée.

#### Le deuxième mur ne fusionnait plus

Un mur **fusionné n'a plus d'axe** : l'union de plusieurs murs n'en a pas un seul, et les XData
du résultat n'en portent aucun. La jonction ne le voyait donc plus. Le mur suivant restait là où
le clic était tombé, les deux corps ne se touchaient pas — et il n'y avait rien à unir. D'où
« le premier fusionne, les suivants non ».

On retrouve l'axe là où il est : à **une demi-largeur de la face**. Le point le plus proche du
contour donne la face, la normale rentrante donne la direction, la demi-largeur donne la
distance. Pour un pan droit, c'est exactement l'axe — et cela marche sur un contour en L comme en
rend une fusion.

#### Le vrai plantage de `CANALISATION` : quatre mots contre cinq

Mon correctif précédent visait le jig. Il était utile, mais ce n'était pas là. La faute est à
deux lignes du début de la commande :

```csharp
"\nType de canalisation [EauxPluviales/EauxUsees/EauPotable/Unitaire]: ",   // 4
"EauxPluviales EauxUsees EauPotable Unitaire Reseau"                        // 5
```

`Reseau` avait été ajouté à la liste globale — comme alias de l'ancien nom — **sans** l'être
entre les crochets. AutoCAD exige exactement le même nombre des deux côtés, et levait
`Mismatched number of global and local keywords` à la **première invite** : la commande mourait
avant le premier point. L'alias est donc affiché, ce qui a l'avantage de se voir.

Un audit a passé toutes les invites à deux listes du dépôt : **trois**, toutes accordées
maintenant.

#### Un mur fusionné devenait invisible — la fusion s'arrêtait au deuxième

> « les murs après le deuxième ne fusionnent pas. La règle c'est que les murs de même type
> doivent fusionner »

Une ligne, et elle coûtait la règle entière :

```csharp
return largeur > 0 && axePlat.Count >= 4;   // la relecture des XData d'un mur
```

Un mur **fusionné n'a pas d'axe** — l'union de plusieurs murs n'en a pas un seul. Cette
relecture le déclarait donc « pas un mur », et il disparaissait pour tout le monde : la fusion ne
le prenait plus comme candidat, la jonction ne le voyait pas, l'accrochage sur contour ajouté la
veille n'était **jamais atteint**. D'où : le premier mur fusionne, les suivants non.

Ce que cette relecture répond, c'est « est-ce un mur à moi ? ». La présence de l'axe est une
**autre** question, et chaque appelant se la pose désormais : `OUVERTURE` refuse de percer sans
axe — avec un message qui dit pourquoi —, `OFFSETAROD` retombe sur le contour plutôt que de
refuser, la fusion et la jonction n'en ont pas besoin.

#### Les hachures : une frontière, plus aucune détection

> « toujours le souci avec les hachures, inspire-toi des meilleurs logiciels du marché »

Ce que font les logiciels de bâtiment, c'est ne **pas** poser de hachure indépendante : le
remplissage fait partie du mur, donc rien ne peut se tromper d'îlot. J'ai essayé de m'en
approcher par le procédé classique du **trou de serrure** — une seule frontière qui fait le tour
du nu extérieur, saute au nu intérieur par un pont, en fait le tour en sens inverse et revient
par le même pont. La topologie en était juste : le banc le montrait par l'aire, 3,20 m² sur un
mur fermé de 4 m et 0,20 d'épaisseur.

**Et c'était une mauvaise idée, retirée depuis.** AutoCAD *dessine* le pont : un trait blanc
traversait la pièce, et plusieurs ponts convergeaient vers le même sommet. Un remplissage juste
qui ajoute un trait faux ne vaut pas mieux qu'un remplissage absent.

On en revient donc à ce qu'AutoCAD sait faire — **deux boucles et son analyse d'îlots** —, avec
les trois verrous ci-dessus. Ce qui la faisait échouer était ailleurs, et a été corrigé depuis :
les hachures laissées à moitié construites, les boucles d'une fusion hachurées une à une, les
reliquats des versions précédentes. Si elle échoue encore, la hachure est **effacée** et la
commande le dit : pas de remplissage vaut mieux qu'un trait parasite.

#### Reprendre le remplissage d'un plan déjà dessiné

Un plan tracé avec une version antérieure porte les hachures qu'elle posait, justes ou non, et
**elles survivent à la correction du code**. Redessiner les murs pour les corriger serait
absurde : `MURCONFIG` se termine donc par une question de plus.

> `Reprendre le remplissage de TOUS les murs du dessin [Oui/Non] <Non>:`

Elle efface **toutes** les hachures des trois calques `AH*` — ces calques n'existent que pour le
remplissage des murs, la charte le dit, donc rien d'autre n'y vit —, relit les contours de mur
**par type**, refait leur emboîtement et ne remplit que les **pleins**, chacun avec ses trous.
Une seule transaction : un seul `U` revient en arrière.

Elle sert aussi à changer d'avis sur tout un plan — passer de `Solide` à `Hachures` pour voir ce
qui circule sous les murs, puis revenir.

#### Le trait parasite : un trou qui s'ajoutait au lieu de se retrancher

> « voilà ce que j'obtiens, un trait parasite subsiste »

Le pont du trou de serrure était **visible**, et la pièce se remplissait. Les deux viennent de
la même erreur, et elle est à moi : je retournais le trou **systématiquement**, en pensant que
c'était cela qui le retranchait.

C'est le sens **relatif** qui compte. Les boucles que rend une union arrivent dans un ordre
quelconque : quand AutoCAD rendait déjà le trou à l'envers, le retourner le remettait dans le
sens du nu extérieur — il s'**ajoutait**. La pièce se remplissait, et le pont, n'étant plus la
frontière de rien, se voyait comme un trait en travers du plan.

Le sens est désormais **calculé** : l'aire algébrique du trou est comparée à celle du nu
extérieur, et le trou n'est retourné que s'il tourne déjà dans le même sens. Le banc vérifie les
quatre combinaisons — trou droit ou retourné, nu extérieur droit ou retourné — et les quatre
donnent la même aire de matière, 3,20 m².

#### Toute largeur se mesure sur le dessin

> « pour la largeur du mur il faut que tu ajoutes une option point pour définir la largeur en
> cliquant sur deux points sur le dessin » · « pareil pour les ouvertures et les portes »

C'est le geste du relevé : la largeur cherchée est **déjà dessinée** sur le fond de plan, et la
retaper après l'avoir lue ajoute une erreur de copie à une mesure. Un mot-clé `[P]oints` est
donc offert partout où une dimension se saisit :

| invite | ce que la mesure donne |
| --- | --- |
| `MURCONFIG` · largeur par défaut | la largeur, en cm |
| en cours de tracé · `[L]argeur` | la nouvelle largeur du segment |
| `OUVERTURE` · longueur | la longueur du percement |
| `PORTE` · choix du bloc | **le bloc le plus proche** de la baie relevée |

> **Pourquoi un mot-clé et non `GetDistance`.** AutoCAD sait déjà prendre une distance par deux
> points, mais toujours en unités de dessin — des mètres. Or ces invites se tapent en
> centimètres depuis toujours, et changer leur unité ferait saisir des murs de 20 m. Le mot-clé
> garde le clavier en centimètres et la souris en mètres, et la conversion est faite en **un
> seul endroit**.

Le cas de la porte est différent des trois autres, et c'est voulu : une porte n'a **pas** de
largeur libre. Le gabarit en porte quatre — percements 0,81 · 0,91 · 1,01 · 1,54 — et les
redimensionner déformerait le vantail et son arc de débattement. La mesure ne règle donc pas la
porte, elle la **choisit**, et l'écart est annoncé. Au-delà de **5 cm** — la moitié du pas du
catalogue, pas un chiffre inventé — la commande prévient qu'aucun bloc n'approche cette largeur
et renvoie vers `OUVERTURE`, qui perce sans bloc.

#### On n'efface que si le remplacement est prouvé complet

> « quand je dessine des murs qui traversent d'autres murs, tu les effaces »

Le recollage des arêtes rendues par l'union abandonne une chaîne qui ne se referme pas — mais
les arêtes qu'elle avait **consommées restent prises**, et elles ne reparaissent dans aucune
boucle. La fusion posait alors les boucles qu'elle avait, puis effaçait **tous** les contours
d'origine : un pan absent des boucles disparaissait sans remplaçant.

Un mur qui en traverse plusieurs produit beaucoup d'arêtes et beaucoup d'occasions qu'une chaîne
échoue : c'est exactement le cas signalé.

La règle est maintenant sans exception : **le nombre d'arêtes employées par les boucles doit
égaler le nombre d'arêtes à recoller.** Sinon rien n'est effacé, les murs restent tels qu'ils ont
été posés, et la commande dit le compte — « le recollage de l'union est incomplet (14 arêtes sur
17) ». Un mur mal fusionné se corrige ; un mur effacé se redessine.

#### Savoir quelle copie de la DLL tourne

Un bundle peut être installé à plusieurs endroits à la fois — `%APPDATA%`, `%PROGRAMDATA%`,
`Program Files` — et AutoCAD n'en charge **qu'un**. Remplacer la mauvaise copie donne alors
exactement le symptôme d'une mise à jour qui n'aurait servi à rien : les commandes répondent,
mais c'est l'ancienne version qui répond. Et avec deux bundles portant le même `ProductCode`,
rien ne dit lequel gagne.

La seule façon de trancher, c'est de demander à l'assembly chargée **où elle est**. Le démarrage
et `AIDE` affichent désormais son chemin complet et sa date :

```
DLL chargee du 05/12/2026 14:02 : C:\ProgramData\Autodesk\ApplicationPlugins\AutoCADExtensions.bundle\Contents\net48\AutoCADExtensions.dll
```

Le chemin dit quelle copie a gagné, la date dit si c'est bien la dernière livrée.

#### Le rechaînage repart par le virage le plus serré

> « des éléments de mur qui ne fusionnent pas »

AutoCAD fait le booléen ; ce qui revient au code, c'est de **recoller** ce qu'il rend — un
contour éclaté en segments et en arcs, dans un ordre quelconque. Ce recollage était glouton : à
chaque sommet il prenait la *première* arête libre rencontrée dans l'ordre du tableau.

Tant que tous les sommets sont de degré deux — une arête qui arrive, une qui repart — ce choix
est le seul possible. Mais l'union de deux murs produit des sommets de **degré quatre** : le
point où deux contours se touchent sans se recouvrir, c'est-à-dire exactement un angle de pièce
où arrive une cloison. Là, deux continuations existent, et « la première du tableau » revient à
tirer à pile ou face.

Le mauvais choix traverse d'un contour à l'autre et rend un **huit** : une polyligne qui se
recoupe elle-même. Le reste des arêtes ne se referme alors plus, la chaîne est abandonnée — et
la fusion s'arrête. Le banc le montre : sur trente ordres de départ du même couple de contours,
l'ancien recollage rendait un huit une fois sur deux.

La règle est maintenant celle du **parcours de face**, celle des moteurs de géométrie planaire :
au sommet, on repart par l'arête dont la tangente fait le **virage le plus serré** par rapport à
celle d'où l'on vient. On longe la frontière au lieu de la traverser. Pour un arc, la tangente
n'est pas la corde : c'est la corde tournée du demi-angle au centre, soit 2·arctan(bulge).

Trois garde-fous s'y ajoutent :

- une boucle qui **repasse par un sommet déjà vu** est refusée, et le chemin cherche ailleurs ;
  on ne s'y résout qu'en dernier recours, pour les géométries qui se pincent vraiment ;
- une chaîne qui ne se referme pas **rend** les arêtes qu'elle avait prises, au lieu de les
  garder — c'est ce qui faisait disparaître des pans entiers ;
- le retour arrière a un **budget** : sur un plan chargé, mieux vaut abandonner une boucle (rien
  n'est effacé) que faire attendre.

#### La parité de l'emboîtement ne vaut que sur la pile entière

> « des éléments de mur qui ne se dessinent pas mais font disparaître une partie des murs
> existants »

Un mur fermé est posé en deux contours : le nu extérieur, et le nu intérieur qui est le vide
qu'il entoure. On les distingue par la **parité de la profondeur** d'emboîtement — profondeur
impaire, c'est un trou, et il se soustrait de son parent.

La règle est juste, **à condition que toute la pile soit là**. Or l'union ne rassemblait que les
contours qui se *touchent*. Une cloison dessinée dans une pièce touche le nu **intérieur** de la
pièce, et pas son nu extérieur. La pile vue par le calcul était donc « cloison dans le nu
intérieur » : profondeur un, parité impaire — **la cloison était prise pour un trou et
soustraite**. Elle ne se dessinait pas, et elle creusait au passage le mur qu'elle touchait.

Le cas ne se produit que pour une cloison qui **ne traverse pas** la pièce de part en part : une
cloison traversante a ses quatre sommets sur le bord du nu intérieur, et l'emboîtement ne
tranchait pas. Une cloison qui s'arrête au milieu a, elle, deux sommets franchement à
l'intérieur — et c'est ce qui la condamnait.

La fusion **ferme maintenant la pile** avant de calculer : elle va chercher au dessin les
contours du même type qui emboîtent ce qu'elle tient, et ceux qu'il emboîte, de proche en proche
jusqu'à ce que plus rien ne s'ajoute. Avec le nu extérieur dans le calcul, la même cloison est à
la profondeur deux : parité paire, c'est un plein.

Et le gain est double, parce que l'anneau complet entre alors dans l'union : la cloison peut
enfin **fusionner avec la pièce**, ce qu'elle ne pouvait pas faire contre un simple nu intérieur.

#### Chaque boucle doit être posée avant qu'on efface quoi que ce soit

La fusion posait les boucles rendues par le recollage, puis effaçait les contours d'origine dès
qu'**une seule** polyligne avait pu être construite. Une boucle refusée en cours de route laissait
donc un trou dans le dessin. La condition est maintenant que **toutes** les boucles soient
posées : sinon ce qui venait d'être posé est retiré, rien n'est effacé, et la commande dit le
compte.

### La jonction par l'axe — ce que font les autres logiciels

> « inspire-toi des autres logiciels qui arrivent à dessiner des murs pour améliorer ta fonction »

Ce qu'ils font tous, sous des noms différents — *wall cleanup* dans AutoCAD Architecture, *wall
join* dans Revit, connexion dans ArchiCAD — tient en une phrase : **un mur ne se raccorde pas par
ses faces, il se raccorde par son axe.** Quand on amène un refend sur un pan existant, ils ne
laissent pas le nouveau mur s'arrêter où le clic est tombé : ils prolongent son axe **jusqu'à
l'axe du mur rencontré**.

C'est ce qui manquait ici, et c'est ce qui rendait la fusion inopérante au moment où elle aurait
servi : un clic à deux centimètres près laissait un interstice ou un dépassement, donc deux corps
qui ne se touchent pas, donc rien à unir.

Désormais, le **premier et le dernier point** du tracé rejoignent l'axe du mur de même type dans
le corps duquel ils tombent. Trois limites, toutes volontaires :

| | |
| --- | --- |
| la distance de nettoyage | la **demi-largeur du mur rencontré**, plus le millimètre de contact. Ce n'est pas un réglage inventé : c'est l'épaisseur du mur, qui est une mesure. Un mur plus épais attrape de plus loin, et c'est juste — son corps est plus large |
| les bouts seulement | un sommet intermédiaire qui frôle un mur n'est pas une jonction, c'est un mur qui en **longe** un autre ; le déplacer trahirait le relevé |
| jamais sur un tracé fermé | il n'a pas de bout libre |

Le déplacement est **annoncé** en ligne de commande, en centimètres : un point qui bouge sans
explication est pire qu'un point qui ne bouge pas.

#### Le premier point s'accroche tout de suite

Un mur qui **commence dans l'épaisseur** d'un autre est le cas courant d'un refend. Accroché
seulement à la fin du tracé, il faisait mentir l'aperçu : on dessinait un mur partant du clic, et
on en obtenait un partant de l'axe du mur rencontré. Le premier point rejoint donc l'axe **dès
qu'il est posé**, et tout ce qui suit — l'aperçu, les guides, la longueur affichée — porte sur le
point réel. Le dernier point, lui, ne peut s'accrocher qu'à la fin : on ne sait qu'il est le
dernier qu'une fois le tracé terminé.

Le résultat attendu d'un refend amené sur un pan existant est un **T franc** : le morceau de face
du mur porteur compris entre les deux faces du refend disparaît, parce que l'union n'a plus de
bord à cet endroit. Le banc porte cette configuration exacte.

### La fusion des murs — ce qui fermait mal

Un mur était posé en **un contour par tronçon** : chaque changement de largeur, chaque arc,
chaque commande ouvrait sa propre polyligne fermée. Deux pans qui se touchent restaient donc
deux objets, et leurs faces se croisaient dans l'angle — d'où le liseré en coin et
l'échancrure qu'on voit dès qu'un refend arrive sur un pan existant.

**La fusion unit ces contours**, et c'est elle qui ferme le mur : l'union de deux contours qui
se chevauchent n'a plus de face intérieure dans le recouvrement, donc plus de trait en travers.
Elle joue à la fin de chaque tracé, sur les contours du mur **et** sur les murs déjà au dessin
qu'il touche.

#### Un mur ne fusionne qu'avec un mur du même type

Les murs de sous-sol entre eux, ceux de RDC entre eux, les cloisons entre elles. **Jamais l'un
avec l'autre** : ils n'ont ni le même calque (`A220` / `A210` / `A230`), ni la même hachure
(`AH2` / `AH1` / `AH3`), ni la même hauteur — et une entité ne porte qu'un calque. Fusionner
une cloison dans un mur de RDC la ferait disparaître du **relevé**, pas seulement de l'écran.
Le muret suit la même règle, sur `A800`.

Le type se lit aux **XData**, pas au calque : une polyligne posée sur `A210` par quelqu'un
d'autre n'a pas ces XData et n'entre donc jamais dans l'union. Un contour n'y entre que s'il
est **fermé**, porte les XData de mur de cette extension, est du **même type**, et que sa boîte
englobante chevauche celle du mur posé à **1 mm** près.

#### Qui fait quoi

L'union booléenne est faite par **AutoCAD** (`Region.BooleanOperation`) : une union de polygones
écrite à la main se trompe sur les cas tangents, AutoCAD la fait exactement. Ce qui revient au
code, c'est de **recoller** ce qu'AutoCAD rend — un contour éclaté en segments et en arcs, dans
un ordre et des sens quelconques. Ce rechaînage est **pur et tenu par le banc** :
`ChainerBoucles` remet les arêtes bout à bout, rend plusieurs boucles quand l'union en a
plusieurs, inverse le **bulge** d'un arc parcouru à l'envers, et **abandonne** une chaîne qui ne
se referme pas — un contour ouvert n'est pas un mur.

> **Si la fusion échoue, rien n'est effacé.** Les contours d'origine ne disparaissent
> qu'**après** que les boucles unies ont été posées. Une région qui ne se crée pas, une boucle
> qui ne se ferme pas : le mur reste tel qu'il a été tracé, et la commande le dit.

La hachure suit : les remplissages des contours disparus sont effacés et refaits sur le
nouveau contour, sans quoi l'ancien remplissage dépasserait du nouveau trait.

### La justification

Le tracé cliqué n'est pas forcément l'axe du mur.

- **axe** — le mur déborde symétriquement de part et d'autre du tracé ;
- **face extérieure** — le tracé cliqué **est** la face extérieure, le mur part vers l'intérieur ;
- **face intérieure** — l'inverse.

C'est ce qui permet de suivre un nu de façade relevé au lieu de deviner l'axe. La
justification est conservée d'une commande à l'autre dans la session.

### Changer la largeur en route

Après `L` et la nouvelle largeur, la commande demande **quelle face reste affleurante**.
Trois réponses :

1. **un clic du côté voulu** — le plus direct : on montre la face qui ne doit pas bouger ;
2. **`A`** — axes alignés, le mur s'épaissit symétriquement ;
3. **Entrée** — reconduit la justification courante.

Un côté cliqué est **prioritaire** sur la justification globale. C'est la règle du C# d'origine,
conservée par l'app (`alignmentDelta`, commentaire « C# Side ≠ 0 ») et reportée telle quelle.

### Deux refus à la saisie

- un point **confondu** avec le précédent (à moins de 1 mm) est ignoré ;
- un angle au sommet **inférieur à 15°** est refusé : le raccord se replierait sur lui-même et
  le contour deviendrait faux. Même seuil que l'app (`CORNER_MIN_DEG`).

### Comment le mur est dessiné

**Un contour unique par tronçon de largeur constante**, et non un rectangle par segment.
C'est le point qui change tout : un rectangle par segment ne se raccorde à rien — à chaque
angle, les deux rectangles laissent une **encoche en V** du côté saillant et se chevauchent de
l'autre. Le contour, lui, suit les deux faces décalées **en onglet** (`MurRules.ContourTroncon`,
port de `buildContour`), donc les angles se ferment d'eux-mêmes.

Un changement de largeur ouvre une **frontière** : le tracé se découpe en tronçons
(`DecouperTroncons`, port de `buildVariableRuns`), chacun avec son propre axe décalé.

### Les patchs de raccord

À la frontière entre deux tronçons, les deux bouchons ne se font pas face : l'union des contours
laisse un vide. `MurRules.PatchsDeRaccord` (port de `buildBoundaryPatches`) y pose un polygone
convexe couvrant les quatre coins des bouchons, plus le **point d'onglet** du côté saillant.

Deux comportements à ne pas « corriger », parce qu'ils sont justes :

- **tronçons en ligne droite ⇒ aucun patch.** Les quatre coins sont alors alignés, l'aire est
  nulle, et il n'y a effectivement rien à combler : le mur fait un **ressaut** dans son contour,
  ce qui est la bonne géométrie ;
- **onglet trop long ⇒ pas de point d'onglet.** Au-delà de `4·(hwA + hwB)`, l'onglet part à
  l'infini dans les angles très fermés ; on garde les quatre coins, ce qui donne un **chanfrein**.

### Le repli

Si un décalage de face échoue (segment de longueur nulle), le tronçon retombe sur un rectangle
par segment — comme `segmentRectangles` dans l'app. Moins beau, mais un mur dessiné vaut mieux
qu'un mur manquant, et le message le signale.

## `OFFSETAROD` — dessiner un parallèle

Sélectionner un élément, donner une distance (**10 cm par défaut**), cliquer du côté voulu.

### Ce que l'`OFFSET` d'AutoCAD ne fait pas

La commande native copie la géométrie sélectionnée **telle quelle**. Pour un mur, l'entité
dessinée est son **contour** : la copier décalée donne une forme qui n'est le contour de rien —
ni la bonne largeur, ni les bons raccords, ni les XData. Pour une canalisation, elle copierait
le trait mais ni la flèche, ni l'étiquette, ni le matériau.

`OFFSETAROD` décale l'**axe**, puis **recrée un vrai élément AROD** :

| Élément reconnu | Ce qui est reposé |
|---|---|
| **mur** (XData `AUTOCADEXT_WALL`) | contours en onglet + patchs, même largeur, même calque — par le **même code** que `MURRDC` |
| **canalisation** (XData `AUTOCADEXT_PIPE`) | trait à 0,03, flèche et étiquette, même matériau et même Ø |
| polyligne quelconque | décalée telle quelle sur son calque — et la commande le dit avant de le faire |

### Pourquoi l'axe d'un mur est désormais enregistré

Sans lui, un mur n'est pas décalable : son entité dessinée est un contour. `AddWallXData`
stocke donc l'axe, un point par sommet (code DXF 1010). **Un mur tracé avant cette version n'a
pas son axe** : il tombera dans le cas « polyligne quelconque », et la commande propose de le
retracer. C'est dit à l'écran, pas deviné.

### Le côté se lit au clic

C'est le segment **le plus proche** du clic qui décide, pas le premier — ce qui rend le geste
naturel sur un tracé en L : on clique à côté du segment qu'on regarde.

### Deux offsets dans le dépôt, et c'est voulu

`MurRules.DecalerTrace` décale un tracé qu'on vient de **saisir** (un décalage par segment, et
il **refuse** un segment de longueur nulle — c'est une saisie fautive). `OffsetRules.DecalerPolyligne`
décale un dessin **existant** (une distance et un côté uniques, et il **recopie** un sommet
double au lieu de refuser — un dessin réel en contient).

Leur **arithmétique**, elle, doit rester identique. Un test l'épingle sur 40 combinaisons de
tracés, distances et côtés : si l'une dérive, le banc le dit.

## `DEFAUT` — annoter un défaut

### Une ligne de repère, pas un texte posé

Relevé dans le gabarit : `A700-OBSERVATIONS` porte **34 MULTILEADER** contre une poignée de
MTEXT isolés. C'est la convention du plan, et elle a une raison — la flèche désigne le défaut
sur la canalisation, le texte va où il reste de la place. Hauteur **0,12**, la hauteur dominante
des observations du gabarit (ni les 0,17 des canalisations, ni les 0,2 des ouvrages).

Si le dessin refuse la ligne de repère (style absent), repli sur un MTEXT et un trait de rappel
— et la commande le dit.

### Deux façons de désigner le défaut

| Mode | Geste | Quand |
|---|---|---|
| `Point` | un clic | on sait où c'est sur le plan |
| `Metrage` | sélectionner la canalisation, donner la distance depuis l'amont | c'est ainsi que le relevé d'inspection note les défauts |

Le métrage suit le **tracé**, pas le vol d'oiseau : à 5 m sur un coude 3-4-5, on est à 2 m sur la
seconde branche. Au-delà de la longueur du tracé, le défaut est posé à l'extrémité **et c'est
signalé** — pas une étiquette au hasard.

### Plusieurs défauts d'un coup

La saisie boucle : un défaut par ligne dans l'étiquette, séparés par `\P` comme le gabarit le
fait déjà (« dépôt dur \P incrusté »).

Le catalogue est le **vocabulaire contrôlé AROD** (`vocabulaire_controle_arod.md` §3), treize
libellés extraits des menus déroulants des trames Word de référence. `Autre` laisse saisir un
libellé libre — le gabarit lui-même en contient (« colerette fissurée », « dégradation totale du
revêtement »).

### Le marquage : l'annotation sait de quel tronçon elle parle

Chaque annotation porte dans ses XData le **handle** de la canalisation concernée. C'est ce
qui rend la couverture d'inspection calculable par `COTATION ITV`.

| Mode | Coût du marquage |
|---|---|
| `Metrage` | **gratuit** — le tronçon est déjà désigné pour relever la distance ; il suffisait de ne plus jeter la sélection |
| `Point` | une **touche** — le tronçon est demandé, et `Entrée` passe |

> **La polyligne est vérifiée, pas seulement son type.** L'invite d'AutoCAD ne sait filtrer
> que sur la classe : un mur est une polyligne comme une canalisation. La seule marque fiable
> est la **donnée** que `CANALMODIF` enregistre, et c'est elle qui est lue — marquer une
> annotation du handle d'un mur serait **pire** que de ne pas la marquer, car la couverture
> compterait un tronçon qui n'existe pas. Quand la polyligne n'en porte pas, la commande le
> dit et n'invente rien.

La commande annonce ce qu'elle a fait, dans les deux cas : `Marquée sur la canalisation 1A4`,
ou `⚠ Non marquée, faute de canalisation désignée`.

### Deux champs demandés, jamais déduits

- **la sévérité** 1–5 (EN 13508-2) : le catalogue qui associe une note à chaque défaut vit dans
  l'app (`obsSev`) et n'est pas porté ici. La deviner serait inventer une donnée ;
- **la famille** (structurel / étanchéité / fonctionnement hydraulique) : le vocabulaire donne
  les treize défauts **et** les trois familles, mais **pas la correspondance** entre eux.

Les deux sont facultatifs : Entrée les laisse de côté.

## Les 27 calques

Relevés dans la table `LAYER` du gabarit. **Aucun autre nom n'est admis**, à UNE exception
près, dite plus bas : `CalquesArod.Existe` le vérifie, et le banc de test rejoue toutes les
combinaisons que le code peut produire.

| Famille | Calques |
|---|---|
| Bâtiment | `A210-MURS RDC` · `A220-MURS SSOL` · `A230-CLOISONS CAVES` |
| Hachures | `AH1-HACH MURS RDC` · `AH2 HACH MURS SS` · `AH3-HACH MURS CLOISONS` · `AH4-ESP VERTS` |
| Canalisations | `A510-CANA EU ENT` · `A520-CANA EU ELEV` · `A530-CANA EP ENT` · `A540-CANA EP ELEV` · `A550-CANA UNITAIRE ENT` · `A560-CANA UNITAIRE ELEV` · `A570-CANA ENT SUPPOSE` · `A580-CANA ELEV SUPPOSE` |
| Ouvrages, textes | `A600-ELEMENT ASSAINISSEMENT` · `A600-REGARDS` · `A700-OBSERVATIONS` · `AT1-TEXTE` |
| Aménagement | `A800-AMENAGEMENT EXTERIEUR` · `A801-AMENAGEMENT INTERIEUR` |
| Fond de plan | `A001-IMAGE` · `A002-CADASTRE` · `A002-LEGENDE` · `A005-CARTOUCHE` |
| AutoCAD | `0` · `Defpoints` |

**Deux pièges à connaître :**

- **`AH2 HACH MURS SS` a une ESPACE** après `AH2`, là où ses deux voisins ont un tiret.
  C'est ainsi dans le gabarit ; le « corriger » créerait un 28ᵉ calque que rien ne connaît.
- **`A600-REGARDS` ne porte aucun INSERT** dans le gabarit : les regards réels sont sur
  `A600-ELEMENT ASSAINISSEMENT`. Deux documents du dépôt affirment le contraire, à tort.

### La seule exception : `A610-COTES OUVRAGES`

Le gabarit **ne porte aucun calque de cotation** — j'ai relevé ses 27, aucun nom ne parle de
cote. Mais `arod-design-system.js` en déclare deux, et le relevé croisé est net : ce sont
**exactement les deux seuls** calques que le design system déclare et que le gabarit n'a pas.

| Calque | ACI | Type de ligne | Usage déclaré |
|---|---|---|---|
| `A610-COTES OUVRAGES` | 5 | `Continuous` | cotes des ouvrages |
| `A611-COTES OFFSETS` | 6 | `CACHE` | cotes d'offset (inspection TV) |

L'explication tient : **un gabarit ne contient pas de cotes**, parce qu'une cote se dessine, ce
n'est pas du mobilier de fond de plan. Le nom suit la nomenclature `Annn-` de la charte, et
`A610` est le voisin immédiat de `A600-ELEMENT ASSAINISSEMENT`.

C'est donc une **autorité de la charte, pas une invention** — mais une autorité plus faible que
le gabarit, et traitée comme telle : `A610` n'est **pas** dans les 27, `COTATION` le **crée**
avec la couleur du design system, et un test vérifie qu'il n'a pas été glissé dans la liste.
`A611` n'est pas utilisé : l'extension ne fait pas de cote d'offset TV.

## Architecture

```
AutoCADExtensions/
  ExtensionApplication.cs      point d'entrée (IExtensionApplication) + commande AIDE
  GlobalUsings.cs              alias Application -> ApplicationServices.Core
  Modules/
    CalquesArod.cs             ★ PUR — les 27 calques, source de vérité
    TypesDeLigne.cs            garde-fou des types de ligne du gabarit
    TypesDeLigneNoms.cs ★      les noms des motifs, extraits pour le banc
    OffsetRules.cs ★           décalage d'un tracé existant      · OffsetCommands.cs
    AmenagementRules.cs ★      muret / clôture / bordure         · AmenagementCommands.cs
    DefautRules.cs ★           catalogue et étiquettes de défaut · DefautCommands.cs
    GuidesRules.cs ★           aides de tracé                    · GuidesDessin.cs (jig)
    Batiment/                  WallConfig, WallCommands, MurRules ★, MurArc ★, MurDessin,
                               HachureMurRules ★,
                               OuvertureRules ★, OuvertureCommands,
                               EtageRules ★, EtageCommands
    Canalisations/             CanalisationRules ★PUR, CanalisationConfig, PipeConfig, PipeCommands,
                               DiametresRules ★, EtiquetageRules ★, PenteRules ★,
                               CoteProfondeurRules ★, RegardCoteRules ★,
                               EspacementRegardsRules ★,
                               ChangementDirectionRules ★, RupturePenteRules ★,
                               CouvertureRules ★, LitDePoseRules ★,
                               GrillageRules ★, TrancheeRules ★,
                               EnrobageRules ★, RemblaiRules ★, CompactageRules ★,
                               DeblaiRules ★, RefectionRules ★, ChantierRules ★,
                               RecolementRules ★, EssaisRules ★, ItvRules ★,
                               CurageRules ★, EntretienRules ★,
                               LimiteProprieteRules ★,
                               RegardBranchementRules ★, TeVisiteRules ★,
                               BlocsPiecesNoms ★, SiphonParcoursRules ★,
                               SiphonSolRules ★, GrilleAvaloirRules ★,
                               CaniveauRules ★, RegardVisiteRules ★,
                               TamponRules ★, PiedDeChuteRules ★,
                               BoiteBranchementRules ★,
                               DispositifRaccordementRules ★,
                               MaterialisationRules ★,
                               BranchementRectiligneRules ★,
                               EquipementPrivatifRules ★,
                               ModificationPubliqueRules ★,
                               DefautsBranchementRules ★,
                               EtudeJusquAuBranchementRules ★,
                               ContrebasEgoutRules ★, AntiRefoulementRules ★,
                               NombreBranchementsRules ★,
                               BranchementClandestinRules ★, EmprisePriveeRules ★,
                               SymbolesConstatsRules ★, PreTraitementRules ★,
                               BroyeurRules ★, PiscineRules ★, StockageRules ★,
                               CalquePublicRules ★, AepRules ★, RejetsInterditsRules ★,
                               EffluentsNonDomestiquesRules ★,
                               ControleEtConformiteRules ★,
                               DiametreTerritoireRules ★, EtudeSolRules ★,
                               MurFusionRules ★, MurFusion,
                               TraceAssisteRules ★, SymboleChangementRules ★,
                               EntretienReparationRules ★,
                               RaccordRules ★,
                               BranchementRules ★, BranchementCommands, CanalModifCommands
    VRD/                       VoirieRules ★, VRDConfig, VRDCommands
    Assainissement/            ColonneRules ★, RegardRules ★, AssainissementRules ★,
                               FilEauRules ★, FilEauCommands, ReseauLecture,
                               FosseRules ★, FosseCommands,
                               CoupeRules ★, CoupeCommands,
                               CotationRules ★, CotationCommands,
                               OuvrageCarre, OuvragePonctuel, AssainissementDraw,
                               *Config, *Commands
tools/
  Tests/                       banc de test des règles (lie les fichiers ★)
  InventaireCommandes/         vérifie que les [CommandMethod] existent dans la DLL
  GuideSymboles/               dessine la planche du guide DEPUIS la charte ★
AutoCADExtensions.bundle/      chargement automatique (PackageContents.xml)
```

★ = fichier **pur**, sans type AutoCAD, donc compilé et testé par le banc.

## Ce qui a été corrigé, et ce qui reste faux

### Corrigé

| Défaut | Ce qui se passait |
|---|---|
| `eKeyNotFound` sur les canalisations | un « raccordement automatique » posait un cercle à chaque coude sur un calque `RACCORDS` **jamais créé**. Ne se déclenchait qu'avec un coude — d'où l'impression que seules les EU plantaient. Fonction **retirée** : ce cercle n'existe dans aucun plan AROD |
| Calques inventés, 3 modules | `EAUX_USEES`, `MURS_RDC`, `ROUTES`… au lieu de la série `A5x0`/`A2x0`. Un plan sur un calque inventé est invisible pour la chaîne de relecture |
| Largeur de trait = diamètre | `diamètre / 1000`, soit 0,11 m pour un DN 110. Le gabarit trace **0,03 fixe**, quel que soit le diamètre |
| Pas de matériau | la commande ne le demandait pas et l'étiquette n'existait pas |
| Pas de flèche | le bloc `Flèche canalisation` **porte** l'étiquette (ATTDEF `CANA`, défaut `F%%C100`) et n'était jamais inséré |
| Deux façons d'écrire Ø | `\U+00D8` ici, caractère `Ø` là. Le gabarit n'a **aucun** échappement : c'est le caractère. Trouvé par le banc de test |
| Étiquette en double | les blocs dynamiques `R01Carre`/`G01grille` embarquent **leur propre** MTEXT figé ; on en ajoutait un second |
| Réglage mort | `CANALCONFIG` annonçait « Raccordement auto : Activé » pour un réglage qui ne pilotait plus rien |
| `CULOTTE` inventée | un bloc de deux traits de **50 et 100 unités** et un texte de 2,5 m, sans aucun rapport avec la canalisation. **Refondue** : voir plus bas |
| Calques VRD inventés | `VOIRIE` écrivait sur `ROUTES`, `RUES`, `CHEMINS`, `PARKINGS`, `AXES_VOIRIE`, `MARQUAGE_SOL`. Tout est passé sur `A800-AMENAGEMENT EXTERIEUR` |
| `VOIRIE` échouait | elle posait les types de ligne `CENTER` et `DASHED`, **absents** du gabarit. Affecter un type de ligne absent lève `eKeyNotFound` : la commande plantait dans un dessin AROD |
| `Standards` inventés | une classe « Standards de voirie française » (largeurs minimales, rayons de courbure, pentes maximales) sans aucune source, et utilisée par rien. Supprimée |
| `RACCORDER` jamais relue | six défauts, dont trois destructeurs : pas de recherche des bouts les plus proches, perte de TOUS les arcs, aucun contrôle de distance, écrasement des données du second, étiquette orpheline, sens d'écoulement muet. **Refondue** |
| Un attribut orphelin | en retirant l'ancienne `CULOTTE`, `[CommandMethod("CULOTTE")]` se serait appliqué à la méthode SUIVANTE : `RACCORDER` aurait répondu aux deux noms. Attrapé à l'inventaire |
| Le guide perdait deux modes | l'extracteur de l'`AIDE` coupait chaque appel au premier `;` — y compris **à l'intérieur d'un littéral**. Les lignes de `Points` et de `ENTretien` disparaissaient du guide, et son tableau annonçait 58 modes pour 61. L'extracteur compte désormais les parenthèses |
| « aucun calque ne le porte » | `RegardBranchementRules` le disait du tracé public, et `A590-CANA PUBLIC` existe depuis. Ce qui manque est le **relevé**, pas le calque |
| « aucun symbole de clapet » | le commentaire de la famille `Dispositif` d'`AntiRefoulementRules` le disait encore. Le clapet a son symbole : un clapet posé **répond** désormais à la question, même sans étage déclaré |
| « aucun bloc, aucun calque » (gestion EP) | item (4) du hors-contrôle de `GrilleAvaloirRules`. Les trois dispositifs ont leur symbole ; ce qui reste hors contrôle est le **dimensionnement** |
| « AUCUN SYMBOLE » (prétraitement) | `EntretienRules` le disait du bac à graisse et du séparateur. `COTATION SYMbole` les pose, et `REParation` les compte |
| Le rappel promettait trop | pendant un tracé de mur, la ligne de rappel annonçait `[T]ype` sur un **muret** — qui n'a pas de type à cycler — et `[D]euxFaces` **après** le premier point, alors que l'invite refusait les deux. L'invite et le rappel partagent désormais une seule liste, décidée dans `MurRules.OptionsDuTrace` et rejouée au banc |
| Ligne `Défauts` non barrée | le tableau des portages de l'app la donnait encore à faire, alors que `DEFAUT` existe depuis longtemps — la page HTML, elle, l'avait barrée |

### Encore faux

**Rien.** La liste est vide.

Les 31 commandes ont toutes été relues, aucune ne produit de dessin hors charte ni de
géométrie inventée, et le dernier poste — les trois calques de hachures exposés mais
inutilisés — est traité (voir *Les hachures de mur*).

**Et plus rien n'est en attente de source.** Les trois diamètres `a_verifier` que je citais
encore — « acier EN 1123-2, PP EN 1451-1, cuivre, qui demandent des normes payantes » —
étaient une erreur sur les trois points : voir *Les diamètres par matériau*.

> Les fosses et bassins, que j'avais aussi notés bloqués, ne le sont plus non plus : dans les
> deux cas le relevé a montré que la question était mal posée. Voir *Les fosses et les bassins*.

## Murs courbes — comment ça marche

Le mode **`[A]rc`** de `MURRDC` / `MURSOUSOL` / `CLOISON` fait de chaque point suivant un arc
au lieu d'un segment droit. Deux cas :

- **il y a déjà un segment** : l'arc part **tangent** à lui, donc les courbes s'enchaînent sans
  cassure. Un seul clic suffit ;
- **c'est le premier segment** : il n'y a aucune tangente à hériter, alors la commande demande
  un **point intermédiaire** et fait passer l'arc par les trois points.

Un arc est stocké comme AutoCAD le stocke : un **bulge** par segment, `tan(balayage / 4)`.
Zéro = segment droit, positif = l'arc tourne vers la gauche du sens de tracé.

**Ce qui rend l'épaisseur juste.** Décaler un arc concentriquement **conserve son balayage**,
donc son bulge : seules les extrémités glissent le long du rayon. Les deux faces d'un mur
courbe sont donc deux arcs *concentriques* dont les rayons diffèrent exactement de la largeur
— pas une suite de cordes qui pincerait le mur dans les virages. Le banc de test le vérifie
sur un quart de cercle : faces de rayon 0,9 et 1,1 pour un mur de 20 cm sur un axe de rayon 1.

| Fichier | Rôle |
|---|---|
| `Modules/Batiment/MurArc.cs` | **pur** — `DonneesArc`, tangentes, `BulgeTangent`, `BulgeTroisPoints`, `RayonArc`, `Offset`, `Inverser` |
| `MurRules.ContourTronconArc` | contour fermé d'un tronçon courbe, **un bulge par sommet** |
| `MurDessin.PolyligneFermee(Chemin)` | pose les bulges sur la polyligne |

**Les trois refus, et pourquoi ils existent plutôt qu'un dessin faux :**

1. **rayon ≤ demi-largeur** → point refusé à la saisie. La face intérieure se recouperait ;
   il n'existe aucun contour correct, autant le dire tant que l'utilisateur peut viser plus large ;
2. **point à plus de 165° de la tangente** → l'arc se replierait en boucle presque fermée ;
   le segment est tracé **droit**, avec un message ;
3. **offset qui se scinde** (segment inversé, arc dont le balayage change de signe) →
   `MurArc.Offset` rend `null` et le dessin retombe sur son repli, exactement comme l'app.

**Report dans les XData.** Les bulges voyagent dans le **Z des sommets de l'axe** : le Z du
sommet `i` porte le bulge du segment `i → i+1`. C'est la convention d'un sommet de polyligne
AutoCAD, et elle a un effet utile — un mur enregistré par une version antérieure a des Z nuls,
donc des bulges nuls, c'est-à-dire la bonne valeur pour un mur droit. **Rien à migrer.**
C'est ce qui permet à `OFFSETAROD` de décaler un mur courbe *en restant courbe*.

## Lignes de guidage — comment ça marche

La touche **`G`** (active par défaut) allume l'aperçu dynamique : pendant que la souris
bouge, l'extension affiche en **vert** les lignes de guidage et ajuste le point avant même
le clic. C'est le repérage polaire et objet d'AutoCAD, mais nourri par **la géométrie déjà
dessinée** plutôt que par des angles fixes.

**Trois étapes, et l'ordre compte :**

1. **direction** — la direction candidate la plus proche à ≤ **2°**. Le point est reprojeté
   à la **même distance** de l'ancre : on corrige l'angle, jamais la longueur, parce que
   c'est d'abord une longueur qu'on vise à l'écran. Demande un point de départ, et se tait
   en mode arc, où la tangente décide déjà de la direction ;
2. **alignement** — un point clé qui partage le X ou le Y, ou le **prolongement** d'une face
   au-delà de son extrémité ;
3. **combinaison** — si une direction est accrochée, le point devient l'**intersection** du
   rayon et de la meilleure ligne d'alignement. C'est le geste le plus utile de tous : suivre
   l'horizontale *et* s'arrêter pile sous un angle de mur existant.

**Les candidates.** Quatre directions sont toujours proposées — 0, 45, 90, 135° — même dans
un dessin vide. S'y ajoutent les directions des faces droites trouvées, dédoublonnées à
**0,5°** : sans ce filtre, un plan un peu fourni propose des dizaines de directions à 0,1°
l'une de l'autre et l'accrochage devient un tirage au sort.

**Les points clés** d'une face sont son **début** et son **milieu** — jamais sa fin, qui est
le début de la suivante. Sur un contour fermé, tous les sommets sont donc couverts sans
doublon.

| Réglage | Valeur | Pourquoi |
|---|---|---|
| tolérance angulaire | 2° | assez pour rattraper la main, trop peu pour voler un angle voulu |
| tolérance positionnelle | **1 % de la hauteur de vue** | suit le zoom : une aide doit rester à distance constante *à l'écran* |
| dédoublonnage | 0,5° | voir ci-dessus |
| plafond de récolte | 20 000 faces | au-delà, chaque mouvement coûterait plus que le confort apporté — et c'est **dit** |
| intersection direction × alignement | ≤ 3 × tolérance | une face quasi parallèle au rayon la coupe à des kilomètres ; sans ce garde-fou le point partirait à l'autre bout du plan |

**Ce qui n'est pas récolté, et pourquoi :**

- **les calques gelés ou éteints.** S'accrocher à une géométrie qu'on ne voit pas est
  déroutant : le point saute et rien à l'écran ne l'explique ;
- **les segments en arc.** L'app devait filtrer les cordes de tessellation de ses emprises
  par une règle de parallélisme ; ici la polyligne dessinée porte de **vrais** arcs, donc il
  suffit de les sauter. Une face courbe n'a de toute façon ni direction ni prolongement
  uniques.

**Un ajout par rapport à l'app :** les faces du **tracé en cours** entrent aussi dans les
aides. L'app ne récolte que l'existant ; or refermer un rectangle en retombant sur
l'alignement de son premier point est le geste le plus courant du tracé de murs. La
convention « début + milieu » y aide d'elle-même — le dernier point posé n'est le début
d'aucune face terminée, donc il ne retient pas le curseur collé à lui, tandis que le premier
en est un et qu'on peut refermer dessus.

| Fichier | Rôle |
|---|---|
| `Modules/GuidesRules.cs` | **pur** — `NormDir`, `DedupeDirections`, `AccrocheDirection`, `Appliquer`, `Augmenter`, `Recolte` |
| `Modules/GuidesDessin.cs` | récolte dans la base, et le `DrawJig` qui affiche |
| `Modules/SaisiePoint.cs` | la saisie d'un point, **partagée par les cinq commandes qui tracent** |

**Une seule saisie pour tout le monde.** Murs, murets, clôtures, bordures et canalisations
passent par le même `SaisiePoint.Demander` — aperçu dynamique, repli sur l'invite simple,
mode arc tangent. Il y en avait deux copies le temps d'écrire les clôtures ; en écrire une
troisième pour les canalisations aurait garanti qu'elles divergent. Ce qui reste **propre** à
chaque commande, ce sont ses mots-clés et ce qu'elle en fait : la boucle elle-même ne se
partage pas, parce qu'un mur porte une largeur et une justification dont une clôture n'a aucun
usage.

Au passage, le réglage des aides a quitté `WallConfig` pour `SaisiePoint` : il n'avait plus de
sens dans la configuration des murs dès que cinq commandes le partageaient. `MURCONFIG`
continue de le régler, par délégation.

**Deux chemins de saisie, et c'est voulu.** Avec les aides, la saisie passe par un
`DrawJig` — seul moyen de *montrer* quelque chose avant le clic, là où `GetPoint` ne rend la
main qu'une fois le clic fait. Sans elles, on garde l'invite d'origine, éprouvée. La touche
`G` bascule entre les deux : si le jig se comportait mal sur une version d'AutoCAD, la
commande reste utilisable, et `MURCONFIG` règle le défaut.

> **Non vérifié en vrai.** Tout le reste de cette extension a été contrôlé sur le gabarit ou
> au banc. Le jig est le premier morceau qui ne peut pas l'être ici : il n'existe qu'en
> interaction. Les **décisions** sont pures et testées, mais l'affichage et l'enchaînement
> des invites restent à confirmer sur ton poste.

## Changer le Ø ou le matériau en cours de route

`CANALISATION` garde trois options pendant la saisie des points :

| Touche | Effet |
|---|---|
| `D` | **Diamètre** : nouveau Ø à partir du **prochain** segment |
| `M` | **Matériau** : nouveau code matériau, à partir du prochain segment |
| `P` | **Pente** : nouvelle pente (% descendants) à partir du **prochain** segment |
| `A` | **Arc** : canalisation courbe, arc tangent au segment précédent |
| `G` | **Guides** : aperçu dynamique et accrochages |
| `U` | **Undo** : retire le dernier point |

La **pente** est une propriété de la portion : elle part dans ses XData, et c'est elle que
`FILEAU` relit tronçon par tronçon. La changer ouvre une portion, comme un changement de
diamètre — c'est ce qui lui donne un sens, puisqu'une polyligne est **une** canalisation pour
`FILEAU` et qu'une canalisation a **une** pente.

> **Conséquence assumée.** Deux portions qui ne diffèrent que par leur pente portent la
> **même étiquette**, puisque le plan n'affiche pas la pente. C'est voulu : la donnée diffère
> même si le dessin n'en montre rien. La commande le dit à l'écran au moment du changement.
> Un changement de diamètre ou de matériau qui redonnerait la valeur courante est refusé, lui,
> parce qu'il donnerait deux étiquettes identiques **sans rien changer du tout**.

Les touches `A` et `G` sont **exactement** les mêmes que pour les murs, et pour une raison
simple : une canalisation suit les mêmes alignements qu'eux, et un collecteur en courbe est un
cas courant. Le bulge voyage ensuite jusqu'au bout — `DecouperTroncons` le porte, la polyligne
le reçoit, `OFFSETAROD` le relit, et `CANALMODIF` sait couper **dans** un arc.

Les changements sont **cumulatifs**, exactement comme la largeur d'un mur : chacun ne touche
que ce qu'il nomme et vaut jusqu'au suivant. On peut donc changer le matériau seul, le Ø
seul, ou les deux au même point.

**Ce que ça produit.** Chaque portion homogène devient **une polyligne à part**, avec ses
propres XData, **sa** flèche et **son** étiquette. C'est ainsi que le changement se lit sur
le plan — par deux étiquettes qui diffèrent, `PVCØ125` puis `FØ160` — et c'est la seule
façon dont le gabarit le montre. Le point de frontière appartient aux deux portions, donc le
trait reste continu. `OFFSETAROD` lit ensuite la bonne valeur portion par portion.

Deux cas qui **ne coupent pas**, et c'est voulu :

- **redonner la valeur courante** — sinon on obtiendrait deux portions et donc deux
  étiquettes identiques ;
- **changer avant le premier point** — ce n'est pas un changement, c'est le réglage de
  départ.

### L'annotation du changement : proposée, pas imposée

Le modèle de l'app (`arod-cana-assocs.js`) génère une **observation** à chaque frontière :

| Code | Texte |
|---|---|
| `AUG` | `Augmentation de section de Ø125 à Ø160` |
| `RED` | `Réduction de section de Ø160 à Ø125` |
| `CHG` | `Changement de matériau : de PVC à F` |

Trois choses à savoir sur ces textes :

1. **les codes `AUG` / `RED` / `CHG` ne figurent PAS dans le vocabulaire contrôlé AROD** —
   contrairement aux treize libellés de défaut, qui en viennent. L'app est donc la seule
   autorité dont on dispose pour eux, et c'est pour cela qu'ils sont repris tels quels ;
2. **le gabarit n'annote aucun changement** : ni « réduction », ni « augmentation », ni
   « changement de matériau » n'y apparaissent une seule fois. La commande **pose donc la
   question** (défaut : oui, comme l'app) au lieu de trancher. Le mécanisme, lui, est vérifié :
   ligne de repère sur `A700-OBSERVATIONS`, hauteur 0,12, et le même code de pose que `DEFAUT` ;
3. **deux écarts assumés avec l'app**, tous deux pour une raison vérifiable :
   - l'app écrit `Ø160 → Ø125`. Le `→` est U+2192, et le gabarit ne contient **aucun**
     caractère au-dessus de U+00FF — accents, `Ø` et `°` seulement. Avec une police SHX,
     qui ne couvre souvent que sa page de codes, il s'afficherait en `?`. D'où « de … à … » ;
   - l'app passe le matériau précédent en **minuscules**, pour l'enchâsser dans sa phrase :
     ses noms sont des mots (« fonte », « béton »). Ici ce sont les **codes** de la charte,
     ceux-là mêmes que portent les étiquettes (`FØ125`), et `f` ou `pvc` seraient faux.

La position du texte est **cliquée**, ou à défaut décalée de huit hauteurs de texte
perpendiculairement au tracé. Ce décalage **n'est pas une valeur de charte** : le gabarit
n'annotant aucun changement, il n'y avait rien à relever — c'est une commodité pour éviter le
texte sur le trait, et un clic la remplace.

> **L'autre lecture de « en cours de route ».** Celle-ci change le Ø **pendant** le tracé,
> donc il faut le savoir d'avance. Modifier une canalisation **déjà dessinée** — « à 12 m, le
> Ø passe à 125 » — est une commande distincte, qui reste à faire. Toute la mécanique est
> déjà là (`DecouperTroncons`, `Changements`, `PointADistance`) ; il manque surtout un moyen
> fiable de retrouver la flèche d'une portion pour la refaire, ce qui demande de la marquer
> en XData à la pose.

### `[S]ituation` : changer d'enterré à élévation en cours de tracé

Le type de canalisation se choisit d'abord — **EauxPluviales / EauxUsees / EauPotable /
Unitaire** —, puis la situation : **enterré, élévation, supposé enterré, supposé élévation**.
Le mot `Unitaire` est celui du métier ; `Reseau`, le nom de la valeur d'énumération, reste
accepté et rend la même chose.

Et la situation **change maintenant en cours de tracé**, par la touche `S`. C'est le même geste
que `[D]iametre` ou `[M]ateriau`, mais il porte plus loin : la situation choisit le **calque**,
et une entité n'en porte qu'un. Un changement de situation **ouvre donc une portion neuve**,
exactement comme un changement de diamètre — le tracé continue, le calque suit.

| Situation | Calque (eaux usées) |
|---|---|
| enterrée | `A510-CANA EU ENT` |
| en élévation | `A520-CANA EU ELEV` |
| supposée enterrée | `A570-CANA ENT SUPPOSE` |
| supposée en élévation | `A580-CANA ELEV SUPPOSE` |

Les quatre situations donnent **quatre calques distincts**, et le banc le vérifie : c'est ce qui
rend le découpage nécessaire plutôt que décoratif. Avant le premier point, `S` change simplement
le réglage de départ ; après, elle coupe.

### Chanfrein, inversion, offset — les trois aides de tracé

Trois touches de plus en cours de tracé, et un symbole à la place d'une étiquette.

#### `[CH]anfrein` — 10 × 10 cm, sur les angles droits seulement

Activé, chaque sommet dont l'angle est **droit** est remplacé par deux points à 10 cm de lui sur
chaque branche : la coupe que le métier appelle un chanfrein. Ce qu'il **refuse**, et pourquoi :

- un angle **qui n'est pas droit** — à 2° près : la valeur demandée est 0,1 × 0,1 et elle ne veut
  rien dire sur un angle quelconque ;
- un sommet dont **une branche est plus courte que l'écart** : la coupe mangerait le segment
  voisin et retournerait le tracé ;
- un sommet en **arc** : une courbe est déjà un raccord.

Le chanfrein ne touche ni le diamètre, ni les étiquettes, ni les portions : c'est une géométrie,
appliquée portion par portion au moment du dessin.

#### `[I]nverser` — les étiquettes à rebours, l'écoulement intact

La flèche, le diamètre et le matériau se posent par défaut **dans le sens du tracé** ; inversés,
ils le prennent à rebours. C'est un demi-tour exact, pas un miroir — une étiquette retournée
reste lisible. **Le sens d'écoulement ne bouge pas** : il vient du tracé, et `FILEAU` continue de
calculer dans le sens où la canalisation a été dessinée.

#### `[O]ffset` — suivre un mur à 10 cm

Désignez un mur ou une canalisation, cliquez du côté voulu, et le tracé reprend sa ligne décalée
de **10 cm**. Le décalage est celui d'`OFFSETAROD`, repris tel quel — un seul calcul d'offset
dans l'extension, donc un seul comportement : les arcs par `MurArc.Offset`, les tracés droits par
`OffsetRules.DecalerPolyligne`, et le côté par `CoteDuPoint`, qui prend le segment le plus proche
du clic.

#### Le changement de diamètre devient un bloc

Une frontière de portion était annotée par une ligne de repère sur `A700` — « Ø110 → Ø125 ».
C'est le calque des **défauts** : un changement de diamètre s'y trouvait rangé avec les
désordres, alors que c'est un **ouvrage**. Il se pose désormais comme le bloc **`chgmtDnMat`**,
sur `A600-ELEMENT ASSAINISSEMENT`, orienté dans le sens de la portion.

> **Si le dessin porte déjà `chgmtDnMat`, c'est lui qui sert.** La géométrie de charte — un cône
> de réduction vu en plan, large à l'amont — n'est créée que lorsque le bloc manque, pour que la
> commande ne reste pas muette. Elle est une **décision**, pas un relevé : le bloc n'est ni dans
> les 138 du gabarit, ni dans les 92 du plan fourni. Le jour où le vrai bloc arrive, il prend la
> place sans qu'une ligne de code change.

#### Et le sanibroyeur est redessiné

Le symbole du sanibroyeur était un carré et un cercle inscrit. C'est maintenant **un WC vu en
plan — arrière droit, avant en pans coupés — et un carré à l'arrière**, là où serait le réservoir
d'eau : c'est ce qui le distingue d'un WC ordinaire. Le bloc s'appelle `wcsanibroyeur`.

Le gabarit porte bien un bloc `WC`, mais il compte **40 arcs pour 4,11 × 2,48 unités** : hors du
registre de cette charte, qui tient entre 0,2 et 1,2. Le symbole est donc dessiné, pas repris.

## `CANALMODIF` — modifier une canalisation déjà tracée

C'est l'autre moitié du changement en cours de route. `CANALISATION` le fait **pendant** le
tracé, donc il faut le savoir d'avance ; `CANALMODIF` reprend un tracé existant, ce qui est
le cas réel quand on reporte un rapport d'inspection : « à 12 m, le Ø passe à 125 ».

Sélection → **métrage** depuis l'amont (ou un point cliqué, projeté sur le tracé) → nouveau Ø
et/ou matériau → la canalisation est **remplacée** par deux portions, chacune avec ses XData,
sa flèche et son étiquette. Le résultat est identique à ce que produit `CANALISATION` quand
on change en cours de tracé : les deux chemins aboutissent au même dessin.

**Le métrage suit le tracé développé**, arcs compris : sur un coude 3-4-5, 5 m tombe à 2 m sur
la seconde branche. Et quand le métrage coupe **dans un arc**, l'arc est coupé en deux arcs
du **même cercle** — le bulge valant `tan(balayage / 4)`, les moitiés valent
`tan(balayage·f / 4)` et `tan(balayage·(1−f) / 4)`. Prendre la corde à la place déplacerait
le trait ; le banc vérifie que les deux moitiés gardent le centre et le rayon d'origine.

Deux refus plutôt qu'un dessin faux :

- **le métrage tombe sur une extrémité** → il n'y a rien à couper, et la commande le dit :
  pour changer toute la canalisation, il faut la retracer ;
- **le métrage tombe pile sur un sommet existant** → aucun sommet n'est inséré, celui qui
  existe est simplement désigné. Insérer donnerait un sommet double, donc un segment de
  longueur nulle, que tout le reste du module refuse à juste titre.

### Ce qu'il a fallu ajouter pour que ce soit fiable

Retrouver la flèche d'une canalisation pour la refaire au bon diamètre n'était pas possible :
la seule piste aurait été de chercher un bloc « près du milieu du plus long segment », ce qui
tombe faux dès que deux canalisations se croisent. Chaque étiquette porte donc maintenant,
en XData, **le handle de la polyligne qu'elle étiquette** (`AUTOCADEXT_FLECHE`). `CANALMODIF`
la retrouve à coup sûr.

Une étiquette **sans** ce marquage n'est pas touchée — l'effacer au jugé risquerait de retirer
celle d'une voisine. Quand c'est le cas, la commande **le signale** : une canalisation tracée
avant cette version peut donc garder son ancienne étiquette, et tu es prévenu.

## `[O]ffset` — placer un ouvrage par deux axes décalés

Demandé à l'essai : « pour les colonnes je souhaite également une fonction offset qui va me
permettre de placer le point central à une certaine distance de deux points ». Deux lectures
étaient possibles — deux cercles de mesure, ou deux axes décalés —, et la question posée a tranché
pour les **axes** : on désigne deux objets du dessin, le côté et la distance de chacun, et le
centre tombe là où les deux parallèles se croisent. Puis, l'essai suivant : « tu peux élargir
effectivement avec une fonction offset pour les regards, les grilles, les T et les siphons, de la
même manière que les colonnes. »

C'est le geste du relevé. Un ouvrage ponctuel est dans un angle, et ce qui se mesure sur place,
c'est sa distance à **deux faces** : « 15 cm du mur du fond, 30 cm de la cloison ».

### Cinq commandes, un seul dialogue

| commande | invite |
| --- | --- |
| `COLONNE` | `Point d'insertion du bloc [Offset]:` |
| `REGARD` | `Point d'insertion du regard [Offset]:` |
| `GRILLE` | `Point d'insertion de la grille [Offset]:` |
| `TE` | `Point d'insertion du té [Offset]:` |
| `SIPHON` | `Point d'insertion du siphon [Offset]:` |

Le dialogue n'est écrit **qu'une fois**, dans `PlacementDeuxAxes` : `COLONNE` l'appelle
directement, `REGARD` et `GRILLE` par `OuvrageCarre`, `TE` et `SIPHON` par `OuvragePonctuel`.
Cinq copies auraient fini par ne plus proposer la même chose — le mot-clé, l'ordre des questions,
la distance par défaut. Le mot-clé lui-même est une constante des règles, et le banc l'épingle.

La **distance mémorisée est commune aux cinq** : un relevé enchaîne les ouvrages à la même
distance du même mur, et la colonne puis le regard d'un même angle se mesurent ensemble.

`CANIVEAU` ne l'a pas : il a son propre corps de commande, et il n'était pas dans la demande. Le
banc le dit, pour que l'ajout reste un choix et non un oubli.

### Le dialogue, invite par invite

```
Point d'insertion du regard [Offset]: O
Premier objet à décaler (mur, cloison ou canalisation):   ← désignation
  Côté du décalage : cliquez du côté où est l'ouvrage:
  Distance à cet objet [m] <0.10>:                        ← ou deux points pour la mesurer
Second objet à décaler (mur, cloison ou canalisation):
  …
  Centre à 15 cm du segment 2, cote gauche et à 30 cm du segment 0, cote droit.
```

Le mot-clé **s'ajoute** au clic, il ne le remplace pas : un relevé où les murs ne sont pas encore
tracés garde le geste direct. `Échap` quitte la commande, un échec de calcul ramène à l'invite.

### Le croisement n'a pas besoin d'exister dans le dessin

Les deux supports ne sont **pas bornés** : un mur de 2 m et une cloison de 3 m qui ne se touchent
pas délimitent quand même l'angle où l'ouvrage se trouve. Exiger que les deux parallèles se
croisent entre leurs extrémités refuserait le cas le plus courant du relevé — l'angle réel est
souvent hors plan, ou faux. Le contrôle qui reste est le bon, et il est **affiché** : la distance
du point trouvé à chacun des deux supports doit valoir celle qui a été demandée.

### Un seul calcul d'offset dans l'extension

Le côté se lit comme partout ailleurs, par `OffsetRules.CoteDuPoint`, qui prend le **segment le
plus proche du clic** — le même clic choisit donc le côté et le segment. La convention de normale
est celle de `DecalerPolyligne` : `(−dy, dx)` pour le côté `+1`, soit la gauche du sens du tracé,
et le banc épingle leur accord. Un segment en **arc** donne un cercle, de rayon
`r − signe(bulge) × d` — la formule de `MurArc.Offset`, mot pour mot. Les trois intersections
(droite/droite, droite/cercle, cercle/cercle) sont celles de `MurArc`, devenues `internal` plutôt
que recopiées : deux arithmétiques d'intersection dans le même dépôt finiraient par différer.

Un arc change le compte des solutions — une droite coupe un cercle en **deux** points, deux
cercles aussi. La solution retenue est la plus proche du **milieu des deux clics de côté**, qui
encadrent l'angle où l'on travaille, et la commande dit qu'il y en avait deux.

### Ce qui est refusé, et dit

| situation | ce qui se passe |
| --- | --- |
| deux axes **parallèles** | aucun centre : l'invite revient, rien n'est posé |
| droite qui passe à côté du cercle, cercles disjoints ou concentriques | idem |
| segment dégénéré, distance NaN ou infinie | le support est refusé, la désignation reprend |
| arc dont le rayon décalé tombe à zéro ou s'inverse | refusé : le décalage s'inverserait sans le dire |

## `REGARD` — cadre carré ou rectangle, chambre ronde ou carrée

Demandé à l'essai : « pour les regards on doit pouvoir choisir si l'on met un regard carré ou
rectangle avec une chambre intérieure rectangulaire ou circulaire ; la chambre intérieure doit
être dessinée dans le calque A600 en type de ligne caché ».

### Le choix existait déjà dans le gabarit — en deux blocs

Relevé bloc par bloc dans `app/ui-v2/data/_trame-arod-extrait.dxf` :

| bloc | calque | ce qu'il dessine |
| --- | --- | --- |
| `Regard NxN` — 9 tailles (20, 30, 40, 50, 60, 70, 80, 100, 120) | `A600-REGARDS` | un carré, **trois cercles** concentriques, un point de centre : cadre carré, chambre **circulaire** |
| `R02Rectangle` | `A600-ELEMENT ASSAINISSEMENT` | 10 états × **deux carrés** concentriques, le second à 11/12 du premier : cadre carré, chambre **rectangulaire** |
| `R01Carre` | — | 10 INSERT des `Regard NxN` : le même contenu, empaqueté en bloc dynamique |

Le choix ronde / carrée est donc dans la charte **depuis toujours**, et c'est ce qui explique
enfin `R02Rectangle` : un bloc que l'extension n'exploitait pas, et dont `RegardCoteRules`
relevait l'existence sans pouvoir la trancher.

### Et pourtant aucun des deux ne répond à la demande

Trois raisons, toutes vérifiables dans le DXF :

1. leurs chambres sont en **trait plein** (`ParCalque`), et c'est le trait **caché** qui est
   demandé ;
2. ils sont **carrés** — `R02Rectangle` aussi, malgré son nom : ses dix étiquettes figées disent
   « 20x20 » … « 120x120 », et ses polylignes sont des carrés. Aucun des **138** blocs du gabarit
   ne porte deux cotes distinctes ;
3. chaque état embarque son **MTEXT figé** (« R1 / 60x60 / Fe : 0.00 »), qui appartient à la
   **définition** et ne se corrige pas par instance — c'est précisément pour cela que la commande
   n'osait pas poser d'étiquette par-dessus un bloc dynamique.

D'où la règle : **la chambre demandée est tracée**, en `CACHE` sur `A600-ELEMENT ASSAINISSEMENT`,
le cadre restant en trait plein. Et le symbole du gabarit reste accessible tel quel par
`[G]abarit`, qui est le **défaut** sur un carré : une touche Entrée ne change pas un plan déjà
commencé.

### Le dialogue

```
Forme du cadre [Carre/Rectangle] <Carre>:
Cote intérieure du regard [cm] <60>:
Largeur intérieure [cm]:                                  <- rectangle seulement
Chambre intérieure [Circulaire/Rectangulaire/Gabarit] <Gabarit>:
Diamètre de la chambre [cm] <40>:                         <- ou Longueur puis Largeur
Repère <R03>:
Fil d'eau [m] <aucun>:
Point d'insertion du regard:
Direction du grand côté <0>:                              <- rectangle seulement
Point de l'étiquette:
```

Deux cotes égales ramènent au carré, et c'est **dit** plutôt que tracé comme un rectangle qui
n'en est pas un. `Gabarit` n'est pas offert sur un rectangle : aucun bloc ne le porte. Une
chambre qui **sort** du cadre est signalée et tracée telle quelle — corriger une mesure en
silence serait pire que l'afficher fausse. L'orientation n'est demandée que pour un rectangle :
c'est le seul cas où elle change le dessin.

### Aucune épaisseur de paroi ne se déduit

On pourrait croire la chambre calculable depuis le cadre. Rapport du **rayon de chambre** au
demi-côté, relevé dans les blocs du gabarit :

| taille | demi-côté | rayon de chambre | rapport |
| --- | --- | --- | --- |
| 20x20 | 0,10 | 0,09 | **0,90** |
| 60x60 | 0,30 | 0,25 | **0,83** |
| 100x100 | 0,50 | 0,40 | **0,80** |
| 120x120 | 0,60 | 0,40 | **0,67** |

Quatre valeurs pour quatre tailles — et le 120x120 reprend telles quelles les cercles du
100x100. Ces cercles ont été dessinés à la main : il n'y a pas de règle à en tirer. La chambre est
donc **saisie**, et proposée **à l'aplomb du cadre** : une proposition à l'aplomb se voit et se
corrige, un retrait inventé ne se verrait pas. Le point de centre du gabarit n'est pas repris non
plus — son rayon varie lui aussi (0,01 au 20x20, 0,02 ailleurs).

### Pourquoi un bloc, et non des traits libres

`ReseauLecture` ne retient que des `BlockReference`, et reconnaît un ouvrage à son **préfixe de
nom**. Un regard posé en polylignes nues serait invisible au calcul de fil d'eau, aux coupes et à
`COTATION`. Le tracé est donc enfermé dans une définition de bloc, nommée par ses cotes :

| ce qui est posé | nom du bloc créé |
| --- | --- |
| 60 × 40, chambre ronde Ø 38 | `Regard 60x40 chambre D38` |
| 60 × 40, chambre 55 × 35 | `Regard 60x40 chambre 55x35` |
| 60 × 60, cadre seul | `Regard 60x60 cadre` |

Le suffixe est **toujours** présent, et pour une raison précise : sans lui, un cadre carré tracé
s'appellerait `Regard 60x60`, c'est-à-dire le nom d'un bloc du gabarit, avec un dessin qui n'est
pas le sien — et `RegardRules.TailleDepuisNomBloc` l'offrirait ensuite comme une taille de la
charte. Deux géométries différentes ne partagent jamais un nom ; les mêmes cotes réutilisent le
bloc déjà créé, qui n'est **jamais redéfini** : le dessin peut l'avoir ajusté.

Les calques sont portés par les **traits**, pas par la référence — c'est la pratique du gabarit
lui-même, dont les `Regard NxN` écrivent `A600-REGARDS` sur chaque entité. C'est ce qui rend vraie
la demande « la chambre dans le calque A600 » : qui ouvre le bloc y lit A600, et non le calque 0.

### Ce que le tracé gagne : l'étiquette juste

Un bloc tracé n'embarque aucun texte. `txtRegard` est donc posé, avec la dimension **mesurée** —
« 60x40 » pour un rectangle, que la chaîne de relecture lit bien (`profondeurs.py` :
`(\d+\s*[xX]\s*\d+)`, vérifié, pas supposé). Sur `R01Carre` ou `R02Rectangle`, la commande doit au
contraire s'abstenir, sous peine de deux étiquettes dont une fausse.

Si le dessin ne porte pas le type de ligne `CACHE`, la chambre est quand même tracée — en trait
plein — et c'est dit, avec le chemin pour le charger.

## `FILEAU` — caler automatiquement les profondeurs

L'équivalent de la pente et des cotes de radier de Revit MEP, avec la convention AROD. Le
calcul tient en une ligne, et elle vient du métier :

```
prof_aval = prof_amont + (Ø_aval − Ø_amont)/1000 + L × pente/100
```

**Pourquoi le terme en diamètre.** Au passage d'un ouvrage, les tuyaux sont raccordés
**couronne contre couronne** — « alignement par le dessus », convention **fascicule 70**, qui
évite les remous quand la section change. Donc `Ø_aval − prof_aval = Ø_amont − prof_amont`.
Conséquence contre-intuitive à garder en tête : **réduire** le diamètre à l'aval **remonte**
le fil d'eau, puisque les couronnes restent alignées. Prendre la formule à l'envers ferait
remonter le réseau.

**Trois règles qui font la justesse du résultat :**

1. **plusieurs amonts sur un même aval ⇒ on garde le pire** (la profondeur maximale). C'est
   le radier amont le plus bas qui impose le fil d'eau aval ; prendre le premier arrivé
   donnerait un réseau qui remonte. Le banc vérifie que l'ordre de déclaration n'y change
   rien, et que ce maximum **se propage** au-delà ;
2. une profondeur **déjà écrite** est respectée — c'est un relevé de terrain — mais elle sert
   de **contrainte** à l'aval ;
3. un regard de **tête** sans profondeur part à la couverture minimale : **0,80 m**
   (fascicule 70 sous voirie légère ; 0,60 sous trottoir ou cour), réglable à l'invite.

### Comment le réseau est reconstitué depuis le dessin

| Ce qu'il faut | D'où ça vient |
|---|---|
| la position d'un ouvrage | son **symbole** (`Regard NxN`, `Grille NxN`, siphon, caniveau…) |
| son **repère** (`R1`, `G2`…) | ses **XData**, écrites à la pose |
| le sens d'écoulement | **le tracé** : premier point = amont, dernier = aval |
| la longueur d'un tronçon | sa longueur **développée** — un collecteur en courbe est plus long que sa corde |
| le diamètre | les XData de la canalisation |
| la **pente** | les XData de la canalisation, tronçon par tronçon |
| où écrire | l'attribut **`FILEAUREGARD`** du bloc `txtRegard` |

Le sens d'écoulement est déjà la convention de la **flèche de sens**, qui s'oriente sur le
tracé : il n'y a rien de nouveau à apprendre, et un tronçon tracé à l'envers se voit sur le
plan.

**Ce qu'il a fallu ajouter.** Le repère était porté par le bloc d'**étiquette** seul, posé à
un second point cliqué et sans lien avec le symbole. Or le calcul a besoin des deux : la
position vient du symbole — c'est là qu'arrivent les canalisations — et le repère est la clé
du réseau. Les relier par la plus courte distance serait un pari dès que deux ouvrages sont
proches ; le symbole porte donc désormais son repère en XData. Un ouvrage posé avant cette
version n'en a pas : il est **ignoré et compté**, et la commande dit de le reposer.

### Le format écrit

`Fe : 0.85`, deux décimales, point décimal — c'est `RegardRules.FormatFilEau` qui met en
forme, donc **un seul endroit** décide du format du gabarit, et c'est la forme que relit
`skills/arod-plan-lecture/scripts/profondeurs.py`. Quand le fil d'eau n'est pas connu, le
gabarit écrit `-`, et c'est ce que la commande relit comme « pas de contrainte ».

### Ce que la commande dit, et qu'elle ne masque pas

- **la pente demandée n'est qu'un repli** : chaque canalisation qui porte la sienne la garde,
  et la commande dit combien de tronçons sont tombés sur le défaut — avec quoi faire pour y
  remédier (les retracer, ou les reprendre avec `CANALMODIF`) ;
- les canalisations **non raccordées** (plus de 60 cm du centre d'un ouvrage — une
  demi-cote de regard 120x120) sont listées avec leur étiquette et le bout en défaut ;
- les ouvrages **sans étiquette** : leur fil d'eau est calculé mais n'a nulle part à
  s'écrire ;
- un réseau **sans aucun regard de tête** est signalé — c'est impossible pour du gravitaire,
  donc un sens de tracé à revoir. **Ajout par rapport à l'app**, qui rendait silencieusement
  un résultat vide ;
- et toutes les profondeurs sont **listées** en fin de commande, avec leur origine (relevé
  conservé / tête de réseau / calculée) : un calcul silencieux n'apprend rien sur un réseau
  qu'on découvre.

## `COUPE` — le profil en long

La représentation classique du métier, et l'équivalent d'une coupe Revit :

```
  sol  ────●─────────────────●──────────  sol (+0.00 m)
           │                 │
           │ -2.50 m         │ -2.10 m
           ●─────────────────●            (fil d'eau)
          R1                R2
```

**C'est ce qui rend lisible le travail de `FILEAU`.** Une profondeur écrite dans un attribut
se vérifie mal ; un fil d'eau qui remonte se voit du premier coup d'œil.

On **désigne les deux bouts** de la branche sur le plan — « profil de R1 à R5 » — et la
commande trouve le chemin **en suivant le sens des canalisations**. Pas de chemin ? Elle le
dit, et explique : sur un réseau bien tracé, deux ouvrages d'une même branche sont toujours
joignables, donc c'est un sens de tracé à revoir ou les deux bouts à inverser.

| Élément | Ce qui est dessiné |
|---|---|
| le sol | une ligne horizontale, avec son libellé à droite |
| chaque **niveau déclaré** (`ETAGE`) | une ligne tiretée à son altitude, libellée `R+1 (+3.00 m)` |
| chaque ouvrage | son fût vertical du sol au fil d'eau, un cercle au sol, son repère au-dessus, sa cote en dessous |
| chaque tronçon | la ligne de fil d'eau, avec `PVCØ125 · 2 %` au milieu |
| la graduation | sous le profil, au pas adapté |
| le **regard de limite de propriété** | double cercle + badge `LP` — c'est lui qui marque la limite de responsabilité (fascicule 70) |

### L'exagération verticale

**×2 par défaut**, et ce n'est pas un ornement : sur une branche de 60 m creusée à 1,50 m, un
profil à l'échelle 1:1 est illisible. L'app rend 10 px/m à l'horizontale contre 20 à la
verticale — le même rapport. Réglable à l'invite, 1 pour l'échelle vraie.

### La pente réelle, qui est un contrôle

Chaque tronçon porte la pente **réellement obtenue** entre ses deux profondeurs, et pas celle
qui avait été saisie. Sur un réseau calé à diamètre constant les deux coïncident — le banc le
vérifie. Un écart signale un diamètre qui change (couronnes alignées) ou une profondeur
verrouillée, et une pente **négative** signale un fil d'eau qui **remonte** : la commande le
marque d'un avertissement, et le dessin le montre.

### Le calque, et pourquoi

`A002-LEGENDE`. La charte n'a pas de calque de profil, mais celui-là n'est pas une simple
liste de mots : relevé dans le gabarit, il porte **26 lignes, 29 polylignes, 162 MTEXT**, des
arcs, un cercle, des hachures et un bloc. C'est la couche du **dessin d'accompagnement**
posé à côté du plan, donc la seule qui corresponde à un profil encadré. Un test vérifie qu'il
fait bien partie des 27.

### Les niveaux, quand il y en a

Sans étage déclaré, le profil garde **une seule ligne de sol au niveau zéro** — c'est ce
qu'il faut à un plan de plain-pied, et c'est ce que la commande faisait avant. Dès que le
dessin porte des niveaux cotés (`ETAGE`), elle demande **auquel se rapporte la branche**, et
leur altitude devient celle de la ligne de sol :

```
  R+1  ---------------------------------  R+1 (+3.00 m)

  sol  ────●──────────────────●──────────  RDC · sol (+142.50 m)
           │                 │
           ●─────────────────●            (fil d'eau)
```

Trois décisions s'y cachent :

- **la hauteur suit la même exagération que la profondeur.** Un niveau à +3 m monte de
  3 × l'exagération. Sinon les deux moitiés du dessin ne se compareraient pas ;
- **le niveau de référence n'a pas de ligne à lui** : c'est la ligne de sol, qui prend son
  nom — `RDC · sol (+142.50 m)`. Deux traits superposés avec deux libellés qui se chevauchent
  seraient pires que pas de niveau du tout ;
- **les libellés de niveau sont relatifs** (`+3.00 m`), pas en NGF. La ligne de sol porte déjà
  l'altitude absolue, et une altitude **déduite d'un nom** écrite « 3.00 NGF » laisserait
  croire à un relevé.

Le trait tireté est le type de ligne **`CACHE`** — le seul motif tireté que le gabarit AROD
porte réellement dans sa table (`CACHE`, `INTERROMPU`, `LIMITE1`, `CACHEX2`, `RAYITAS`,
`ACAD_ISO12W100`, `CONTINU`), relevé dedans. Il n'est appliqué **que s'il est présent dans le
dessin** : affecter un type de ligne absent lève une exception, et une ligne continue reste
préférable à un profil qui échoue. Son motif mesurant 9,525 unités — 9,5 m ici — l'échelle
est réglée pour une quarantaine de tirets sur la longueur tracée, sans quoi un profil de 12 m
n'en montrerait qu'un.

> Le garde-fou est partagé avec `VOIRIE` (`TypesDeLigne`) : c'est ce même défaut qui faisait
> **échouer** `VOIRIE`, qui posait `CENTER` et `DASHED`, absents du gabarit.

### Une seule lecture du réseau

`FILEAU` et `COUPE` reconstituent le réseau par le **même** code (`ReseauLecture`) — un profil
qui contredirait les profondeurs du plan serait pire que pas de profil. Un ouvrage sans
profondeur est dessiné **au niveau du sol**, et la commande dit combien et quoi faire.

## `ETAGE` — les niveaux et leur altitude NGF

L'équivalent des **Levels** de Revit — `arod-etages-store.js` se dit lui-même « inspiré de
Revit (Levels) et Bluebeam Sets/Sheets ».

```
ETAGE [Lister/Ajouter/Modifier/Supprimer/Deduire] <Lister>
```

| Option | Ce qu'elle fait |
|---|---|
| `Lister` | les niveaux du **plus bas au plus haut**, et combien ne sont pas cotés |
| `Ajouter` | un niveau, avec une altitude **proposée** d'après son nom |
| `Modifier` | son altitude |
| `Supprimer` | le niveau |
| `Deduire` | complète les altitudes **manquantes** d'après les noms, pour une hauteur d'étage donnée |

### C'est une donnée du dessin, pas de la session

Une altitude NGF appartient au projet : elle doit survivre à la fermeture d'AutoCAD et voyager
avec le fichier. Les niveaux vont donc dans le **dictionnaire d'objets nommés**
(`AUTOCADEXT_ETAGES`, un `Xrecord` par niveau), le mécanisme prévu pour les données à
l'échelle du dessin — une variable statique aurait disparu au premier redémarrage.

### Les noms reconnus, et ce qu'ils valent

`RDC` → 0, `R+n` → n, `R-n` → −n, auxquels j'ai ajouté `SS` / `SSOL` / `sous-sol` → −1 et
`SS-2` → −2. **Ajout assumé** sur l'app, qui ne lit que les trois premiers : la charte AROD
nomme elle-même un calque `A220-MURS SSOL`, le sous-sol est donc un niveau de son vocabulaire,
et un réseau d'assainissement y passe.

Un nom reconnu × la hauteur d'étage (3 m par défaut, comme `computeEtageZ`) donne une altitude
**proposée**. Un nom non reconnu — `Combles`, `Mezzanine` — n'en donne **aucune** : la
fonction rend `NaN` plutôt qu'un zéro, parce que **mieux vaut une altitude absente qu'une
altitude inventée, quand un fil d'eau s'y rapporte.** Un niveau non coté existe, se liste, se
signale — et ne se dessine pas.

De la même eau : à l'invite d'altitude, **Entrée seule laisse l'altitude inconnue** plutôt que
de mettre zéro. Zéro est une altitude, pas une absence. Et `Deduire` ne touche **jamais** une
altitude déjà renseignée : une altitude saisie est un relevé, une altitude déduite est une
estimation.

### Ce qui n'est pas porté, et pourquoi

L'app attache à chaque niveau une **couleur** (huit hexadécimaux web cyclés), un drapeau de
**visibilité** et des **planches de fond**. Ce sont des besoins d'un canevas où tous les
niveaux se superposent à l'écran. Dans la charte AROD, c'est le **calque** qui donne la
couleur : inventer une correspondance ACI pour ces huit teintes serait une invention sans
autorité. La visibilité et les planches, elles, n'ont pas d'équivalent dans un dessin.

## Les diamètres par matériau — et la fin du `a_verifier`

Je traînais depuis plusieurs tours : « trois diamètres `a_verifier` (acier EN 1123-2, PP
EN 1451-1, cuivre), qui demandent des normes payantes ». **C'était faux sur les trois
points.**

### Ce que la bibliothèque de pièces porte vraiment

`skills/arod-pieces/references/bibliotheque_produits.json` a un bloc `normes_produits` — une
table transversale des normes produit par matériau — et un bloc `diametres_courants_mm`. Soit
**huit séries de DN**, chacune avec sa norme, son type de DN et sa source :

| Matériau | Norme | Type de DN | DN (mm) |
|---|---|---|---|
| fonte de bâtiment | `NF EN 877` | intérieur | 40 → 600 |
| fonte ductile | `NF EN 598` | intérieur | 80 → 600 |
| PVC enterré | `NF EN 1401-1` | **extérieur** | 110 → 630 |
| grès vitrifié | `NF EN 295` | intérieur | 100 → 300 |
| béton | `NF EN 1916` | intérieur | 300 → 1200 |
| **PP enterré** | **`NF EN 1852-1`** | **extérieur** | **110 → 500** |
| évacuation bâtiment | série DTU | extérieur | 32 → 200 |
| **fonte, relevée sur le gabarit** | *aucune — c'est un relevé* | intérieur | 75 → 300 |

**Le type de DN n'est pas décoratif** : il dit si le nombre est l'intérieur ou l'extérieur, ce
qui change tout au dimensionnement. La bibliothèque le précise pour chaque série, et
l'extension le reporte à l'invite.

Et le relevé du gabarit porte **135** et **180**, que `NF EN 877` n'a pas. C'est exactement
pourquoi il est gardé à part, et le banc vérifie cet écart dans les deux sens.

### Les trois, un par un

**Le PP était résolu et je citais la mauvaise norme.** La bibliothèque le donne sous
`NF EN 1852-1` + `NF EN 13476-2`, DN/OD 110 à 500, sourcé sur le dossier technique PP MASTER
(Pipelife) — et elle le note « **matériau imposé AROD** » pour l'enterré gravitaire.
L'extension citait `NF EN 1451-1`, sans source. Corrigé.

**Le cuivre et l'acier ne sont pas bloqués par une norme payante.** Ils sont bloqués par la
bibliothèque elle-même :

- le **cuivre** y figure avec `norme : "—"` et pour seule source « la légende du gabarit ».
  L'extension lui attribuait `NF EN 1057`. Cette norme existe, mais le référentiel de la maison
  ne la cite pas pour ce matériau : on ne lui en attribue donc pas une ;
- l'**acier** ne figure **pas du tout** parmi les 17 codes matériau de la bibliothèque.
  L'extension citait `NF EN 1123`. Il reste proposé — on en rencontre sur le terrain — mais
  désormais sans norme inventée.

Il n'y avait donc **rien à aller chercher** : il y avait à le **dire**. Et c'est ce que la
commande fait, matériau par matériau.

### Ce que ça change à l'invite

```
CANALISATION   → type → situation → matériau → DIAMÈTRE → pente
```

Le diamètre est demandé **après** le matériau et la situation, et pas avant comme il l'était.
C'est cet ordre qui permet de proposer la série : la bibliothèque **ne donne pas les mêmes DN
au PVC de bâtiment et au PVC enterré** — elle les distingue par deux codes, deux normes et deux
séries. Le 32 n'existe qu'en élévation, le 630 qu'en enterré ; le banc vérifie les deux.

La série est **proposée, pas imposée** : la bibliothèque les dit « courantes », pas
exhaustives, et un relevé tombe parfois entre deux. Une valeur hors série est donc **acceptée**,
et la commande dit seulement laquelle en est la plus proche.

Quand il n'y a pas de série, elle dit **pourquoi**, et que le Ø reste libre. C'est tout
l'intérêt du travail : « la bibliothèque n'en cite aucune » est une information utilisable,
là où « a_verifier » ne l'était pas.

### Au passage, deux défauts attrapés

- **une référence morte.** `CanalisationRules` citait `data/diametres_canalisations.md` comme
  son référentiel maison. **Ce fichier n'existe pas** dans le dépôt de l'app — vérifié, et
  rien d'autre ne s'y réfère. Les trois citations sont redirigées vers la bibliothèque de
  pièces, qui est le référentiel réel ;
- **un commentaire orphelin.** La documentation du choix de matériau flottait une centaine de
  lignes au-dessus de sa méthode, collée juste avant le résumé d'une **autre** — qu'elle
  documentait donc à tort. Déplacée. C'est le second de ce genre dans ce fichier, après
  l'attribut orphelin de `CULOTTE`.

## Les fosses et les bassins — une question mal posée

J'avais noté ce poste **bloqué** : « le gabarit n'a ni bloc ni code repère ». Les deux manques
sont réels — et ce n'était pas le sujet.

### Ce que trois sources disent

| Source | Ce qu'elle dit |
|---|---|
| le **gabarit** | aucun bloc de fosse ni de bassin, relevé sur ses **138** |
| le **vocabulaire contrôlé** | aucun code repère, et aucune de ses **34** entrées ne les nomme |
| `constat_article_index.json` | une famille entière nommée **`ancienne_fosse`**, déclinée sur les **13 territoires**, titres « SUPPRESSION DES ANCIENNES INSTALLATIONS (FOSSES…) » |
| `questions_canoniques.md` | `Q038b` : « Ancienne fosse d'aisance présente ? », article « suppression des fosses » |

> **Une fosse n'est pas un ouvrage à dessiner : c'est un CONSTAT à relever, dont l'issue
> réglementaire est la suppression.** Exactement comme la culotte s'est révélée être une
> observation et non un symbole. Ce qui se dessine, c'est son **emprise relevée** et le constat
> qui s'y attache.

### Les 13 constats, et leurs articles

Le texte **et** l'article varient d'un territoire à l'autre. Trois formulations distinctes :

| Territoire | Article | Constat |
|---|---|---|
| T1 | `ARTICLE 31` | Ancienne fosse d'aisance |
| T2 | `ARTICLE 36` | Ancienne fosse d'aisance |
| T4 | `ARTICLE 43` | Ancienne fosse d'aisance |
| T5 | `ART 2.5` | Ancienne fosse d'aisance |
| T6 | `ARTICLE 44` | Ancienne fosse d'aisance |
| T7 | `ARTICLE 53` | Ancienne fosse d'aisance |
| T8 | `ARTICLE 46` | Ancienne fosse d'aisance |
| T9 | `ARTICLE 50` | Ancienne fosse d'aisance |
| T10 | `ARTICLE 43` | Ancienne fosse d'aisance |
| T11 | `ARTICLE 31` | Ancienne fosse d'aisance **non neutralisée** |
| T12 | `ARTICLE 43` | Ancienne fosse d'aisance |
| CPS | `ARTICLE 54` | **Fosse septique** non supprimée malgré existence du branchement |
| VGP | `ARTICLE 31` | **Fosse septique** non supprimée malgré existence du branchement |

Trois choses s'y lisent, et le banc les vérifie :

- **`T3` n'existe pas.** Le classeur passe de T2 à T4. L'inventer serait ajouter un
  territoire ;
- **`ART 2.5` ne s'écrit pas comme les autres.** Le normaliser en « ARTICLE 2.5 » serait le
  réécrire ;
- **l'index porte lui-même la règle de la maison**, dans son en-tête :
  « **Aucun n° d'article inventé** ».

Le territoire est **facultatif** à l'invite. Sans lui, l'étiquette porte le constat mais
**aucun article**, et la commande le dit : un article faux serait pire qu'un article absent. Il
n'y a pas de territoire par défaut.

### Ce que la commande pose : deux rectangles, deux traits

```
FOSSE   [Fosse/Bassin] → territoire → [Rectangle/Rond]
        → côtes INTÉRIEURES → côtes des PLAQUES (facultatives)
        → coin + direction + côté
```

| Ce qui est dessiné | Trait | Pourquoi |
|---|---|---|
| la **dimension intérieure** de l'ouvrage | **`CACHE`** (tireté) | elle est **enterrée** : on ne la voit pas depuis la surface |
| les **plaques** de couverture, de 1 à 50 | **trait plein** | elles sont **au sol**, donc visibles |

Les deux sur `A600-ELEMENT ASSAINISSEMENT`, et le constat en ligne de repère sur
`A700-OBSERVATIONS` :

```
Ancienne fosse d'aisance
int. 2.50 x 1.20 m · plaques 0.80 x 0.80 m · ARTICLE 31 (T1)
```

C'est la convention du dessin, et `CACHE` est le motif tireté que le gabarit porte
réellement ; le garde-fou de `TypesDeLigne` s'applique, donc si le dessin ne l'a pas,
l'ouvrage reste en trait continu **et la commande le dit** — en précisant qu'il devient alors
indistinguable des plaques.

**Deux mesures, pas une.** L'intérieur et les plaques ne se déduisent pas l'un de l'autre :
une dalle déborde ou non, et c'est la **dimension intérieure** qui dit le volume de l'ouvrage.
L'étiquette porte donc les deux. Les plaques sont **facultatives** : une fosse dont on n'a pas
mesuré la dalle se relève quand même.

### Plusieurs plaques

Une grande fosse en porte deux ou trois. On donne leur **nombre** (1 à 50), et la rangée se
répartit le long du grand côté : la longueur est divisée en autant de parts, chaque plaque
centrée dans la sienne.

```
  ┌─────────────────────────────────┐   intérieur, en trait CACHÉ
  │  ┌────┐    ┌────┐    ┌────┐    │
  │  │    │    │    │    │    │    │   trois plaques, en trait plein
  │  └────┘    └────┘    └────┘    │
  └─────────────────────────────────┘
     │── entraxe ──│
```

Trois choses en découlent, et le banc les vérifie :

- **la rangée est symétrique** par rapport à l'ouvrage, quel que soit le nombre : la somme
  des abscisses est nulle, testée de 1 à 50 plaques, et aucune ne sort de l'emprise ;
- **une seule plaque n'est pas un cas particulier** : c'est le même calcul, et son abscisse
  vaut 0. Les abscisses sont **recalculées** à chaque rang et non cumulées, pour qu'une longue
  rangée ne dérive pas ;
- **l'entraxe et le jour sont annoncés** — trois plaques de 0,80 m sur 3 m donnent un entraxe
  de 1 m et un jour de 0,20 m. Et si les plaques **se chevauchent**, la commande le dit avec
  le compte : « 3 × 0.90 m ne tient pas dans 2.00 m ». Elle dessine quand même, mais c'est le
  relevé qu'il faut revoir — un chevauchement veut dire que les deux mesures ne sont pas
  compatibles, et l'empiler en silence serait pire.

Pour une fosse **ronde** à plusieurs plaques, la commande demande la **direction de la
rangée** : un cercle n'a pas de grand côté, et choisir l'axe X en silence serait arbitraire.

**Aucune dimension n'est proposée à l'invite**, et c'est voulu : le gabarit n'a pas de bloc de
fosse, donc rien à suggérer. Une fosse mesurée est une donnée ; une fosse standard serait une
invention.

### Le positionnement : par un COIN

C'est le geste réel d'un relevé. On **accroche un coin qui existe déjà** — l'angle d'un mur,
un coin de dalle — puis on donne la **direction** du grand côté et le **côté** où l'ouvrage se
développe.

> **Les côtes saisies font loi, pas les clics.** Le second point ne donne que la
> **direction**, jamais la longueur : sinon un clic approximatif deviendrait une mesure. Le
> banc vérifie l'invariant qui compte — le coin accroché **est** bien l'un des quatre coins du
> rectangle obtenu, à 10⁻⁹ près, y compris sur un ouvrage tourné.

Un **cercle** se positionne par son centre : un cercle n'a pas de coin.

### Le décalage des plaques

Une dalle n'est pas toujours centrée sur la fosse qu'elle couvre. Deux décalages signés se
saisissent donc, **zéro par défaut** — sans mesure, centré est la seule position qu'on puisse
justifier :

| Décalage | Effet |
|---|---|
| **dans l'axe** du grand côté | glisse **toute la rangée**, sans changer l'entraxe |
| **en travers** | pousse les plaques perpendiculairement, du côté positif de la direction |

Le signe suit la direction donnée au positionnement : les deux décalages se lisent dans le
repère de l'ouvrage, pas dans celui du dessin. Le banc le vérifie à cinq orientations : la
distance de la plaque à l'axe vaut **exactement** le décalage transversal, et son abscisse le
long de l'axe reste celle demandée — les deux décalages sont bien indépendants.

**Le débordement est annoncé, pas refusé.** Une dalle déborde souvent de la fosse qu'elle
couvre, et c'est précisément pour ça que les deux emprises sont deux mesures distinctes. La
commande dit donc de combien ça dépasse, et où — avant le début du grand côté, après sa fin,
ou latéralement — en ajoutant « une dalle déborde souvent, mais vérifie la saisie ». Un
débordement de 40 cm sur une fosse de 2 m est plus probablement un chiffre tapé de travers.

Et un invariant qui mord, au banc : **glisser la rangée ne change pas le débordement total.**
Le jeu se reporte d'un bout à l'autre, il ne se crée pas — vérifié à cinq décalages, du
négatif au très positif.

Sans décalage relevé, les plaques sont centrées sur l'ouvrage et la commande le **dit**.

### La rotation des plaques, indépendante de l'ouvrage

Une dalle posée de travers se relève comme elle est, pas comme elle devrait être. La rotation
des plaques se saisit donc **relativement à l'ouvrage** — 0 = alignées — et seul leur
**rectangle** tourne : leur **position** reste celle que la répartition et les décalages leur
donnent, le long de l'axe de l'ouvrage.

```
  ┌─────────────────────────────┐
  │    ◇          ◇          ◇    │   trois plaques à 45°, toujours sur l'axe
  └─────────────────────────────┘
```

**Et ça oblige à corriger deux calculs.** Une plaque de travers occupe plus de place qu'alignée :
ce qui compte n'est plus sa côte mais son **étendue projetée**, `|L·cosθ| + |l·sinθ|` dans
l'axe et `|L·sinθ| + |l·cosθ|` en travers. Sans cette correction, le **jour** et le
**débordement** annoncés seraient faux dès qu'une plaque n'est plus alignée — et c'est
précisément le cas qu'on vient d'ouvrir. La commande annonce donc l'étendue obtenue, par
exemple « étendue dans l'axe 0.990 m (au lieu de 0.80 m alignées) ».

Le banc vérifie la projection par ses trois valeurs rondes — à 0° la longueur, à **90° les deux
s'échangent**, à 45° `(L+l)/√2` — puis les bornes sur six angles (jamais moins que la plus
petite côte, jamais plus que leur somme), l'indifférence au **signe** de l'angle et au
**demi-tour**, et deux effets indépendants : à 90° sur une fosse étroite, la plaque rentre
**mieux** dans l'axe et **moins bien** en travers. L'invariant du débordement total tient
aussi avec une rotation.

**Et pas de repère.** Le vocabulaire contrôlé n'a pas de code pour une fosse, là où il en a
pour les regards (`R`), les grilles (`G`), les caniveaux (`C`), les tés (`T`) et les siphons
(`SPH`). La commande le **dit** plutôt que d'en inventer un : un préfixe inventé rendrait le
plan illisible à la chaîne de relecture.

### Les bassins : relevés, jamais dimensionnés

Un bassin de rétention n'apparaît dans l'écosystème que comme un **renvoi vers l'extérieur** :
`dimensionnement_collecteurs` le range dans « À compléter par le web (hors corpus local) », et
`dimensionnement_ep_dtu60-11` dit « hors DTU 60.11 : voir règlements EPT / Instruction
technique 1977 / NF EN 752 ».

Donc la commande relève l'**emprise** d'un bassin existant — c'est une mesure de terrain comme
une autre — et **ne dimensionne rien** : ni volume, ni débit de fuite, ni période de retour.
Elle l'annonce à l'invite, avec ces trois renvois. Et son étiquette ne porte **jamais**
d'article, même si un territoire a été saisi : l'écosystème n'a aucun constat à lui opposer.

## Les hachures de mur — deux autorités qui divergent

Le dernier poste de la liste « encore faux ». Ce n'était pas un dessin faux mais une
**capacité inutilisée** : les trois calques existaient, `WallConfig.GetHatchLayerName` les
exposait déjà, et aucune commande ne les employait.

### Le relevé, et le désaccord

| Source | Ce qu'elle dit du remplissage d'un mur |
|---|---|
| **le gabarit** | sur chacun des trois calques `AH1` / `AH2` / `AH3`, **exactement une hachure `SOLID`** (code 70 = 1 : pas de motif, pas d'échelle) |
| **l'app** | 45°, pas **0,12 m** (`hatchLinesForLoops`) — mais émis en **LINE clippées**, et son propre en-tête dit pourquoi : « **R12 sans HATCH** » |

Le désaccord est réel, et les deux sources le sont aussi. **Le gabarit gagne** : sa preuve
porte précisément sur ces trois calques, alors que le 45° de l'app est un **substitut** de
hachure — elle n'en émet pas une parce que le DXF R12 n'a pas d'entité `HATCH`.

Donc **solide par défaut**. Mais les hachures restent offertes, pour une raison de métier : un
remplissage solide **masque ce qui passe dessous**, et sur un plan d'assainissement on a
souvent besoin de voir une canalisation traverser un mur.

```
MURCONFIG    Remplissage des murs [Solide/Hachures/Aucun] <Solide>
```

### Et le pas des hachures vient du gabarit, pas de l'app

`ANSI31` est le motif à 45°, et le gabarit l'emploie **déjà** — sur `A700-OBSERVATIONS`,
`A600-ELEMENT ASSAINISSEMENT` et `A002-CADASTRE`. Le relevé de la **définition du motif**
portée par ces hachures dans le DXF donne un espacement de base de **3,175 unités** : c'est la
table de motifs **ISO** (3,175 mm = 1/8 de pouce), et non l'impériale à 0,125 qu'on suppose
d'ordinaire.

Les deux échelles que le gabarit emploie, et ce qu'elles donnent dans un plan au mètre :

| Échelle | Espacement | Où | 
|---|---|---|
| 0,05 | **0,159 m** | `A600-ELEMENT ASSAINISSEMENT` |
| 0,1 | 0,318 m | `A002-CADASTRE` |

C'est **0,05** qui est retenue. Le 0,12 de l'app est un nombre choisi pour un autre support ;
deux observations indépendantes du gabarit concordent sur 3,175, et le banc vérifie les deux.

> **Le piège non évident** : la rotation de la hachure est **zéro**. La définition d'`ANSI31`
> est **déjà** à 45° — c'est ce que montre le relevé (son angle de motif vaut 45 pour une
> hachure dont la rotation vaut 0). Y remettre 45° donnerait des hachures à **90°**.

### Où ça se pose, et dans quel ordre

Sur le calque de **hachures** du type de mur, jamais sur celui du mur : c'est toute la raison
d'être des trois calques `AH*`, qui se gèlent indépendamment. `MURSOUSOL` → `AH2`,
`CLOISON` → `AH3`, `MURRDC` → `AH1` — la correspondance existait déjà.

Trois détails qui comptent :

- **la hachure est posée AVANT le contour.** AutoCAD dessine dans l'ordre d'ajout : un
  remplissage solide posé après masquerait le trait du mur ;
- **les bulges du contour sont transmis** à `AppendLoop`, donc le remplissage suit les **arcs**.
  Sur un mur courbe, un remplissage hachuré à la corde se verrait ;
- **les patchs de raccord sont remplis aussi.** Ils font partie du mur ; sans eux un
  élargissement dans un angle laisserait un trou blanc dans l'épaisseur.

Et comme le remplissage vit dans `MurDessin`, les **trois** commandes qui dessinent un mur en
héritent d'un coup : `MURRDC` / `MURSOUSOL` / `CLOISON`, `OUVERTURE` (qui retrace le mur en
deux tronçons) et `OFFSETAROD`.

Un refus d'AutoCAD — un contour qui se recoupe — ne fait pas échouer la commande : le mur est
dessiné, et le fait que son épaisseur n'ait pas été remplie est **dit**.

## `RACCORDER` — refondue : six défauts, dont trois destructeurs

La dernière commande du dépôt qui n'avait **jamais été relue** depuis l'origine. L'audit en a
tiré ceci :

| # | Ce qu'elle faisait | Conséquence |
|---|---|---|
| 1 | elle **ne cherchait pas** les extrémités les plus proches, malgré son commentaire qui l'annonçait. Elle prenait le DERNIER sommet du premier et le PREMIER du second, sans condition — la variable `end1` était calculée et **jamais utilisée** | deux tuyaux se faisant face par leurs débuts donnaient une polyligne traversant tout le plan |
| 2 | elle recopiait chaque sommet avec un **bulge de 0** | raccorder deux collecteurs courbes les **redressait** |
| 3 | elle ne vérifiait **aucune distance** | deux canalisations aux deux bouts du plan étaient jointes sans un mot |
| 4 | la polyligne fusionnée gardait le Ø et le matériau du **premier** | elle **affirmait un faux diamètre** sur toute la longueur du second |
| 5 | elle effaçait le second sans toucher à son étiquette | une flèche et un libellé **orphelins**, flottant au-dessus d'une canalisation disparue |
| 6 | le **sens d'écoulement** n'était ni vérifié ni annoncé | alors que la convention du dépôt est nette : premier point = amont, dernier = aval |

### Le refus qui compte

**Deux canalisations de Ø, de matériau ou de pente différents ne se fusionnent pas.** Ce n'est
pas un empêchement technique, c'est une **information** que la fusion effacerait : le dépôt
modélise un changement de section comme **deux portions adjacentes** — c'est ce que
`DecouperTroncons` produit, ce que `CANALISATION` dessine et ce que `CANALMODIF` manipule. La
commande le dit et renvoie où il faut : la touche `[D]` de `CANALISATION`, ou `CANALMODIF`.

Elle refuse aussi un EU avec un EP (deux calques distincts dans la charte), et une polyligne
**sans données** de canalisation — sans elles, une fusion affirmerait des valeurs qu'on n'a pas.

La comparaison des pentes passe par `CanalisationRules.MemePente`, qui porte déjà le piège du
NaN : `Math.Abs(NaN − 2) > 1e-9` vaut **faux**, donc une comparaison naïve manquerait la
frontière entre « pas de pente » et 2 %.

### Le sens d'écoulement, dit à voix haute

Le joint doit être le bout **aval** du premier et le bout **amont** du second. Les quatre
couples de bouts sont essayés, le plus proche gagne, et à égalité c'est **celui qui ne demande
aucun retournement** — pour ne pas toucher au sens que l'utilisateur a tracé.

Quand un retournement est nécessaire, il est fait **et annoncé** : deux canalisations qui se
font face par des bouts de même rôle signifient que l'une a été tracée à contre-courant, et
retourner un tracé change son sens déclaré. `MurArc.Inverser` s'en charge — elle **négue et
renverse** les bulges, ce qui est la seule façon correcte de retourner un chemin courbe.

### La tolérance, empruntée exprès

**0,60 m**, et c'est la tolérance de raccord du fil d'eau. Là-bas elle dit « ce bout touche cet
ouvrage », ici « ces deux bouts sont le même joint » : c'est la même idée physique, et une
seule valeur dans le dépôt vaut mieux que deux qui divergeront. Au-delà, rien ne dit que les
deux canalisations se rejoignaient, et les joindre **inventerait** un tronçon.

En dessous du millimètre les deux bouts sont le même point : le sommet du joint n'est écrit
**qu'une fois**. Sinon un segment droit les relie — droit, parce qu'on n'a aucune raison d'y
mettre une courbure que personne n'a demandée — et la commande dit l'écart qu'elle a comblé.

### L'ordre des opérations

Les deux anciennes polylignes ne sont effacées **qu'à la fin**, après que tout le reste a
réussi. Si quoi que ce soit échoue avant, la transaction est abandonnée et le dessin est
intact. Les étiquettes des **deux** sont retirées par le même `EffaceEtiquettes` que
`CANALMODIF` — celle du second serait orpheline, celle du premier porterait une longueur
fausse — puis une seule flèche est reposée sur la fusion, taguée de son handle.

### Le banc, et l'invariant qui mord

68 vérifications, dont une qui tient tout : **la longueur développée se conserve** — celle de
la fusion vaut la somme des deux, plus l'écart comblé. Et le contrôle qui lui donne du
mordant : en ignorant les bulges, la **même** fusion serait strictement plus courte. C'est
exactement ce que produisait l'ancienne commande.

## Les calques VRD — et la commande qui a été supprimée

C'était le dernier endroit où l'extension écrivait hors charte : **dix calques inventés** et
une commande sans autorité.

### Le relevé

| Ce qu'écrivait le code | Dans les 27 du gabarit ? | Dans les 26 du design system ? |
|---|---|---|
| `ROUTES` `RUES` `CHEMINS` `PARKINGS` `AXES_VOIRIE` `MARQUAGE_SOL` | non | non |
| `RESEAU_ELECTRIQUE` `RESEAU_GAZ` `RESEAU_TELECOM` `ECLAIRAGE_PUBLIC` | non | non |

### La voirie : tranchée par un précédent

Tout part sur **`A800-AMENAGEMENT EXTERIEUR`**, et ce n'est pas un choix par dépit :
**`BORDURE` y dessine déjà des bordures de VOIRIE** — 14 types au catalogue — et `MURET` et
`CLOTURE` y vont aussi. Une chaussée est de l'aménagement extérieur dans cette charte, au même
titre que la bordure qui la borde. Un test vérifie que les deux commandes tombent bien sur le
**même** calque.

Un seul calque pour les quatre natures : la charte n'en a qu'un pour l'aménagement extérieur,
et inventer `A810-VOIRIE` serait retomber dans le défaut qu'on corrige.

**La couleur ne vient plus de la nature de voie.** L'ancien code posait du rouge pour une
route, du vert pour une rue, du magenta pour un chemin. Dans la charte, c'est le **calque** qui
donne la couleur ; une couleur d'entité par-dessus un calque de charte est hors charte. Les
entités héritent.

### `RESEAU` : supprimée

Les réseaux **secs** — gaz, télécom, électricité, éclairage — n'ont **aucun** calque AROD :
absents des 27 du gabarit, absents des 26 du design system, et le skill `arod-plan-cad` note
lui-même, pour les calques de fond, « **à définir** ».

Il n'y avait donc pas de relevé à faire mais une **décision à prendre**, et elle ne m'appartenait
pas : j'ai posé la question avec les quatre options (supprimer, demander le calque à la saisie,
tout sur `A800`, ou sur `A002-CADASTRE` comme fond de tiers). **Réponse : supprimer.**

C'est le choix cohérent. La charte AROD est une charte d'**assainissement** ; un outil qui ne
peut pas nommer son calque sans l'inventer n'y a pas sa place, et l'extension est déjà « un
sous-ensemble volontaire ». Mettre un branchement gaz sur `A800` l'aurait rendu indistinguable
d'un muret au gel de calque — sur un plan dont on se sert pour creuser, c'est pire que rien.

### Le défaut qu'on ne voyait pas : `VOIRIE` échouait

En relevant les types de ligne, j'ai trouvé autre chose. `VOIRIE` posait `CENTER` sur l'axe et
`DASHED` sur le marquage. Or le gabarit ne porte que **sept** motifs, et ce sont des noms
français :

```
Continuous · CONTINU        ligne continue
CACHE                       tirets,          motif  9,525 u
CACHEX2                     tirets,          motif  0,75  u
INTERROMPU                  tirets longs,    motif 19,05  u
RAYITAS                     tirets fins,     motif  0,375 u
LIMITE1                     ligne-cercles,   motif 36,83  u
ACAD_ISO12W100              tiret deux points, motif 21   u
```

`CENTER`, `DASHED`, `DASHDOT`, `DOT` sont les noms de l'`acad.lin` **anglais**. Affecter un type
de ligne absent du dessin lève `eKeyNotFound` — donc **`VOIRIE` plantait** dans un dessin issu
du gabarit, à la ligne de son axe. Exactement le même piège que le calque `RACCORDS`, déjà
corrigé une fois dans ce dépôt.

D'où `TypesDeLigne`, un garde-fou **partagé** avec les lignes de niveau de `COUPE` : on
n'applique un motif que **s'il est dans le dessin**, et l'échelle est réglée pour que le motif
se répète un nombre lisible de fois sur la longueur tracée — sans quoi un motif de 21 unités
de planche couvrirait toute une rue d'un seul tiret. Si le motif manque, la commande le **dit**
et trace en continu : mieux vaut un trait plein qu'une commande qui échoue.

L'axe prend `ACAD_ISO12W100`, le seul motif d'**axe** du gabarit. Le marquage prend
`INTERROMPU`. Ce n'est **pas** la reproduction d'un marquage réglementaire : l'écosystème AROD
n'en déclare aucun.

### Et des « normes » qui n'en étaient pas

Le module portait une classe `Standards`, intitulée « **Standards de voirie française** » :
largeurs minimales (6 m pour une route…), rayons de courbure minimaux (50 m…), pentes maximales
(5 %…). **Aucune source** dans l'écosystème, et **aucun code ne l'utilisait**. Supprimée : une
valeur réglementaire sans référence est pire qu'une valeur absente, parce qu'on la croit.

Les largeurs proposées à l'invite (7 / 5 / 3 / 5 m) restent, mais dites pour ce qu'elles sont
— des **ordres de grandeur**, pas une norme — et la commande le répète à l'écran.

### La géométrie : le moteur des murs, tel quel

Une voie de 7 m est géométriquement **le même objet** qu'un mur de 7 m. `VOIRIE` ne décale
donc plus son axe avec `GetOffsetCurves` d'AutoCAD en segments droits : elle passe par le même
chemin que `MURRDC`.

```
VOIRIE   en cours de tracé : [L]argeur [A]rc [G]uides [B]ord [I]nverser [F]ermer [U]ndo
```

| Ce qu'elle gagne | D'où ça vient |
|---|---|
| les **arcs** tangents, `[A]rc` | `SaisiePoint.BulgeModeArc` et `MurArc` |
| les **guides** et l'aperçu dynamique, `[G]uides` | `SaisiePoint` et `GuidesRules` |
| un **contour fermé** en onglet au lieu de deux bords indépendants | `MurRules.ContourTronconArc` |
| le **chanfrein** quand l'onglet part trop loin | le même contour |
| l'**élargissement en cours de tracé**, `[L]argeur` | `MurRules.DecouperTroncons` |
| les **patchs** qui comblent l'encoche en V d'un élargissement dans un angle | `MurRules.PatchsDeRaccord` |
| `[F]ermer` pour une boucle (un parking, un giratoire) | le même découpage |

**`[B]ord` est la justification des murs, avec les mots d'une voie.** On relève souvent une
bordure, pas un axe : `[B]ord` dit que le tracé suit un **bord de chaussée**, et `[I]nverser`
choisit de quel côté est la chaussée. En interne c'est `Justification.Ext` — l'enum des murs
dit « extérieur » parce qu'il parle d'un bâtiment ; pour une voie c'est simplement le bord
d'où l'on a tracé.

Même logique pour un élargissement : sur un tracé **axial** la chaussée s'élargit
symétriquement (`ModeAlignement.Axe`) ; sur un **bord**, c'est le bord tracé qui reste en place
et la chaussée qui s'élargit de l'autre côté (`ModeAlignement.Ext`) — le geste réel d'un
élargissement de voie.

### La hachure suit enfin les virages

C'est le gain le plus visible. `Hatch.AppendLoop` accepte une collection de **bulges** : la
chaussée est donc hachurée sur le **contour du tronçon**, arcs compris. L'ancien code
reconstruisait un polygone à partir des seuls sommets de l'axe, et une voie courbe se
retrouvait hachurée **de travers**, le virage coupé à la corde.

### Le refus à la saisie, et ce qu'il n'est pas

Un virage dont le rayon est **inférieur ou égal à la demi-largeur** est refusé au clic : le
bord intérieur de la chaussée se recouperait, et il n'existe alors **aucun** contour. C'est de
la géométrie, pas un rayon de giration réglementaire — l'écosystème AROD n'en déclare aucun,
et la classe `Standards` qui prétendait le contraire a été supprimée.

Le banc le vérifie **à l'échelle d'une voirie**, là où la demi-largeur est grande devant les
rayons courants : un quart de cercle de rayon 50 avec une voie de 7 m donne bien deux bords
concentriques à 46,5 et 53,5 m, bulge conservé ; à rayon 3 le bord intérieur **n'existe pas**
alors que l'extérieur existe toujours — ce qui prouve que c'est bien l'intérieur qui limite ;
et pile à la demi-largeur il dégénère.

### Ce qui reste volontairement de côté

La voirie **ne porte pas** de XData. Les murs en écrivent (type, largeur, hauteur, axe,
bulges) et `OFFSETAROD` les relit — si une voie en portait, elle serait relue comme un
**mur**. Lui donner ses propres données persistantes serait une fonctionnalité de plus, pas
une réutilisation ; `OFFSETAROD` ne sait donc pas décaler une voie.

## `CULOTTE` — refondue : une culotte n'est pas un symbole

```
CULOTTE          (alias BRANCHEMENT)
```

L'ancienne commande dessinait un bloc inventé de **deux traits de 50 et 100 unités** — 50 et
100 **mètres** dans un plan au mètre — avec un texte de **2,5 m** de haut, posé n'importe où,
sans aucun rapport avec une canalisation. Elle était inutilisable, et le dépôt le disait.

### Le relevé qui l'a refondue

En cherchant le bon bloc, j'ai trouvé qu'il n'y en a pas — et surtout **pourquoi** :

| Source | Ce qu'elle dit de la culotte |
|---|---|
| le gabarit | **aucun bloc**. Ses raccords sont `Té de visite`, `Té pied de chute`, `Siphon Té`, `Départ de chute`, `C01Raccord` (quatre cercles concentriques et une tige), `racord sur chute` (un cercle, une tige, une cuvette) |
| `bibliotheque_produits.json` | une famille `culotte / embranchement`, « simple ou double, à 45°/87° » — **sans `blocs_plan`, sans repère** |
| le catalogue d'observations | `BRCHT_RAC` « Branchement avec raccordement par culotte » et `BRCHT_RAC_DBL` « … par culotte double » |
| le wizard `WIZ_BRANCHE` | numéro, type de raccordement, orientation horaire, qualificatifs, métrage |

Le détail qui tranche : **toutes les familles de pièces qui ont un symbole listent un
`blocs_plan`.** `té de visite` en a trois, `regard de visite` aussi. `culotte / embranchement`
n'en a aucun — comme `coude` et comme `manchon / raccord`.

> **Une culotte est une pièce au bordereau et une OBSERVATION au plan, pas un symbole.** Ce
> qui se dessine, c'est le **branchement** qu'elle raccorde.

D'où la commande refondue, qui suit le wizard de l'app : on désigne la canalisation, on donne
le métrage, et elle pose une **observation `BRCHT`** en ligne de repère.

### Ce qu'elle demande

| Étape | Détail |
|---|---|
| la canalisation | **obligatoire** — pas de mode « point libre » comme `DEFAUT` : sans axe, l'orientation horaire n'a aucun sens, et c'est elle qui porte le relevé |
| le métrage | métrage depuis l'amont, ou point projeté — le **même** code que `CANALMODIF` |
| le numéro | proposé d'après ce que le dessin porte déjà, comme `nextBn` |
| le type | les **8** de `BRANCH_TYPES` |
| l'orientation | `1h` à `12h`, facultative comme dans l'app |
| les qualificatifs | les **19** en 5 groupes, autant qu'on veut |

### Une culotte double pose DEUX branchements

À lettres consécutives et au **même métrage** — `n°4a` et `n°4b` — chacun avec **son**
orientation et **ses** qualificatifs. C'est le port exact de l'app, et c'est juste : une
culotte double raccorde deux branchements distincts au même point.

L'ordre du libellé **change** entre simple et double, et ce n'est pas une inattention de
l'app :

```
simple :  Branchement n°1a à 3h - raccordement par culotte - pénétrant
double :  Branchement n°1a à 3h - pénétrant - raccordement par culotte double
```

Pour un double le type est **commun** aux deux branchements, donc il passe en queue des deux
libellés, après les qualificatifs qui, eux, sont propres à chacun. Le banc vérifie les deux
ordres sur le même jeu de données — c'est ce qui donne du mordant au contrôle.

### Le trait d'arrivée, et ce qu'il refuse de dessiner

L'horaire d'une inspection télévisée se lit **en regardant vers l'aval**, 12h à la voûte. Donc
1h à 5h arrivent à **droite** de l'écoulement, 7h à 11h à **gauche** — et la commande pose un
court trait de ce côté, perpendiculaire à la tangente au métrage (donc juste aussi **dans une
courbe**).

**`12h` et `6h` n'en reçoivent aucun**, et c'est dit à l'invite : une arrivée en voûte ou en
radier est **verticale**, elle n'a aucune direction en plan. Inventer un côté pour elles
mettrait un trait là où le relevé ne dit rien. L'heure reste au libellé.

Sa longueur vaut trois hauteurs de texte d'observation (0,36 m). Le gabarit ne déclare aucune
longueur pour ce trait — il n'a pas de symbole de branchement — donc elle est prise dans la
même famille d'échelle que l'annotation qu'elle accompagne, comme `COUPE` dérive ses cercles
de la sienne, plutôt que posée sans origine.

### Deux écarts assumés

- **le défaut est la culotte**, là où l'app propose `raccordement par piquage direct`
  (`BRANCH_TYPES[0]`). Son outil n'est pas nommé d'après un type ; cette commande s'appelle
  `CULOTTE`. Le vocabulaire est le même, seul le défaut diffère ;
- **le séparateur est le tiret ASCII.** L'app emploie le demi-cadratin `–` (U+2013), au-delà
  du plafond U+00FF du gabarit. Quatrième fois que ce plafond impose un écart, après les cotes
  de profondeur, les changements de section et le `dH` de la cotation. Les 19 qualificatifs,
  eux, tiennent tous dessous — accents compris, et le banc le vérifie dans les deux sens.

### Un numéro invalide est refusé, pas produit

Au-delà de `z`, l'app incrémenterait le code de caractère et produirait `1{`. Ici le numéro
est **refusé** : un numéro illisible vaut moins qu'un refus.

### Au passage, deux défauts attrapés

- **un attribut orphelin.** En retirant l'ancienne commande, `[CommandMethod("CULOTTE")]`
  restait seul juste au-dessus de la méthode suivante — en C# il se serait appliqué à elle,
  et **`RACCORDER` aurait répondu aussi à `CULOTTE`**. Ça compile sans un mot ; l'inventaire
  des commandes l'a montré ;
- **les lignes de repère étaient invisibles au relevé.** Le texte d'un `MLeader` n'est pas une
  entité de l'espace objet, c'est le `MText` qu'il porte. Le lecteur d'étiquettes existantes
  ne le lisait pas, donc aucune annotation posée par `DEFAUT` ou `CULOTTE` n'aurait compté
  dans une numérotation automatique. Corrigé dans le lecteur commun.

## `COTATION` — coter, dans les deux sens du mot

```
COTATION [Points/Canalisation/Branche] <Points>
```

L'app a **trois** modules de cotes. Un seul méritait d'être porté, et le dire est le cœur de
cette commande.

| Module de l'app | Dans l'extension |
|---|---|
| `arod-cotation.js` — le triplet `L` / `dH` / `p` | **porté** : AutoCAD n'a aucun équivalent natif |
| `arod-cotes-plan.js` — cotes de plan, modes topo et schéma | **non porté** : c'est une cote AutoCAD, en mieux |
| `arod-cotes-anticollision.js` — trois passes anti-chevauchement | **non porté** : sans objet dans AutoCAD |

Et **cinquante-huit** modes qui ne viennent pas de l'app : `Diametres`, l'étiquetage automatique
des Ø de tout le plan, `Profondeurs`, la cotation automatique des profondeurs, `Pentes`,
celle des pentes, `Regards`, celle des dimensions d'ouvrage, `Espacement`, le contrôle de
la distance entre regards de visite, `Direction`, celui des coudes sans regard, `Rupture`,
celui des changements de pente, `Couverture`, celui de la hauteur de terre au-dessus du
tuyau, `Lit`, la profondeur de fouille que le lit de pose impose, `Grillage`, le relevé du
grillage avertisseur, `Tranchee`, la largeur de tranchée et le blindage, `ENrobage`, la
zone d'enrobage et son volume, `REMblai`, le remblai proprement dit au-dessus d'elle, et
`COMpactage`, le nombre de couches et la méthode à préciser, et `DEblai`, l'évacuation des
déblais, `REFection`, la réfection de surface, et `CHantier`, les habilitations et
l'installation de chantier, et `REColement`, l'inventaire des données manquantes, et
`ESSais`, le périmètre des essais de réception, et `ITV`, le
vocabulaire des observations, et `CUrage`, l'auto-curage et l'hydrocurage, et `ENTretien`, le
classement par besoin d'entretien, et `LIMite`, le regard de limite de propriété, et `BPE`,
le regard de branchement, `TE`, la pièce au pied de chaque descente, `SIPhon`, sa moitié
EP, `SOL`, le siphon de sol et la grille, `AValoir`, la grille avaloir pour
elle-même, `CANiveau`, la grille caniveau, `VISite`, la cunette et le rôle
des regards, `TAMpon`, l'origine des profondeurs, `PIed`, le té de
visite en pied de chute, `BOIte`, la boîte de branchement sous le nom de son
territoire, `DISpositif`, l'ouvrage apparié que rien ne définit, `MATerialisation`,
la frontière elle-même, `RECTiligne`, le tracé du branchement, `EQUipement`,
ce qui se trouve en aval de la limite, `MODification`, les traces d'une reprise, et
`DEFauts`, ce qui rend un désordre chiffrable, `ETUde`, le bord du dessin, et
`CONtrebas`, le fil d'eau privé face à celui de l'égout, `ANTirefoulement`, la
protection contre le reflux, `NOMbre`, le compte des branchements rapporté à l'unité du
territoire, `CLAndestin`, les candidats que le plan peut désigner sans jamais les qualifier, et
`EMPrise`, le tiers de question que la charte autorise, et `SYMbole`, qui pose les onze symboles
que la charte n'avait pas, et `PREtraitement`, les trois constats que CPS range sous un seul
article, et `BROyeur`, les deux objets d'un seul constat, et `PIScine`, les cinq conditions d'une seule
question, `STOckage`, la limite de la charte que je venais de poser, et `PUBlic`, le critère
qu'elle n'avait pas, et `AEP`, `REJets`, `EUNd` et `MISe`, les sept derniers constats de
l'index, `MINi`, le diamètre minimal au seuil du territoire, et `INFiltration` et
`REParation`, les deux derniers constats — les **cinquante-six** derniers appuyés sur le
référentiel.

### `Points` : une **vraie** cote AutoCAD

L'app dessine ses cotes à la main — un trait, deux bornes, un libellé — parce qu'un canevas
SVG n'a rien d'autre. AutoCAD a un objet de cote **associatif** : une `AlignedDimension` se
recalcule quand les points bougent. Reproduire le trait et le texte à la main aurait donné une
cote qui **mentirait dès le premier déplacement**, et une cote qui mente est pire qu'une cote
absente.

Le **mode schéma** de l'app (une valeur saisie, pour un plan qui n'est pas à l'échelle) est
couvert par l'invite de texte : Entrée laisse AutoCAD mesurer, un texte saisi s'impose — et la
commande prévient que ce texte **ne suivra pas** la géométrie.

Le style de cote est celui **courant dans le dessin**, donc celui du gabarit quand on travaille
dedans. En inventer un imposerait une hauteur de texte et un format de flèche que la charte
n'a jamais déclarés.

### `Canalisation` et `Branche` : le triplet du métier

```
R1 - R5  (3 troncons)
L = 46.31 m   dH = -0.92 m   p = 2.0 %
```

Ce que l'extension a et que l'app n'a pas : **les vraies profondeurs et les vraies longueurs**,
lues dans le dessin. D'où deux choix qui comptent :

- la portée est la longueur **développée** — deux regards distants de 50 m à vol d'oiseau
  peuvent être reliés par 58 m de collecteur courbe, et la pente creuse sur sa vraie longueur.
  Un banc le vérifie : à dénivelé égal, la courbe donne une pente **plus douce** que la corde ;
- la pente est **déléguée** à `CoupeRules.PenteReelle`, celle que `COUPE` dessine et que
  `FILEAU` calcule. Une cote qui contredirait le profil du même réseau serait pire que pas de
  cote. Le cheminement entre deux ouvrages est lui aussi celui de `COUPE` (`CheminEntre`).

La commande ne se contente pas d'afficher trois nombres : elle **dit ce qu'ils signifient**
quand ils sont anormaux — fil d'eau qui remonte, pente nulle, profondeur manquante à l'un des
deux bouts, tronçon sans longueur exploitable (et dans ce dernier cas, que la portée est
sous-estimée **donc** la pente surestimée).

### `Diametres` : étiqueter tout le plan

```
COTATION Diametres   [Manquantes/Toutes]
```

Une canalisation traçée par `CANALISATION` reçoit sa flèche et son étiquette `PVCØ125` au
moment du tracé. Mais **un plan réel en perd en route** : une étiquette effacée à la main, une
canalisation copiée par un `COPIER` d'AutoCAD, un Ø modifié par une édition directe. Le plan
porte alors des canalisations muettes, et **rien ne le dit**.

Ce mode les retrouve toutes et les étiquette — par le **même code** que `CANALISATION`
(`PoserFleche`), donc même bloc, même calque, même format. Une étiquette posée après coup est
indistinguable d'une étiquette posée au tracé.

**Le lien existait déjà.** Chaque étiquette porte le **handle** de sa polyligne dans ses
XData — posé là pour que `CANALMODIF` retrouve la bonne. C'est ce même lien qui dit ici, sans
ambiguïté, quelle canalisation est déjà étiquetée. Chercher « un bloc près du milieu »
tomberait faux dès que deux canalisations se croisent.

**Deux parcours, pas n².** Le plan est lu **deux fois** : une pour indexer les handles que les
étiquettes désignent, une pour relever les canalisations. Demander « celle-ci a-t-elle une
étiquette ? » une fois par canalisation referait le tour de l'espace objet à chaque coup, soit
un coût au carré sur un plan fourni.

| Option | Pour quoi |
|---|---|
| `Manquantes` (défaut) | le cas sûr : on ne touche pas à ce qui existe |
| `Toutes` | quand un Ø a changé sans que l'étiquette suive — les anciennes sont retirées puis reposées au Ø que porte chaque canalisation |

**Pourquoi `Toutes` est nécessaire, et pourquoi ce n'est pas automatique :** l'étiquette ne
porte que le **handle** de sa canalisation, pas le diamètre qu'elle affichait. On ne peut donc
**pas détecter** qu'elle a vieilli. Faute de pouvoir comparer, on laisse choisir plutôt que de
tout refaire d'office.

Le bilan ne mentionne **que ce qui est arrivé** — un plan déjà en ordre ne produit pas une
liste de zéros — et il explique les polylignes sans données : s'il n'y a **que** cela, c'est
que le plan n'a pas été tracé par `CANALISATION`, et le dire évite de chercher longtemps
pourquoi rien ne s'étiquette. Un Ø ne se devine pas d'un simple trait.

### `Profondeurs` : coter tout le plan d'un coup

```
COTATION Profondeurs
  Étages du dessin : SS (+139.15 m), RDC (+142.50 m)
  Étage de ces ouvrages, Entrée pour « RDC »: SS
  Coter [Manquantes/Toutes] <Manquantes>:
```

**Ce que le plan dit déjà.** Le gabarit porte la profondeur dans l'attribut
`FILEAUREGARD` de l'étiquette `txtRegard`, au format `Fe : 0.85`, et c'est `FILEAU` qui
l'y écrit. Restent deux trous, tous deux vérifiés :

1. **un ouvrage sans étiquette n'a nulle part où la porter.** `FILEAU` le dit lui-même —
   « leur fil d'eau est calculé mais n'a nulle part à s'écrire » — et s'arrête là ;
2. **un `Fe` ne dit pas de quel plancher il descend.** `profondeurs.py` du dépôt
   `arod-ecosystem` documente la règle et en tire son option `--cote-ssol` : « un regard
   dans l'emprise des murs de sous-sol a son fil d'eau référencé au **plancher du
   sous-sol**, ~2 à 3 m plus bas que le RDC ». Deux ouvrages marqués `Fe : 0.85` peuvent
   donc être à 3 m l'un de l'autre en profondeur réelle, et rien sur le plan ne le dit.

Ce mode comble les deux. La cote s'écrit :

```
R1 · Fe : 0.85
R3 · Fe : 0.85 (SS) · prof. 4.20 m sous RDC
```

**Rien n'est recalculé ici.** Les profondeurs viennent de `FilEauRules.Calculer`, par le
**même appel** que `COUPE` : celles déjà écrites sont conservées, les manquantes
complétées. Une cote du plan ne peut donc pas contredire le profil en long ni l'étiquette
d'à côté — et c'est tout l'intérêt de n'avoir qu'une seule lecture du réseau
(`ReseauLecture`) et qu'un seul calcul.

**L'étage n'est pas deviné.** La règle de `profondeurs.py` parle de « l'emprise des murs
de sous-sol », et un contour de mur n'est pas l'emprise d'un local : prétendre le déduire
serait inventer. L'étage est donc **demandé**, comme `--cote-ssol` demande sa cote — et la
question ne se pose **que** si le dessin a au moins deux étages cotés par `ETAGE`. Sur un
plan à un niveau, aucune invite de plus et la cote porte le `Fe` seul.

| Ce que la cote sait | Ce qu'elle écrit |
|---|---|
| l'étage est celui de référence | le `Fe` seul — la profondeur absolue **est** le `Fe`, un second nombre identique n'apprend rien |
| l'étage est plus bas, et coté | `Fe`, l'étage, et `prof. 4.20 m sous RDC` (la formule de `--cote-ssol`) |
| l'étage est plus haut | `au-dessus du RDC`, et non une profondeur négative, qui se lirait à contresens |
| l'étage n'a pas d'altitude | `altitude de Combles inconnue` — mieux vaut une cote qui dit ce qu'elle ne sait pas |
| la profondeur est inconnue | **rien** : une profondeur ne s'invente pas, et `FILEAU` est nommé |

**Où la cote se pose.** Dans le **plus grand vide angulaire** autour de l'ouvrage — la
bissectrice du plus grand écart entre les directions par lesquelles les canalisations le
quittent et celle de son étiquette. Une cote posée sur une canalisation n'est pas une
cote, et c'est le seul choix qui ne demande rien à l'opérateur. Un regard de tête, avec
une seule canalisation, reçoit donc sa cote à l'opposé.

> Des vides **égaux** vont au premier lu, et la comparaison se fait à `1e-9` près. Ce
> n'est pas une précaution de style : trois branches à 120° donnent trois vides qui
> diffèrent d'un *ulp*, et une comparaison stricte laissait le bruit du calcul flottant
> choisir le côté où la cote se pose. Le banc l'a attrapé.

La distance est de **1,20 m**, dix hauteurs de texte d'observation : de quoi dégager le
plus grand regard du gabarit (`Regard 120x120`, demi-diagonale 0,85 m). Ce n'est pas une
règle de la charte, c'est un point de départ — et une ligne de repère AutoCAD se déplace
à la souris. C'est exactement pourquoi `arod-cotes-anticollision.js` n'a pas été porté.

**`Manquantes` / `Toutes`** comme pour les diamètres, et pour la même raison : la cote ne
porte que le **repère** de son ouvrage dans ses XData, pas la valeur qu'elle affichait. On
ne peut donc pas détecter qu'elle a vieilli. Une différence toutefois : la clé est ici un
repère et non un *handle*, donc la comparaison **ignore la casse** — tout le réseau indexe
ainsi, et sans cela `R2` et `r2` recevraient deux cotes. Et en mode `Toutes`, un ouvrage
dont la profondeur est devenue inconnue **garde** son ancienne cote : effacer un nombre
pour n'en écrire aucun ferait perdre au plan une information qu'il portait.

### `Pentes` : coter tout le plan, avec le verdict

```
COTATION Pentes
  Coter [Manquantes/Toutes] <Manquantes>:
```

**La seule donnée du dessin que le plan n'affichait nulle part.** La pente est enregistrée
dans les XData de chaque portion depuis `CANALISATION` et `CANALMODIF`, et
`CanalisationRules` l'écrit noir sur blanc :

> « deux portions qui ne diffèrent que par leur pente portent la **MÊME étiquette**,
> puisque le plan n'affiche pas la pente »

La donnée est donc dans le dessin et **invisible** — une contre-pente peut s'y trouver sans
que rien ne le dise. Ce mode l'écrit, et la **juge**.

```
p = 2.0 %
p = 1.5 % (cible AROD 2.0-3.0 %)
p = 0.5 % (mini 1.0 % DTU 60.11 P2 §6.1 et §6.3)
p = -0.8 % CONTRE-PENTE
p = 2.0 % · reel 1.2 %
```

#### Les seuils, et leurs sources

Tous relevés dans `arod-ecosystem/skills/arod-prescriptions/references/`. **Aucun n'est
inventé.**

| Seuil | Valeur | Source |
|---|---|---|
| Cible de conception AROD | **2 à 3 %** | `regles_conception.md` §1 — « règle métier imposée par AROD », fourchette de **bonne pratique** |
| Minimum en élévation (bâtiment) | **1 %** | DTU 60.11 P2 §6.1 (raccordement) et §6.3 (collecteurs), p. 16 |
| Minimum enterré, eaux usées | **0,2 %** (2 ‰) | CEREMA 2014 p. 15, d'après INT 77-284 |
| Minimum enterré, EP et unitaire | **0,3 %** (3 ‰) | CEREMA 2014 p. 16, d'après INT 77-284 |

Deux choses que le référentiel souligne et que le code respecte :

- **la cible AROD est plus exigeante que les planchers**, qui sont « des planchers, pas des
  cibles ». Une pente de 1,5 % en bâtiment est donc *conforme* **et** *sous la cible* : ce
  sont deux énoncés différents, et le libellé les distingue ;
- **aucun barème fin Ø → pente** n'existe dans les sources dépouillées
  (`coefficients_rugosite_auto-curage.md` : « non trouvé sous forme de table »). Le minimum
  ne dépend donc **pas** du diamètre, et la signature de `Minimum` n'en prend pas.

> **La même pente ne dit pas la même chose selon la situation.** 0,5 % en élévation est
> **sous le plancher** du DTU ; la même 0,5 % enterrée en EU est au-dessus du plancher
> public de 0,2 %. C'est tout l'intérêt de juger sur la `Situation` que la canalisation
> porte déjà dans ses XData.

#### Ce qui n'est pas tranché, et qui est donc dit

Pour une canalisation **enterrée**, le référentiel distingue le réseau *public* (minima
CEREMA) du *privatif* (où le DTU 60.11 s'applique), et prévient que le règlement
d'assainissement de l'EPT impose souvent ~3 % à un branchement. Les XData ne disent pas
laquelle des deux : la commande cite le minimum du réseau public et **signale la
réserve** en console, au lieu de choisir à la place de l'opérateur.

**Et aucun plafond.** Le référentiel ne limite pas la pente ; il plafonne la **vitesse** à
4 m/s (CEREMA p. 15-16), ce qui n'est pas la même grandeur et demande un débit pour être
évalué. Une pente de 20 % est donc rapportée comme **hors cible**, et pas comme un défaut.

| Verdict | Ce que la cote porte |
|---|---|
| dans la cible | la valeur seule — rien à ajouter |
| sous la cible / au-delà | la cible rappelée : un nombre seul ne dit pas s'il est bon |
| sous le minimum | le minimum **et sa source** : la seule non-conformité normative des sept cas, et elle se défend sur le plan |
| nulle, contre-pente | dit **en mots**. Un `-0.8 %` passe inaperçu, un « CONTRE-PENTE » non |
| non déclarée, eau potable | **rien** — et l'eau potable est sous pression, la pente n'a pas d'objet |

#### La pente réelle comme contrôle

`CoupeRules.PenteReelle` se décrit elle-même comme un **contrôle** : « elle doit retomber
sur la pente saisie, et un écart signale un diamètre qui change ou une profondeur
verrouillée ». Quand les deux divergent, la cote montre les **deux** — la déclarée est
l'intention, la réelle est ce que les profondeurs calées donnent. N'en afficher qu'une
serait choisir laquelle mentir.

Le seuil de divergence n'est pas une tolérance inventée : c'est celui de l'**affichage**.
Deux pentes qui s'écrivent pareil ne diffèrent pas, et `p = 2.0 % · reel 2.0 %` serait du
bruit.

> **Deux conditions, et non une.** `EcartVisible` dit si les deux pentes *diffèrent*, et
> une pente inconnue diffère bien d'une pente déclarée — c'est la sémantique de
> `CanalisationRules.MemePente`. Mais afficher un second nombre demande de l'**avoir** :
> sans profondeurs aux deux bouts, il n'y a pas de contradiction à montrer, seulement un
> calcul qui n'a pas eu lieu. Le banc a attrapé le `reel NaN %` que la confusion
> produisait.

#### Deux pièges, deux fois attrapés par le banc

- **le zéro n'a pas de signe.** Une pente de −1e−12 arrondie à la décimale est nulle, et
  `(-1e-12).ToString("0.0")` écrit `-0.0` : un moins devant un zéro, qui se lit comme une
  contre-pente alors que c'est une pente nulle. Le signe se lit sur la valeur
  **arrondie** — troisième fois que ce piège se présente, après le dénivelé de
  `CotationRules.Format` et la profondeur absolue ;
- **le format du nombre** est celui de `CotationRules.Format`, une décimale, point décimal,
  culture invariante. Un **témoin** vérifie que le triplet `L / dH / p` et le passage
  automatique écrivent la même pente : deux façons de l'écrire finiraient par différer.

#### Où la cote se pose

L'ancre est le milieu de la **corde du plus long segment** — exactement là où
`PoserFleche` pose l'étiquette de Ø, par le même `CanalisationRules.SegmentLePlusLong`.
Les deux annotations d'une même canalisation partent donc du même point.

Le texte part **à droite du sens d'écoulement** : l'étiquette de Ø occupe l'axe, et son
repli en MTEXT est ancré en bas à gauche, donc s'étend vers la gauche du tracé. La
distance est celle des cotes de profondeur, pour que toutes les cotes automatiques de
`A610` se tiennent au même retrait.

### `Regards` : coter les dimensions, et ce qu'elles disent de l'accès

```
COTATION Regards
  Coter [Manquantes/Toutes] <Manquantes>:
```

**Il n'y a pas de « diamètre » à lire.** Relevé dans `_trame-arod-extrait.dxf` : le gabarit
n'a que des regards **carrés** — `Regard 20x20`, `30x30`, `40x40`, `50x50`, `60x60`,
`70x70`, `80x80`, `100x100`, `120x120`. Pas de `90x90`, et **aucun regard rond**. La
dimension est un **côté, en centimètres** ; le barème normatif, lui, parle de `DN/ID` en
millimètres, d'où la conversion.

**Et le barème existe.** `regles_conception.md` §6.2 cite **NF EN 476** via F70-I §2.7.3
p. 35 :

| DN/ID | Accès |
|---|---|
| **≥ 1000 mm** | regards **visitables** (accès personnel) |
| **800 à 1000 mm** | accès **exceptionnel avec harnais** |

Les deux seuils tombent **exactement entre deux tailles du gabarit** : `80x80` est le cas
du harnais, `100x100` le premier visitable. Comme le gabarit saute de 80 à 100, **une
seule** de ses neuf tailles demande le harnais et **deux** sont visitables — un banc le
vérifie taille par taille.

```
R1 · 100x100 cm · visitable (NF EN 476)
R2 · 80x80 cm · harnais (NF EN 476)
R3 · 60x60 cm
R4 · 80x80 cm (symbole) · harnais (NF EN 476)
G1 · 40x40 cm
```

> **Sous 800 mm, la cote ne porte que la dimension.** Le référentiel donne le seuil du
> harnais et celui du visitable, **pas ce qui est en dessous**. Écrire « non visitable »
> serait une affirmation qu'aucune source dépouillée ne porte : l'opérateur lit la réserve
> en console, pas une invention sur le plan.

#### Trois sources pour la dimension, par ordre d'autorité

1. l'attribut **`DIMENSIONREGARD`** de l'étiquette `txtRegard` — la cote **mesurée** ;
2. l'**état de visibilité** du bloc dynamique `R01Carre`, que le gabarit nomme par le côté
   en cm (« 50 ») ;
3. le **nom du bloc**, `Regard 80x80`.

Les deux dernières sont des tailles de **catalogue**, et la cote le dit : `(symbole)`.
`RegardRules.FormatCote` est explicite — « c'est la cote MESURÉE qui est écrite, pas la
taille du bloc ; le symbole est un symbole, l'étiquette est la donnée ». Une étiquette qui
diffère de son symbole n'est donc **pas** un défaut : c'est le principe.

> L'ordre 2 avant 3 n'est pas cosmétique. Sur un plan tracé avec le gabarit, `REGARD` pose
> `R01Carre`, dont le **nom ne dit rien** : la taille est dans l'état de visibilité. Il a
> donc fallu un **lecteur** d'état (`AssainissementDraw.EtatVisibilite`) à côté de
> l'écrivain qui existait déjà — sans lui, un regard posé par `REGARD` et dépourvu
> d'étiquette n'aurait de dimension nulle part. Le **choix** de la propriété de visibilité
> (son nom dépend de la langue de l'AutoCAD qui a créé le bloc) est désormais mis en
> commun : deux copies finiraient par lire un état que l'autre n'écrit pas.

#### Un rectangle est jugé sur son petit côté

C'est la plus petite dimension qui décide si un homme passe. **Choix raisonné, pas une
norme** : NF EN 476 n'est pas reproduite au référentiel, qui n'en donne que les deux
brackets en `DN/ID`. Un `80x200` reste donc le cas du harnais, et le dire ainsi vaut mieux
que de laisser croire à une règle. Le gabarit porte d'ailleurs un bloc `R02Rectangle` que
l'extension **n'exploite pas encore** — `RegardRules.FormatCote` n'écrit qu'un carré.

#### Le barème ne vaut que pour les regards

F70-I §6.2 traite les **regards de visite du réseau enterré**. Une grille, un caniveau, un
té de visite ou un siphon n'en sont pas, et le référentiel ne leur donne aucun barème de
dimension : leur cote porte la dimension, **sans verdict**. Une grille de 120x120 n'est pas
« visitable ».

L'hypothèse est **dite** une fois par passage, pas supposée en silence : la qualification
s'applique aux repères `R`, parce que les ouvrages de bâtiment de l'extension ont leurs
propres repères (`T` pour un té de visite, `SPH` pour un siphon) et qu'un regard de
bâtiment n'a pas de barème de dimension dans les sources.

#### Deux cotes sur le même ouvrage ne se superposent plus

`Profondeurs` et `Regards` cotent tous deux **le même** ouvrage, et tous deux visaient le
plus grand vide angulaire autour de lui : leurs textes se seraient recouverts. Chaque
passage compte désormais les cotes de l'autre **comme obstacles**, au même titre que les
canalisations et l'étiquette. La direction d'une cote existante est prise sur le centre de
son encombrement, ce qui vaut pour un multileader comme pour le repli en MTEXT.

> **Et la distance entre regards ?** Le même §6.2 donne aussi la **distance maximale entre
> deux regards de visite** : ≤ 80 m (F70-I §2.7.3, CCTP ; CEREMA : 80 m maxi, standard
> 50 m). Ce n'est pas une dimension d'ouvrage, donc pas ici : c'est le mode `Espacement`,
> à la section suivante.

### `Espacement` : le contrôle de la distance entre regards

```
COTATION Espacement
  Coter [Manquantes/Toutes] <Manquantes>:
```

La règle que la section précédente renvoyait ici.

**Deux textes, un maximum et un standard.**

| Seuil | Valeur | Source |
|---|---|---|
| Maximum | **80 m** | CEREMA 2014 p. 15-16 (« regard de visite tous les 80 m maxi ») ; F70-I §2.7.3 p. 35, fixé au CCTP, pour les regards `DN/ID ≥ 1000` (NF EN 476 / NF EN 752) |
| Standard | **50 m** | CEREMA 2014 p. 15-16 (« standard 50 m ») |

Le maximum n'a **pas** besoin de la condition de diamètre : la règle CEREMA est énoncée
sans elle, et c'est F70-I qui l'attache aux regards visitables. La commande cite donc
CEREMA dans tous les cas, et **ajoute** F70-I quand les deux regards de la portée sont
visitables — ce qu'elle sait juger par `RegardCoteRules`. La citer à tort serait aussi faux
que l'omettre.

```
R1 - R2 · 42.50 m
R2 - R3 · 62.40 m · au-dela du standard de 50 m
R3 - R5 (par G1) · 120.00 m · au-dela du maximum de 80 m (CEREMA 2014)
```

> Un **seuil de règlement est un nombre rond** : `80 m`, et non `80.00 m`, qui laisserait
> croire à une précision que le texte n'a pas. Une longueur **mesurée**, elle, se donne au
> centimètre. Deux formats, parce qu'ils ne disent pas la même chose.

#### La distance se mesure le long du réseau

C'est la longueur **développée cumulée** des canalisations, celle que `ReseauLecture`
relève déjà et que `COUPE` et `COTATION Canalisation` utilisent. Deux regards à 70 m à vol
d'oiseau peuvent être séparés par 95 m de collecteur courbe — **et c'est le collecteur
qu'on cure.**

#### Une grille ne coupe pas une portée

La règle parle de **regards de VISITE** : ceux par lesquels un homme ou un furet entre. Une
grille, un caniveau, un té de visite, un siphon n'en sont pas. Le parcours les
**traverse**, et les relève.

Un collecteur `R1 → G1 → R2` de 60 + 60 m est donc **une portée de 120 m**, hors maximum,
et non deux portées de 60 m toutes deux conformes. C'est cette lecture qui rend le
contrôle utile ; l'autre le rendrait complaisant. La cote le montre : `(par G1)` — ce qui
explique la portée longue.

Le découpage « regard / autre ouvrage » se lit sur le **préfixe du repère** (`R`), les
autres familles ayant les leurs : `G`, `C`, `T`, `SPH`.

#### Ce que le parcours fait des réseaux douteux

| Cas | Ce qui est rendu |
|---|---|
| **embranchement** sur un ouvrage traversé | une portée **par branche** : les deux chemins doivent être contrôlés |
| **boucle** | coupée et **signalée**. Sans garde, le parcours tournerait indéfiniment |
| **chemin sans regard aval** | rendu, qualifié `sans regard aval` : un collecteur qui finit sur une grille **n'est pas curable** |
| **un tronçon sans longueur** | le cumul devient **NaN** et la portée n'est pas jugée. Une portée sous-estimée se dirait conforme à tort |
| **longueur nulle** | acceptée : deux ouvrages accolés existent |
| **plus de 200 portées** | le parcours est **borné**, et le dit. Un réseau qui en produit autant a des embranchements en cascade |

La clé d'une portée est le **chemin** — `R1>G1>R2` — et non le handle d'une entité : une
portée n'est pas un objet du dessin. Les ouvrages traversés en font partie, parce que deux
chemins différents peuvent relier les mêmes regards et qu'une clé réduite aux bouts n'en
coterait qu'un. Le `>` rappelle que le sens compte.

#### Où la cote se pose

Sur la **plus longue canalisation de la portée** — la plus longue et non la première : sur
une portée qui enchaîne 2 m et 90 m, c'est le second tronçon qu'on regarde. Et **à gauche**
du sens d'écoulement, l'opposé de la cote de pente, pour que les deux ne se superposent
pas quand elles visent la même canalisation.

> Réserve assumée : le repli en MTEXT de l'étiquette de Ø est ancré en bas à gauche, donc
> s'étend aussi vers la gauche. Ce repli n'arrive que lorsque le bloc de flèche du gabarit
> manque au dessin — cas que `CANALISATION` signale déjà — et les deux textes peuvent alors
> se chevaucher.

#### Et les changements de pente et de direction ?

La même règle CEREMA demande aussi **un regard à chaque changement de pente ou de
direction**. Les deux ont leur mode : `Direction` pour le changement de direction — les
sources ne disent pas à partir de quel angle, donc le seuil y est **demandé** — et
`Rupture` pour le changement de pente.

### `Direction` : les coudes sans regard

```
COTATION Direction
  La regle vient de CEREMA 2014 p.15-16 : « regard a chaque changement de direction ».
  Le SEUIL, lui, n'est dans aucune source.
  Deviation minimale comptee comme coude [deg, defaut = plus petit coude du catalogue AROD] <15>:
  Signaler [Manquantes/Toutes] <Manquantes>:
```

Le contrôle que les deux sections précédentes annonçaient comme **non fait**, et pour une
raison qui n'a pas disparu : **la règle est sourcée, le seuil ne l'est pas.**

> CEREMA 2014 p. 15-16, dans la phrase même qui donne les 80 m : « regard de visite tous
> les 80 m maxi (standard 50 m), **regard à chaque changement de pente/direction** ».

Mais **aucun texte dépouillé ne dit à partir de quel angle** il y a « changement de
direction », et la question n'est pas rhétorique : un collecteur courbe en change
continûment sans qu'aucun coude existe. D'où deux conséquences assumées :

1. **le seuil est demandé**, pas imposé. L'opérateur le règle selon son CCTP ;
2. **le défaut vaut 15°, et il a une origine traçable** : c'est le **plus petit coude du
   catalogue AROD**. `bibliotheque_produits.json` liste, pour le PP/PVC enterré,
   « coudes **15/30/45/87,5°** », et pour la fonte de bâtiment « coudes 22/45/68/88° ».
   **Sous 15°, aucune pièce n'existe** : une déviation plus petite n'est pas un coude
   posé, c'est un tracé approximatif ou une courbe à grand rayon.

Une **convention de la commande fondée sur un catalogue**, donc, et non un seuil normatif.
La commande le dit à chaque passage : la règle et le seuil ne doivent pas être confondus.

```
coude 90° · aucun regard (CEREMA 2014)
coude 87.5° · G1 n'est pas un regard de visite
```

#### La déviation tient compte des arcs

Elle est mesurée entre la tangente de **sortie** du segment qui précède et la tangente
d'**entrée** de celui qui suit — `MurArc.TangenteFin` et `MurArc.TangenteDebut`, qui
existaient déjà. Un raccordement tangent arc-droite donne donc **zéro** : une courbe lisse
n'est pas un coude.

| Tracé | Déviation |
|---|---|
| trois points alignés | 0 |
| arc de 90° prolongé **tangentiellement** | **0** — une courbe lisse n'est pas un coude |
| arc de 90° prolongé dans l'axe de sa **corde** | **45°** — et comparer les cordes aurait dit 0 |
| deux arcs de même sens sur la même corde | **90°** |
| arc et contre-arc sur la même corde | **0** |

> **Le banc a corrigé l'intuition.** Les deux dernières lignes sont l'inverse de ce que
> j'avais écrit : sur une même corde à 45°, ce sont les arcs de sens **opposé** qui se
> raccordent tangentiellement. Le premier arrive cap au nord ; pour rejoindre un point au
> nord-**est**, le second doit revenir vers la droite, donc tourner en sens inverse. Le code
> était juste, mes attentes non.

#### Seuls les sommets intérieurs

Un angle entre **deux canalisations distinctes** n'est pas un sommet. Si leur jonction ne
porte pas d'ouvrage, `ReseauLecture` la signale déjà comme « canalisation non
raccordée » — le contrôle existe, ailleurs et sous un autre nom.

#### Trois verdicts, dont un ambigu

| Au sommet | Verdict |
|---|---|
| un **regard de visite** (repère `R`) | conforme — **aucune annotation** |
| un ouvrage qui n'est **pas** un regard de visite | compté à part |
| **rien** | signalé : ni inspectable ni curable au-delà |

Le cas du milieu est compté à part et non déclaré non conforme, parce que **la phrase
CEREMA est ambiguë** : elle dit « regard à chaque changement de direction » sans répéter
« de visite », là où la première moitié de la phrase le précise. L'exigence exacte n'est
pas tranchée ; le dire vaut mieux que de choisir en silence.

**Un coude conforme ne reçoit aucune annotation.** C'est un contrôle : un plan couvert de
mentions « conforme » ne se lit plus. Le compte des conformes va en console.

#### Pas de garde sur les ouvrages

Contrairement aux autres passages, celui-ci **ne s'arrête pas** quand le plan n'a aucun
ouvrage repéré : c'est au contraire le cas où **tous** les coudes sont sans regard, donc
celui qu'il faut rapporter. La commande le dit explicitement, et rappelle que des regards
posés avant cette version ne sont pas reconnaissables.

L'annotation se pose **vers l'extérieur du coude** : les deux branches sont données à
`DirectionLibre` comme directions occupées, et le plus grand vide entre elles est
précisément l'extérieur — 270° de place sur un coude à 90°.

#### Et le changement de pente ?

La même phrase CEREMA le demande aussi, et il a son propre passage : le mode `Rupture`, à
la section suivante.

> J'avais d'abord soutenu qu'il n'en avait pas besoin — un changement de pente étant
> forcément une frontière entre deux polylignes, et une frontière sans ouvrage étant déjà
> rapportée comme « canalisation non raccordée ». **C'était incomplet**, et la section
> suivante dit en quoi.

### `Rupture` : les changements de pente sans regard

```
COTATION Rupture
  Signaler [Manquantes/Toutes] <Manquantes>:
```

L'autre moitié de la phrase CEREMA : « regard de visite tous les 80 m maxi (standard
50 m), regard à chaque changement de **pente**/direction ».

#### Et ce n'était pas déjà couvert, contrairement à ce que j'ai soutenu deux fois

J'ai écrit, dans les deux sections précédentes, qu'un changement de pente était forcément
une frontière entre deux polylignes et qu'une frontière sans ouvrage était **déjà**
rapportée par `ReseauLecture` comme « canalisation non raccordée ». C'était **incomplet**,
de deux façons :

1. **une jonction peut porter un ouvrage qui n'est pas un regard de visite.** Les deux
   canalisations sont alors *parfaitement raccordées* au sens de `ReseauLecture`, qui ne
   dit rien — et la pente change pourtant sur une grille, un caniveau, un té ou un siphon,
   par lequel **on n'entre pas**. Ce cas échappait à tout contrôle ;
2. **« non raccordée » n'est pas un diagnostic de pente.** Quand la jonction ne porte
   rien, `ReseauLecture` **écarte les deux canalisations du réseau** : elles disparaissent
   de `FILEAU`, de `COUPE` et de tous les autres passages. Le signalement existe, mais il
   dit « ton tracé est douteux », pas « la pente change ici sans regard ». Ce ne sont ni
   les mêmes mots, ni la même action à prendre.

Ce passage lit donc les canalisations **directement dans l'espace objet**, sans passer par
la reconstitution du réseau, et appaire les bouts lui-même. C'est ce qui lui permet de voir
**ce que le réseau jette**.

```
rupture de pente : 2.0 % puis 3.0 % · aucun regard (CEREMA 2014)
rupture de pente : 2.0 % puis 3.0 % · G1 n'est pas un regard de visite
```

#### Ce qu'est une jonction, ici

**L'aval de l'une sur l'amont de l'autre** : la continuité de l'écoulement, dans la
tolérance de raccordement (0,60 m, celle qui décide partout ailleurs qu'un bout de
canalisation arrive **sur** un ouvrage).

| Configuration | Jonction ? |
|---|---|
| aval de A sur amont de B | **oui** — la pente change le long du parcours |
| deux **amonts** au même point | non : une bifurcation |
| deux **avals** au même point | non : une confluence |
| aval de A sur son propre amont | non : un tracé fermé |

Une bifurcation ou une confluence est un **nœud de réseau**, pas un changement de pente le
long d'un parcours — et un nœud sans ouvrage reste signalé par `ReseauLecture`. La commande
le dit à chaque passage, pour qu'on ne la croie pas plus large qu'elle n'est.

#### La comparaison des pentes est celle du découpage

`CanalisationRules.MemePente` décide déjà, dans `CANALMODIF`, si deux portions diffèrent
par leur pente. **C'est elle qui décide ici aussi** : deux définitions de « la même
pente » finiraient par se contredire, et un plan découpé par l'une serait jugé par l'autre.
Un témoin au banc le vérifie.

| Les deux pentes | Résultat |
|---|---|
| égales | pas de rupture |
| toutes deux **absentes** | pas de rupture — rien ne change, au sens de `MemePente` |
| une seule absente | jonction rendue, marquée **indéterminée** : l'affirmer serait pire que de se taire |
| différentes | **rupture**, et on regarde ce qu'il y a au point |

> **La donnée a le dernier mot, pas le verdict.** `Texte` refuse d'écrire une jonction
> indéterminée même si l'appelant l'a jugée autrement : sans cette garde, un
> `rupture de pente : ? % puis 3.0 %` serait possible.

#### Quatre verdicts

| Au point de jonction | Verdict |
|---|---|
| un **regard de visite** (repère `R`) | conforme — **aucune annotation** |
| un ouvrage qui n'est **pas** un regard de visite | signalé — **l'angle mort** que ce contrôle comble |
| **rien** | signalé, et la conséquence est dite : les deux canalisations sont écartées du réseau |
| une pente non déclarée | compté à part, avec `CANALMODIF` nommé |

Comme pour les coudes, **une rupture conforme ne reçoit aucune annotation** : c'est un
contrôle, et un plan couvert de mentions « conforme » ne se lit plus.

#### Le coût quadratique, assumé

L'appairage compare l'aval de chaque canalisation à l'amont de chaque autre. C'est
quadratique, et c'est assumé : il s'agit d'**arithmétique sur une liste déjà en
mémoire**, pas d'un tour de l'espace objet par canalisation. C'est ce dernier qui coûte,
et c'est lui qu'on évite ailleurs (`HandlesEtiquetes`, les deux passes des autres modes).

L'annotation se pose dans le plus grand vide entre les deux canalisations de la jonction,
tangentes exactes comprises : une canalisation qui arrive **en courbe** n'occupe pas la
direction de sa corde.

### `Couverture` : la terre au-dessus du tuyau

```
COTATION Couverture
  Coter [Manquantes/Toutes] <Manquantes>:
```

**Couverture n'est pas profondeur**, et c'est tout le point. Le `Fe` que porte le plan est
la distance du sol au **radier**, le bas intérieur du tuyau. La couverture est la hauteur de
terre au-dessus de la **génératrice supérieure**. Entre les deux, il y a tout le diamètre
**extérieur** :

```
couverture = profondeur du fil d'eau - diametre exterieur
```

> Un collecteur de **500 posé à 0,90 m de fil d'eau** a une profondeur supérieure au seuil
> de 0,80 m — et une couverture de **0,40 m**. Confondre les deux le ferait passer pour
> conforme. Le banc vérifie exactement ce cas.

#### Les seuils, et leurs sources

Tous relevés dans `arod-ecosystem/skills/arod-prescriptions/references/`.

| Seuil | Valeur | Source |
|---|---|---|
| Sous **chaussée** | **0,80 m** | `regles_conception.md` §5, F70-I p. 70 — domaine d'application du calcul mécanique |
| Sous **trottoir ou cour** | **0,60 m** | Fascicule 70, la valeur déjà citée sur `FilEauRules.ProfondeurSourceDefaut` |
| **Grillage avertisseur** | **0,30 m** au-dessus de la génératrice supérieure | F70-I §6.8.3.3 p. 133, NF P 98-332 |
| **Remblai initial** | **0,15 m** au-dessus de la génératrice supérieure | F70-I p. 72 |

Le 0,80 m **n'est pas une interdiction** : c'est le domaine du calcul mécanique, et le
référentiel dit ce qui se passe en deçà — « conditions spéciales / méthode de compactage
adaptée à préciser au marché ». Le verdict le dit ainsi, et non « non conforme », qui
serait plus fort que la source.

```
R1 · couv. 1.20 m
R2 · couv. 0.65 m · sous 0.8 m : pas sous chaussee (F70-I)
R3 · couv. 0.45 m · sous 0.6 m : conditions speciales (F70-I)
R4 · couv. 0.25 m · pas de place pour le grillage avertisseur a 0.3 m (F70-I)
R5 · couv. 0.10 m · sous le remblai initial de 0.15 m (F70-I)
R6 · couv. -0.05 m · CONDUITE A NU
R7 · couv. 0.85 m (majorant)
```

**Une couverture conforme est cotée aussi**, à la différence des contrôles de coude et de
rupture : c'est un nombre que le plan n'a nulle part et **qu'un terrassier lit**, pas
seulement un verdict.

#### La couverture calculée est un majorant

Deux approximations tirent dans le même sens, et il faut le dire plutôt que de laisser
croire à une mesure :

1. **le diamètre extérieur n'est pas toujours connu.** `DiametresRules` **type** ses
   séries, et c'est ici que ça paie : le PVC et le PP enterrés sont en `DN/OD`, donc le
   nombre **est** le diamètre extérieur et la soustraction est exacte — et le PP est le
   matériau imposé AROD pour l'enterré. La fonte, le grès et le béton sont en `DN
   intérieur` : l'extérieur vaut l'intérieur plus deux épaisseurs de paroi, que le
   référentiel ne donne pas ;
2. **la profondeur d'un ouvrage est celle du fil d'eau le plus BAS** qui s'y raccorde
   (`FilEauRules`). Une canalisation dont le radier est plus haut se voit donc créditer une
   profondeur trop grande.

> D'où la seule lecture correcte, que la commande énonce à chaque passage : **un passage
> sous le seuil est une certitude, un dépassement n'est pas une preuve de conformité.** Et
> la cote porte `(majorant)` quand elle est dans ce cas — sans quoi un `0.85 m` de fonte
> passerait pour une mesure. Une série inconnue est traitée comme un majorant : c'est le
> sens prudent.

#### Le point contrôlé est l'amont

Le fil d'eau remonte vers l'amont, donc la couverture y est la plus faible : c'est là qu'on
la contrôle, et non à l'aval ni en moyenne. La limite de ce choix est dite aussi — un
terrain qui remonte en cours de tronçon pourrait créer un point plus défavorable ailleurs,
et le dessin ne porte pas le profil du terrain, seulement les cotes aux ouvrages.

**Une canalisation en élévation n'a pas de couverture** : elle est comptée `sans objet`, pas
jugée non conforme.

#### Les cotes automatiques s'empilent radialement

La cote de couverture s'ancre au **premier** segment — celui de l'amont, le point
contrôlé — à droite du sens d'écoulement et au **second retrait**. La cote de pente est au
premier. Les deux cotes d'une même canalisation ne se superposent donc pas, même quand
elle n'a qu'un segment et que les deux partent du même point.

| Cote | Ancre | Côté | Retrait |
|---|---|---|---|
| pente | plus long segment | droite | 1,20 m |
| couverture | **premier** segment | droite | **2,40 m** |
| espacement | plus long segment de la portée | gauche | 1,20 m |
| fouille | dernier segment (aval) | gauche | 2,40 m |

### `Lit` : le lit de pose, et la fouille qu'il impose

```
COTATION Lit
  Lit de pose, F70-I S5.1.2.2.2 p.72 : sol normal 0.1 m, sol dur ou rocheux 0.15 m.
  Nature du sol [Normal/Dur] <Normal>:
  Coter [Manquantes/Toutes] <Manquantes>:
```

**Les valeurs, et leur source.** `regles_conception.md` §5, qui cite F70-I §5.1.2.2.2
p. 72 et le fascicule 70 simplifié p. 43/59 :

| Sol | Épaisseur du lit |
|---|---|
| normal | **≥ 0,10 m** |
| dur ou rocheux | **≥ 0,15 m** |

Mesurée **sous la génératrice inférieure**. Le même texte ajoute deux prescriptions :
« lit dressé à la **pente du projet** ; **niches** au droit des collets/emboîtures ».

Le dessin ne dit pas la nature du sol : elle est **demandée**, et le défaut est le sol
normal — le cas le plus fréquent, et le lit le plus mince, donc la fouille la moins
profonde, celle qui ne surestime rien.

#### Ce qui se contrôle, et ce qui ne se contrôle pas

**L'épaisseur posée sur le chantier n'est pas dans le dessin.** Ce n'est pas un défaut du
plan, c'est une grandeur de mise en œuvre, et prétendre la juger serait inventer. Ne sont
pas contrôlées non plus les **niches** au droit des collets et emboîtures, que le même
§5.1.2.2.2 demande, ni l'assise ni le remblai latéral de la zone d'enrobage.

Ce que le plan détermine, en revanche, c'est la **profondeur de fouille** que le lit
impose :

```
fouille = profondeur du fil d'eau + epaisseur de paroi + lit de pose
```

C'est un nombre que le plan n'a nulle part et **qu'un terrassier lit** — comme la
couverture, et pour la même raison.

```
R5 · fouille 1.45 m mini · lit 0.1 m sur sol normal
R5 · fouille 1.50 m mini · lit 0.15 m sur sol dur ou rocheux
R7 · fouille 1.45 m mini · lit 0.1 m sur sol normal · pas de pente a dresser
```

L'épaisseur retenue et le sol choisi sont écrits sur la cote : sans eux, le nombre ne
serait pas reproductible, et c'est l'opérateur qui a tranché.

#### `mini` : la fouille cotée est un minorant

Exactement à l'inverse de la couverture :

- l'**épaisseur de paroi** n'est pas au référentiel. Elle est donc omise, ce qui
  **sous-estime** la fouille d'une épaisseur de paroi ;
- la profondeur d'un ouvrage est celle du fil d'eau le plus BAS qui s'y raccorde, ce qui
  **sur**-estime la fouille d'une canalisation dont le radier est plus haut.

> Les deux ne tirent **pas** dans le même sens, à la différence de la couverture dont les
> deux approximations se cumulent. Seule la borne basse est donc affirmée : la fouille ne
> peut pas être moins profonde que le fil d'eau plus le lit. D'où le `mini`, qui n'est pas
> une précaution de style.

#### Un seul verdict, et il est sourcé

Le lit se dresse « à la pente du projet ». Une canalisation qui n'enregistre **aucune
pente** n'a donc pas de pente à dresser, et la cote le dit. La **contre-pente**, elle, est
déjà signalée par `COTATION Pentes` — la redire ici serait du bruit, et un banc vérifie
qu'elle ne l'est pas.

#### Le point coté est l'aval

La fouille est la plus profonde à l'aval, et c'est la profondeur maximale qui dimensionne
le **blindage** et le volume terrassé. C'est l'inverse du contrôle de couverture, qui
regarde l'amont parce que la couverture y est la plus faible : **chaque contrôle regarde
là où il peut être mis en défaut.**

Et c'est aussi ce qui donne à chaque cote sa place. Les cotes de l'**amont** vont à droite
du sens d'écoulement, celles de l'**aval** à gauche, chacune à son retrait :

| Cote | Ancre | Côté | Retrait |
|---|---|---|---|
| pente | plus long segment | droite | 1,20 m |
| couverture | premier segment (amont) | droite | 2,40 m |
| espacement | plus long segment de la portée | gauche | 1,20 m |
| **fouille** | **dernier segment (aval)** | **gauche** | **2,40 m** |

Une même canalisation peut donc porter ses **quatre** cotes automatiques sans qu'aucune en
recouvre une autre.

### `Grillage` : le grillage avertisseur, et ce qu'on ne peut pas en dire

```
COTATION Grillage
```

**La prescription, et sa source.** `regles_conception.md` §5, qui cite F70-I §6.8.3.3
p. 133 : grillage avertisseur « posé **à 0,30 m au-dessus de la génératrice supérieure**,
conforme **NF P 98-332** ».

La hauteur de 0,30 m n'est pas redéclarée : c'est `CouvertureRules.GrillageM`, déjà posée
pour le contrôle de couverture. **Une seule définition**, donc les deux passages ne peuvent
pas se contredire — et un banc le vérifie en comparant leurs verdicts sur les mêmes
valeurs.

#### Ce passage ne dessine rien, et c'est voulu

C'est le constat qui a décidé de sa forme :

- la seule non-conformité qu'il pourrait dessiner — « le grillage n'a pas sa place » — est
  **déjà dessinée** par `COTATION Couverture`, dont le verdict `sous 0,30 m (pas de
  grillage)` dit exactement cela, **en lisant la même constante** ;
- la profondeur de pose, elle, est la couverture **moins une constante**. Une étiquette de
  plus, à côté de la cote de couverture, pour un nombre obtenu en soustrayant 0,30 m,
  serait une étiquette qui n'apprend rien.

C'est donc un **relevé**, et non une cotation : il écrit en console la profondeur de pose
ouvrage par ouvrage — comme `FILEAU` le fait de ses profondeurs — la longueur à poser, et
ce qu'il ne peut pas dire. D'où l'absence d'invite `[Manquantes/Toutes]` : il n'y a rien à
reposer.

> Un contrôle qui **rapporte** est un contrôle ; un contrôle qui **redessine** ce qui est
> déjà dessiné est du bruit.

```
  ── profondeurs de pose ──
      R1 · grillage a 0.50 m
      R2 · grillage a 0.50 m (majorant)
      R3 · pas de place : couv. 0.20 m sous 0.3 m (F70-I)
  142.50 m de grillage a poser, en longueur DEVELOPPEE : un collecteur courbe
  en demande plus que sa corde.
```

La longueur est la longueur **développée** cumulée des canalisations enterrées, celle que
`ReseauLecture` relève déjà. Et le `(majorant)` suit la couverture dont la profondeur de
pose est tirée : si la couverture surestime, la profondeur de pose surestime d'autant.

#### Trois choses que ce passage ne dit pas, faute de source

| Ce qui manque | Pourquoi |
|---|---|
| la **conformité** à NF P 98-332 | ce n'est pas une propriété du dessin : c'est une pièce achetée. Le plan ne peut que rappeler la norme |
| la **couleur** | NF P 98-332 code les réseaux par couleur, mais le référentiel AROD **n'en reproduit pas la table**. L'inventer serait sans autorité |
| le **coût** | `prix_base.json` du skill `arod-devis-travaux` porte bien « Grillage avertisseur » à **2 €** — mais avec `unite: null` |

> **Le prix existe et reste inutilisable.** Le mètre linéaire ? Le mètre carré ? Le
> rouleau ? Sans unité, multiplier serait **fabriquer un chiffre**. La longueur est donc
> donnée, le prix seulement signalé — et c'est le genre de manque qui se corrige au
> référentiel une fois nommé.

### `Tranchee` : la largeur de tranchée, et le blindage

```
COTATION Tranchee
  Nature du sol [Normal/Dur] <Normal>:
  Signaler [Manquantes/Toutes] <Manquantes>:
```

**Le Tableau 11 du fascicule 70-I, p. 127**, reproduit depuis `regles_conception.md` §4 :
largeur minimale **entre blindages**, en fonction du diamètre **extérieur** du fût et de la
**profondeur de tranchée**. Les valeurs sont des **surlargeurs en millimètres** à ajouter
au Dext.

| Dext (mm) | &lt; 1,30 m | 1,3 à &lt; 2,5 m | 2,5 à &lt; 4 m | ≥ 4 m | Fond non blindé |
|---|---|---|---|---|---|
| ≤ 225 | +500 | +700 | +1000 | +1000 | +500 |
| &gt; 225 à 350 | +600 | +700 | +1000 | +1200 | +600 |
| &gt; 350 à 600 | +800 | +800 | +1100 | +1300 | +800 |
| &gt; 600 à 1200 | **—** | +900 | +1100 | +1300 | +900 |
| &gt; 1200 | **—** | +1000 | +1100 | +1400 | +1000 |

Ces largeurs vont **au-delà** des minima de NF EN 1610 : elles permettent l'accès du
personnel et le compactage (F70-I §6.7.4 p. 126). La profondeur de tranchée est celle du
lit de pose, donc la nature du sol est **demandée**, comme pour `COTATION Lit`.

> **Les quinze valeurs et les dix bornes sont au banc**, une par une : les bornes hautes
> de Dext (225, 350, 600, 1200 inclus) et les bornes basses de profondeur (1,30 / 2,50 /
> 4,00 incluses), plus les deux cases vides.

#### Le décret, et comment il choisit la colonne

F70 simplifié p. 35 et le **décret du 8 janvier 1965 art. 66** : blindage obligatoire si la
tranchée à parois verticales dépasse **1,30 m** de profondeur **et** que sa largeur est
inférieure aux **deux tiers** de cette profondeur. **Les deux conditions**, pas l'une ou
l'autre — une tranchée de 3 m de profondeur et 2,20 m de large n'est pas visée, parce que
2,20 dépasse les deux tiers de 3.

C'est ce test qui choisit la colonne, et **sans circularité** : on l'évalue sur la largeur
**non blindée**, la plus faible, donc celle qui déclenche la règle. S'il déclenche, la
colonne de la tranche de profondeur s'applique ; sinon, celle du fond non blindé.

```
R5 · BLINDAGE OBLIGATOIRE · tranchee 2.00 m x 0.90 m · decret du 8/1/1965 art. 66

  ── largeurs de tranchée (Tableau 11) ──
      R2 · largeur 0.70 m pour 1.00 m de profondeur
      R5 · largeur 0.90 m pour 2.00 m de profondeur · blindage obligatoire
  ── fouilles d'ouvrage (F70 simpl. p.38) ──
      R1 · fouille 1.80 m mini
```

**Deux choses seulement sont dessinées** : le **blindage obligatoire**, qui change la
méthode de chantier et le prix, et le **hors tableau**. Une largeur ordinaire est une
quantité de métré : elle va en console, comme la longueur de grillage.

#### Ce que le banc a révélé : le tableau est complet

Les deux cases vides sont **exactement là où le décret n'exige pas de blindage** : elles
tiennent dans la colonne des profondeurs inférieures à 1,30 m, et le décret ne mord
qu'au-delà. Une tranchée peu profonde prend donc la colonne « fond non blindé », qui a bien
une valeur pour ces diamètres — et la case vide n'est **jamais consultée**.

> Autrement dit : **le Tableau 11 est complet pour tous les cas qui peuvent se
> présenter**, et le verdict `hors tableau` est **inatteignable par construction**. Un
> balayage du banc le prouve sur quinze diamètres et soixante profondeurs. Le verdict reste
> comme garde-fou : si la source changeait, il parlerait. Une branche morte qu'on sait
> morte et qu'on **dit** morte vaut mieux qu'une branche absente dont on découvrirait le
> besoin.
>
> C'est mon attente qui était fausse, pas le code : j'avais écrit un test qui exigeait le
> `hors tableau` sur un 800 à 1,00 m, et c'est en cherchant pourquoi il échouait que la
> structure est apparue.

#### Les fouilles d'ouvrage, au passage

F70 simplifié p. 38 : largeur de fouille d'un regard ou d'une boîte = sa dimension
extérieure **+ 0,50 m de part et d'autre**. C'est la même question, un métré a besoin des
deux, et la dimension est déjà lue par `COTATION Regards`. Elle est **intérieure**, donc
la fouille calculée ignore l'épaisseur des parois de l'ouvrage : un minorant, comme la
fouille du lit de pose, et le relevé porte `mini`.

#### Deux choses qui ne sont pas faites

| Ce qui manque | Pourquoi |
|---|---|
| le **repère de pré-métré** du référentiel | le même §4 le donne — « largeur ≈ Dext + 0,30 à 0,60 m » — en le faisant suivre de « **à recaler impérativement sur le Tableau 11** ». Le référentiel se méfie de son propre ordre de grandeur : il n'a pas sa place dans un calcul |
| la **pose multiple** | F70-I p. 128 en donne la règle (espace de travail 0,40 m jusqu'à Dext 600, 0,50 m au-delà ; largeur au fond = L1/2 + Dext1 + D + Dext2 + L2/2), mais reconnaître que deux canalisations partagent une tranchée demande de décider **à partir de quelle distance** — et cela, aucune source ne le dit |

Les largeurs relevées sont donc celles d'une tranchée à **un** tuyau. La règle de pose
multiple est quand même codée et testée (`EspaceTravailM`) : le jour où le seuil de
reconnaissance sera au référentiel, il n'y aura que l'appel à brancher.

| Cote | Ancre | Côté | Retrait |
|---|---|---|---|
| pente | plus long segment | droite | 1,20 m |
| couverture | premier segment (amont) | droite | 2,40 m |
| espacement | plus long segment de la portée | gauche | 1,20 m |
| fouille | dernier segment (aval) | gauche | 2,40 m |
| **blindage** | **dernier segment (aval)** | **gauche** | **3,60 m** |

### `ENrobage` : la zone d'enrobage, et ce qu'on ignore sans que le total en souffre

```
COTATION ENrobage
  Nature du sol [Normal/Dur] <Normal>:
```

**Ce que la zone contient.** `regles_conception.md` §5, qui cite F70-I §5.1.2.2.2 et le
fascicule 70 simplifié p. 56 : « lit de pose → **assise** → **remblai latéral** → remblai
initial = **zone d'enrobage** ; puis remblai proprement dit ».

Quatre sous-zones, dont le référentiel ne **chiffre que deux** :

| Sous-zone | Épaisseur au référentiel |
|---|---|
| lit de pose | **0,10 m** / **0,15 m** sur sol dur (F70-I §5.1.2.2.2 p. 72) |
| assise | **non chiffrée** |
| remblai latéral | **non chiffré** |
| remblai initial | **≥ 0,10 m au-dessus du collet** ET **≥ 0,15 m au-dessus de la génératrice supérieure** (F70-I p. 72) |

#### Et c'est pourtant calculable

L'assise et le remblai latéral sont les matériaux qui entourent le tuyau **entre** le lit
et le remblai initial : leur épaisseur verticale n'est pas libre, elle **vaut le
diamètre**. La hauteur totale est donc connue même si sa décomposition ne l'est pas.

```
hauteur d'enrobage = lit de pose + diametre exterieur + remblai initial
```

> C'est le genre de cas où il faut distinguer **ce qu'on ignore de ce qu'on peut
> déduire** : la *répartition* interne est hors sources, le *total* ne l'est pas. Dire
> « non chiffré, donc incalculable » aurait été aussi faux que d'inventer les deux
> épaisseurs manquantes.

#### Le volume, et le tuyau qu'on retire

Avec la largeur du Tableau 11 (`COTATION Tranchee`) : la section de la tranchée sur la
hauteur d'enrobage, **moins celle du tuyau**, multipliée par la longueur **développée**.

Le tuyau occupe cette place : l'oublier surestimerait le matériau d'un 500 sur 100 m de
près de **20 m³**.

```
  ── zones d'enrobage ──
      R1 · enrobage 0.45 m de haut, 14.18 m3
      R2 · enrobage 0.45 m de haut, 14.18 m3 (majorant)
      R3 · enrobage 0.75 m de haut, 38.40 m3 · remblai initial insuffisant
  142.50 m3 de materiau d'enrobage, section de tranchee MOINS celle du tuyau,
  sur la longueur DEVELOPPEE.
```

#### Deux choses hors de portée

| Ce qui manque | Pourquoi |
|---|---|
| le **≥ 0,10 m au-dessus du collet** | le diamètre du collet est une donnée de **produit**, absente du référentiel. Seule la condition sur la génératrice supérieure est vérifiable, et c'est celle que `COTATION Couverture` contrôle déjà. La constante est **déclarée sans être employée** : c'est le seul moyen de ne pas laisser croire qu'on l'a vérifiée |
| le **prix** | **aucun matériau d'enrobage n'est spécifié** dans les sources dépouillées |

> **Le parallèle avec le grillage est instructif.** Là, `prix_base.json` donnait un prix
> **sans unité**. Ici il donne le sable à **110 €/m³ avec** son unité — mais rien ne dit
> que l'enrobage est du sable. Deux manques différents, la même conséquence : multiplier
> serait **fabriquer un chiffre**. Le volume est donné, le prix non.

#### Et ce passage ne dessine rien

Même raison que `COTATION Grillage` : la seule non-conformité qu'il pourrait poser — le
remblai initial de 0,15 m ne tient pas — est **déjà posée** par `COTATION Couverture`,
dont le verdict `sous 0,15 m (pas de remblai initial)` dit exactement cela en lisant la
même constante. Un banc vérifie l'accord des deux passages de part et d'autre du seuil.

Hauteur et volume sont des quantités de métré : elles vont en console.

### `REMblai` : le remblai proprement dit, et le pavage qui prouve les deux calculs

```
COTATION REMblai
  Nature du sol [Normal/Dur] <Normal>:
```

**Où il commence.** La même phrase du référentiel que pour l'enrobage, lue jusqu'au bout.
`regles_conception.md` §5, citant F70-I §5.1.2.2.2 et F70 simpl. p. 56 : « lit de pose →
assise → remblai latéral → remblai initial = zone d'enrobage ; **puis remblai proprement
dit** ». Le remblai initial tient ses 0,15 m au-dessus de la génératrice supérieure
(F70-I p. 72) : le remblai proprement dit part donc de là et monte au terrain.

```
hauteur de remblai = couverture - remblai initial = couverture - 0,15 m
```

#### Le pavage : la vérification qui rend les deux calculs solidaires

C'est ce qui donne confiance au chiffre, et ça tombe juste :

```
enrobage          = lit + Dext + 0,15
remblai           = couverture - 0,15 = (Fe - Dext) - 0,15
enrobage+remblai  = lit + Fe = profondeur de fouille
```

Les deux zones **pavent** la tranchée, sans trou ni recouvrement. Ce n'est pas une
coïncidence : ce sont les **deux seules** zones du F70-I, et la fouille n'a pas de
troisième étage. Le banc en fait un témoin sur un balayage de 60 cas — cinq fils d'eau,
six diamètres, deux natures de sol.

> Pourquoi le vérifier, puisque c'est de l'algèbre ? Parce qu'une erreur de **0,15 m** dans
> un sens ou dans l'autre serait **invisible** sur chacun des deux calculs pris séparément,
> et ne se verrait que sur leur somme. Le sol dur le montre bien : il épaissit l'enrobage de
> 0,05 m **et** approfondit la fouille d'autant, le remblai ne bouge pas — le témoin n'est
> pas trivial.

#### La hauteur varie : la moyenne est exacte, pas commode

Le terrain est plat — les profondeurs se mesurent depuis lui — et le fil d'eau est en
pente : la hauteur de remblai varie donc **linéairement** d'un bout à l'autre. Sa moyenne
est la valeur **exacte** du volume d'un prisme à fond incliné et à dessus plat, pas une
approximation. Prendre un seul bout minorerait (l'amont) ou majorerait (l'aval) tout le
tronçon.

Mais le **verdict** ne se prend pas sur la moyenne :

| Grandeur | Prise sur | Pourquoi |
|---|---|---|
| le **volume** | la **moyenne** des deux bouts | exacte pour une variation linéaire |
| le **verdict** et le test du grillage | le **point le plus mince** | c'est là que le remblai manque d'abord |
| la **largeur** | la profondeur **aval** | comme `Tranchee` et `ENrobage` : une largeur du Tableau 11 est un palier, on prend le plus défavorable |

Un remblai peut être suffisant **en moyenne** et trop mince à un bout. Le plus mince est
normalement l'amont — mais pas toujours : sur une **contre-pente** c'est l'aval, et c'est
pourquoi la commande passe un minimum plutôt qu'un bout nommé.

#### Le volume ne retire pas le tuyau

Contrairement à `ENrobage`, qui soustrait la section de la conduite parce qu'elle occupe la
place : ici le tuyau est **entièrement en dessous** — il est dans l'enrobage. Section
pleine, donc. Un banc vérifie que l'écart entre les deux volumes vaut **exactement** `πr²`.

```
  ── remblais ──
      R1 · remblai 0.85 m de haut en moyenne, 127.50 m3
      R2 · remblai 0.40 m de haut en moyenne, 60.00 m3 · trop mince pour le grillage
      R3 · pas de remblai : l'enrobage affleure
  240.00 m3 de deblai (toute la fouille), dont 127.50 m3 de remblai proprement dit.
  Section PLEINE pour le remblai -- le tuyau est en dessous, dans l'enrobage -- sur
  la longueur DEVELOPPEE.
```

#### Où passe le grillage avertisseur — et pourquoi il est là

Le grillage est posé à 0,30 m au-dessus de la génératrice supérieure (F70-I §6.8.3.3
p. 133), le remblai initial en occupe 0,15 : le grillage est donc **dans ce remblai**, à
**0,15 m au-dessus de sa base**. Cette hauteur **ne dépend pas** de la profondeur de la
conduite, les deux constantes étant fixes — le banc le vérifie sur quatre couvertures.

> Et cela dit sa raison d'être : il est la **première chose** qu'un terrassier rencontre
> après le remblai courant, avant d'avoir atteint quoi que ce soit de fragile. Si la
> couverture descend sous 0,30 m, le remblai n'a plus l'épaisseur de l'accueillir — et le
> seuil coïncide, au banc, avec celui que `COTATION Grillage` refuse déjà.

#### Le compactage : nommé, pas contrôlé

Trois exigences du référentiel (§5, citant F70 simpl. p. 55–62 et F70-I tableaux 6–7), et
**aucune n'est une grandeur du plan** :

| Exigence | Pourquoi elle n'est pas contrôlée |
|---|---|
| remblayage **par couches successives**, objectif de densification fixé au **CCTP** | c'est le marché qui fixe l'**objectif** — mais l'**épaisseur** de couche, elle, est connue : voir `COMpactage` ci-dessous, et la correction qui l'accompagne |
| le compactage **ne doit pas endommager le tuyau** | c'est une méthode de chantier |
| le **retrait du blindage par couche AVANT compactage** est recommandé | idem — mais à rapprocher de `COTATION Tranchee` : **là où le blindage est obligatoire, c'est son retrait qui conditionne le remblai** |

Elles sont donc **rappelées à chaque passage**. Nommer une exigence qu'on ne peut pas
vérifier vaut mieux que la taire : elle ne disparaît pas du chantier parce que le plan
l'ignore.

#### Ce que le référentiel ne dit pas du remblai

La **prescription** ne dit **pas si les déblais sont réutilisables** en remblai proprement
dit : c'est une question de nature de sol et d'aptitude au compactage, renvoyée au CCTP. Le
volume est donc donné **sans prix** ici.

> Trancher entre matériau du site et matériau d'apport changerait le coût **du tout au
> tout**. Troisième refus de chiffrer, après le grillage (prix sans unité) et l'enrobage
> (matériau non spécifié).

**Complété depuis.** Ce passage disait aussi ne pas savoir ce qui est **évacué**. Le
**devis AROD**, lui, tranche : sa ligne est « Terrassement manuel en tranchée, y compris
coltinage et **évacuation en décharge publique** — m3 » sur le volume terrassé **entier**
majoré de 1,1. Le devis n'assume donc **aucun réemploi** — et `COTATION DEblai` en donne le
volume, les bennes et un prix indicatif.

#### Et ce passage ne dessine rien

Comme `Grillage` et `ENrobage` : hauteur, volume et déblai sont des **quantités de métré**,
elles vont en console. Et la seule non-conformité qu'il pourrait poser — l'enrobage qui
affleure, donc pas de remblai — est **déjà posée** par `COTATION Couverture`. Un banc
vérifie que les deux passages se prononcent au même point, `ENrobage` depuis le bas
(« remblai initial insuffisant ») et `REMblai` depuis le haut (« l'enrobage affleure »).

### `COMpactage` : les couches, et une valeur que j'avais déclarée absente

```
COTATION COMpactage
  Nature du sol [Normal/Dur] <Normal>:
```

#### Une correction d'abord

`REMblai` affirmait que l'épaisseur des couches n'était **chiffrée nulle part** dans les
sources. C'était **faux**, et le dépouillement du compactage l'a montré : elle est au
**bordereau type AROD** — `arod-devis-travaux/references/bordereau_type.md`, « Remblaiement
et compactage **par couches de 20 cm** », repris à l'identique dans
`comprehension_devis_travaux.md`.

> **Pourquoi je l'avais manquée, et pourquoi ça compte.** Je cherchais une valeur de
> *prescription*, et elle est dans le *devis*. Le F70-I ne la donne pas : il renvoie
> l'objectif de densification au **CCTP** (§5, citant F70 simpl. p. 55–62 et F70-I tableaux
> 6–7). Les 20 cm sont donc la **pratique AROD**, qui vient remplir exactement la case que
> la norme laisse au marché. Les deux sources ne se contredisent pas, elles se complètent —
> mais il faut dire **laquelle parle**, parce qu'elles n'ont pas la même autorité : un CCTP
> d'affaire peut changer les 20 cm, il ne peut pas changer le F70-I. Le texte de `REMblai`
> porte la correction, et le banc vérifie maintenant l'inverse de ce qu'il vérifiait.

#### Deux zones, deux comptes

L'exigence n'y est pas la même, donc un total unique aurait masqué la différence :

| Zone | Hauteur | Exigence propre |
|---|---|---|
| zone d'enrobage | `lit + Dext + 0,15` | le compactage **ne doit pas endommager le tuyau** (§5) |
| remblai proprement dit | `couverture − 0,15` | couches successives, objectif au **CCTP** |

Le compte est l'arrondi **au-dessus** de la hauteur divisée par 0,20 m. Les deux zones
arrondissent **chacune** leur dernière couche, ce qui peut donner **une couche de plus** que
la fouille comptée d'un bloc — c'est voulu : on ne compacte pas à cheval sur la génératrice
supérieure. Le banc vérifie que l'écart ne dépasse jamais une couche, et que les trente
premiers multiples exacts de 0,20 m ne produisent pas la couche de trop classique du
`ceil` sur un flottant.

#### La largeur de tranchée est une donnée de compactage

C'est le référentiel qui le dit, et c'est facile à manquer : les largeurs du Tableau 11 vont
**au-delà** des minima NF EN 1610 « pour permettre l'accès du personnel **et le
compactage** » (F70-I §6.7.4, p. 126).

La largeur que `COTATION Tranchee` calcule déjà n'est donc pas qu'une affaire de pose : elle
est la **condition de faisabilité** du compactage. Là où elle manque, le nombre de couches
ne veut plus rien dire.

#### Le blindage et le compactage sont couplés

Le référentiel recommande le retrait du blindage **par couche, avant compactage**. Là où
`COTATION Tranchee` rend le blindage obligatoire, le nombre de couches du remblai est donc
**aussi** le nombre d'opérations de retrait.

> C'est une conséquence que **ni l'un ni l'autre des deux passages ne tire seul** : la
> largeur dit que le blindage est obligatoire, la hauteur dit combien de couches, et c'est
> leur produit qui est une donnée de chantier.

#### Où la méthode doit changer

Sous 0,80 m de couverture, le F70-I (p. 70) sort du domaine de son calcul mécanique et
demande « conditions spéciales / **méthode de compactage adaptée** à préciser au marché ».
Le plan sait **où**, le marché dit **comment**.

Le verdict est **déduit** de celui de `COTATION Couverture`, jamais remesuré — un témoin
balaye 151 centimètres de couverture et prouve que la déduction coïncide **exactement** avec
le seuil de 0,80 m.

```
  ── couches a compacter ──
      R1 · 9 couches de 0.2 m (3 enrobage + 6 remblai), derniere 0.15 m
      R2 · 5 couches de 0.2 m (3 enrobage + 2 remblai) · 2 retraits de blindage
      R3 · 4 couches de 0.2 m (3 enrobage + 1 remblai) · methode adaptee a preciser au marche
  18 couches de 0.2 m a compacter au total, dont 2 precedees d'un retrait de blindage.
```

#### Ce qui ne se chiffre pas — et pourquoi c'est un cas nouveau

| Ce qui manque | De quelle nature |
|---|---|
| l'**objectif de densification** | **pas absent** des sources : il y est **désigné** comme ne leur appartenant pas (renvoyé au CCTP). La nuance compte — une valeur absente pourrait être retrouvée ailleurs, une valeur renvoyée au marché ne peut pas l'être |
| la **durée** de location du matériel | `prix_base.md` donne la pilonneuse à **30 €** et la plaque vibrante à **56 €**, **par jour de location** : le prix *et* l'unité sont nets, c'est la **quantité** — un nombre de **jours** — qui manque. *Corrigé depuis* : j'avais écrit qu'aucune géométrie ne la donne, et c'était trop fort — la cadence de **3 m/jour** du référentiel donne les jours de **terrassement** (voir `DEblai`) ; reste à savoir si le compacteur est loué sur cette même durée |
| l'**énergie**, le nombre de passes par couche, le choix du matériel | méthodes de chantier, pas des grandeurs du plan |

> **Troisième manque, de troisième nature.** Pour le grillage, le prix était **sans unité** ;
> pour l'enrobage, le **matériau** n'était pas spécifié ; ici le prix et l'unité sont nets et
> le défaut est du côté du **plan**, pas du référentiel. Le bordereau AROD tranche d'ailleurs
> la question à sa façon : le remblaiement-compactage y est au **forfait, quantité 1** — le
> nombre de couches change le **chantier**, pas le devis.

Et une réserve sur le compte lui-même : c'est un **ordre de passes**, pas une prescription
de mise en œuvre. Une dernière couche de quelques centimètres n'est pas une passe, c'est un
reliquat que le chantier répartit — la commande l'affiche quand elle est partielle, et se
tait quand elle tombe juste.

#### Et ce passage ne dessine rien

Quatrième de suite, et c'est devenu un principe plutôt qu'une excuse : **les quatre passages
de mise en œuvre — `Grillage`, `ENrobage`, `REMblai`, `COMpactage` — rapportent, ils ne
redessinent pas ce qui est déjà sur le plan.** Tout ce que celui-ci pourrait poser l'est
déjà : la couverture insuffisante par `COTATION Couverture`, le blindage obligatoire par
`COTATION Tranchee`.

### `DEblai` : l'évacuation, trois volumes, et un prix pour une fois

```
COTATION DEblai
  Nature du sol [Normal/Dur] <Normal>:
```

Ce dépouillement-là donne tout : le classeur AROD chiffre le foisonnement, la benne, la
majoration de devis, le prix d'évacuation et la cadence. Rien n'est inventé, et **deux de
mes affirmations précédentes tombent**.

#### Trois volumes, parce qu'il y a trois questions

C'est le cœur du passage, et les confondre serait l'erreur à ne pas faire :

| Volume | Formule | À quoi il sert | Nature du coefficient |
|---|---|---|---|
| **terrassé** (en place) | largeur × profondeur × longueur développée | la géométrie de la fouille | — |
| **foisonné** | terrassé × **1,4** | ce qu'il faut **transporter** : la terre remuée gonfle | **physique** |
| **quantité du devis** | `ROUND(terrassé × 1,1)` | ce qui est **facturé** | **commercial** |

> Les employer l'un pour l'autre donnerait **27 %** d'écart sur la facture, ou 21 % sur les
> bennes. Le banc chiffre l'écart et vérifie que les deux constantes ne sont jamais le même
> nombre.

Et l'arrondi du devis est celui d'**Excel** — au plus loin de zéro à la demie — et non
l'arrondi **au pair** de .NET. Sur 15 m³ terrassés, le produit vaut 16,5 : Excel porte
**17** au devis là où `Math.Round` sans option porterait **16**. Un mètre cube facturé pour
un défaut de réglage ; un témoin au banc le prouve dans les deux sens.

#### Une ambiguïté de la source, signalée et non masquée

Le référentiel écrit `nb benne = ROUNDUP(vol/6,0)` en utilisant le **même symbole `vol`**
que dans `Vol foisonné = Vol × 1,4`. Lequel des deux ?

Physiquement, ce ne peut être que le **foisonné** : une benne transporte de la terre remuée,
pas de la terre en place. C'est donc celui-là qui est retenu, et la raison est dite — mais
sur 100 m³, l'écart est de **7 bennes**, alors le classeur `_ETUDE BASE` mérite vérification,
d'autant que `guide_etude_base.md` signale déjà des `#REF!` et une **formule cassée** dans
le bloc « Vol terre foisonnée ».

#### La largeur : celle du Tableau 11, pas celle du classeur

Le classeur saisit une largeur typique de **0,5 m**, que le Tableau 11 contredit — il donne
Dext + 500 mm au minimum, soit 0,70 m pour un Dext 200.

> Et c'est le **référentiel qui arbitre**, pas moi : son « repère pratique de pré-métré » est
> à **recaler impérativement sur le Tableau 11** (`regles_conception.md` §4). Le volume
> calculé ici est donc **plus grand** que celui du classeur, et c'est voulu.

#### Première correction : le réemploi

`REMblai` disait ne pas savoir si les déblais sont réutilisables. La **prescription** ne le
dit toujours pas — mais le **devis AROD**, lui, tranche : sa ligne est « Terrassement manuel
en tranchée, y compris coltinage et **évacuation en décharge publique** — m3 », et sa
quantité est le volume terrassé **entier** majoré de 1,1.

Le devis AROD n'assume donc **aucun réemploi** : tout sort, et le matériau de remblai est
d'apport. Ce n'est pas une règle de l'art, c'est une pratique de chiffrage — mais c'en est
une, et elle répond à la question.

#### Seconde correction : les jours

`COMpactage` affirmait qu'**aucune géométrie ne donne un nombre de jours**. C'était trop
fort : le référentiel donne une **cadence de terrassement enterré de 3 m/jour**
(`nb jours = L/3`). Les jours de **terrassement** se déduisent donc de la longueur. Ce qui
reste hors sources, c'est de savoir si le matériel de compactage est loué sur cette même
durée.

#### Et un prix, enfin

`prix_base.md` donne « Gravat (raboni) | **m3** | 110 », avec une unité nette, et le
`SKILL.md` d'AROD en fait explicitement sa ligne d'évacuation. Après trois refus de chiffrer
— grillage sans unité, enrobage sans matériau, compactage sans durée —, celui-ci **se
calcule**.

Avec la réserve que le référentiel y attache **lui-même** : « **Estimation seulement**, le
chiffrage de RÉFÉRENCE reste le classeur `_ETUDE BASE` ». Et la ligne « Benne Gravat 6m3 |
250 | 300 » n'est **pas** employée : sa colonne « Unité » porte `250`, et le fichier
avertit qu'elle reprend telle quelle l'indication du classeur, parfois une référence de
benne. Un prix dont on ne sait pas l'unité ne se multiplie pas.

```
  ── deblais a evacuer ──
      R1 · 112.00 m3 en place, 156.80 m3 foisonnes · 27 bennes
      R2 · 18.90 m3 en place, 26.46 m3 foisonnes · 5 bennes
  130.90 m3 terrasses en place, 183.26 m3 foisonnes (x 1.4), 31 bennes de 6 m3.
  Au devis : 144.00 m3 (terrasse x 1.1, arrondi), soit 15840.00 EUR indicatifs
  a 110 EUR/m3. Terrassement : 38.30 jours a 3 m/jour.
```

> Le total **recompte** les bennes sur le volume foisonné **global**, et non comme la somme
> des bennes par tronçon : une benne se partage entre tronçons, et arrondir chacun au-dessus
> gonflerait le compte.

#### Une divergence trouvée en chemin

Hors du champ de ce passage, mais signalée parce qu'elle touche la **sécurité** : le
classeur AROD déclenche le **boisage si « prof > 1,4 m »**, alors que le décret du 8/1/1965
art. 66 — que `COTATION Tranchee` applique — impose le blindage dès **1,30 m**.

> **Entre 1,30 et 1,40 m, le classeur ne déclenche donc pas ce que la réglementation
> exige.** Le décret prime : c'est le classeur qui doit être recalé, et `COTATION Tranchee`
> reste sur 1,30 m. Un banc vérifie que ce seuil n'a pas bougé dans le code qui l'applique.

#### Ce qui reste hors de portée

La **nature** du sol évacué — inerte, pollué, amiante — n'est pas dans les sources, et elle
change la filière comme le prix. La distance à la décharge et le nombre de rotations non
plus. Ce passage dit **combien** sort ; il ne dit pas **où** cela va.

Et il ne dessine rien, cinquième de suite.

### `REFection` : la même surface, deux ou trois fois, et deux prix qui s'ajoutent

```
COTATION REFection
  Nature du sol [Normal/Dur] <Normal>:
  Finition [Dalle/Carrelage/Paves/Enrobe/GraveCiment/Aucune] <non renseignée>:
  Epaisseur de dalle [m, Entrée = non renseignée, aucune valeur au référentiel]:
```

#### La surface est celle de la tranchée, sans surlargeur

Le métré AROD est explicite : la ligne « Découpe et démolition de dalle béton, évacuation
des gravois » est en m² et vaut `ROUNDUP(CoutX!N5, 0)`, où `N5` est la **surface de
tranchée** `Σ L × l`.

> Les travaux de voirie ajoutent souvent une **surlargeur de réfection** — on découpe plus
> large qu'on ne creuse, pour un raccord propre. Le référentiel dépouillé n'en donne
> **aucune**, et en inventer une serait fabriquer des mètres carrés.

Et l'arrondi est **au-dessus** (`ROUNDUP`), là où le terrassement arrondit **au plus
proche** (`ROUND`). Deux règles différentes dans le même classeur : chacune est respectée
telle quelle, et le banc les oppose sur un cas. L'arrondi s'applique au **total**, pas
tronçon par tronçon.

#### La même surface est facturée deux ou trois fois

Elle est démolie, puis refaite, puis éventuellement carrelée :

| Ligne du devis | Unité | Quantité |
|---|---|---|
| Découpe et démolition de dalle béton, évacuation des gravois | m² | `ROUNDUP(N5, 0)` |
| Réalisation de dalle béton en raccordement avec la dalle existante | m² | **`= surface découpée`** |
| Fourniture et pose de carrelage au plus proche de l'existant | m² | **`= surface de dalle`** |

Les deux dernières sont **chaînées par formule** à la première : les trois portent donc le
**même entier**, l'arrondi au-dessus se propageant.

> **C'est un contrôle de cohérence que le plan peut faire.** Si les trois quantités divergent
> dans un devis, une formule a été **écrasée à la main**. Et comme la largeur retenue est
> celle du Tableau 11 et non le 0,5 m du classeur, l'écart au classeur est **multiplié par
> deux ou par trois** — c'est le seul poste du métré où une erreur de largeur se paie
> plusieurs fois.

#### Un conflit de prix, qui n'en est pas un

`prix_base.md` donne **deux** prix pour le pavé, dans deux blocs différents, et un grep naïf
en choisirait un au hasard :

| Bloc du fichier | Ligne | Ce que c'est |
|---|---|---|
| **Fourniture** — « consommables et éléments préfabriqués » | `Pavé \| m² \| 100` | la **matière** |
| **Sous-traitants** — « prestations sous-traitées … pavage/enrobé/asphalte » | `Pavage m² \| 55` | la **pose** |

Ce ne sont pas deux estimations du même poste : c'est la fourniture **et** la pose, et elles
**s'additionnent** — **155 €/m² posé**. La structure en blocs que `prix_base.md` décrit
lui-même le dit. Le banc vérifie l'addition et chiffre les deux erreurs possibles : −55 € en
prenant la fourniture seule, −100 € en prenant la pose.

L'**enrobé**, lui, est à **31 €/m²** et n'a **aucune** ligne de fourniture distincte : son
prix est pris tel quel, sans addition. La dalle béton, le carrelage et le grave-ciment n'ont
**aucun prix** dans les sources — le grave-ciment par contraste frappant avec ses deux
voisins de cour.

#### Une omission qui parle

Dans le bloc des sous-traitants, deux désignations portent leur unité dans leur **nom** —
« Pavage **m²** », « Enrobé **m²** » — et la troisième, « Asphalte », ne la porte pas.

> L'omission est donc **informative** : on ne peut pas supposer que 45 soit un prix au m².
> L'asphalte est **nommé, pas chiffré**, et il n'est même pas proposé comme finition — même
> discipline que pour le grillage avertisseur, dont le prix était lui aussi sans unité.

#### Ce que le plan ne porte pas, et qui est donc demandé

| Donnée | Pourquoi elle est demandée |
|---|---|
| la **nature** de la surface existante | c'est une observation de terrain, pas une donnée du dessin |
| l'**épaisseur de dalle** | c'est une **saisie** du classeur (`C17`), aucune source ne la fixe |

Et aucune des deux n'a de défaut inventé. Le défaut de la finition est **« non
renseignée »**, pas la dalle béton : supposer une dalle ferait apparaître deux lignes de
devis et un volume de béton que rien ne justifie. Sans l'épaisseur, le volume de béton est
simplement **tu** — la surface, elle, ne dépend pas d'elle.

```
  ── surfaces a refaire ──
      R1 · 70.00 m2 de surface
      R2 · 12.60 m2 de surface
  82.60 m2 de surface de tranchee, 83.00 m2 au devis (arrondi AU-DESSUS),
  finition dalle beton + carrelage. Elle y passe 3 fois, soit 249.00 m2 factures.
  Dalle de 0.15 m : 12.45 m3 de beton.
```

#### Ce qui reste hors de portée

Le délai de séchage du béton, la signalisation de chantier, et les règles de raccord
d'aspect : « **au plus proche de l'existant** » est un engagement de **résultat**, pas une
quantité. Ce passage dit **combien** de surface est touchée et combien de fois elle passe au
devis ; il ne dit pas **de quoi** elle est faite.

Et il ne dessine rien, sixième de suite — l'emprise qu'il pourrait hachurer est exactement
la tranchée, dont la largeur est déjà celle que `COTATION Tranchee` cote.

### `CHantier` : un refus, puis trois habilitations que le plan sait déterminer

```
COTATION CHantier
  ⚠ LA SIGNALISATION DE CHANTIER PROPREMENT DITE N'EST PAS DANS LES SOURCES.
  Forfait de Poste 0 annonce au devis [EUR, Entrée = ne pas situer ;
                                       fourchette observée 300 à 1500]:
```

#### Le refus, et il passe avant tout résultat

**Panneaux, balisage, alternat, distances d'implantation, barrières, cônes : rien de tout
cela ne figure dans le référentiel dépouillé** — ni une quantité, ni un prix unitaire. Le
dépouillement a été complet, et il réserve même un faux ami : la seule occurrence du mot
« cône » dans `prix_base.json` désigne des **cônes de réduction de canalisation**.

> L'autorité en la matière est l'instruction interministérielle sur la signalisation
> routière et les manuels de chantier qui en découlent. Ils ne sont pas dans le référentiel
> AROD, et un schéma de balisage inventé ici serait exactement le genre de valeur fabriquée
> que la maison s'interdit. **Ce n'est pas une limite du code, c'est l'état des sources** —
> et le message est affiché *avant* les résultats, parce que le mettre après laisserait
> croire à un oubli.

#### Ce que les sources portent, en revanche

Le bordereau a un **Poste 0 — Amenée et repli de chantier**, sept lignes toutes au
**forfait, quantité 1** : préparation du chantier · demande d'autorisations administratives
et de **DICT** · frais de stationnement · amenée et repli de l'équipe et du matériel ·
**protection et nettoyage** · dévoiement des effluents pendant les travaux · dossier de
récolement.

Son métré est **nul par construction** — « forfait unique fonction de la taille du
chantier, **observé 300 à 1500 €** ». Le plan ne peut donc pas le **calculer** ; il peut le
**situer**, et un forfait hors fourchette mérite une question. Ce n'est pas une
non-conformité : il n'y a pas de barème.

#### Et le nota du bordereau donne trois habilitations

Une ligne discrète — « personnel agréé **AIPR, CATEC, SS4** » — que le plan sait rattacher
à sa propre géométrie :

| Habilitation | Ce qu'elle couvre | Ce que le plan lit |
|---|---|---|
| **AIPR** | intervention à proximité des réseaux | toute canalisation **enterrée** |
| **CATEC** | travail en espaces confinés | tout ouvrage où un agent **descend** |
| **SS4** | amiante, sous-section 4 | toute canalisation en **fibrociment** (code `FC`) |

**Aucun seuil n'est redéfini.** L'accès humain passe par `RegardCoteRules.Acces`, donc par
les 1000 et 800 mm de la NF EN 476 que `COTATION Regards` applique déjà ; le fibrociment
par le code `FC` de la bibliothèque de produits, qui porte en propre la mention
« **AMIANTE — diagnostic obligatoire avant dépose** » (décret 96-1133, interdiction 1997).

> **Le harnais est plus confiné, pas moins.** Entre 800 et 1000 mm, l'accès est
> « exceptionnel avec harnais » : c'est précisément une descente en espace confiné, et le
> harnais en est l'équipement. CATEC s'applique donc aux **deux** cas — l'exclure du second
> aurait été lire le barème à l'envers.

Et **CATEC et SS4 ne dépendent pas de la situation des canalisations** : un réseau
entièrement en élévation n'appelle pas l'AIPR, mais une canalisation amiantée s'y dépose
quand même, et un ouvrage s'y descend quand même. Le banc le vérifie.

#### Le stationnement, et une anomalie signalée

`prix_base.md` donne « stationnement | **jour** | 80 ». La ligne figure dans le bloc
**Personnel** du fichier, dont la description est « main-d'œuvre AROD/intérim, tarif
jour » : un stationnement n'y est pas à sa place.

> Mais le classeur **confirme** ce rangement en listant « chef AROD, aide AROD, aide
> intérim, **stationnement** » parmi les sous-parties *personnel* de chaque feuille de coût.
> L'anomalie est donc **signalée** et le prix employé tel quel : son unité ne fait aucun
> doute, seul son classement surprend.

Et comme `DEblai` donne désormais les jours (cadence de 3 m/jour), le stationnement
s'estime : **80 €/jour × jours**. C'est un **contrôle de vraisemblance** du forfait que le
bordereau facture, pas son remplacement.

```
  ⚠ LA SIGNALISATION DE CHANTIER PROPREMENT DITE N'EST PAS DANS LES SOURCES. [...]
  ✓ 5 canalisations enterrees · 2 ouvrages a descente humaine · 1 canalisation en fibrociment
  ── habilitations exigees ──
      AIPR
        AIPR -- intervention a proximite des reseaux. Declenchee par 5 canalisations [...]
      CATEC
        CATEC -- travail en espaces confines. Declenchee par 2 ouvrages ou un agent DESCEND [...]
      SS4
        SS4 -- amiante, sous-section 4. Declenchee par 1 canalisation en FIBROCIMENT [...]
  CATEC -- ouvrages concernes : R1, R4
  SS4 -- canalisations concernees : R2
  62.00 m de reseau enterre, soit 20.67 jours de terrassement a 3 m/jour.
  Stationnement : 1653.33 EUR indicatifs a 80 EUR/jour. Forfait de Poste 0
  annonce : 800.00 EUR -- Dans la fourchette observee (300 a 1500 EUR).
```

#### Ce qui reste hors de portée

Outre la signalisation elle-même : le **délai** de la DICT et les exploitants à prévenir, le
**résultat** du diagnostic amiante (le plan dit **où** il est obligatoire, pas ce qu'il
trouvera), la durée réelle du chantier au-delà de la cadence de terrassement, l'emprise au
sol des installations, et la permission de voirie — le référentiel nomme « autorisations
administratives » sans les énumérer, et le règlement de l'EPT prime localement.

Le cantonnement, lui, est un forfait **conditionnel** : son titre précise « poste **non
facturé** dans le cas où la copropriété peut le mettre à disposition », et cette condition
est une négociation, pas une donnée du plan.

Ce passage dit **quelles** habilitations ce plan exige et **pourquoi** ; il ne dit pas
comment baliser. Et il ne dessine rien, septième de suite — ce qu'il serait utile de
dessiner, le balisage, est précisément ce que les sources ne donnent pas.

### `REColement` : le dossier n'est pas spécifié, mais le plan l'est

```
COTATION REColement
  ⚠ LE CONTENU D'UN DOSSIER DE RECOLEMENT N'EST PAS SPECIFIE DANS LES SOURCES.
```

#### Le constat, et le pivot du raisonnement

Le référentiel ne mentionne le récolement **qu'une seule fois**, comme la septième ligne du
Poste 0 du bordereau : « Fourniture de dossier de récolement **sur support informatique** »,
au forfait, quantité 1. Pas de liste de pièces, pas de format, pas d'échelle, pas de
nomenclature. La NF EN 1610, qui régit la mise en œuvre et les essais, est **nommée** dans
le cadre normatif et nulle part développée — c'est une norme payante, elle n'est pas
reproduite ici.

> **Mais ce qu'un plan AROD doit porter, lui, est spécifié.** Et comme le récolement *est*
> le plan, c'est là que le contrôle est possible : `logique_metier_plan_arod.md` §2.2 à §2.4
> énumère les données du tracé, avec le marquage de confiance d'AROD lui-même.

#### Les huit points, dont sept contrôlés

| Donnée | Confiance AROD | Contrôlée |
|---|---|---|
| **raccordement** à deux ouvrages | condition de tout le reste | ✅ |
| **nature d'effluent** EU / EP / unitaire | ✅ vérifié (légende) | ✅ |
| **position** enterré / élévation / supposé | ✅ vérifié (légende) | ✅ |
| le **type de ligne** qui en découle | ✅ vérifié (§2.2 et §7) | ✅ |
| **matériau** | ✅ vérifié (gabarit) | ✅ |
| **diamètre** | ✅ vérifié (gabarit) | ✅ |
| **étiquette** `F Ø100` sur le tronçon | ✅ vérifié (gabarit) | ✅ |
| **fil d'eau** sur les regards (`FE` / `PROF`) | ✅ vérifié (§2.1, §2.3) | ✅ |
| **flèche** de sens d'écoulement vers l'aval | ✅ vérifié / 🟡 déduit | ❌ |

Le huitième point n'est pas contrôlé, et il faut dire pourquoi plutôt que de le passer sous
silence : les noms de blocs flèche du gabarit — `Flèche canalisation`, `Flèche Dynamique`,
`TxT_Flèche_Fonte` — sont documentés dans la logique métier mais **absents de l'extrait de
gabarit** que l'extension peut vérifier. Chercher un bloc dont je n'ai pas pu confirmer le
nom reviendrait à **inventer un nom de bloc**. Le *sens*, lui, n'est pas en cause : il vient
de l'ordre du tracé, et `COTATION Canalisation` l'écrit déjà.

#### Le type de ligne : le seul contrôle vraiment nouveau

Les six autres manques sont déjà signalés, chacun par son passage. Celui-ci confronte **deux
sources qui peuvent se contredire** : la **situation** enregistrée en XData et le **type de
ligne** effectivement porté par la polyligne.

> Un tronçon déclaré enterré mais tracé en **trait plein** est un plan qui se contredit
> lui-même — et aucun autre passage ne le voit.

Trois précautions, chacune vérifiée au banc :

- un type **hérité du calque** (`ByLayer`, `ByBlock`, ou un nom vide) est **accordé** : c'est
  alors le calque qui porte le motif, et le gabarit le prévoit ainsi ;
- un tracé **supposé** n'attend **rien** : la légende le range à part (« tracé approximatif
  ou supposé ») et le référentiel ne lui fixe pas de motif. Ne rien attendre vaut mieux
  qu'attendre à tort ;
- la ligne continue du gabarit porte **deux noms** — « Continuous » et « CONTINU », selon la
  langue du dessin d'origine. **N'en accepter qu'un signalerait à tort tous les tracés de
  l'autre.**

#### Un fichier extrait pour que la règle reste pure

`RecolementRules` doit lire le nom du motif `CACHE`, qui vivait dans `TypesDeLigne` — un
fichier plein de types Autodesk, donc hors banc. Recopier la chaîne aurait créé **une
seconde définition**, et deux définitions d'une même valeur finissent toujours par diverger.

Les noms et les longueurs de motif sont donc sortis dans **`TypesDeLigneNoms.cs`**, un
fichier **pur** que le banc peut lier, et `TypesDeLigne` les lit comme tout le monde. Une
seule définition, les deux côtés servis.

#### Ce que le passage produit

```
  ⚠ LE CONTENU D'UN DOSSIER DE RECOLEMENT N'EST PAS SPECIFIE DANS LES SOURCES. [...]
  ✓ 3 points incomplets sur les sept controles.
  ── raccordement a deux ouvrages · 1 sur 8 (R7 (aval non raccorde))
      Un troncon qui ne joint pas deux ouvrages sort du calcul de reseau [...]
      > RACCORDER, ou corriger le trace [...]
  ── type de ligne accorde a la position · 2 sur 7 (R2, R5)
      La position pilote le TYPE DE LIGNE : enterre = pointille CACHE [...]
      > CANALMODIF -- reappliquer la situation repose le type de ligne du gabarit [...]
  ── etiquette de diametre sur le troncon · 4 sur 7 (R1, R2, R3, R6)
      La donnee enregistree et l'etiquette DESSINEE sont deux choses differentes [...]
      > COTATION Diametres -- etiquette tout le plan d'un coup [Manquantes/Toutes].
  Chaque point incomplet est suivi de la commande qui le comble. [...]
```

Chaque point incomplet est suivi de **la commande qui le comble** — c'est la seule raison
d'être de ce passage, et c'est pourquoi il arrive en dernier. Les totaux diffèrent selon le
point : le raccordement se compte sur **toutes** les canalisations, le fil d'eau sur les
**ouvrages**, le reste sur les seules canalisations raccordées. Et ce passage est le seul
qui **n'écarte pas** les polylignes sans XData : pour tous les autres, une canalisation sans
donnée est hors sujet ; ici, elle est précisément le constat.

#### Deux limites, dites

Un plan **complet** au sens de ce contrôle ne vaut **pas quitus du dossier** : son contenu
n'est pas spécifié, et la flèche n'est pas vérifiée. Et un plan vide n'est pas « complet » —
il n'y avait rien à contrôler, ce qui n'est pas la même chose.

> Surtout : ce contrôle vérifie que les données sont **présentes**, pas qu'elles sont
> **justes**. **Un diamètre faux passe ce contrôle**, et seul le relevé sur site le
> corrigera.

Restent hors de portée le format de remise, l'échelle, le cartouche, la nomenclature des
fichiers, les essais de réception, l'inspection télévisée et les photos. Et ce passage ne
dessine rien, huitième de suite — un inventaire de manques n'est pas une cote.

### `ESSais` : pas de protocole, mais la chaîne du prix en entier

```
COTATION ESSais
  ⚠ LE PROTOCOLE DES ESSAIS DE RECEPTION N'EST PAS DANS LES SOURCES.
```

#### Le refus, et sa conséquence entière

Les essais de réception relèvent de la **NF EN 1610**, que le référentiel **nomme** deux
fois — cadre normatif de `regles_conception.md` §12 et de `regles_de_l_art.md` §F — et ne
développe **jamais**. C'est une **norme payante** : ses pressions d'épreuve, ses durées, ses
hauteurs d'eau et ses méthodes à l'air ne sont pas reproduites ici, et aucune valeur n'en
est devinée.

> **Et il faut dire la conséquence en entier** : sans protocole, le plan ne peut même pas
> **compter** les essais. C'est le protocole qui fixe l'unité d'épreuve — par tronçon, par
> section entre regards, par ouvrage. Ce qui reste déductible, c'est le **périmètre** :
> combien de tronçons, quelle longueur, combien d'ouvrages, et combien d'entre eux demandent
> une descente. La descente est empruntée au barème NF EN 476 de `COTATION Regards`, via
> `ChantierRules` — éprouver un ouvrage où un agent descend demande l'habilitation CATEC.

#### Deux essais sont tarifés — dont le contrôle de compactage

| Essai | Prix de revient | Unité |
|---|---|---|
| **pénétromètre** *(contrôle de compactage)* | 1 300 € | **absente** du fichier |
| **carottage** | 732 € | **absente** du fichier |

Le pénétromètre est **précisément** le contrôle de compactage que `COTATION COMpactage` ne
pouvait que nommer. Mais le bloc sous-traitants n'a que deux colonnes — désignation et prix
unitaire — et, contrairement à « Pavage m² » ou « Enrobé m² », ces deux désignations ne
portent **pas** leur unité dans leur nom. Elles ne se multiplient donc pas : c'est un prix
**par intervention**, pour une intervention dont le nombre dépend du protocole absent.

#### Mais leur prix de devis, lui, se calcule

C'est l'apport du passage. `comprehension_devis_travaux.md` donne la **chaîne d'assemblage
complète** du classeur, et elle s'applique telle quelle à un prix de sous-traitant :

```
prix de devis = ROUNDUP( revient × 1,20 × 1,05 / 0,90 , dizaine )
                                 \_ FG ST  \_ aléas  \_ marge
```

| Essai | Revient | **Au devis** |
|---|---|---|
| pénétromètre | 1 300 € | **1 820 €** |
| carottage | 732 € | **1 030 €** |

Le facteur tombe juste : `1,20 × 1,05 / 0,90 = 1,40` **exactement**.

> **La marge est une marge sur prix de vente**, appliquée en **division** — `TOTAL / (1 −
> 0,10)`. Diviser par 0,90 majore de **11,1 %**, non de 10 % : un `×1,10` sous-estimerait le
> prix de **1 %**. Le banc chiffre les deux.

**Un désaccord dans la source, signalé plutôt que tranché en silence** : le référentiel écrit
« arrondi à la **dizaine** » en clair, et `ROUNDUP(…, −10)` dans la formule — alors qu'Excel
arrondit à la dizaine avec `−1`. C'est l'intention écrite en clair qui est suivie.

#### Ce que cela corrige dans deux passages précédents

`COTATION DEblai` donne l'évacuation à **110 €/m³** et `COTATION REFection` le pavé posé à
**155 €/m²**. Ce sont des **coûts de revient**, pas des prix de devis. Les deux passages le
disaient « indicatif » ; ils ne disaient pas **de quoi**.

> Pour le pavé, dont la matière est une **fourniture** (frais généraux +25 %) et la pose une
> **sous-traitance** (+20 %), la chaîne donne environ **223 €/m²** au devis contre 155 de
> revient — **44 % d'écart**. Les chiffres restent justes ; c'est leur **étiquette** qui
> manquait. Les deux textes la portent désormais, et le banc vérifie l'arithmétique de
> l'écart.

#### Une séquence d'ITV existe, mais ailleurs

Le poste « Chemisage » porte **trois** inspections télévisées — « ITV validant la
technique », « ITV avant chemisage », « **ITV de contrôle** » — et la dernière est bien une
réception. Mais le chemisage est une décision de travaux issue du diagnostic, pas une donnée
du plan : le passage la nomme sans pouvoir la compter. Son métré se fait **par tir**, saisi
par diamètre dans `coutChemis`.

#### Et la source est tronquée sur un point

Le nota météo du chemisage interdit l'intervention par pluie et hors plage de température —
mais le référentiel l'écrit « T° **< 5 °C ou > … °C** », avec des **points de suspension à
la place de la borne haute**.

> La borne basse est donc connue, la haute ne l'est pas, et il n'y a **rien à deviner** :
> c'est la fiche du produit de chemisage qui la porte. Une source tronquée se signale ; elle
> ne se complète pas de mémoire.

#### Ce qui reste hors de portée

Outre le protocole : le nombre d'essais, les critères de réussite, les suites d'un essai
manqué, la nature du fluide d'épreuve, le matériel, et qui les réalise. Ce passage dit **sur
quoi** les essais porteront et **ce qu'ils coûtent** à l'intervention ; il ne dit ni combien
ni comment. Et il ne dessine rien, neuvième de suite.

### `ITV` : le référentiel abonde, et c'est un autre problème

```
COTATION ITV
```

Contrairement à la signalisation ou aux essais, l'ITV est le **cœur du métier AROD** : le
vocabulaire contrôlé, la codification NF EN 13508-2 de `canalyse_codes_defauts.json`, les
trames de rapport, le poste 2.2 du devis. Mais tout cela vit dans le **dossier
d'inspection**, pas dans le dessin. Ce que le dessin porte, ce sont les **observations**
posées sur `A700-OBSERVATIONS` par la commande `DEFAUT` — et c'est de cela, et de cela
seulement, que ce passage parle.

#### Le vocabulaire est aligné, et prouvé plutôt que supposé

Les **treize** libellés de défaut et les **trois** familles que l'extension pose sont
exactement ceux du vocabulaire contrôlé (`vocabulaire_controle_arod.md` §3), **dans son
ordre**. Le banc recopie la liste du référentiel et la confronte **libellé par libellé** —
seize assertions, pas une supposition.

> C'est la condition pour que `arod-redaction-rapport` lise le plan, et le référentiel le
> demande en propres termes : « → aligner … sur ce lexique ». Une ligne hors vocabulaire est
> **muette pour la chaîne de rédaction** : elle sera sur le plan et absente du rapport.

Le banc vérifie aussi la double contrainte des deux formes : les **mots-clés** restent
tapables dans une invite AutoCAD (ni espace ni accent, tous distincts), et les **libellés**
portent bien leurs accents tout en tenant sous le plafond U+00FF du gabarit.

#### Le contrôle : ce qui est écrit, pas ce qui est juste

`DEFAUT` pose des libellés du catalogue, mais rien n'empêche un MTEXT tapé à la main sur le
calque des observations. Chaque ligne est donc confrontée au lexique, sévérité retirée :

| Écrit sur le plan | Verdict |
|---|---|
| `fissures`, `fissures (4/5)`, `Fissures`, `CASSE` | **au vocabulaire** |
| `dépôt dur incrusté` | **au vocabulaire** |
| `depot dur incruste` *(sans accents)* | **hors vocabulaire** |
| `fissure` *(singulier)*, `tuyau casse`, `RAS` | **hors vocabulaire** |

> La **casse** est ignorée — un plan ancien peut porter une capitale initiale — mais **pas
> les accents** : « depot dur incruste » n'est pas le libellé du vocabulaire, et le laisser
> passer rendrait le contrôle inutile. Et la sévérité n'est retirée que sous la forme exacte
> que `DEFAUT` écrit (`(3/5)`) : `casse (amont)` garde sa parenthèse, parce que l'effacer
> masquerait ce que l'analyste a écrit.

#### La couverture, tronçon par tronçon

`DEFAUT` **marque** désormais chaque annotation du **handle** de la canalisation concernée, et
c'est ce qui rend la couverture calculable. Les tronçons muets sont **listés**, pas seulement
comptés — pour que l'analyste confirme qu'ils ont été vus.

**Deux cas restent non marqués, et ce ne sont pas des erreurs** : les annotations posées
*avant* ce marquage, et celles où l'opérateur a passé la désignation.

> Elles rendent la couverture **incomplète et non fausse** : un tronçon compté muet peut
> porter une observation non marquée. Le passage le signale **à chaque fois**, parce qu'un
> inventaire incomplet lu comme complet est pire que pas d'inventaire — et le banc vérifie
> qu'**une seule** annotation non marquée suffit à déclencher l'avertissement.
>
> Aucun rattrapage automatique n'est possible : il faut reposer l'annotation ou la marquer à
> la main. Deviner par **proximité géométrique** reste ce que c'était — une observation posée
> entre deux tracés appartiendrait au plus proche, ce qui n'est pas un critère.

#### La réserve capitale

Un tronçon **sans observation** est soit **sain**, soit **non inspecté**, et *le plan ne sait
pas lequel*. L'absence d'observation n'est pas un constat de conformité, et **le marquage n'y
change rien** : il dit quels tronçons *portent* une observation, pas lesquels ont été
*inspectés*.

> Le dessin ne porte pas la trace du **passage de la caméra** : seulement celle de ce qu'elle
> a trouvé. C'est au dossier d'inspection de dire ce qui a été vu.

#### Trois manques du référentiel, dont un nouveau

| Manque | État |
|---|---|
| la correspondance **défaut → famille** | absente : le vocabulaire donne les deux listes et pas le lien, et prévoit même la « **combinaison** » — donc un défaut peut en porter plusieurs. La famille reste **saisie** et facultative |
| la **sévérité** 1–5 selon EN 13508-2 | son catalogue (`obsSev`) n'est pas porté dans l'extension : elle est **saisie** à la pose et seulement **relue** ici |
| la **table des codes EN 13508-2** | **nouveau** : la codification existe en propre, le modèle de données de Canalyse porte bien un champ `code` — mais **rien ne dit quel code va avec lequel des treize libellés AROD** |

Ce passage ne code donc **aucune** observation : il vérifie le **libellé**, pas le code. Une
table de correspondance, même partielle, rendrait le codage automatique — elle est à écrire
du côté du référentiel, pas à deviner ici.

#### Une référence cassée, trouvée en chemin

Le `SKILL.md` de `canalyse-entrainement` renvoie, pour le « vocabulaire défauts /
EN 13508-2 », à `data/lexique_defauts_en13508.md`.

> **Ce fichier n'existe pas** — le dossier `data/` du skill n'existe pas non plus, il ne
> contient que son `SKILL.md`. La référence est morte, et c'est peut-être la table de
> correspondance qui manque ci-dessus. À corriger du côté du référentiel.

```
  ✓ 5 annotations · 9 lignes au vocabulaire · 2 hors vocabulaire
  ── hors vocabulaire controle ──
      2 lignes hors vocabulaire sur 11 · « tuyau casse », « RAS »
  4 observation(s) portent une severite, 3 une famille. Les deux sont
  FACULTATIVES et SAISIES : leur absence n'est pas un defaut du plan.
  ⚠ COUVERTURE : 5 troncon(s) sur 7 portent une observation marquee ;
  2 troncons sans observation (R3, R6). ATTENTION, INCOMPLETE : 1 annotation
  n'est pas marquee, donc un troncon compte comme muet peut en porter une.
  PERIMETRE DE L'ITV : 7 troncons enterres sur 62.00 m developpes. C'est ce
  qui alimente le poste 2.2 « Inspection televisee » du devis d'inspection.
```

Reste hors de portée tout ce qui vit au dossier : la vidéo, les photos, les métrages
d'observation, le code de chaque défaut, la qualification de l'opérateur, le rapport. Le plan
ne dit pas non plus si l'observation est **juste** : il vérifie qu'elle est **dicible** par la
chaîne de rédaction. Et il ne dessine rien, dixième de suite — poser une observation est le
travail de `DEFAUT` ; vérifier qu'elle sera lue est celui-ci.

### `CUrage` : un mot, trois choses — et l'une se calcule

```
COTATION CUrage
```

Le référentiel distingue **trois** curages, et les confondre serait fautif :

| Sens | Ce que c'est | Ce que le plan en dit |
|---|---|---|
| **auto-curage** | la vitesse qui empêche le dépôt de se former | **calculable** — Manning-Strickler |
| **curage préalable** à l'ITV | l'état du réseau avant que la caméra passe | **hors dessin** : un champ du rapport Canalyse |
| **hydrocurage** comme travaux | celui qu'un dépôt constaté impose | **localisable** depuis les observations marquées |

#### L'auto-curage se calcule — sans débit

C'est la trouvaille du dépouillement. Une vitesse demande normalement un **débit**, que le
plan ne porte pas. Mais la vitesse **à pleine section** n'en demande pas :

```
V = Ks · Rh^(2/3) · i^(1/2)     avec Rh = D/4
```

Elle ne tient qu'au **coefficient de rugosité**, au **diamètre** et à la **pente** — et les
trois sont dans le dessin. Mieux : les seuils normatifs portent **précisément** sur cette
vitesse-là.

| Cas | Seuil | Source |
|---|---|---|
| eaux usées / unitaire, pleine ou demi-section | **V ≥ 0,70 m/s** | cible ; **0,50** « à l'extrême rigueur » |
| eaux pluviales, pleine section | **V ≥ 1,00 m/s** | circulaire (0,90 en ovoïde) |
| au-delà de | **4,00 m/s** | abrasion → le référentiel renvoie vers fonte ou PEHD |

> **Le cas qui bascule.** Un Ø 315 à 0,5 % donne 0,91 m/s : **conforme en eaux usées, sous
> le seuil en eaux pluviales**. La nature de l'effluent change le verdict du même tronçon,
> et le plan la porte. Un banc le vérifie sur ce couple exact.

#### Le coefficient ne dépend pas du matériau — et c'est contre-intuitif

On s'attendrait à une table Ks par matériau. Le référentiel dit le contraire, et il le dit
fort : pour un réseau **en service**, « la rugosité réelle est dominée par le **biofilm et
les dépôts**, pas par le matériau du tuyau », et les sources convergent vers « une valeur Ks
quasi unique tous matériaux confondus » — **70 à 80**, dont **70** est la valeur de calcul
recommandée, borne basse et prudente.

> Les Ks de laboratoire montent à 100–110 mais sont jugés « **non représentatifs** du réseau
> en exploitation ». Il n'y a donc **pas** de table par matériau à écrire — et c'en est une
> à ne pas inventer. Le fichier va jusqu'à noter `ancien_incruste: None`, « non trouvé — à
> dire de l'analyste ».

#### Deux réserves d'autorité, et elles comptent

**1. Ces valeurs sont hors corpus AROD.** Le fichier qui les porte le dit en titre —
« complément WEB » — et en exergue : le corpus local, fascicule 70 et DTU 60.11, « ne
contient ni coefficient de Strickler Ks par matériau, ni seuil de vitesse d'auto-curage de
conception ». Elles viennent du guide **CEREMA 2014** restituant l'instruction technique de
1977, et de la **NF EN 752-4** — référencées, jamais reproduites.

**2. Le diamètre du dessin est extérieur, l'hydraulique veut l'intérieur.** L'épaisseur de
paroi est une donnée de produit, absente du référentiel.

> Le calcul **majore** donc la vitesse — d'environ **9 %** sur un PP 200. Conséquence à dire
> dans le bon sens : **un échec est une certitude, une réussite n'est pas une preuve**. Même
> discipline que la couverture minimale.

#### L'hydrocurage se localise, et la règle est du référentiel

Pas une déduction de ma part : `arod-devis-travaux` l'écrit en propres termes — « **Curage /
hydrocurage : tronçon à dépôts / rétention** ». Et deux des treize libellés du vocabulaire
contrôlé sont exactement ceux-là : `dépôt dur incrusté` et `rétention d'effluents`, lus chez
`DefautRules` **par leur mot-clé** et jamais recopiés — si le vocabulaire change, la règle
suit.

Depuis que `DEFAUT` **marque** ses annotations, le plan sait donc dire **lesquels** des
tronçons en relèvent. Le banc vérifie aussi qu'**aucun autre** des treize ne déclenche la
règle, ni aucune des trois familles : elle est étroite, et c'est voulu.

#### Trois unités pour le même travail, et une cadence qui manque

| Où | Unité |
|---|---|
| le pipeline `arod-devis-travaux` | des **ml** de curage agrégés |
| `prix_base` / classeur | **2 100 €/jour** en sous-traitance ; robotique **80 €/unité** |
| le poste Chemisage | un **forfait** |

La chaîne d'assemblage des sous-traitants porte le jour à **2 940 €** au devis — calculé par
`EssaisRules`, pas recopié.

> **Ce qui manque pour relier les ml aux jours : une cadence de curage.** Le référentiel
> donne 3 m/jour pour le **terrassement**, rien pour le curage. Les mètres sont donc donnés,
> les jours non — même manque que la durée de location du compacteur.

#### Et le curage préalable reste au rapport

La page de garde du projet Canalyse porte un champ « **état du curage** » à trois valeurs —
**Correct** (le défaut), **Insuffisant**, **Inexistant** — et un champ « nom du cureur ».

> Un curage insuffisant rend l'inspection douteuse : **la caméra voit le dépôt, pas la
> paroi**. Ce passage ne peut pas lire ces champs, et il n'a pas à les deviner.

#### Ce qui reste hors de portée

La vitesse au **débit réel** — le référentiel donne aussi des seuils au débit journalier
moyen et à `h/D = 2/10`, qui demandent un débit que le plan ne porte pas. Le taux de
remplissage, la capacité, la fréquence de curage d'entretien, la cadence, le matériel.

Et ce passage ne dessine rien, onzième de suite : la non-conformité qu'il pourrait poser —
une pente trop faible — est **déjà posée** par `COTATION Pentes`. Celui-ci dit ce que cette
pente **produit**.

### `ENTretien` : la fréquence n'existe pas, l'ordre oui

```
COTATION ENTretien
  ⚠ LA FREQUENCE D'ENTRETIEN N'EST PAS DANS LES SOURCES.
```

#### Le dépouillement est exhaustif, et il est négatif

Cherchées : « tous les N », « N fois par an », « N mois », « annuellement »,
« périodique ». Le référentiel **entier** ne porte que **trois** quantités de temps, et
aucune n'est une période d'entretien :

| Quantité trouvée | Ce que c'est |
|---|---|
| **3 mois** | la validité d'un devis |
| **6 mois** | la durée de stockage d'un liner de chemisage, sous 25 °C |
| « **tous les 80 m** » | l'espacement des regards — une **distance**, pas une fréquence |

> La troisième est le piège : c'est le **seul** « tous les » du corpus, et il ne parle pas
> de temps. Aucune périodicité n'est donc inventée ici.

#### Ce qui est là, c'est l'obligation

Et elle est documentée avec soin : `constat_article_index.md` donne l'article d'entretien
**territoire par territoire** — treize territoires plus CPS et VGP — avec son titre
(« SURVEILLANCE, ENTRETIEN, RÉPARATIONS », « OBLIGATION D'ENTRETIEN DES OUVRAGES
TECHNIQUES »…).

Mais l'article dépend de la **commune**, donc du territoire, qui est une donnée du
**dossier** et non du dessin. Ce passage nomme l'obligation et dit où trouver l'article ; il
ne le choisit pas.

#### Et les installations les plus concernées ne sont pas sur le plan

Le **bac à graisse** et le **séparateur à hydrocarbures** ont leur propre article d'entretien
dans chaque règlement — et **aucun symbole dans le gabarit**. L'extension ne peut donc pas
les détecter, et ce n'est pas un oubli de code : c'est le gabarit qui n'en porte pas.

> **Un faux ami de plus, au passage.** La seule occurrence de « Separateur » dans
> l'extension est `BranchementRules.Separateur`, qui vaut un **tiret** — c'est le séparateur
> d'un libellé. Après les « cônes » de réduction de canalisation, il fallait le vérifier
> avant de conclure.

#### Alors le plan dit l'ordre, pas la période

Un tronçon sous la vitesse d'auto-curage déposera, et **redéposera après chaque curage** :
son entretien sera plus fréquent, quelle que soit la périodicité que le marché finira par
fixer. Le classement est donc **dérivé** de `COTATION CUrage` et des dépôts **constatés** à
l'ITV.

| Priorité | Déclenchée par |
|---|---|
| **soutenu** | pente nulle, contre-pente, ou vitesse sous le plancher de 0,50 m/s |
| **renforcé** | vitesse sous le seuil d'auto-curage, **ou** dépôt déjà constaté |
| **courant** | l'écoulement s'auto-cure et rien n'a été relevé |

> **Le constat pèse, mais ne fait pas baisser.** Un dépôt vu sur un tronçon *conforme* le
> fait monter à **renforcé** — le dépôt y est quand même, c'est alors un apport extérieur et
> non un défaut de pente. Mais un tronçon déjà **soutenu** le reste : le banc vérifie les
> deux sens. Et l'**abrasion** ne monte pas : au-delà de 4 m/s l'écoulement nettoie, le
> problème est ailleurs.

**Le propos, en une phrase : le plan ne dit pas tous les combien, il dit lesquels d'abord.**

#### Une concordance, trouvée en dépouillant

Le fichier d'auto-curage restitue le guide **CEREMA 2014** — source **indépendante** de
celles qui ont servi aux passages précédents — et il donne les **mêmes nombres** que trois
contrôles déjà en place :

| Valeur | Déjà appliquée par | CEREMA 2014 |
|---|---|---|
| regards tous les **80 m** maxi, **50 m** standard | `COTATION Espacement` | p. 15-16 |
| pente mini **0,2 %** en EU, **0,3 %** en EP/unitaire | `COTATION Pentes` | p. 15 et 16, d'après INT 77-284 |
| un regard à **chaque changement de pente ou de direction** | `COTATION Direction`, `COTATION Rupture` | p. 15-16 |

> Une concordance n'est pas une preuve, mais deux sources qui ne se sont pas copiées et qui
> tombent sur les mêmes nombres, **cela se dit**. Le banc en fait des témoins. Le même
> fichier note en revanche « pente mini par diamètre : **non trouvé** » sous forme de table —
> il n'y a donc pas de barème fin à espérer.

#### Ce qui reste hors de portée

La périodicité elle-même, bien sûr. Mais aussi le **coût** d'un entretien récurrent — il
faudrait une périodicité pour le multiplier —, le contrat d'exploitation, et **qui entretient
quoi** entre le propriétaire et le territoire : la limite de propriété le décide et le
règlement l'écrit.

Ce passage **classe** les tronçons par besoin d'entretien ; il ne planifie rien. Et il ne
dessine rien, douzième de suite — pour une raison plus nette que d'habitude : un classement
d'entretien n'est pas une donnée du plan de récolement, il vit dans le rapport et dans le
contrat. Les causes qu'il invoque, elles, sont déjà dessinées : la pente par `COTATION
Pentes`, les dépôts par `DEFAUT`.

### `LIMite` : la limite n'est pas dessinée, le regard oui

```
COTATION LIMite
  ⚠ LA LIMITE DE PROPRIETE N'EST PAS DESSINEE.
```

#### Le refus, et ce qu'il interdit de faire

Le gabarit n'a **ni calque ni bloc** pour la limite de propriété. Le dépouillement de
`logique_metier_plan_arod.md` ne trouve le mot « limite » qu'**une seule fois** — dans le
**libellé de défaut** « absence de regard de limite de propriété ».

Conséquence directe : la prescription « **en limite de propriété, le plus près possible de
celle-ci** » (`regles_conception.md` §6.1) n'est **pas mesurable**.

> **Et surtout : aucune limite n'est devinée depuis une clôture ou un mur.** Ce serait
> prendre un ouvrage pour une donnée foncière. Une limite de propriété se relève ou se lit
> au cadastre ; elle ne se déduit pas d'un réseau.

#### Trois points restent contrôlables

| Point | Fondement |
|---|---|
| **la présence** | prescription réglementaire (règle AROD, confirmée Règl. EPT T1 Paris art. 4–5) — et son absence est l'un des **treize libellés** du vocabulaire contrôlé |
| **le compte** | le bordereau porte le *poste* à l'unité, quantité « **0 ou 1** » — mais l'attendu par **site** dépend du réseau public, 1 en unitaire et 2 en séparatif (`regles_conception.md` §7) : voir [`BPE`](#bpe--le-regard-de-branchement-et-une-correction), qui corrige ce passage |
| **ce qui est en aval** | le RLP marque la limite de responsabilité, et le règlement **interdit l'équipement privé en partie publique** (`questions_canoniques.md` Q011 → art. 4.1) |

#### Localiser n'est pas qualifier

Le plan sait ce qu'il y a en aval du RLP ; il ne sait pas si c'est **légitime**. Un
branchement particulier et l'égout lui-même le sont — c'est précisément ce à quoi le RLP se
raccorde. Un regard, un siphon ou un té en aval le sont beaucoup moins.

> C'est l'article du territoire qui tranche, et `constat_article_index.md` le donne
> territoire par territoire. **Rien n'est donc déclaré non conforme ici** : ce qui est en
> aval est **nommé**, pour être soumis au règlement.

#### Le rapprochement plan / ITV

L'absence relevée à l'ITV est confrontée à ce que le plan porte, et les trois cas sont
distingués :

| Plan | ITV | Verdict |
|---|---|---|
| aucun RLP | absence relevée | **accord** — c'est le poste « création de regard » du bordereau qui suit |
| un RLP | absence relevée | **contradiction à lever** — repère mal nommé, regard non conforme, ou observation mal placée |
| aucun RLP | rien relevé | à lever au relevé : soit il n'y en a pas et personne ne l'a dit, soit il n'est pas dessiné |

Le passage **ne tranche pas** la contradiction : il la signale.

#### Une divergence trouvée au banc, et signalée

La reconnaissance du RLP n'est pas réécrite : elle délègue à `CoupeRules.EstLimiteProp`, qui
sert déjà au profil en long. Mais le banc a révélé que ce recogniseur traite le **type** et
le **nom** différemment — le type contre une liste exacte (`RLP`, `BPE`, `limiteProp`…), le
nom contre des motifs.

> Un repère littéralement nommé `RLP` n'est donc reconnu **que** par la voie du type. Et
> `COUPE` ne passe les chaînes que comme **noms** : **il laisserait filer ce cas**, et le
> profil en long ne signalerait pas un RLP ainsi nommé. Ce passage-ci essaie **les deux
> voies**. La divergence est **dite plutôt que corrigée en passant** — changer `COUPE` sort
> de ce qui était demandé.

#### Ce que le référentiel demande d'autre n'est pas du dessin

Le regard doit être « de visite **et de curage** », fermé par **tampon hermétique**, « modèle
**agréé par le service** ». Le modèle et l'emplacement précis sont fixés par le règlement de
**chaque** territoire — une donnée du dossier, pas du plan, et le référentiel renvoie
lui-même au skill `arod-formulaire-reglement`.

#### Ce qui rendrait la mesure possible

Un **calque de limite de propriété** dans le gabarit. La distance du RLP à la limite
deviendrait calculable, « au plus près » vérifiable — et, en prime, la séparation
privé/public serait disponible pour tout le reste du réseau.

> C'est le même genre d'ajout que le marquage des annotations de `DEFAUT`, et il est du côté
> du **gabarit**, pas du code : donnez-lui un nom de calque et le contrôle suit.

Et ce passage ne dessine rien, treizième de suite — il ne va **surtout pas** dessiner la
limite. La seule non-conformité qu'il pourrait poser, l'absence du regard, est un **libellé**
du vocabulaire : c'est le travail de `DEFAUT`.

### `BPE` : le regard de branchement, et une correction

```
COTATION BPE
  QUATRE NOMS, UN OUVRAGE. [...]
  Branchement [Ouvert/Ferme/Canalise] <non renseigne>: Ouvert
  Reseau public [Unitaire/Separatif] <non renseigne>: Separatif
  ✓ 1 regard(s) de branchement sur 14 ouvrage(s) : BPE1, 3 canal(aux) y arrivant.
```

#### Quatre noms, un ouvrage

Le référentiel nomme quatre fois le même ouvrage, et ce passage commence par le dire.
`constat_article_index.md` range « **regard de branchement** » parmi les *synonymes
déclencheurs* du constat « regard de limite de propriété », avec « boîte de branchement » et
« regard de façade ». `bordereau_type.md` définit le poste `CoutRLP` comme la
« création/reprise du **regard de branchement** réglementaire en limite domaine
privé/public ». Et `regles_conception.md` §6.1 appelle le RLP « regard de façade ».

Le plan, lui, le porte sous un cinquième nom : le bloc **`BPE`** — « branchement particulier
à l'égout », calque `A600-ELEMENT ASSAINISSEMENT`, repère métier `Brchmt` / `Égout`
(✅ VÉRIFIÉ au gabarit). D'où le mot-clé de ce passage.

> La reconnaissance est donc **déléguée** à celle de `COTATION LIMite`, qui délègue
> elle-même à `CoupeRules.EstLimiteProp`. **Une seule définition**, et aucune seconde
> écrite — le banc le prouve en retrouvant par la voie déléguée le bloc `BPE`, le repère
> `RLP` et le nom « regard de limite de propriété ».

#### 1. Une précondition que `LIMite` ne posait pas

Les cinq questions du regard de limite — Q015 à Q019, « non étanche », « absence »,
« absence de matérialisation » — ont toutes pour **parent `Q004=Oui`** : elles ne sont
**actives que si le branchement est OUVERT**.

| Type | Article | La famille du RLP |
|---|---|---|
| **ouvert** (Q004) | Art. 4.2.1 | **active** |
| **fermé**, galerie visitable (Q005) | Art. 4.2.2 | inactive → c'est Q014, la rectilinéarité, qui s'applique |
| **canalisé** (Q007) | Art. 4.2.3 | inactive |

Les trois sont **exclusifs deux à deux** (colonne M du questionnaire). `COTATION LIMite`
énonçait la prescription de présence sans cette condition ; elle y est ici, et le type est
**demandé**, jamais supposé — c'est une donnée du **dossier**.

> Aucun défaut n'est proposé à l'invite. Le questionnaire T1 en a un, `Q005=Oui` — mais
> c'est le défaut d'un **formulaire à corriger**, pas un constat. Le prendre pour tel
> désactiverait la famille du RLP sans que personne ne l'ait dit.

#### 2. L'unicité annoncée par `LIMite` était fausse — correction

`COTATION LIMite` disait : « le bordereau porte ce regard à l'unité, quantité 0 ou 1 : il
n'y a qu'une limite », et comptait plusieurs RLP comme **une anomalie**. **C'est faux en
séparatif.**

Le « 1 regard » du bordereau est la quantité du **poste de devis** — en créer un —, pas un
plafond par site. Et `regles_conception.md` §7 prescrit l'inverse : « en séparatif, prévoir
**deux antennes (EU, EP) jusqu'aux regards de branchement distincts** ».

Le corpus donne lui-même l'arbitrage, dans une conclusion de rapport réelle
(`conclusions_style.md`) :

> « la séparativité des eaux est obligatoire **jusqu'au regard de limite de propriété**
> (réseau public unitaire) **ou jusqu'à l'égout** (réseau public séparatif) »

| Réseau **public** | Attendu | Pourquoi |
|---|---|---|
| **unitaire** | **1** regard | les deux natures peuvent se rejoindre au regard ou après lui |
| **séparatif** | **2** regards distincts | elles doivent rester séparées jusqu'au bout |
| non renseigné | aucun | le type « dépend du territoire » (§7) — le compte est dit, pas jugé |

Les deux prescriptions ne se contredisaient pas : il leur manquait le **type du réseau
public**. Il est demandé, lui aussi.

> **Tension signalée, non tranchée.** Q038 demande « plus d'un branchement par
> copropriété ? » (Art. 5), défaut « Non ». Mais en séparatif, le §7 en **prescrit** deux.
> Ce passage compte, confronte, et **nomme Q038** pour qu'elle soit posée au règlement du
> territoire. Un branchement et deux regards de branchement ne sont peut-être pas la même
> unité de compte — le corpus ne le dit pas.

#### 3. La séparativité au regard — le contrôle vraiment nouveau

Celui-là se calcule **entièrement depuis le plan** : chaque canalisation porte sa **nature**
dans ses XData. Un regard de branchement qui reçoit **à la fois EU et EP** rompt la
séparativité **en amont** de la limite — interdit dans les deux cas de figure, puisqu'elle
est due *au moins* jusqu'au RLP. C'est une **erreur de raccordement**, et la mise en
conformité se préconise.

`EauPotable` et `Reseau` ne comptent dans aucune des deux natures : un réseau général est
traité en unitaire, et l'eau potable n'est pas un effluent.

> Et l'inverse est dit aussi : **une absence de mélange lu n'est pas une preuve**. Le
> passage annonce combien de canaux sont arrivés **sans nature lisible**.

#### 4. Les diamètres, et un désaccord

Q009 et Q010 (parent `Q001=Oui`, donc séparatif) font du **Ø EU < 160 mm** et du
**Ø EP < 200 mm** dans le branchement des anomalies. Ces seuils ne sont **pas** dans
`regles_conception.md` : ils viennent du questionnaire T1, dont la règle de transposition
conserve les libellés.

> **Désaccord signalé.** `conclusions_style.md` décrit **quatre fois** les branchements — EU
> comme EP — en **Ø160** comme le cas *normal* : « les branchements sont en Ø160 et les
> collecteurs en Ø200 », y compris sous le titre « canalisations d'eaux pluviales ». Et le
> poste `CoutRLP` du devis tarife du **PP F110/F160**, non du F200. Le verdict est donc dit
> **avec sa source**, et le désaccord avec la pratique de la maison **avec lui**. Trancher
> demande le règlement du territoire.

#### 5. Le prix, et une référence cassée

`bordereau_type.md` renvoie, pour ce poste, à « l'entrée `regard … limite de propriété` de
la feuille `Prix base` ». **Cette entrée n'existe pas.** Ce qui existe :

| Ligne de `prix_base.md` | Revient |
|---|---|
| Regard 30x30 Plq trot | 99 € |
| Regard 40x40 Plq trot | 100 € |
| Regard 60x60 Plq trot | 220 € |
| Regard 70x70 Plq trot | 480 € |
| Regard **F1000** Plq trot (**rond**) | 700 € |
| Tampon a sceller | 73,17 € |

Le prix est donc **reconstitué à partir des composants**, et l'écart avec la référence est
dit plutôt que comblé.

**Cinq des neuf tailles n'ont pas de prix.** Le gabarit porte neuf regards *carrés* — 20,
30, 40, 50, 60, 70, 80, 100 et 120 cm de côté (relevé DXF) — et quatre seulement sont
tarifés. **Rien n'est interpolé** : un 50x50 rend « pas de prix », pas la moyenne de 40 et
60. Et le F1000 est un regard **rond** : le gabarit n'en a aucun, donc un `100x100` n'est
pas un `F1000` et ne prend pas ses 700 €. À noter sans en conclure : le pas de 30x30 à 40x40
est de **1 €**, celui de 40x40 à 60x60 de **120**.

La chaîne appliquée est celle d'une **fourniture**, pas d'une sous-traitance — c'est le 1,25
contre 1,20 qu'annonçait `COTATION ESSais` :

```
petites fournitures x1,05 · FG sur Fourniture+Materiel x1,25 · aleas x1,05 · marge /0,90
   = 1,53125 exactement        (contre 1,4 pour un sous-traitant)
```

Un regard est une **pièce** au sens de l'étape 1 de l'assemblage : il ne subit donc pas le
×1,1 d'achat réservé aux canalisations vendues en barres. Les aléas et la marge sont **lus
chez `EssaisRules`**, qui les porte déjà.

> **Le tampon prescrit n'est pas celui qui est tarifé.** `regles_conception.md` §6.1 exige un
> regard « de visite **et de curage** fermé par **tampon hermétique**, modèle agréé par le
> service », et le bordereau décrit le poste comme « terrassement local + regard normalisé +
> raccordement + **tampon fonte** ». Or le tarif ne porte qu'un « Tampon a sceller » à
> 73,17 €, sans dire ni fonte ni hermétique, et les lignes de regard portent « Plq trot » —
> une plaque de trottoir. **Aucun tampon hermétique agréé n'est au tarif.** Le prix calculé
> est donc celui d'un regard tamponné, **pas** celui d'un regard conforme au §6.1.

#### Ce qui reste hors contrôle

Six choses, dites plutôt que comblées : le **type** du branchement et celui du **réseau
public** (demandés) ; l'**étanchéité** du regard (Q015, Q016), qui se constate à l'essai — et
`COTATION ESSais` a déjà dit que le protocole NF EN 1610 n'est pas dans les sources ; la
**matérialisation** de la limite (Q019), qui suppose la limite, non dessinée — le refus de
`LIMite` tient ; la **rectilinéarité** (Q014), qui demanderait le tracé en domaine public ; et
la **servitude**, quand un branchement vient d'une parcelle voisine, qui demande le cadastre.

Et ce passage ne dessine rien, **quatorzième** de suite : l'ouvrage est déjà dessiné — c'est
le bloc `BPE` — et son étiquette est déjà posée par `COTATION Regards`. Ce qui manquait
n'était pas un trait, c'était la **confrontation**.

### `TE` : deux pièces pour deux natures, et la forme hors sources

```
COTATION TE
  ⚠ LA SOURCE REFUSE ELLE-MEME D'EN DIRE LA FORME. [...]
  Tolerance de rapprochement (m) <aucune>: 0.5
  ✓ 6 descente(s), 4 piece(s) de pied dont 3 te(s) et 2 siphon(s) de parcours.
```

#### Le refus vient de la source, et il est cité mot pour mot

`regles_conception.md` tient une liste intitulée « **Points à compléter / confirmer (ne pas
combler en inventant)** », et son point 2 est exactement celui-ci :

> « **Té de visite** et siphon de parcours : **forme, garde d'eau, obligation exacte** →
> règlement EPT + DTU 60. »

Ce passage s'y tient : il ne contrôle **ni** la forme, **ni** la garde d'eau, **ni** le
caractère obligatoire au-delà de ce qui est écrit. La bibliothèque de pièces donne bien une
plage de fabrication — « tés de visite (**DN 40–300**) » — mais une plage de catalogue n'est
pas une prescription, et elle n'est pas prise pour telle.

#### Deux pièces, deux natures — et c'est une dichotomie, pas un détail

`regles_conception.md` §6.1 prescrit **deux** pièces de pied, différentes :

| Au pied d'une | Pièce prescrite |
|---|---|
| colonne de chute **EU/EV** | **té (ou tampon) de visite/curage**, pour l'accès au curage |
| descente **EP** | **siphon de parcours** (siphon disconnecteur), avant raccordement |

Le gabarit porte un bloc qui satisfait les deux : **`Siphon Té`**, que sa légende nomme
« siphon de parcours **avec té de visite** ». Une colonne **unitaire** n'est nommée par aucune
des deux prescriptions : rien ne lui est donc attendu, et rien ne lui est inventé.

> **Une pièce de la mauvaise famille est signalée, pas condamnée.** Un té au pied d'une
> descente EP n'est pas la pièce que le §6.1 prescrit là. Le constat-type « Siphon de parcours
> / de cour / de sol » porte « absence de siphon » et « siphon de descente EP » parmi ses
> déclencheurs, avec ses articles par territoire (T2 art. 40, T4 art. 46, T10 art. 46, CPS
> art. 63, VGP art. 36). Mais le §6.1 dit « té **ou tampon** de visite/curage » pour l'EU et
> laisse la forme au règlement : juger l'inverse demanderait le texte du territoire.
>
> À noter : le té a une **question canonique** (Q035) *et* un constat-type ; le siphon de
> parcours a un constat-type mais **aucune question**.

#### Le défaut du questionnaire est « Oui », et ce n'est pas rien

**Q035 — « Absence de té de visite en pied de chute des colonnes ? »**, article T1 34/49, que
le classeur T3/T5 fait correspondre à l'**ART. 49 « Colonnes de chute d'eaux usées »** — a
pour valeur par défaut **Oui**. Le questionnaire de la maison **présume le té absent**. C'est
l'inverse de presque tous les autres défauts, « Non ». **Q037** — « Joint, té ou regard non
étanche ? » — a le même défaut « Oui ».

Ces défauts ne sont pas des constats et ne sont pas pris pour tels ici. Mais ils disent où se
portent les attentes de la maison, et un pied sans pièce n'est donc pas une surprise.

> Q035 n'a **ni parent ni exclusivité** : contrairement aux cinq questions du regard de limite,
> dont `COTATION BPE` a montré qu'elles dépendent de `Q004=Oui`, celle du té est active **sans
> condition**.
>
> **Corrigé par [`PIed`](#pied--onze-territoires-contre-une-bizarrerie-que-javais-cru-voir)** :
> j'avais signalé ici comme un décalage que sa section s'intitule « Réseau en élévation / eaux
> pluviales » alors que l'article auquel elle renvoie parle des colonnes d'eaux usées. **Il n'y a
> pas de décalage** — le constat-type `te_visite_pied_chute` couvre **onze** territoires et tous
> les onze posent la question sur les colonnes **EP**. La section est cohérente ; c'était ma
> lecture qui ne l'était pas.

#### L'étanchéité est sur deux registres, et le té est le seul ouvrage dans ce cas

| Registre | Ce qui s'écrit | Atteignable ? |
|---|---|---|
| **tronçon** | « **té de visite fuyard** » — l'un des treize libellés contrôlés, et le **seul des treize** qui nomme une pièce | oui, et le passage les compte |
| **regard** | code **`OB05` « absence té de visite étanche »**, famille `OB` (obstruction) de l'attribut `OBS` | **non** |

`OBS` appartient au bloc **`AROD_REGARD` du LISP**, qui n'est pas dans le gabarit : sur un plan
tracé avec le gabarit, `OB05` est **inatteignable**. Le passage dit pourquoi il ne peut pas le
compter. Le corpus ne donne d'ailleurs la famille `OB` qu'**une seule fois**, sans liste
complète.

#### « En pied de » n'est pas une distance

Le corpus n'en donne aucune. Le « 80 m » de `regles_conception.md` §6.2 est l'espacement de
deux **regards de visite**, pas un rayon de pied de colonne — `COTATION ENTretien` avait déjà
eu à désamorcer ce chiffre.

Une colonne est verticale : en plan, elle et sa pièce de pied sont au **même endroit**. Le
passage mesure donc la distance à la pièce la plus proche **de la bonne famille** et la
**rapporte** ; la tolérance, elle, est **demandée**, sans défaut.

> **Sans tolérance, aucune absence n'est déclarée** : seule la distance est dite, et c'est
> l'opérateur qui juge. Avec une tolérance, une pièce au-delà vaut absence — mais la distance
> reste dite, pour qu'on voie de combien.

#### Une asymétrie de lecture, déjà documentée dans le dépôt

| Ouvrage | Où est sa nature |
|---|---|
| le **té** | sur son **calque** — `TeConfig` porte un calque `null` : « un té de visite suit la canalisation à laquelle il appartient » |
| le **siphon** | **nulle part** — il est sur le calque des ouvrages (`SiphonConfig` : « contrairement au té… ») |
| la **colonne** | dans le **texte** de son étiquette (`EU\PFØ100`) : elle ne porte **aucune XData** |
| le **dauphin** | dans son **bloc** (`C04`, ou `EP Dauphin`) : une descente EP par construction, et la seule dont la nature se lise sans étiquette |

Trois ouvrages, trois façons de savoir — ou de ne pas savoir. `EPM` compte comme EP : le pont
`arod-unified` le pose explicitement, et le vocabulaire des légendes porte « Té de visite EP »
et « Té de visite EPM » côte à côte.

> **La moitié EP de la prescription n'est posée par aucune commande.** Le bloc `sphParcours`
> est bien dans le gabarit, mais le README du module le range parmi les « autres blocs du
> gabarit sans commande ». `SIPHON` pose `Siphon de sol` et `Siphon Té`, pas le siphon de
> parcours nu. Il est **lu** ici, puisque c'est lui que le §6.1 prescrit — mais un plan tracé
> avec l'extension ne peut satisfaire cette moitié qu'avec le `Siphon Té`. Dit plutôt que
> corrigé en passant : ajouter une variante à `SIPHON` sort de ce qui était demandé.

#### Le prix : trois fontes pour un seul code de plan

`prix_base.md` tarife le té **par matériau et par diamètre**, sur six familles. Mais le plan
n'écrit qu'un code matériau, et **`F` vaut pour les trois fontes de bâtiment** :

| Famille | Té Ø100 |
|---|---|
| SME (fonte) | 72,798 € |
| SMU (fonte) | 81,356 € |
| SMU+ (fonte) | 118,47 € |

Soit un écart de **63 %**. Le passage rend donc **les trois** et n'en choisit **aucun**. Et
`POLO / KAL XS` n'est atteignable par **aucun** code de plan : il n'y a pas de code POLO dans
`CanalisationRules.Materiaux`.

**Des cellules sont vides, et rien n'est interpolé.** En PVC CR8, le té n'est tarifé qu'en 110
et 125 : les cellules 160, 200, 250 et 315 sont **vides** au classeur — et 160 est justement le
diamètre de branchement. En POLO / KAL XS, la ligne 200 est vide en entier. En SME, le tarif
s'arrête à 150 alors que la bibliothèque annonce des tés jusqu'au DN 300. Une cellule vide rend
`NaN`, jamais une moyenne entre voisins.

> À l'inverse, la règle de plausibilité que `guide_etude_base.md` pose pour ces colonnes —
> « **aucune inversion** : le prix croît avec le Ø » — est **vérifiée sur les six colonnes de
> té**, et le banc la rejoue. Un pas détonne sans être une inversion : en PP CR10, le té passe
> de 81,4 € en Ø160 à **527,802 €** en Ø200, soit ×6,5 quand ses voisins font ×2. C'est noté,
> pas conclu.

Le prix de devis est **délégué** à `RegardBranchementRules.PrixDevisEuro` : un té est une
**pièce** au même titre qu'un regard, donc la même chaîne de fourniture (×1,53125) et le même
`ROUNDUP` à la dizaine. Un té SMU Ø100 à 81,356 € de revient fait **130 €** au devis.

#### Ce qui reste hors contrôle

Six choses : la **forme** et la **garde d'eau** — la source les range elle-même dans « ne pas
combler en inventant » ; l'**étanchéité**, qui se constate à l'ITV ou à l'essai, et
`COTATION ESSais` a dit que le protocole NF EN 1610 n'est pas dans les sources ; le code
**`OB05`**, inatteignable sur un plan du gabarit ; la **ventilation** de colonne, que le
constat-type « Colonnes de chute EU / ventilation » nomme mais qui n'a ni bloc ni calque ; les
**tableaux de diamètres** du DTU 60.11 P2, qui sont en **images** dans le PDF — et
`regles_conception.md` le dit ; et **laquelle des trois fontes** est posée.

Et ce passage ne dessine rien, **quinzième** de suite : le té est déjà posé par la commande
`TE`, la colonne par `COLONNE`. Ce qui manquait n'était pas un trait, c'était le
**rapprochement** — chaque descente face à la pièce que sa nature appelle.

### `SIPhon` : la garde d'eau n'est nulle part, et la référence est circulaire

```
COTATION SIPhon
  ⚠ LA GARDE D'EAU N'EST NULLE PART, ET LA REFERENCE EST CIRCULAIRE. [...]
  Tolerance de rapprochement (m) <aucune>: 0.5
  Surface de toiture (m2) <non renseignee>: 100
  ✓ 3 descente(s) EP, 2 siphon(s) de parcours, 1 reduction(s) de diametre.
```

#### Le refus, et il est circulaire

C'est plus fort qu'une absence. Les deux fichiers **se renvoient l'un à l'autre** :

| Fichier | Ce qu'il dit |
|---|---|
| `regles_conception.md` §6.1 | le **type** et la **garde d'eau** du siphon de parcours sont « à confirmer dans le règlement de l'EPT / **DTU 60.11 P3** » |
| `dimensionnement_ep_dtu60-11.md` (l'extrait du DTU 60.11 P3) | « Garde-fou métier AROD (séparation EU/EP, **siphon de parcours en pied de DEP**) : voir `regles_conception.md` §6 et §7. **Ce fichier ne couvre que le dimensionnement hydraulique.** » |

**La garde d'eau n'est dans aucun des deux.** Elle n'est donc pas devinée — et le point 2 de la
liste « ne pas combler en inventant » de `regles_conception.md` couvre explicitement ce cas,
pour le té comme pour le siphon.

#### Ce que le DTU couvre, lui, est utilisé

L'extrait porte le **Tableau 3** (§5.4.1, p. 17) : le débit admissible `Qrwp` d'une descente EP
par diamètre **intérieur**, de 60 à 300 mm, au taux de remplissage **0,20** et au sens de la
NF EN 12056-3. Vingt-quatre lignes, recopiées telles quelles — et le banc vérifie qu'elles sont
**strictement croissantes** et que l'aller-retour débit ↔ diamètre est exact sur les vingt-quatre.

Il porte aussi la règle qui tombe **exactement à l'endroit du siphon**, lequel se pose « avant
raccordement » :

> « Le diamètre des descentes **ne diminue jamais** dans le sens de l'écoulement » (§4.2) · « Le
> diamètre du collecteur est **au minimum celui de la descente**, sans réduction » (§5.7)

Le passage compare donc le Ø de la descente, lu dans son étiquette, à celui de la canalisation EP
la plus proche de son pied. Un diamètre manquant rend « non contrôlable » — **jamais** une
réduction.

#### Le Tableau 3 est en diamètre intérieur, et le plan n'écrit pas toujours celui-là

C'est pourquoi le débit n'est pas annoncé pour tous les matériaux. `DiametresRules` porte déjà,
pour chaque série, le **type** du nombre — et c'est lui qui est lu, non une règle réécrite :

| Série | Type du nombre | Comparable au Tableau 3 |
|---|---|---|
| fonte de bâtiment (NF EN 877), fonte ductile (NF EN 598), grès (NF EN 295), béton (NF EN 1916), relevé du gabarit | **DN intérieur** | oui |
| PVC enterré (NF EN 1401-1), PP enterré (NF EN 1852-1), série d'évacuation du DTU | **DN/OD**, donc extérieur | **non** |
| PP en élévation | *aucune série* | non |

L'épaisseur de paroi n'étant pas dans les sources, la conversion n'est **pas** faite et le débit
n'est **pas** annoncé pour ces séries. Un chiffre faux serait pire que pas de chiffre.

> La surface de toiture, elle, n'est pas sur le plan d'assainissement : elle est **demandée**,
> sans défaut. Donnée, elle ouvre `Q = 0,05 × S` (métropole) puis le Tableau 3. Le facteur DOM,
> 0,075, n'est pas appliqué faute de savoir où l'on est — et un débit qui dépasse le tableau est
> **dit**, pas extrapolé.

#### Une correction d'un cadrage de `COTATION TE`

`COTATION TE` a signalé que le bloc `sphParcours` est dans le gabarit sans qu'aucune commande ne
le pose, et en a conclu que « la moitié EP de la prescription n'est satisfaite qu'avec le
`Siphon Té` ». Le dépouillement de la bibliothèque de pièces **corrige le cadrage** : son entrée
`siphon de parcours` ne déclare qu'**un seul** bloc de plan, et c'est `Siphon Té`, avec la note
« prescription : siphon disconnecteur en pied de descente EP ».

> Donc `Siphon Té` n'est **pas** un pis-aller : c'est **le** bloc du siphon de parcours selon la
> maison, et `sphParcours` est un bloc du gabarit que la bibliothèque **ne référence pas**. Le
> constat de `COTATION TE` était juste ; sa conclusion était trop sévère.

#### Et une divergence de repère, trouvée en passant

La bibliothèque donne le repère `SPH` au **siphon de sol** — et **aucun repère** au siphon de
parcours : son entrée n'a pas de champ `repere` du tout. Or `SiphonConfig` applique le même
préfixe `SPH` aux **deux** variantes de la commande `SIPHON`. Un siphon de parcours reçoit donc
sur le plan un repère que la bibliothèque ne lui assigne pas.

Dit plutôt que corrigé : changer `SIPHON` sort de ce qui était demandé, et le vocabulaire
contrôlé ne liste de son côté que « Siphon de sol SPH ».

#### Aucune question canonique, mais un constat-type

Le té de visite a Q035 ; le siphon de parcours n'a **rien** dans `questions_canoniques.md` — la
seule question qui nomme un siphon est Q036, « siphon ou appareil sanitaire en sous-sol ? », qui
porte sur l'**anti-reflux** et non sur le pied de descente.

En revanche `constat_article_index.md` tient un constat-type complet, « **Siphon de parcours /
de cour / de sol (pose de siphons)** », dont les déclencheurs sont « siphon de parcours »,
« siphon de cour », « siphon de sol », « pose de siphons », « **absence de siphon** » et « siphon
de descente EP », avec ses articles par territoire : **T2** art. 40, **T4** art. 46, **T10**
art. 46, **CPS** art. 63, **VGP** art. 36.

> L'absence se **rapporte** donc, même sans question : c'est le constat qui la porte.

#### Le poste qui refait un pied de colonne EP ne chiffre aucun siphon

Le poste « Mise en conformité de la colonne pluviale sur rue » (feuille `CoutConfPluviale`) a
pour déclencheur exact « une **EP de façade non conforme** (rejet pluvial à reprendre **en pied
de colonne**) » — c'est-à-dire l'endroit même où le §6.1 prescrit un siphon de parcours. Ses
quatre lignes :

| Désignation | Unité | Quantité |
|---|---|---|
| Découpe et dépose du pied de colonne sur 70 cm environ | u | 1 par colonne |
| Carottage du mur de fondation à l'outil diamanté | u | 1 par traversée, sous-traité (732 €) |
| F&P de tuyaux en fonte SMU/SME F100 (parfois F125) | ml | longueur en dur |
| Raccordement au réseau principal | u | 1 |

**Pas de siphon.** Forfait observé 2 890 → 4 120 €. Le siphon est donc à ajouter au devis si la
prescription est appliquée — et son prix existe par ailleurs, au bloc des pièces par matière.

#### Le tarif existe, par matière et par diamètre, mais seulement en fonte

| Famille | Colonne « siphon » |
|---|---|
| SMU (fonte) | Ø100 197,153 € · Ø125 275,055 € · Ø150 434,61 € · Ø200 869,242 € — **250 et 300 vides** |
| SMU+ (fonte) | Ø100 316,261 € · Ø125 443,025 € · Ø150 651,97 € · Ø200 1 303,94 € — **250 et 300 vides** |
| SME (fonte) | Ø75 202,268 € · Ø100 347,193 € · Ø125 414,293 € — **150 vide** |
| POLO / KAL XS | la colonne existe, **toutes ses cellules sont vides** |
| PVC CR8, PP CR10 | **aucune colonne de siphon** |

Les vides ne sont pas interpolés. La règle de plausibilité de la maison — « aucune inversion :
le prix croît avec le Ø » — est **vérifiée sur les trois colonnes**, et le banc la rejoue.

> À noter sans conclure : l'**ordre des familles change avec le diamètre**. En Ø100,
> SMU 197,153 < SMU+ 316,261 < SME 347,193 ; en Ø125, SMU 275,055 < SME 414,293 < SMU+ 443,025.
> SME passe devant SMU+ entre les deux. Le banc prouve les deux ordres.

**Trois siphons sont tarifés au bloc Fourniture, et aucun n'est un siphon de parcours** :
« Siphon junior "cave" » 245,45 €, « Siphon fonte panier haut » 289 €, « Siphon fonte panier
bas » 188 €. Deux portent « panier », un porte « cave » : ce sont des siphons de **sol** ou de
**cour**, des ouvrages de collecte. Le prix de devis est **délégué** à `TeVisiteRules`, donc à la
chaîne de fourniture : un siphon SMU Ø100 à 197,153 € de revient fait **310 €** au devis.

#### Ce qui reste hors contrôle

Six choses : la **garde d'eau** et le **type** — référence circulaire ; le caractère
**disconnecteur**, qui ne se lit pas sur un plan, le bloc étant le même quelle que soit la pièce
posée ; la **surface de toiture**, demandée plutôt que supposée ; le **facteur DOM** ; les
descentes de **section non circulaire**, que le DTU ramène à `d = 2ab/(a+b)` et qui demandent
`a` et `b` quand le plan ne porte qu'un diamètre ; et le **regroupement** de descentes, qui
demande de savoir lesquelles sont regroupées.

Et ce passage ne dessine rien, **seizième** de suite — et il ne **réécrit** rien non plus : le
rapprochement géométrique, les natures et la tolérance sont ceux de `COTATION TE`, dont il est
la moitié EP. Ce qui s'ajoute, c'est le DTU.

### `SOL` : la maison n'en prescrit rien, les territoires si

```
COTATION SOL
  ⚠ LE SIPHON DE SOL N'A AUCUNE PRESCRIPTION DE LA MAISON. [...]
  Rayon (m) <aucun>: 0.2
  ✓ 4 siphon(s) de sol et 2 grille(s) avaloir, 3 sur de l'EP, 1 a raccordement multiple.
```

#### Le point de départ est un silence, et il n'est pas du même genre que les précédents

`regles_conception.md` §6.1 — « Prescriptions réglementaires imposées » — nomme **trois**
ouvrages : le regard de limite de propriété, le té de visite en pied de chute, et le siphon de
parcours. **Le siphon de sol n'y est pas.** Il n'est pas non plus dans la liste des « points à
compléter / confirmer » : il n'est simplement pas traité.

| Passage | La forme du silence |
|---|---|
| `TE` | la source dit « **ne pas combler en inventant** » |
| `SIPhon` | les références sont **circulaires** |
| `SOL` | la maison **ne prescrit rien du tout** |

Tout ce qui s'applique vient donc des **règlements de territoire**, via
`constat_article_index`.

#### Trois constats-types le visent, avec cinq questions distinctes

| Constat | Question | Territoires |
|---|---|---|
| `raccordement_obligatoire` | « Siphon de sol **intérieur non raccordé au réseau EU** ? » | **2** — CPS art. 55 (*pose de siphons*), VGP art. 40 (*siphons de sol ou grilles intérieurs*) |
| `anti_refoulement_contrebas` | « Siphon ou appareil sanitaire **sous sol** ? » | **12** — T1, T2, T4 à T12, VGP |
| `siphon_parcours_cour_sol` | « **Raccordement multiple** d'appareils sur un même siphon ? » | **3** — T2 art. 40, T4 art. 46, VGP art. 36 |
| `siphon_parcours_cour_sol` | « Siphon de **cour** défectueux ou **sans dispositif de retenue** ? » | **2** — CPS art. 63, VGP art. 36 |
| `siphon_parcours_cour_sol` | « Absence de siphon ou de protection contre les **odeurs** ? » | **1** — T10 art. 46 |

Les quatre comptes sont tenus **au banc** : c'est le résultat du dépouillement, et une
régression dessus se verrait. VGP est le seul territoire présent dans les **quatre** listes —
le banc le prouve aussi.

#### Deux de ces cinq se calculent depuis le plan

**1. La nature du raccordement.** Chaque canalisation porte sa nature dans ses XData : on sait
donc si un siphon de sol arrive sur de l'EU ou sur de l'EP. Un **mélange** n'est pas lu comme
l'une des deux — dire « EU » d'un siphon qui reçoit aussi de l'EP serait choisir pour
l'opérateur.

> **Mais le plan ne distingue pas l'intérieur de l'extérieur, et la règle ne vise que
> l'intérieur.** Un siphon de sol est toujours sur `A600-ELEMENT ASSAINISSEMENT`, qu'il soit
> dans un local ou dans une cour. Trancher demanderait de tester chaque point contre les murs
> des calques `A210` et `A220` — ni demandé ni fiable. Donc la nature est **dite**, la règle et
> ses deux articles sont **dits**, et **rien n'est déclaré non conforme** : un siphon de
> **cour** est extérieur et collecte légitimement de l'EP, et c'est précisément pourquoi un
> verdict automatique serait faux une fois sur deux.

**2. Le raccordement multiple.** Compter les canalisations qui arrivent sur un même siphon est
immédiat, et **trois** règlements en font une question. Le passage compte ; il ne tranche pas.

#### La grille entre dans le relevé, parce qu'un règlement l'y met

L'article VGP s'intitule « **SIPHONS DE SOL OU GRILLES INTÉRIEURS** » : le règlement traite les
deux ensemble. Le plan, lui, les sépare :

| | Bloc | Taille | Repère |
|---|---|---|---|
| siphon de sol | `Siphon de sol` | 0,3 × 0,3 | `SPH` |
| grille avaloir | `Grille 30x30` … `60x60`, `G01grille` | 30 à 60 cm | `G` |

Un contrôle qui ne regarderait que les `SPH` manquerait donc ce que VGP met sous le même
article. Les grilles sont relevées, et **distinguées** dans le rendu : ce n'est pas qu'une
grille et un siphon soient la même chose, c'est qu'un règlement les juge ensemble.

#### La question la plus répandue est celle que l'extension ne peut pas trancher

Douze territoires demandent « siphon ou appareil sanitaire **sous sol** ? », et **T2 écrit le
critère en clair** :

> « Absence de dispositif anti-reflux alors que **le fil d'eau est inférieur au niveau de la
> chaussée** ? »

C'est une comparaison de deux **altitudes**. Or l'extension travaille en **profondeur** :
`OuvrageFilEau` ne porte qu'une profondeur, positive vers le bas depuis le terrain **au point
considéré**, et la coupe dessine `sol (+0.00 m)` comme origine. Il n'y a donc aucune altitude
absolue à comparer au niveau de la chaussée, qui est un autre point.

Rien n'est deviné : le critère est **cité avec sa source**, et il reste à trancher au dossier.

> **Ce qui rendrait la mesure possible** : une cote de terrain **absolue** par ouvrage. Du côté
> du **gabarit** et du relevé, pas du code — comme le calque de limite de propriété que
> `LIMite` réclamait.

#### Le remède, lui, est chiffré

`bordereau_type.md` porte un poste « **Siphon de sol équipé de clapet anti-refoulement** ;
clapet anti-refoulement PVC », à l'unité, et `prix_base.md` tarife le « Clapet anti retour
PVC » à **220 €**. Le déclencheur n'est pas calculable depuis le plan, mais la réponse l'est :
dès que le dossier établit qu'un siphon est en contrebas, le poste et son prix sont là.

Et `comprehension_devis_travaux.md` porte la ligne de métré correspondante — « fourniture et
pose de siphon de sol (de cour) », à l'unité, « **nb de siphons (en dur)** » — donc comptés sur
le plan, ce que ce passage fait.

#### Trois siphons sont tarifés, et deux nomment leur dispositif de retenue

| Ligne de `prix_base.md` | Revient |
|---|---|
| Siphon junior « cave » | 245,45 € |
| Siphon fonte **panier haut** | 289 € |
| Siphon fonte **panier bas** | 188 € |
| Clapet anti retour PVC | 220 € |

Le **panier** est précisément le « dispositif de retenue » que CPS art. 63 et VGP art. 36
interrogent. Il ne se **dessine** pas : le bloc est le même avec ou sans, et sa position haute
ou basse encore moins. Mais le nommer et le tarifer relie la question du règlement à un produit
du classeur, ce qui est tout ce que le plan permet.

Le prix de devis est **délégué** à `TeVisiteRules`, donc à la chaîne de fourniture : un siphon
panier bas **avec** son clapet fait 408 € de revient, soit **630 €** au devis.

#### Ce qui reste hors contrôle

Six choses : l'**intérieur** ou l'extérieur — même calque, même bloc ; le **sous-sol** et le
niveau de la chaussée — profondeur, pas altitude ; le **dispositif de retenue** et sa position
haute ou basse — rien dans le bloc ne le dit ; le **clapet**, qui est un poste de devis et non
un symbole ; la **protection contre les odeurs** de T10 art. 46, qui suppose une garde d'eau —
et `SIPhon` a montré que cette garde d'eau est introuvable dans le référentiel ; et les
**appareils sanitaires** eux-mêmes, dont le gabarit a bien les blocs mais dont le raccordement
à tel siphon demanderait un tracé que le plan ne porte pas toujours.

Et ce passage ne dessine rien, **dix-septième** de suite : le siphon de sol est déjà posé par
`SIPHON`, variante Sol, avec son repère `SPH` — le seul des deux variantes auquel la
bibliothèque donne ce repère, comme `SIPhon` l'a signalé. Ce qui manquait n'était pas un trait :
c'était de rapprocher cinq questions de règlement de ce que le plan sait dire, et de dire
lesquelles il ne sait pas dire.

### `AValoir` : quatre tailles dessinées, zéro prix, et deux règlements qui l'interdisent

```
COTATION AValoir
  ⚠ LA GRILLE AVALOIR N'A AUCUN PRIX ET AUCUN POSTE. [...]
  Rayon (m) <aucun>: 0.2
  ✓ 4 grille(s) avaloir, 1 sur de l'EU, 1 avec une descente au pied, 1 en aval du RLP.
```

#### Pas de prescription, et pas de prix non plus — le silence va plus loin

Comme le siphon de sol, la grille avaloir n'est dans **aucune** des trois prescriptions de
`regles_conception.md` §6.1, et le §8 ne traite que gouttières, chéneaux et descentes —
c'est-à-dire la **toiture**, pas le sol.

Mais elle va plus loin : **elle n'a aucun prix.** Le gabarit en dessine **quatre tailles** et
le classeur n'en tarife aucune.

| Objet | Tarifé ? |
|---|---|
| regards carrés 30x30, 40x40, 60x60, 70x70 | **oui** |
| siphons de sol (cave, panier haut, panier bas) | **oui** |
| grilles avaloir 30x30, 40x40, 50x50, 60x60 | **aucune** |
| « Caniveau grille fonte ml » | oui, 85 €/ml — mais c'est le **caniveau**, repère `C`, au **mètre** |

`bordereau_type.md` et `comprehension_devis_travaux.md` n'ont pas davantage de ligne d'avaloir.
Rien n'est donc chiffré ici — et **surtout aucun prix de regard n'est repris par ressemblance** :
un regard de 40x40 à 100 € n'est pas une grille de 40x40. Le banc tient ce refus les deux
tailles à la main.

#### Sa fonction est écrite, et c'est ce qui rend le contrôle possible

`bibliotheque_produits.json` donne, pour la famille « grille / avaloir », la note
« **collecte EP** ». Une grille qui déverse dans de l'**EU** rompt donc la séparativité, que
`regles_conception.md` §7 interdit en clair — « les eaux usées et les eaux pluviales sont
collectées dans des ouvrages **distincts** » — et que le constat `separation_eu_ep` porte.

> **C'est l'inverse du siphon de sol**, dont `SOL` a montré que deux règlements veulent le voir
> sur de l'**EU** quand il est intérieur. Même lecture de plan, **attente opposée**. D'où deux
> passages distincts — et d'où la **délégation** : le verdict de raccordement est celui de
> `SiphonSolRules`, pas un second. Le banc prouve que les deux *lectures* de l'EU, elles,
> diffèrent.
>
> Une réserve est posée : en réseau public **unitaire**, la séparativité n'est due que jusqu'au
> RLP — ce que `BPE` a établi.

#### Deux règlements interdisent qu'on s'y raccorde, et leurs deux nuances comptent

Au constat `descentes_gouttieres` :

| Territoire | Article | Question |
|---|---|---|
| **T2** | ARTICLE 44 — *descente des gouttières* | « **Raccordement sur avaloirs ou grilles ?** » — sans restriction |
| **VGP** | ARTICLE 93 — ***pratiques interdites*** | « … **du domaine public** ? » — restreint au public |

VGP est **plus sévère sur la qualification** — son article s'intitule « pratiques interdites »,
ce n'est plus une question — et **plus étroit sur le périmètre**. T2 l'inverse. Le passage dit
les deux et ne choisit pas.

#### Et le domaine public, le plan sait en dire quelque chose

`LIMite` a établi que le regard de limite de propriété marque la limite de responsabilité — le
privé en amont, le **domaine public en aval** — et `LimiteProprieteRules.EnAval` le calcule
déjà. Une grille trouvée **en aval du RLP** est donc du côté public, et la lecture de VGP art. 93
s'y applique ; une grille qui n'y est pas ne relève que de T2.

> C'est une **déduction du corpus, pas une mesure**. Et si le plan ne porte aucun RLP — ce que
> `LIMite` a dit être fréquent — la question du domaine public reste entière, et le passage
> l'annonce.

#### Une tension de fond, avec onze territoires

Le constat `gestion_ep_parcelle` compte **onze** territoires qui demandent une gestion des EP
**à la parcelle** : « zéro rejet » (T4, CPS), « maîtrise des ruissellements » (T6 à T9),
« gestion à la source » (T5), « limitation des débits » (T2). Or un avaloir est exactement
l'ouvrage qui **collecte** le ruissellement pour l'**envoyer au réseau** : son existence est une
donnée de cette question.

Le passage les **compte sans conclure**, et pour deux raisons précises : T2 limite sa propre
exigence aux « **nouveaux projets** » alors qu'un diagnostic porte sur de l'existant, et aucun de
ces articles n'**interdit** l'avaloir — ils demandent un *dispositif de gestion*, dont l'avaloir
peut faire partie en amont d'un stockage. Le plan ne porte **ni bassin ni noue** : il ne peut
donc pas en juger.

#### Le barème d'accès ne la vise pas, et c'était déjà écrit

`RegardCoteRules.Acces` rend `SansObjet` pour une grille, quelle que soit sa taille : le barème
de la NF EN 476 via F70-I §6.2 ne concerne que les **regards de visite** du réseau enterré. Une
grille de 60x60 n'est pas un regard non visitable, c'est une grille.

> Ce passage le **réutilise comme témoin** plutôt que de le redire, et le banc le rejoue sur les
> quatre tailles — puis vérifie qu'un **regard** de 120 cm, lui, est bien visitable : la
> différence est le drapeau, pas la taille.

La fouille, elle, vient de `TrancheeRules.FouilleOuvrageM` — une grille 40x40 fouille sur
**1,40 m**, et c'est un **minorant** documenté : l'épaisseur des parois n'est pas au référentiel.

#### Ce qui reste hors contrôle

Six choses : le **domaine public** autrement que par déduction depuis le RLP ; la **surface
collectée** par chaque avaloir — le plan ne porte ni bassin de collecte ni pente de surface, donc
le 0,05 l/m²/s du DTU ne s'applique à rien ici, c'est la **toiture** qu'il dimensionne ; la
**capacité d'avalement** de la grille, dans aucune source dépouillée ; le **dispositif de gestion
EP** — bassin, noue, puits d'infiltration — qu'onze règlements demandent et qui n'a ni bloc ni
calque ; l'**espacement** de deux avaloirs, le « 80 m » du référentiel étant l'espacement de deux
*regards de visite* (désamorcé pour la troisième fois) ; et l'**état** de la grille — cassée,
descellée, obstruée —, qui serait une observation d'ITV alors que le vocabulaire des treize
libellés n'en a **aucun** pour une grille.

Et ce passage ne dessine rien, **dix-huitième** de suite — et il n'écrit presque aucune règle
nouvelle : la reconnaissance vient de `SiphonSolRules`, le verdict de raccordement aussi, la
fouille de `TrancheeRules`, le barème d'accès de `RegardCoteRules`, le côté public de
`LimiteProprieteRules`. Ce qui s'ajoute, c'est le **dépouillement** : deux règlements qui
interdisent qu'on s'y raccorde, onze qui demandent de ne pas en avoir besoin, et **zéro prix**.

### `CANiveau` : le moins documenté de tous, et le seul métré au mètre

```
COTATION CANiveau
  ⚠ LE BLOC EST AU GABARIT, ET DANS AUCUN INVENTAIRE DU REFERENTIEL. [...]
  Rayon (m) <aucun>: 0.5
  ✓ 4 caniveau(x), 9.82 m au total, 1 a l'echelle modifiee, 1 a repere ambigu.
```

#### C'est l'ouvrage le moins couvert de toute la série

Le siphon de sol n'avait pas de prescription mais **cinq questions** de règlement et **trois
prix**. La grille avaloir n'avait pas de prix mais une **famille** à la bibliothèque, une
**taille** au format de plan et une **ligne** au tableau des blocs. La grille caniveau n'a rien
de tout cela :

| Source | La grille caniveau y est ? |
|---|---|
| `regles_conception.md` §6.1 (les trois prescriptions) | **non** |
| `bibliotheque_produits.json` (les familles de pièces) | **non** |
| `logique_metier_plan_arod.md` (le tableau des blocs du gabarit) | **non** |
| `format_plan_arod.md` (les tailles de blocs) | **non** |
| `prix_base.md` | **oui** — « Caniveau grille fonte ml », **85 €/ml** |
| `vocabulaire_controle_arod` (légendes de photo) | **oui**, en deux variantes |
| `conclusions_style.md` | **oui** — une phrase, et elle décrit une panne |

Le bloc `G00caniveau` existe bel et bien — `CaniveauConfig` le relève dans le DXF,
**2,4544 × 0,25 m**, une LWPOLYLINE et un MTEXT statique « caniveau-grille », aucune propriété
dynamique. Mais **aucun des trois inventaires de blocs du référentiel ne le mentionne**, alors
que `format_plan_arod.md` donne bien le siphon de sol à 0,3 × 0,3 et le siphon té à 0,4 × 0,3.

#### Et pourtant c'est le seul métré au mètre

L'avaloir n'a aucun prix — `AValoir` l'a établi. Le caniveau en a un, **au mètre linéaire**, et
c'est **la seule grille tarifée du classeur**. Or le bloc est de **longueur fixe** — non
dynamique, sans paramètre d'étirement — donc la longueur posée se **compte** : nombre de blocs
× **2,4544 m**, à l'échelle de chaque insertion près.

C'est le contrôle le plus directement chiffrable de toute la série, et il tombe sur l'ouvrage le
moins documenté. Dix mètres : 850 € de revient, **1 310 €** au devis par la chaîne de fourniture.

> **Une échelle différente de 1 est signalée, pas corrigée.** Le bloc n'ayant aucun paramètre
> d'étirement, une insertion mise à l'échelle est un étirement fait à la main, et la longueur
> qu'elle représente n'est plus celle du produit tarifé. La longueur est tout de même calculée à
> l'échelle — c'est ce que le dessin dit — mais l'écart est dit avec elle. Une échelle
> **illisible**, elle, est **exclue du total** plutôt que comptée à 1, et son nombre est rendu à
> part.
>
> Le banc a d'ailleurs attrapé un double comptage ici : une insertion illisible figurait à la
> fois dans les « échelles modifiées » et dans les « longueurs illisibles ». Elle ne compte
> plus qu'une fois.

#### La seule phrase du corpus qui décrive un caniveau en service décrit une panne

`conclusions_style.md`, exemple 4 (30 rue René Appère) :

> « les eaux pluviales réceptionnées par la **grille caniveau** sont **relevées** vers le regard
> R3. L'altitude d'arrivée de la canalisation n'étant pas assez élevée, les effluents sont
> susceptibles de **refouler de R3 vers R2** — ce dysfonctionnement peut entraîner une **usure
> accélérée de la pompe de relevage** et **perturber la séparativité**. »

Tout y est : le relevage, l'altitude d'arrivée trop basse, le refoulement vers l'amont, et ses
deux conséquences. **Et cela se contrôle** : sur les canalisations qui **arrivent** au regard
recevant le caniveau, un fil d'eau qui **ne descend pas** est exactement cette signature. Une
pente **nulle** compte comme refoulement — l'écoulement ne se fait pas, et c'est bien ce que la
phrase décrit.

Le calcul est **délégué** à `CoupeRules.PenteReelle`, qui le tient déjà.

> **Avec la même réserve qu'au passage précédent.** La phrase parle d'**altitude** d'arrivée ;
> l'extension travaille en **profondeur** depuis le terrain au point considéré — `SOL` l'a dit
> pour le niveau de la chaussée. Le signe de la pente reste juste quand le terrain est plan entre
> les deux ouvrages, et c'est le modèle que `COTATION Pentes` emploie déjà ; il se dégrade sur un
> terrain en pente. Le verdict est donc un **signal**, pas une mesure de refoulement.

#### Le repère `C` est ambigu, et la maison a déjà choisi quoi en faire

Le même `C` désigne le **caniveau** et la **colonne**. L'import Canalyse de la maison tranche
ainsi : caniveau **par défaut**, plus un drapeau `type_a_valider` et un badge orange « Type à
valider — caniveau ou colonne ? » à relire. `CaniveauConfig` le note déjà.

Ce passage adopte **la même posture** : il signale les repères ambigus, il ne décide pas lequel
est une colonne. Signaler coûte une ligne ; se tromper coûte un mètre.

#### Deux vocabulaires de légende — et ce n'est pas une contradiction

`vocabulaire_controle_arod.json` porte **deux** listes de légendes de photo qui diffèrent, et le
premier réflexe est de crier à l'incohérence. Elles sont en fait **par trame** :

| Trame | Ce qu'elle écrit |
|---|---|
| **T1** (9 entrées) | « Grille avaloir **G** » et « Grille caniveau **C** » |
| **T10 et T2** (10 entrées) | « Grille **G** » et « **Caniveau** », **sans repère** |

Le repère `C` est donc une convention de **T1**, et le Markdown de la même référence ne donne
**que** la variante T1 — en la présentant comme générale.

> **À signaler tout de même** : les deux listes JSON écrivent « EP de faç**ace** » là où le
> Markdown écrit « EP de faç**ade** ». Deux occurrences, un typo, dans les deux trames.

#### Les mêmes questions de règlement que l'avaloir, par lecture du texte

La question de **T2 art. 44** et de **VGP art. 93** porte sur le « raccordement sur **avaloirs
ou grilles** », et le vocabulaire de la maison nomme cet ouvrage « **grille** caniveau » : la
question s'y applique donc textuellement. De même, les **onze** territoires du constat
`gestion_ep_parcelle` visent la collecte du ruissellement, et un caniveau en est l'ouvrage par
excellence — plus encore qu'un avaloir, puisqu'il intercepte sur une **ligne**.

Mais ni T2 ni VGP ne **nomment** le caniveau : c'est une **lecture, pas une citation**, et elle
est dite comme telle. Les listes d'articles sont celles de `AValoir`, **non recopiées**.

#### Ce qui reste hors contrôle

Six choses : la **contiguïté** de deux caniveaux — le plan donne un point d'insertion et une
rotation, pas un chaînage, donc une file de blocs bout à bout et deux caniveaux distincts se
comptent de la même façon : le total en mètres est juste, le nombre de **files** ne l'est pas ;
le **relevage** lui-même, dont la pompe n'a ni bloc ni calque et que la phrase du corpus met
pourtant en cause ; la **section** du caniveau et sa capacité — 0,25 m de largeur dessinée, un
prix au mètre, et aucun débit nulle part ; la **classe** de la grille (B125, C250, D400), absente
de toute source dépouillée alors que c'est elle qui conditionne le passage d'un véhicule ;
l'**état** de la grille, comme pour l'avaloir, le vocabulaire des treize libellés n'en ayant
aucun ; et le **sens d'écoulement** dans le caniveau, qui suit sa pente de surface — absente du
plan.

Et ce passage ne dessine rien, **dix-neuvième** de suite : le caniveau est déjà posé par
`CANIVEAU` — point d'insertion et direction, sans cote, le bloc n'étant pas dynamique — et le
refoulement est déjà cotable par `COTATION Pentes`, qui dit « le fil d'eau REMONTE ». Ce qui
manquait, c'était de **relier** les deux : le caniveau, le regard qui le reçoit, et la phrase du
corpus qui dit ce qui s'y passe quand l'altitude d'arrivée est trop basse. Plus un mètre, celui
que le classeur tarife et que personne ne comptait.

### `VISite` : la troisième règle du §6.2, celle que les deux autres éclipsaient

```
COTATION VISite
  C'EST L'OUVRAGE LE MIEUX COUVERT DU REFERENTIEL, ET CE PASSAGE COMMENCE PAR
  DIRE CE QU'IL NE REFAIT PAS. [...]
  ✓ 12 regard(s) de visite sur 14 ouvrage(s), 1 terminus, 2 sans borne de cunette.
```

#### D'abord : ce que ce passage ne refait pas

C'est l'ouvrage le **mieux** couvert du référentiel — l'inverse exact de la grille caniveau —
et c'est pourquoi il commence par le dire.

| Déjà contrôlé | Par |
|---|---|
| ses **dimensions** et ce qu'elles disent de l'accès | `COTATION Regards`, `RegardCoteRules` |
| la **distance** de 80 m entre deux consécutifs | `COTATION Espacement`, `EspacementRegardsRules` |
| sa **profondeur** et son **fil d'eau** | `COTATION Profondeurs`, `FILEAU` |
| la **pente** des canalisations qui s'y raccordent | `COTATION Pentes` |
| le cas du **regard de limite de propriété** | `COTATION LIMite`, `COTATION BPE` |
| son **prix** par taille | `RegardBranchementRules.PrixRegardEuro` |

Le banc vérifie ces six-là **chez leurs propriétaires**, pas ici : c'est ainsi qu'on voit qu'ils
ne sont pas réécrits.

#### 1. La cunette — une prescription que rien ne lisait

`regles_conception.md` §6.2 porte **trois** règles de regard de visite. Les deux premières sont
contrôlées depuis longtemps — le 80 m et le barème d'accès. La troisième, non :

> « La **largeur de la cunette** ne doit pas excéder celle de la **canalisation sortante** »
> (F70-I p. 35).

La largeur de la cunette n'est pas sur le plan : c'est un relevé, et le schéma de regard de la
maison la range parmi les **désordres**, pas parmi les dimensions. Mais **la borne, elle, est
sur le plan** — c'est le diamètre de la canalisation qui part, porté par ses XData.

Ce passage rend donc **la borne par regard**, ce qui est la moitié du contrôle, et dit laquelle.

> Avec **plusieurs départs**, la borne retenue est **la plus petite** — la plus contraignante.
> La règle parle de « la canalisation sortante » au **singulier** ; retenir la plus grande
> autoriserait une cunette plus large que l'un des départs. Un diamètre illisible est **écarté**,
> jamais compté à zéro, et un regard sans départ lisible n'a **aucune borne** — on ne lui en
> invente pas.

#### 2. Les arrivées et les départs — le rôle de chaque regard

Le schéma de regard de la maison (`schema_troncon_regard_analysecana.json`) porte
`nombreArrivees` et `nombreDeparts`, et le plan les donne. De quoi nommer le rôle de chaque
regard, et surtout voir les deux cas qui le méritent :

| Rôle | Lecture |
|---|---|
| tête de réseau, intermédiaire | le cas courant, rien à dire |
| **terminus** (aucun départ) | **attendu** pour un RLP — `LIMite` l'a établi — et **seulement** pour lui ; ailleurs, canalisation non tracée, raccordement non relevé, ou ouvrage en attente |
| **plusieurs départs** | une **division d'écoulement**, ce qui n'est pas ordinaire en gravitaire : deux départs réels, un sens inversé, ou deux réseaux au même repère |
| isolé | ni arrivée ni départ : posé et pas encore relié, ou tracé manquant |

Ni l'un ni l'autre n'est déclaré non conforme : ils sont **à lever**. Et le terminus se lit
**différemment** selon qu'il est un RLP ou non — le banc tient les deux lectures et prouve
qu'elles diffèrent.

#### 3. Trois défauts du schéma, et ils disent où se portent les attentes

| Champ | Défaut | Ce que le défaut dit |
|---|---|---|
| `presenceCunette` | **false** | la cunette est présumée **absente** |
| `estEtanche` | **true** | l'étanchéité est présumée **acquise** |
| `dispositifAntiIntrusion` | **false** | le verrou est présumé **absent** |

Aucun des trois ne se lit sur un plan, et aucun n'est deviné ici. Mais le premier n'est pas une
vue de l'esprit : `calibration_rapports_reels.md` porte un cas **réel** où l'absence de cunette
déclenche des travaux — « **R4 sans cunette** », et en préconisation « remplacement + réhab
R4 ».

> C'est le même genre de défaut que le « Oui » de **Q035** relevé par `TE` : un formulaire qui
> présume le manque dit quelque chose du terrain.

#### Dix familles de désordres, huit codes, et toutes inatteignables

Le pont `arod-unified` donne les **dix** familles de désordres de regard : `tampon`,
`structure`, `tv`, `etancheite`, `cunette`, `echelons`, `obstruction`, `branchements`,
`dauphin`, `divers`. `logique_metier_plan_arod.md` en donne les préfixes de code — mais pour
**huit** seulement :

| Famille | Code | | Famille | Code |
|---|---|---|---|---|
| tampon | `TC` | | cunette | `CU` |
| structure | `ST` | | echelons | `EC` |
| **tv** | **aucun** | | obstruction | `OB` |
| etancheite | `ET` | | branchements | `BR` |
| | | | **dauphin** | **aucun** |
| | | | divers | `DV` |

Et tous passent par l'attribut `OBS` du bloc `AROD_REGARD` **du LISP**, absent du gabarit : donc
**inatteignables** sur un plan du gabarit, comme `TE` l'avait établi pour `OB05` — dont le banc
vérifie au passage qu'il appartient bien à la famille `OB`.

> Le pont ajoute une règle de conduite qui vaut d'être citée : ces champs n'ayant pas de saisie
> dédiée côté Canalyse, ils sont remontés « en **info** par l'orchestrateur, **jamais cliqués en
> aveugle** ».

#### Le gabarit n'a que des regards carrés, le schéma en prévoit trois formes

Le schéma porte un champ `forme` avec largeur, hauteur **et** diamètre, et le bloc `AROD_REGARD`
du LISP a des états `CARRE`, `RECT`, `ROND` et `GRILLE`. Mais le gabarit ne porte que **neuf
regards carrés** — relevé DXF, de 20 à 120 cm, **aucun rond**. Un plan tracé avec le gabarit
**ne peut donc pas** exprimer un regard rond, alors que le barème d'accès de la NF EN 476 est
écrit en `DN/ID`.

À quoi s'ajoute un trou connu : le **90x90** n'est atteignable par **aucune commande** — les
neuf blocs s'arrêtent à 80 puis sautent à 100, et seul `R02Rectangle` porte un état 90, au prix
de son étiquette figée. Les deux faits sont déjà dans le README du module : ils sont **rappelés,
pas redécouverts**.

#### Ce qui reste hors contrôle

Six choses : la **largeur** de la cunette elle-même — seule sa borne est calculable ; les **dix
familles** de désordres, dont l'étanchéité, le tampon et les échelons ; le **branchement au
radier** contre le **branchement en chute**, que le schéma distingue par deux booléens et que le
plan ne distingue pas — alors que `BranchementRules` porte bien « avec chute » parmi ses
qualificatifs d'ITV ; la **décantation** et l'**état des paliers**, deux champs de sécurité du
schéma sans équivalent au plan ; le **matériau** du regard, que le schéma a et que le gabarit
n'a pas ; et la **forme ronde**, que le gabarit ne sait pas dessiner.

Et ce passage ne dessine rien, **vingtième** de suite — et c'est ici que la série boucle. Le
regard de visite est l'ouvrage que l'extension dessine et cote le mieux : `REGARD` le pose,
`COTATION Regards` le cote, `COTATION Espacement` le vérifie, `FILEAU` le cale. Ce qui manquait
n'était donc ni un trait ni une cote : c'était la **troisième** règle du §6.2, celle de la
cunette, que les deux autres avaient éclipsée — et le **rôle** de chaque regard dans le réseau,
que le plan sait dire depuis toujours et que personne ne lui demandait.

### `TAMpon` : l'origine de toutes les profondeurs, et sa cote n'est nulle part

```
COTATION TAMpon
  ⚠ LE TAMPON EST L'ORIGINE DU MODELE DE PROFONDEUR, ET SA COTE N'EST NULLE PART. [...]
  ✓ 12 regard(s), 9 avec un fil d'eau ecrit, 3 au « - » (75 % cotes).
    AUCUN ne porte de cote de TAMPON : aucun attribut n'existe pour elle.
      attribut(s) de tampon trouve(s) : 0 sur 12.
```

#### Le fait central

`regles_conception.md` §1 écrit la profondeur ainsi :

> « La **profondeur mini en chaque point** = (cote terrain / **tampon** au point) − (cote fil
> d'eau calculée au point) »

Le tampon est donc **l'origine** dont toute profondeur se compte. Et le même fichier ajoute,
repris mot pour mot dans `arod-prescriptions/SKILL.md` : « les cotes (fil d'eau, **tampon**,
profondeur) **se lisent dans les étiquettes des regards sur le plan** ».

**Or aucune étiquette ne la porte.**

| Porteur | Attributs | Tampon ? |
|---|---|---|
| étiquette du gabarit, `txtRegard` | `NOM`, `DIMENSIONREGARD`, `FILEAUREGARD` — **trois** | **non** |
| bloc `AROD_REGARD` **du LISP** | `NOM`, `FORME`, `LEXT`, `lEXT`, `LINT`, `lINT`, `FE`, `PROF`, `OBS` — **neuf** | **non** |

Le référentiel nomme une cote que **rien ne porte**. Le passage la cherche **attribut par
attribut** — douze en tout — pour pouvoir le dire plutôt que le supposer, et le banc rejoue les
douze.

#### Une seule donnée absente, deux contrôles bornés

C'est ici que la cause se trouve, et c'est l'apport de ce passage.

| Passage | Ce qu'il n'a pas pu faire | Ce qu'il en disait |
|---|---|---|
| `SOL` | trancher « le fil d'eau est inférieur au **niveau de la chaussée** » — **douze** territoires le demandent | « l'extension travaille en profondeur, pas en altitude » |
| `CANiveau` | mesurer le refoulement que `conclusions_style.md` décrit par « l'altitude d'arrivée n'étant pas assez élevée » | « le verdict est un **signal**, pas une mesure » |

Les deux fois, la raison annoncée était la même. **La cause, elle, est le tampon** : l'origine
des altitudes, c'est lui, et sa cote manque. Ce qui rendrait les deux contrôles exacts n'est donc
pas du code — c'est **un attribut de plus** sur l'étiquette de regard, du côté du **gabarit**.

#### Et même avec une cote, on ne saurait pas dans quel repère elle est

`logique_metier_plan_arod.md` le dit sans détour :

> « le **référentiel** (NGF vs profondeur relative au **tampon**) **dépend du chantier** : `FE`
> suggère une cote absolue, `PROF` une profondeur relative ; **les deux sont exclusifs dans
> l'outil**. À confirmer au cas par cas. »

Le tampon est donc **deux fois** en cause : il est l'origine du repère relatif, et c'est son
absence qui empêche de passer de l'un à l'autre.

Ce que le passage **compte**, c'est la moitié lisible de la question : combien de regards portent
une cote écrite, et combien portent le « - » du gabarit. Avec aucun regard, la part est rendue en
`NaN` et non en zéro — un zéro passerait pour un constat.

#### Trois registres ne s'accordent pas sur le tampon manquant

| Registre | Ce qu'il dit du tampon absent |
|---|---|
| `arod-conventions` | le tampon est un **non-défaut** : « élément de repérage, **à ne pas compter comme anomalie** », avec le coude, le té de visite et le regard de visite |
| vocabulaire contrôlé (13 libellés) | **aucun** libellé de tampon — `DEFAUT` ne peut donc pas en poser un |
| observations de **regard** | famille `TC`, « **TC01 absent** » — donc un défaut, mais par l'attribut `OBS` du bloc LISP, inatteignable |

**Et la maison a déjà vu le problème.** `calibration_rapports_reels.md` constate que son outil
**ajoute** « Regard sans tampon » au tableau III, « **que le réel ne reporte pas** », le range
parmi les « écarts mineurs assumés », et pose en clair la décision à prendre : « décider si
« Regard sans tampon » doit figurer dans le tableau III ».

> **Cette décision appartient à la maison, pas à ce passage.** Il la rapporte, avec ses trois
> registres et sa source, et s'arrête là.

#### Deux variantes au bordereau, un seul tampon au tarif

`BPE` l'avait déjà dit pour le regard de limite : le **tampon hermétique agréé** que §6.1 exige
n'est **pas** au tarif. Ce passage complète l'inventaire.

| Source | Ce qu'elle porte |
|---|---|
| `bordereau_type.md` | « regard de visite normalisé à **tampon fonte** » **et** « **à carreler** » — deux variantes |
| `comprehension_devis_travaux.md` | métré à l'unité, « nb de regards (en dur) » |
| `prix_base.md` | **un seul** tampon : « Tampon a sceller » à **73,17 €**, sans dire ni fonte, ni à carreler, ni hermétique |
| lignes de regard de `prix_base.md` | « Plq trot » — une plaque de trottoir |

Le prix employé est celui-là, **délégué** à `RegardBranchementRules.TamponAScellerEuro` — une
seule déclaration pour les deux passages — et étiqueté pour ce qu'il est.

#### Un piège de lecture, déjà désamorcé

`logique_metier_plan_arod.md` avertit : « virgule française en saisie/attribut (`0,44`),
convertie en point pour le calcul. **Ne jamais lire `25,5` comme `2550`.** » C'est exactement
l'erreur qui ferait d'une cote de 0,44 m une cote de 44 m.

Le dépôt le traite déjà — `RegardCoteRules` et `RegardRules` convertissent la virgule avant de
lire — et ce passage le **rejoue au banc** plutôt que d'ajouter une seconde conversion : deux
façons de lire le même nombre dans le même module finissent par diverger.

#### Ce qui reste hors contrôle

Six choses : la **cote du tampon**, qui est le constat central ; le **repère** de la cote lue —
NGF ou relatif —, « à confirmer au cas par cas » ; la **présence** du tampon, qui se constate sur
site et sur laquelle les trois registres ne s'accordent même pas ; l'**étanchéité** et
l'**agrément** du modèle, que §6.1 exige et que rien ne tarife ; la **classe** du tampon (B125,
C250, D400), absente de toute source dépouillée comme pour la grille de caniveau ; et le
**descellement** et le **tampon enterré** — ce dernier a pourtant un code, `DV03` « regard
enterré », mais dans la famille `divers` des observations de regard, donc inatteignable.

Et ce passage ne dessine rien, **vingt-et-unième** de suite — et pour une fois ce n'est pas faute
d'avoir quelque chose à **poser**, c'est faute d'avoir quelque chose à **lire**. Le tampon n'a ni
bloc, ni calque, ni attribut : il n'est présent au plan que comme le dessus du regard, et le
regard est déjà posé par `REGARD` et coté par `COTATION Regards`. Ce que ce passage apporte n'est
donc pas une cote de plus : c'est le **diagnostic d'un manque**, et le fait que ce manque
explique deux limites déjà signalées ailleurs.

### `PIed` : onze territoires contre une bizarrerie que j'avais cru voir

```
COTATION PIed
  ⚠ CORRECTION DE COTATION TE : LE DECALAGE N'EXISTE PAS. [...]
  Tolerance de rapprochement (m) <aucune>: 0.3
  ✓ 5 colonne(s) de chute, 2 sans piece au pied, 1 te(s) PIED DE CHUTE
    proprement dit(s), 1 sous le DN mini.
```

#### La correction, d'abord

`COTATION TE` avait lu la prescription dans `regles_conception.md` §6.1 — « té (ou tampon) de
visite/curage en pied de chaque colonne de chute **EU/EV** » — et en avait tiré la dichotomie
**té pour l'EU, siphon de parcours pour l'EP**. Il avait aussi signalé comme une bizarrerie que
Q035 siège dans la section « Réseau en élévation / **eaux pluviales** » alors que son article
parle des colonnes d'eaux usées, et avait conclu : « le décalage est dit, pas corrigé ».

**Le décalage n'existe pas, et c'était une erreur de lecture.** Le constat-type
`te_visite_pied_chute` couvre **onze** territoires, et **tous les onze** posent la question sur
les colonnes **EP** :

| Formulation | Territoires | Articles |
|---|---|---|
| « Absence d'un **té de visite** en pied de chute des colonnes **EP** ? » | **six** | T1 art. 34, T2 art. 44, T7 art. 50, T8 art. 44, T9 art. 47, T10 art. 49 |
| « Absence de **dispositif de visite** en pied de chute **EP** ? » | **cinq** | T4 art. 49, T5 art. 2.5, T6 art. 42, T11 art. 11.1, T12 art. 48 |

Et **cinq** de ces articles s'intitulent « **descentes de gouttières** » — des gouttières, donc
de l'EP. La section du questionnaire est **cohérente** ; c'est ma lecture qui ne l'était pas. La
correction est portée dans `TeVisiteRules` lui-même, et le banc la tient.

#### Deux autorités, et elles ne s'excluent pas

Au pied d'une **descente EP**, deux choses sont dues, pas une :

- un **siphon de parcours**, par la règle de la maison (`regles_conception.md` §6.1) ;
- un **té ou dispositif de visite**, par **onze** règlements de territoire.

La dichotomie de `TE` décrivait fidèlement le §6.1 — mais le §6.1 n'est pas la seule autorité.

> **Et c'est ce qui explique le gabarit.** Il porte le bloc `Siphon Té`, que sa légende nomme
> « siphon de parcours **avec té de visite** ». `TE` et `SIPhon` l'avaient tous deux relevé comme
> une commodité ; on sait maintenant **pourquoi** il existe — c'est la seule pièce qui satisfait
> les deux autorités d'un coup.

#### Cinq noms, un seul constat

`constat_article_index.md` déclare les synonymes du constat : « té de visite », « té de visite en
pied de chute », « **dispositif** de visite en pied de chute », « **té de dégorgement** », « pied
de chute ». Cinq formulations pour un constat — donc le té de dégorgement n'est pas une autre
pièce, **c'est un autre mot**.

Et « dispositif » est plus large qu'un té, ce qui rejoint exactement le « té **ou tampon** de
visite/curage » du §6.1 : **cinq** territoires sur onze emploient ce mot plus large, et un tampon
de visite leur suffirait.

#### T10 est le seul à poser une seconde question, et elle porte sur l'EU

> « Pas de **té de dégorgement** en pied de chute colonne **EU** ? »

Le mot se retrouve deux fois ailleurs, et les deux fois il compte. Une question de territoire
couple « absence de regard de limite de propriété **et** absence de té de dégorgement
**accessible** ? » — donc l'accessibilité est en jeu, pas seulement la présence. Et le
vocabulaire contrôlé porte une condition réglementaire entière : en voie séparative, les EP
peuvent transiter « dans un tuyau **fermé hermétiquement** et **muni d'un té de dégorgement** », à
condition qu'il s'agisse d'un **bien ancien**.

> Le té de dégorgement est donc la pièce qui rend acceptable un EP fermé. Le gabarit, lui, n'a
> **aucun** bloc de dégorgement : ni `TE` ni ce passage ne peuvent le distinguer d'un té de
> visite.

#### Les deux blocs que `TE` confondait

Le gabarit a `Té de visite` (2 LWPOLYLINE) **et** `Té pied de chute` (3 LINE + 1 CIRCLE), et
`TeVisiteRules.EstTe` les accepte indifféremment, avec le `Siphon Té`.

Pour contrôler la **présence** d'un dispositif au pied, c'est juste : les trois satisfont la
demande, et les cinq territoires qui disent « dispositif » sont encore plus larges. Mais pour
**dire ce qui est posé**, c'est insuffisant — l'un des deux porte le nom même de la prescription.
Ce passage les compte donc séparément, **sans rien changer à la reconnaissance** : elle reste
déléguée, et c'est le **rendu** qui distingue.

#### Et un contrôle vraiment nouveau, celui-là complet

Deux autorités **indépendantes** donnent le même nombre :

| Source | Ce qu'elle dit |
|---|---|
| `regles_conception.md` §8 | « **Colonne de chute EV : DN mini 100 mm** » (DTU 60.11 P2 §5.4, p. 14) |
| constat `colonnes_chute_eu` | « Colonne de chute EU non conforme (**diamètre < 100 mm**, non verticale) ? » — CPS art. 57/58, VGP art. 35 |
| constat `descentes_gouttieres` | reprend « diamètre < 100 mm » pour **T4** art. 47 |

Le diamètre, lui, est dans l'étiquette de la colonne, et `SiphonParcoursRules.MateriauEtDiametre`
sait déjà la lire. **Ce n'est donc pas une demi-mesure comme la borne de cunette** : le plan porte
la valeur *et* la règle est chiffrée. Un diamètre illisible rend « non contrôlable » — jamais un
défaut.

#### Ce qui reste hors contrôle

Six choses : le **té de dégorgement**, sans bloc au gabarit donc indistinguable d'un té de
visite ; la **verticalité** de la colonne, que CPS et VGP interrogent et qu'un plan réduit à un
point ; la **ventilation**, que trois territoires interrogent et que `dimensionnement_eu_dtu60-11.md`
détaille — « prolongée en ventilation dans son diamètre jusqu'à l'air libre » — sans bloc ni
calque ; le « **di constant** sur toute la hauteur » du même fichier, le plan ne portant qu'une
étiquette par colonne donc un seul diamètre ; le **nombre d'appareils** raccordés, dont le §8 fait
dépendre le DN au-delà de onze ; et l'**accessibilité** du dispositif, que la question du té de
dégorgement exige explicitement.

Et ce passage ne dessine rien, **vingt-deuxième** de suite, et il n'écrit presque aucune règle
nouvelle : la reconnaissance du dispositif est déléguée à `TeVisiteRules`, la lecture de
l'étiquette à `SiphonParcoursRules`, la nature à `TeVisiteRules` encore. Ce qu'il apporte est
ailleurs : **une correction** — onze territoires contre une bizarrerie que j'avais cru voir —,
**une explication** — pourquoi le gabarit porte un bloc qui est à la fois siphon et té — et **un
contrôle complet**, le DN mini de la colonne, que deux autorités chiffrent et que le plan porte.

### `BOIte` : sept noms pour un ouvrage, et le code n'en connaissait qu'un

```
COTATION BOIte
  SEPT NOMS POUR UN SEUL OUVRAGE. « Boite de branchement » n'est pas un
  ouvrage de plus : c'est le mot de 2 territoires -- T7, T12 -- pour celui
  que COTATION LIMite et COTATION BPE traitent deja. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T7
  T7 -- Paris Terres d'Envol
    Le mot de ce reglement : « boite de branchement ».
    L'ouvrage apparie : « dispositif de raccordement au reseau public ».
    ARTICLE 41 -- DESCRIPTION ET PROPRIETE DU BRANCHEMENT
  ✓ 1 boite(s) de branchement sur 9 ouvrage(s) : Brchmt
```

#### Le même ouvrage, sous le nom que son territoire lui donne

« Boîte de branchement » n'est pas un ouvrage de plus. `constat_article_index.md` le range
noir sur blanc parmi les synonymes du constat-type `regard_limite_propriete` : « regard de
limite de propriété, regard de limite, rlp, **boîte de branchement**, regard de branchement,
regard de façade, dispositif de limite ». La quantité, la séparativité, le diamètre et le prix
sont dans [`BPE`](#bpe--le-regard-de-branchement-et-une-correction) ; la présence et la position en aval dans
[`LIMite`](#limite--la-limite-nest-pas-dessinée-le-regard-oui). Il n'y avait **rien à recontrôler**.

Ce qui manquait, c'est **le mot**. Les treize territoires de l'index en emploient quatre, selon
leur règlement local :

| Mot du règlement | Territoires | Dispositif apparié |
|---|---|---|
| « regard de limite de propriété » | **trois** — T1, T2, T10 | dispositif de limite de propriété |
| « regard de branchement » | **sept** — T4, T5, T8, T9, T11, CPS, VGP | dispositif de raccordement au réseau public |
| « regard de façade » | **un** — T6 | dispositif de raccordement au réseau public |
| « boîte de branchement » | **deux** — T7, T12 | dispositif de raccordement au réseau public |

Et ce n'est pas cosmétique : `marque_arod.json` tient une section
`vocabulaire_a_respecter_dans_le_corps` dont les exemples critiques sont de cette nature exacte
— « « regard de visite » (et non « regard d'inspection » ) ». Écrire « regard de limite de
propriété » dans un rapport T7 est la même faute.

#### La correction, qui est l'apport réel de ce mode

Le recogniseur partagé `CoupeRules.EstLimiteProp` — celui de `COUPE`, de `LIMite` et de `BPE` —
ne connaissait **qu'un** des sept noms de cet ouvrage. Il ignorait :

| Nom ignoré | Autorité | Portée |
|---|---|---|
| « boîte de branchement » | `constat_article_index.json`, et le libellé du palettier | T7, T12 |
| « regard de branchement » | idem | T4, T5, T8, T9, T11, CPS, VGP |
| « regard de façade » | idem | T6 |
| « regard de limite » | la ligne de synonymes du constat | tous |
| repère métier `Brchmt` | `logique_metier_plan_arod.md` §2.4, ✅ **VÉRIFIÉ** | le plan |
| étiquette MTEXT « B.P.E. » | idem — `^BPE` la ratait à cause des points | le gabarit |

**Ce que ça coûtait n'est pas cosmétique.** Un plan T7 dont la boîte porte le mot de son
règlement n'était **pas comptée** : `LIMite` la déclarait absente, et `BPE` jugeait un compte
faux contre le réseau public. Le plus gênant est que `COTATION BPE` **nommait déjà** trois de
ces noms dans son propre texte `QuatreNomsUnOuvrage`, puis déléguait à un recogniseur qui ne les
honorait pas. Le banc en porte les sept témoins, plus dix-huit témoins de non-régression —
`Regard`, `boite`, `limite`, `facade` seuls ne suffisent toujours pas.

Un **faux positif antérieur** est tombé au passage : le motif historique `limite de propriété`
attrapait « dispositif de limite de propriété » et comptait donc le **dispositif apparié**
comme une boîte, gonflant le compte. Il est écarté par le seul test sûr — un nom qui
**commence** par « dispositif » désigne le dispositif —, et « regard de limite de propriété
avec dispositif » reste bien une boîte.

**`Égout` n'est pas entré, et c'est un choix.** Le même §2.4 donne au BPE « repère métier
`Brchmt` / `Égout` », donc les deux. Mais `Égout` figure aussi dans la liste générale des
repères, à côté de `Amont` et `Aval` : c'est le marqueur de **fin de parcours**. Le reconnaître
ferait compter une boîte à chaque branche qui atteint l'égout — et ce compte est précisément ce
que `LIMite` et `BPE` jugent. Un faux positif y coûte plus cher qu'un faux négatif.

#### Les quatre questions, et deux échelles d'exclusivité qui divergent

Chacun des treize territoires pose les mêmes quatre questions : absence de l'ouvrage, absence du
dispositif, ouvrage non étanche, dispositif non étanche. Mais les deux seules sources qui
documentent leurs **exclusivités** ne disent pas la même chose, et il faut le dire plutôt que
choisir en silence :

- `questions_canoniques.md` (modèle T1) : Q017 « absence de regard » porte `excl = Q008,Q015,Q016`,
  et Q018 « absence de dispositif » la même chose. Une absence exclut donc les **deux**
  non-étanchéités, et Q015/Q016 s'excluent entre elles ;
- l'en-tête de `dossiers_complets_T12.js` : « Q010 et Q012 s'excluent (absence de boîte de
  branchement contre boîte non étanche), **Q011 et Q013 de même côté** dispositif de
  raccordement ». L'exclusivité ne joue qu'**à l'intérieur de chaque côté**.

La différence est réelle. Sous l'échelle canonique, « il n'y a pas de boîte, et le dispositif
qui la remplace n'est pas étanche » est **indéclarable** ; sous celle de T12, elle se déclare.
Les deux échelles sont donc implémentées et **nommées**, et c'est le territoire qui choisit —
T12 la sienne, les douze autres la canonique. Pour ces douze, c'est une **présomption** et le
code le dit : `questions_canoniques.md` prescrit de garder la colonne M en transposant, mais
leurs onglets ne sont pas documentés ici.

Une chose est commune aux deux : les deux **absences** peuvent coexister — Q017 et Q018 ne se
portent pas en exclusivité, et c'est le cas où il n'y a plus rien en limite.

#### Le territoire qui manque à l'index n'est pas un trou, c'est un brouillon

L'index couvre **treize** territoires sur les **quatorze** que `intercommunalites.json` nomme
(« le code AROD (T1..T12, CPS, VGP) »). Il manque **T3**, Grand Paris Seine Ouest, et
l'avertissement de l'index est catégorique : « un territoire absent d'un constat = non
couvert ». Un rapport T3 n'aurait donc pas d'article à citer.

Or l'article existe et il est relevé. `maj_classeur_T3_T5.md`, daté du 21/05/2026, mappe
Q015–Q019 — les cinq questions de cet ouvrage — sur **ART. 6 GPSO**, « Définition et
patrimonialité du branchement », avec les mêmes clés que T1. Mais cet onglet porte un bandeau
« **BROUILLON À VALIDER** » dans une *copie de travail* du classeur, l'original étant vérifié
non modifié (SHA256 inchangé), et la dernière action à faire y est écrite : « Une fois validé,
fusionner les onglets T3 et T5 corrigés dans le classeur maître original ». L'index dérive du
maître : voilà pourquoi il ne voit pas T3. Le mode le cite **comme brouillon**, jamais comme
article acquis.

#### L'essai à l'eau a un point d'appui, et ce point est la boîte

Le lien n'est pas déduit. `scenarios.js` porte un scénario T2 dont la **seule** réponse
réglementaire est Q017 = Oui (absence de regard de limite de propriété), et dont l'essai à
l'eau porte `eauConclusion: 'Test non réalisable.'` avec pour motif « l'installation d'un
regard de visite en limite de propriété **permettant la mise en charge du réseau** ». Et
`dossiers_complets_T2.js` donne l'autre cas : la boîte est là mais hors d'atteinte, conclusion
`non_concluant`, motif `acces`, commentaire « La mise en charge n'a pu être maintenue : le
regard de branchement n'est pas accessible depuis la partie privative. »

Donc la boîte n'est pas seulement un ouvrage à contrôler, c'est **l'instrument** du contrôle
d'étanchéité. Le mode en tire les trois états : la mise en charge a son point d'appui, « Test
non réalisable » faute d'ouvrage, essai non concluant faute d'accès.

Ce qu'il ne dit pas, c'est si l'essai **conclut**. `conclusions_style.md` mesure en
**déperdition** et donne les deux verdicts dans la même phrase — « environ 15 cm de déperdition
en 10 minutes (réseau non étanche) » et « très faible déperdition (réseau étanche) » — sans
aucune frontière entre les deux. Rien n'en est deviné, pour la raison que
[`ESSais`](#essais--pas-de-protocole-mais-la-chaîne-du-prix-en-entier) avait déjà posée : le protocole relève de la
NF EN 1610, que le référentiel nomme deux fois, ne développe jamais, et qui est payante.

#### Cinq entrées du palettier, une seule géométrie

`arod-symboles-trame.js` offre « Boite de branchement Ø75 », « Ø100 », « Ø125 », « Ø150 » dans
`ouvrages_par_diametre`, plus « Boite de branchement (BPE) » dans les symboles isolés. Les cinq
portent le **même** `blockName` « BPE », la même bbox 1,10 × 2,00 m et — vérifié caractère par
caractère — le **même** `svgPath`. Le diamètre du libellé n'est pas celui de la boîte : c'est la
case de diamètre de **canalisation** dans laquelle le symbole est offert. Les quatre « Regard
Ø75 » à « Ø150 » des mêmes cases sont dans le même cas, tous sur le bloc « Regard 30x30 ».

À ne pas lire comme une gamme : il n'y a pas de boîte Ø75, et une boîte Ø75 serait d'ailleurs
sous le minimum de 160 mm que `BPE` fait respecter en EU.

#### Ce qui reste hors contrôle

T10 pose, parmi ses **sept** questions, « Raccordement sur les boîtes de branchement **hors
partie basse** ? ». Un raccordement doit arriver en partie basse de la boîte, ce qui se juge sur
un fil d'eau d'arrivée contre un fil d'eau de fond — exactement la cote que
[`TAMpon`](#tampon--lorigine-de-toutes-les-profondeurs-et-sa-cote-nest-nulle-part) a établi n'être dans **aucun**
attribut de bloc. Troisième conséquence de cette seule cote manquante, après les limites déjà
dites de `SOL` et de `CANiveau`.

En revanche T10 « Absence de séparation EU/EP dans le RLP ? » et T12 « Boîte de branchement
mixte (EU+EP) ? » sont déjà tranchées par `BPE`, par la séparativité des canaux qui arrivent.

Et ce passage ne dessine rien, **vingt-troisième** de suite : un mot n'est pas une cote, le bon
terme va dans le rapport et le plan porte déjà l'ouvrage. Sa seule trace durable est dans le
code — le recogniseur reconnaît maintenant les sept noms.

### `DISpositif` : la seule question que tout le monde pose, sur l'ouvrage que rien ne définit

```
COTATION DISpositif
  LE RESULTAT DU DEPOUILLEMENT EST CONTRE-INTUITIF. L'ABSENCE DU DISPOSITIF
  est la seule question du constat-type regard_limite_propriete que les 13
  territoires de l'index posent TOUS. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T10
  T10 demande l'absence sous « dispositif de limite de propriete ».
    T10 EST LE SEUL TERRITOIRE SANS AUCUNE QUESTION D'ETANCHEITE [...]
  ✓ 1 boite(s) sur 9 ouvrage(s) · non-etancheite NON demandee
```

#### Le dépouillement donne l'inverse de ce qu'on attendrait

L'**absence du dispositif** est la seule question du constat-type `regard_limite_propriete`
que les **treize** territoires de l'index posent **tous** :

| Question | Territoires |
|---|---|
| « Absence de dispositif de limite de propriété ? » | T1, T2, T10 |
| « Absence de dispositif de raccordement au réseau public ? » | T4, T5, T6, T7, T8, T9, T11, T12, CPS, VGP |
| « Dispositif de limite de propriété non étanche ? » | T1, T2 |
| « Dispositif de raccordement non étanche ? » | T4, T5, T6, T7, T8, T9, T11, T12, CPS, VGP |
| « Absence de matérialisation de la limite public privée ? » | **T1 seul** |

Soit **13** pour l'absence du dispositif, **12** pour sa non-étanchéité, **12** pour celle de
l'ouvrage, **1** pour la matérialisation. L'ouvrage que rien ne définit est celui dont tout le
monde demande l'absence.

#### Et rien ne dit ce que c'est

Le mot « dispositif » n'apparaît **pas une seule fois** dans les cinq fichiers de
`skills/arod-prescriptions` — `regles_conception.md`, `regles_de_l_art.md`, les deux
dimensionnements DTU 60.11, `dimensionnement_collecteurs.md`. Aucun bloc au gabarit, aucun repère
métier, aucune entrée dans `bibliotheque_produits.json`, aucun symbole au palettier.

> Attention à l'homonyme : le seul « dispositif » qui ait un arbre de codes de défauts dans tout
> le référentiel est le **dispositif de descente** d'un regard — échelons, crosse, crinoline,
> seize codes dans `canalyse_codes_defauts.json`. Il n'a rien à voir avec celui-ci.

Ce qui existe, c'est **un mot dans une liste déroulante**. `vocabulaire_controle_arod.json` tient
les 34 listes des menus Word des trames de référence — « les valeurs standardisées que l'analyste
choisit », dont tous les skills doivent piocher plutôt que générer du texte libre — et
« dispositif » y figure **exactement une fois**, comme l'une des **deux** valeurs d'une liste
propre à T10 : `« regard » / « dispositif »`.

Le dispositif est donc un **terme que l'analyste choisit** quand ce qui matérialise la limite
n'est pas un regard. Pas un ouvrage avec une définition, une géométrie et un prix. C'est
rétrospectivement la justification du choix fait par
[`BOIte`](#boite--sept-noms-pour-un-ouvrage-et-le-code-nen-connaissait-quun) de le tenir **hors**
du reconnaisseur : on ne reconnaît pas sur un plan ce qui n'a pas de forme.

#### Cinq conséquences de ce vide

- **le défaut n'a pas de nom.** Le vocabulaire contrôlé tient **treize** défauts standardisés,
  communs aux trois trames, et c'est eux qui alimentent le tableau III et les conclusions. Un
  seul appartient à cette famille : « absence de regard de limite de propriété ». Il n'y a
  **rien** pour le dispositif. Un « Oui » à la question que les treize territoires posent tous
  n'a donc **aucun libellé standardisé** pour devenir une ligne de rapport — l'analyste n'a que
  le texte libre, que le vocabulaire contrôlé interdit, ou le nom du **regard**, qui n'est pas ce
  qu'il a constaté ;
- **le devis escalade au regard.** Le seul poste de la famille est `CoutRLP`, dont
  `bordereau_type.md` donne la désignation exacte : « Création de regard de visite normalisé de
  **limite de propriété** », unité `u`, composé d'une mini-tranchée, d'un regard, de ml PP, des
  raccordements et d'un test d'étanchéité au forfait. Réparer un dispositif absent se chiffre
  comme la création d'un **regard** : le devis saute le barreau du milieu, parce qu'il n'existe
  pas ;
- **et ce poste a une référence de prix morte.** `bordereau_type.md` renvoie son prix à
  « l'entrée `regard … limite de propriété` de la feuille `Prix base` », et cette entrée
  **n'existe pas** — `prix_base.md` ne tarife que cinq regards : 30x30 → 99 €, 40x40 → 100 €,
  60x60 → 220 €, 70x70 → 480 €, F1000 → 700 €. Seconde fois qu'il faut le dire ;
- **la taxonomie le classe mais ne le laisse pas taper.** `taxonomie_constats.py` — le moteur
  partagé par le générateur d'index et le résolveur d'article — donne au constat
  `regard_limite_propriete` **huit** motifs de question, dont `["dispositif","raccordement"]` et
  `["dispositif","limite","propriete"]` : les deux questions du dispositif tombent bien dans le
  **même** constat que celles de l'ouvrage, ce qui confirme qu'il n'y en a qu'un. Mais sa liste
  `synonymes` — « les termes que l'utilisateur peut taper en `--constat` » — en compte **sept**,
  et « dispositif de raccordement au réseau public » n'y est **pas**, quand « dispositif de
  limite » y est. L'index se construit juste, et une recherche par le nom que **dix** territoires
  sur treize emploient ne résout pas ;
- **le troisième barreau n'existe que chez T1.** Q019, « absence de matérialisation de la limite
  public/privé », est posée par **un** territoire sur treize. Ailleurs l'échelle n'a que deux
  barreaux.

#### Deux corrections apportées à `BOIte`

Ce dépouillement a attrapé deux inexactitudes dans le mode précédent :

1. **les deux longueurs du même nom.** La question d'absence dit « dispositif de raccordement
   **au réseau public** ? » et celle de non-étanchéité dit « dispositif de raccordement non
   étanche ? », sans la queue — les dix territoires concernés font les deux. `BOIte` posait ses
   quatre questions avec le nom long des deux côtés ; il lit maintenant le libellé exact de
   chaque question, un par territoire ;
2. **plus grave : T10 ne pose aucune question d'étanchéité** dans ce constat, ni sur l'ouvrage ni
   sur le dispositif. Les douze territoires qui demandent la non-étanchéité du dispositif sont
   **exactement** les douze qui demandent celle de l'ouvrage, et le banc le vérifie membre pour
   membre. T10 les remplace par quatre questions de fonctionnement : séparation EU/EP dans le
   RLP, RLP couplé au té de dégorgement accessible, RLP entretenu, raccordement hors partie
   basse. `BOIte` posait les deux questions à tout le monde ; il les **saute** désormais quand le
   territoire ne les pose pas.

Deux de ces quatre questions de T10 sont d'ailleurs déjà tranchées ailleurs : la séparation EU/EP
par [`BPE`](#bpe--le-regard-de-branchement-et-une-correction), et le té de dégorgement par
[`PIed`](#pied--onze-territoires-contre-une-bizarrerie-que-javais-cru-voir), qui avait établi
qu'aucun bloc ne le distingue d'un té de visite.

#### Le seul recoupement possible, et pourquoi il n'en existe pas d'autre

L'ouvrage et le dispositif sont des **alternatives**, pas un emboîtement : la liste déroulante de
T10 les oppose, et Q017/Q018 sont déclarables indépendamment. Les voir tous les deux présents, ou
tous les deux absents, ne prouve donc **rien**. La matérialisation, elle, est **impliquée** par
les deux — un regard matérialise la limite, c'est ce qu'il est.

D'où le seul recoupement que l'échelle autorise : un barreau du haut présent alors que la
matérialisation est déclarée **absente**. Et le formulaire **ne l'interdit pas** — Q019 ne porte
que Q008 en exclusivité. Ce mode le **signale** donc au lieu de le refuser : refuser serait
ajouter une règle que le référentiel n'écrit pas, et toute la différence entre contrôler et
inventer tient là. Hors de T1, la question n'étant pas posée, le verdict est « rien à
recouper » — et il le dit plutôt que de le deviner.

Et ce passage ne dessine rien, **vingt-quatrième** de suite, mais pour une raison plus forte que
les précédentes : les vingt-trois d'avant ne dessinaient rien parce que leur objet était un
contrôle et non une cote ; celui-ci ne dessine rien parce que son objet **n'a ni bloc, ni calque,
ni géométrie, ni définition**. Le seul résultat qu'il produit est un constat sur le référentiel.

### `MATerialisation` : le calque que je croyais absent

```
COTATION MATerialisation
  TROIS SENS D'UN MOT, ET LE PLAN N'EN ATTEINT QU'1. [...]
    CORRECTION DE COTATION LIMite. Il affirmait « LE GABARIT N'A NI CALQUE
    NI BLOC POUR ELLE » : la seconde moitie est vraie, la premiere est
    FAUSSE, et c'est celle qui compte. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T1
  ✓ 1 boite(s) sur 9 ouvrage(s) · fond cadastral : TROP PEU D'ENTITES
    pour un parcellaire -- comme le gabarit (2 entite(s))
  Q019 : « absence de materialisation » est CONTREDITE par le dessin
```

#### Trois sens d'un mot, et le plan n'en atteint qu'un

« Matérialisation de la limite » se dit de trois choses différentes, et les confondre est
l'erreur naturelle :

| Sens | Ce que c'est | Le plan peut-il ? |
|---|---|---|
| **sur le terrain** | quelque chose marque physiquement la frontière | **non** — un piquet, une borne, un marquage au sol ne figurent pas sur un plan d'assainissement |
| **au plan** | le dessin documente la frontière, par un fond cadastral | **oui**, et c'est ce que ce mode mesure |
| **désignée** | une entité dit « ceci **est** la limite » | **jamais** — rien ne la désigne |

Q019 — « Absence de matérialisation de la limite public/privé ? », défaut **Non**, parent
**Q004=Oui**, exclusivité **Q008 seule**, Art. 4.2.2 — parle du **premier** sens. Répondre à
Q019 depuis le fond cadastral serait confondre le premier sens avec le second.

#### La correction, et elle porte sur une affirmation centrale

[`LIMite`](#limite--la-limite-nest-pas-dessinée-le-regard-oui) affirmait : « **le gabarit n'a ni
calque ni bloc pour elle** ». La seconde moitié est vraie, la première est **fausse**, et c'est
celle qui compte.

Le gabarit **a** un calque pour ça : **`A002-CADASTRE`**, dont `logique_metier_plan_arod.md`
déclare l'usage « **Fond cadastral** », ACI 251, type de ligne `Continuous`, et que
`format_plan_arod.md` reprend dans sa liste de calques. La mention de légende du gabarit,
✅ VÉRIFIÉ, dit l'usage réel : « D'après relevé sur place, fond de plan fourni et **extrait
cadastral**… », le fond pouvant être cadastre, image (`A001-IMAGE`) et/ou relevé.

Pire : il était **déjà** dans `CalquesArod.Tous` — en clair, pour que la vérification
d'appartenance soit complète — mais **sans constante nommée**, contrairement aux vingt autres.
Aucune commande ne pouvait donc le lire. C'est corrigé : `CalquesArod.Cadastre` existe, avec sa
couleur, et la liste reste à 27.

Ce que `LIMite` avait raison de dire tient par ailleurs : **aucun** calque ni bloc ne porte le
*nom* de la limite, et le mot « limite » n'apparaît **qu'une fois** dans
`logique_metier_plan_arod.md`, dans le libellé de défaut. Ce dépouillement-là était exact.

#### La conclusion de `LIMite` tient, sa raison change

« Au plus près de la limite » reste **incalculable** — mais pas parce que la limite serait absente
du plan : très souvent elle y est, dans le fond cadastral. C'est parce que **rien ne la désigne**.
Un extrait cadastral est une géométrie **indifférenciée** — parcelles, bâtis, voirie, tout sur la
même couche de fond — et aucune de ses lignes ne se déclare être la limite de **la** parcelle
concernée.

La différence n'est pas académique : elle change la recommandation. `LIMite` demandait « un calque
de limite de propriété dans le gabarit » et concluait « donnez-lui un nom de calque et le contrôle
suit ». **Le calque existe.** Ce qu'il faut est une **entité désignée**.

#### Le gabarit livre ce calque quasi vide — relevé de première main

Dans `_trame-arod-extrait.dxf`, le fichier même sur lequel les 27 calques ont été relevés,
`A002-CADASTRE` porte **deux** entités, et deux seulement :

- une **LWPOLYLINE** ouverte de deux sommets, longue de **17,247 m**, largeur globale 0,015,
  échelle de type de ligne 0,35 ;
- une **HATCH** de motif **`ANSI31`**, une boucle, quatre arêtes.

Deux entités ne sont pas un parcellaire. La couche existe, nommée pour cet usage, et sans
données — d'où un verdict à part, « **trop peu d'entités pour un parcellaire** », dont le seuil
est calé sur ce fait et non sur une intuition. Le gabarit lui-même y tombe, et le banc le vérifie.

#### Et l'app sait déjà faire ce qui manque

Le chemin de données existe, du côté de l'app — **quatre** modules traitent le cadastre :

- `arod-shapefile-import.js` importe en **EPSG:2154** et **préserve les polygones tels quels**,
  avec ce commentaire : « permet à l'utilisateur de réimporter des **parcelles cadastre** sous
  forme de **planches** au lieu d'ouvrages » ;
- `arod-pdf-paths.js` extrait les vecteurs d'un extrait `cadastre.gouv.fr` ;
- `arod-cadastre-streets.js` déduit la direction urbaine dominante du parcellaire ;
- `arod-geojson-export.js` exporte le réseau en **Lambert 93** en composant la **calibration L93
  d'une planche cadastre**.

Une limite **géoréférencée** est donc atteignable aujourd'hui. Mais elle arrive comme **planche** —
le commentaire du code le dit en propres termes, « au lieu d'ouvrages » —, c'est-à-dire comme
fond, et aucune entité n'y est désignée. Le maillon qui manque n'est ni la donnée ni le calque :
c'est la **désignation**.

#### Ce que le mode fait de Q019

Deux états seulement, et aucun n'est un verdict de conformité :

- **une boîte est reconnue sur le plan** → « absence de matérialisation » est **contredite par le
  dessin** : un regard matérialise la frontière, c'est ce qu'il *est*. Le formulaire ne l'interdit
  pas pour autant — Q019 ne porte que Q008 en exclusivité —, et c'est exactement la contradiction
  que [`DISpositif`](#dispositif--la-seule-question-que-tout-le-monde-pose-sur-louvrage-que-rien-ne-définit)
  signale sans la refuser ;
- **aucune boîte** → la question **reste entière, et elle est de terrain**. Un piquet, une borne,
  un marquage au sol, un muret peuvent matérialiser la frontière sans être des ouvrages
  d'assainissement, donc sans figurer sur un plan d'assainissement.

Et ce passage ne dessine rien, **vingt-cinquième** de suite — et surtout pas celui-là. Une limite
de propriété est une donnée **foncière** : elle se relève ou se lit au cadastre, elle ne se déduit
pas d'un réseau. La déduire d'une clôture, d'un mur ou de l'alignement des regards serait prendre
un ouvrage pour un titre de propriété. C'est le refus que `LIMite` posait déjà, et il est maintenu
mot pour mot : ce mode **lit** le fond cadastral, il n'en trace aucun.

### `RECTiligne` : le premier qui se mesure, et deux autorités pour deux objets

```
COTATION RECTiligne
  DEUX AUTORITES CHIFFRENT LE TRACE, POUR DEUX OBJETS DIFFERENTS. [...]
  Type de branchement [Ouvert/Ferme/Canalise] <non renseigne>: Ferme
  ✓ 1 repere(s) d'egout sur 9 ouvrage(s) : Egout · 1 trace(s) aboutissant
    a l'egout
    Brchmt -> Egout · 2 deviation(s) · maxi 90.0 deg · total 135.0 deg
      · 1 coude(s) a 90 deg
      NON RECTILIGNE
```

#### Le premier contrôle de cette série dont l'objet se mesure

Les cinq modes précédents butaient sur des ouvrages sans définition, sans bloc et sans prix.
Celui-ci est d'une autre nature : la rectilinéarité d'un tracé **se calcule**, et le dépôt a déjà
la machine — `ChangementDirectionRules.DeviationDeg`, qui mesure la déviation au sommet entre la
tangente de sortie et celle d'entrée, **arcs compris**, et que
[`Direction`](#direction--les-coudes-sans-regard) emploie déjà. Rien n'est réécrit : le banc
rejoue la mesure sur des tracés construits à la main, du coude à 90° au point double.

#### Deux autorités chiffrent le tracé, pour deux objets différents

| Objet | Exigence | Source |
|---|---|---|
| **branchement particulier à l'égout** | **rectiligne** — aucune tolérance chiffrée | T1 ART. 4.2, « tracé du branchement » (Q014) |
| **conduite de raccordement (bâtiment)** | **≤ 10 m**, **max 3 coudes à 90°** hors coude de raccordement, dénivelée **≤ 1,0 m** pour une chute ≥ 45° | DTU 60.11 P2 §6.1 p.16, via `regles_conception.md` §1 **et** `regles_de_l_art.md` §B |

Ce n'est **pas** une contradiction, et il faut le dire plutôt que de choisir : les deux objets ne
sont pas le même. La conduite de raccordement est la liaison du bâtiment, régie par le DTU
plomberie ; le branchement particulier court de la limite de propriété à l'égout public. Mais un
plan dessine les deux comme des polylignes, et appliquer au branchement la tolérance de trois
coudes serait une faute — comme exiger du bâtiment la rectilinéarité du branchement.

Les trois seuils du DTU sont donc **éprouvés** au banc, aux bornes (9 m / pile 10 m / 10,01 m ;
deux / pile trois / quatre coudes ; 0,80 m / pile 1,0 m / 1,01 m, le signe de la chute
n'important pas) — mais ils sont **dits**, jamais appliqués au branchement.

#### Le trou de la lettre du DTU

Son texte dit « max 3 coudes **à 90°** », pas « max 3 changements de direction ». Un tracé fait de
**six coudes à 45°** n'est donc pas visé par la lettre, alors qu'il tourne de 270° en tout — plus
que trois coudes à 90°. Le mode compte les deux séparément et ne tranche pas : les coudes proches
de 90° à 10° près, pour confronter le seuil tel qu'il est écrit, **et** la somme des déviations,
pour que le trou soit visible. Aucun seuil n'est inventé sur la somme, le DTU n'en donnant pas. Le
banc tient le témoin : six coudes à 45° → **zéro** au sens du DTU, somme **> 180°**.

#### La précondition est l'inverse de celle du RLP, et les deux ne peuvent jamais coexister

Q014 a pour parent **Q005=Oui** — branchement **fermé**. Or toute la famille du regard de limite de
propriété, Q015 à Q019, a pour parent **Q004=Oui** — branchement **ouvert**. Et Q004 et Q005 se
portent mutuellement en exclusivité. **Les deux contrôles ne peuvent donc jamais être actifs
ensemble** : ce n'est pas une remarque, c'est un fait de structure, et le banc le vérifie sur les
quatre valeurs du type en confrontant `QuestionActive` à
`RegardBranchementRules.FamilleRlpActive`.

Autre asymétrie : Q005 a **« Oui » pour défaut** quand Q004 a « Non ». La question de
rectilinéarité est donc **active dans la configuration par défaut**, là où la famille du RLP dort
jusqu'à ce qu'un branchement ouvert soit déclaré. Le mode s'arrête net si le type n'est pas
*fermé*, et dit laquelle des préconditions le veut.

#### T1 seule, onze identiques, et T10 encore à part

Le constat-type `branchement_defaut_modification` couvre **treize** territoires, chacun avec son
article — tous intitulés « SURVEILLANCE, ENTRETIEN, RÉPARATIONS » ou « CONTRÔLE DES
INSTALLATIONS ». Et :

- **T1 seule** pose « Branchement non rectiligne jusqu'à l'égout ? » — la **deuxième** question
  propre à T1 de cette série, après Q019 sur la matérialisation ;
- **onze** territoires posent exactement les **deux mêmes** questions, mot pour mot : « Modification
  sur la partie publique du branchement sans autorisation ? » et « Défauts sur le branchement ? » ;
- **T10** en pose **six** qui n'ont **aucune** en commun avec ces deux-là — ouvrage spécifique sur
  le domaine public du BPE, modification à effecteur, immeuble édifié postérieurement au réseau,
  surveillance du domaine public, surveillance du domaine privatif, suppression d'un branchement.
  Le banc prouve la disjonction paire par paire.

T10 est ainsi, pour le **second constat de suite** après celui du regard de limite, le territoire
qui remplace le questionnaire standard par le sien.

#### L'égout entre enfin dans un reconnaisseur

[`BOIte`](#boite--sept-noms-pour-un-ouvrage-et-le-code-nen-connaissait-quun) avait **écarté** le
repère `Égout` de la reconnaissance de la boîte, et motivé ce refus : c'est l'un des **trois**
repères de **fin de parcours** — `Amont`, `Aval`, `Égout` — sur les **neuf** du plan, et le
confondre avec la boîte aurait faussé le compte que `LIMite` et `BPE` jugent.

Il trouve ici son emploi : « jusqu'à l'égout » désigne la **fin** du tracé, donc c'est une fonction
de **parcours** qui en a besoin, pas une fonction d'**ouvrage**. Le refus d'hier et l'usage
d'aujourd'hui sont la même décision. Le banc vérifie que les deux reconnaisseurs restent
**disjoints** : `Égout` n'est pas une boîte, `Brchmt` n'est pas l'égout.

> **Au passage, un bug attrapé par le banc.** `EstEgout` dépliait les accents **avant** de passer
> en minuscules, or la table de `SansAccent` ne couvre que les minuscules : « **É**gout » avec un
> E accentué majuscule lui échappait. L'ordre est maintenant celui de
> `BoiteBranchementRules.MotLu` — minuscules d'abord.

#### Pas de poste de devis, et c'est cohérent

Le constat s'appelle « Défaut / modification de branchement — **partie publique**, entretien », ses
treize articles sont tous des articles de surveillance et d'entretien, et la question que onze
territoires posent est « modification sur la **partie publique** du branchement sans
autorisation ? ». Tout ce constat porte donc sur la partie **publique**, dont l'entretien incombe à
l'EPT — et le bordereau chiffre les travaux du **propriétaire**. Un branchement non rectiligne en
partie publique se **signale** au service, il ne se chiffre pas ici. C'est pourquoi ce mode, seul
de la famille, **ne délègue aucun prix**.

#### Deux relevés pour le côté référentiel

- **« branchement » désigne deux choses**, et le dépôt les traite aux deux endroits : ici le
  branchement **particulier à l'égout** (bloc `BPE`, repère `Brchmt`) ; ailleurs, dans
  `BranchementRules` et la commande `BRANCHEMENT`, le branchement au sens **ITV** — une arrivée
  latérale *vue* dans la canalisation, repérée par son heure d'horloge, raccordée par piquage ou
  par culotte, et chiffrée « +1 raccordement de branchement (u) ». Les deux sont légitimes ; le
  seul risque est de lire un compte de l'un pour l'autre ;
- **un motif mort dans le classifieur** : `taxonomie_constats.py` porte pour ce constat le motif
  `["ouvrage", "spectifique"]` — avec un *T* de trop. Le mot normalisé de la question de T10 est
  « ouvrage **specifique** … », donc ce motif ne peut jamais correspondre. Sans conséquence, le
  motif correct existant juste au-dessus — mais c'est du code mort dans un classifieur, et ça se
  corrige en une frappe.

#### Ce que « rectiligne » ne prouve pas

Un verdict « rectiligne » dit que le tracé est droit **tel qu'il est dessiné**. Un plan de
récolement approximatif, un tracé saisi en deux points entre deux ouvrages distants, ou une portion
non relevée rendront « rectiligne » un branchement qui ne l'est pas sur le terrain. Et un tracé de
moins de trois points n'a **aucun** sommet intérieur : il est droit par *construction*, pas par
relevé — le mode rend alors « non contrôlable » plutôt que de prendre la pauvreté du dessin pour
une conformité.

Et ce passage ne dessine rien, **vingt-sixième** de suite, mais la raison lui est propre : il y
aurait de quoi dessiner — les sommets qui dévient — mais `Direction` les **annote déjà**, un par
un, et les annoter une seconde fois ferait deux mentions pour un même sommet. Surtout, le verdict
de rectilinéarité porte sur un **parcours**, pas sur un sommet : il n'a pas d'endroit où se poser.

### `EQUipement` : une question de position, et la précondition que j'avais manquée

```
COTATION EQUipement
  Q011 EST UNE QUESTION DE POSITION, PAS DE NATURE. [...]
  EU non raccordees (assainissement autonome) ? [Oui/Non] <Non>: Non
  ✓ 1 regard(s) de limite sur 9 ouvrage(s) : Brchmt · 3 ouvrage(s) en aval
    1 l'egout, ou une fin de parcours : Egout (attendu)
    2 un regard de visite : R9, R10 (A SOUMETTRE)
  Q011 : des ouvrages A SOUMETTRE a l'article du territoire
```

#### Q011 porte sur la position, pas sur la nature

« Équipement privatif sur le branchement particulier ? » (Q011, **Art. 4.1 — interdiction
d'équipement privé en partie publique**) ne demande pas ce qu'est un équipement. Le référentiel
les nomme **ailleurs**, chacun avec sa propre question et son propre article, dans d'**autres
sections** du questionnaire :

| Équipement | Question | Article | Section |
|---|---|---|---|
| relevage des EU | Q022 | Art. 33 | II |
| séparateur à graisses | Q028 | Art. 21.1 | III |
| séparateur à hydrocarbures | Q029 / Q030 | Art. 21.2 | III |
| clapet anti-retour | — | — | tarifé 220 € au bloc fourniture de `prix_base.md` |

Aucun n'est illicite **en soi** : ils le deviennent par leur **position**. Or la position est
précisément ce qu'un plan sait — le regard de limite marque la frontière de responsabilité, en
amont le privé, en aval le domaine public.

#### Ce mode termine ce que `LIMite` avait refusé de faire

[`LIMite`](#limite--la-limite-nest-pas-dessinée-le-regard-oui) calcule déjà l'aval du regard et
refuse explicitement d'en tirer un verdict, en ces termes : « **ce passage LOCALISE, le règlement
QUALIFIE** […] ce qui est en aval est **NOMMÉ, pour être soumis au règlement** ».

Ce mode fait le pas suivant, et **pas un de plus** : il **classe par famille** ce que `LIMite` ne
faisait que lister, en déléguant chaque reconnaissance à celui qui la porte déjà — l'égout à
`BranchementRectiligneRules`, la boîte à `LimiteProprieteRules`, le té et le siphon de parcours à
`TeVisiteRules`, le siphon de sol et la grille à `SiphonSolRules`, le caniveau à `CaniveauRules`.
L'ordre des tests compte et il est justifié : l'égout **avant** la boîte, parce qu'un repère de fin
de parcours n'est pas un ouvrage ; la boîte **avant** le regard de visite, parce qu'une boîte *est*
aussi un regard. Le banc le vérifie dans les deux sens.

Deux familles seulement sont **attendues** en aval : l'égout, et une **autre boîte** — le cas du
séparatif, où `regles_conception.md` §7 prescrit « deux antennes jusqu'aux regards de branchement
**distincts** ». Tout le reste est **à soumettre**.

Et le verdict le plus grave que ce mode produise est précisément « **à soumettre** ». Il ne déclare
**aucune** non-conformité, parce que seul le **titre** de l'article 4.1 est dans les sources, pas
son texte.

#### Quatre préconditions dans une seule section, et Q011 est de la plus large

Le relevé complet de la section I de `questions_canoniques.md` en donne **quatre** :

| Précondition | Questions |
|---|---|
| **aucune** — toujours active | **Q011**, Q012, Q013 |
| `Q001=Oui` — réseau **séparatif** | Q009, Q010 (les diamètres) |
| `Q004=Oui` — branchement **ouvert** | Q006, Q015 à Q019 (la famille du RLP) |
| `Q005=Oui` — branchement **fermé** | Q014 (le rectiligne) |

Q011 n'a **pas de parent** : elle est posée quel que soit le type de branchement, et sa seule
exclusivité est Q008 — l'assainissement autonome, où il n'y a pas de branchement sur quoi poser
quoi que ce soit. Le banc le prouve en confrontant les **quatre** types à `FamilleRlpActive` et à
`QuestionActive` du rectiligne : le canalisé, par exemple, n'active ni le RLP ni le rectiligne,
mais laisse Q011 active.

#### Et ce relevé a trouvé une précondition manquante dans le code

**Q009 et Q010 ont pour parent `Q001=Oui`** — réseau **séparatif**. Elles ne sont donc pas posées
en unitaire, et c'est cohérent : une seule conduite y porte les deux natures, et un « diamètre
EU » distinct d'un « diamètre EP » n'y a pas de sens.

Or [`BPE`](#bpe--le-regard-de-branchement-et-une-correction) citait ces deux questions comme
l'autorité de ses minima — « ⚠ R3 EU Ø110 < 160 mm **(Q009, Art. 4.1)** » — **tout en les
appliquant quel que soit le réseau**, alors qu'il **demande déjà** le type. En unitaire, le corpus
ne fixe **aucun** minimum de diamètre de branchement, et annoncer un écart y revenait à appliquer
un seuil qu'il n'établit pas.

C'est corrigé : `RegardBranchementRules.DiametresActifs` porte la précondition, et en unitaire le
passage **dit pourquoi il ne juge rien** au lieu d'annoncer un écart. Les minima eux-mêmes n'ont
pas bougé — la correction porte sur la précondition, pas sur les valeurs, et le banc le vérifie.

#### T1 seule, pour la troisième fois

Des **trois** questions sans parent de T1, les onze autres territoires en gardent **deux** — Q012,
la modification de la partie publique, et Q013, les défauts — et laissent tomber celle de
l'**équipement**. Q011 est donc la **troisième** question propre à T1 de cette série, après
[Q019](#materialisation--le-calque-que-je-croyais-absent) (matérialisation) et
[Q014](#rectiligne--le-premier-qui-se-mesure-et-deux-autorités-pour-deux-objets) (rectiligne). T1
pose **sept** questions dans ce constat là où onze en posent **deux**.

Une exception se prépare : le brouillon T3 de `maj_classeur_T3_T5.md` mappe **Q011 et Q013
ensemble** sur `ART. 17 GPSO — Surveillance, entretien, réparations, renouvellement`. T3 la
poserait donc une fois l'onglet validé — **seconde conséquence** de ce brouillon, après celle que
[`BOIte`](#boite--sept-noms-pour-un-ouvrage-et-le-code-nen-connaissait-quun) avait relevée.

#### Ce que « rien en aval » ne prouve pas

Un plan s'arrête très souvent à la limite de propriété : le branchement jusqu'à l'égout n'est
simplement pas dessiné. Une absence d'aval **lu** n'est donc pas une absence d'équipement, et le
mode le dit dans ce verdict même.

Et ce passage ne dessine rien, **vingt-septième** de suite : ne produisant aucun verdict de
conformité, il n'a rien à annoter — une annotation sur un plan se lit comme un constat, et ce
serait qualifier ce que seul l'article du territoire qualifie.

> **Au passage**, un accent préexistant retiré d'une chaîne produite de
> `RegardBranchementRules` (« fermé » → « ferme ») : la règle maison veut les textes de console
> sans accent, et celui-là avait échappé aux balayages précédents.

### `MODification` : huit types, et le plus suspect est le défaut

```
COTATION MODification
  Q012 PORTE SUR UN EVENEMENT ET SUR UNE AUTORISATION, ET UN PLAN EST UN
  INSTANTANE. [...]
    HUIT TYPES DE RACCORDEMENT, ET LE PLUS SUSPECT EST LE DEFAUT DE L'APP.
  ✓ 3 branchement(s) lu(s) sur 42 annotation(s) · 1 REPRISE(S) DELIBEREE(S)
    : 3a · 1 piquage(s) direct(s) : 2a
    1 raccordement par selle (plaquette) : 3a (CANDIDAT FORT)
    1 raccordement par piquage direct : 2a (candidat faible)
    1 raccordement par culotte : 1a
  Q012 : des reprises DELIBEREES -- trace FORTE, a soumettre
```

#### Un événement, et le plan est un instantané

Q012 — « Modification de la partie publique du branchement sans accord ? », défaut **Non**,
**sans parent**, exclusivité **Q008**, **Art. 4.1 / Art. 10** — demande deux choses qu'un dessin
ne porte pas : ce qui a **été fait**, et si ce l'a été **avec accord**. La première est historique,
la seconde administrative. Ce mode ne prétend donc pas répondre à Q012, et c'est la première chose
qu'il dit.

Ce qu'il fait est plus étroit et vérifiable : relire les étiquettes de branchement que la commande
`BRANCHEMENT` pose sur `A700-OBSERVATIONS`, et les classer par **type de raccordement**.

#### Huit types, et c'est le banc qui l'a montré

J'avais écrit le mode sur **trois** types — les trois qui ont une constante nommée, piquage et les
deux culottes. Le banc a refusé : `BranchementRules.TypesRaccordement` en porte **huit**, dans
l'ordre de `BRANCH_TYPES` de l'app.

| Groupe — **lecture, pas donnée** | Types |
|---|---|
| **pièce moulée**, posée *avec* la conduite et tarifée par diamètre au bordereau | culotte, culotte double |
| **reprise**, faite dans une conduite *déjà posée* | piquage direct, clips, carottage avec joint, carottage avec tulipe scellée, selle (plaquette) |
| **par ouvrage** | regard non visitable |

Le groupement est **une lecture**, et c'est dit comme tel : le référentiel donne les huit noms et
**aucun** classement. Ce qui l'autorise est le sens des mots — on **carotte**, on **pique**, on
**bride** une conduite *existante*, là où une culotte se pose *avec* la conduite. Et c'est
précisément ce que « modifier » veut dire.

#### Et le plus suspect est le défaut de l'app

`BranchementRules.TypePiquage` est **`BRANCH_TYPES[0]`** : « raccordement par piquage direct » est
le **choix par défaut** de l'app. Une étiquette qui le porte peut donc n'avoir **jamais été relue**
par l'opérateur. C'est ce qui renverse la lecture naïve — « piquage = preuve » — et donne les
**trois** niveaux du verdict :

- **trace forte** — clips, les deux carottages, selle : personne ne les choisit par inadvertance ;
- **trace faible** — le piquage direct seul : une reprise, mais c'est le défaut ; à vérifier au
  rapport d'ITV avant d'en tirer quoi que ce soit ;
- **aucune trace** — les culottes, le regard non visitable, ou un type illisible.

Et aucun niveau n'est une non-conformité : même la trace forte peut être **autorisée**, et peut se
trouver en partie **privée**, où l'article 4.1 ne s'applique pas.

#### Q012 est la charnière entre deux articles

Les trois questions **sans parent** de la section I se partagent deux articles, et Q012 est la
seule à porter les deux :

| Question | Article(s) |
|---|---|
| Q011 — équipement privatif | **Art. 4.1** |
| **Q012 — modification de la partie publique** | **Art. 4.1 ET Art. 10** |
| Q013 — défauts sur le branchement | **Art. 10** |

Art. 4.1 interdit l'équipement privé en partie publique ; Art. 10 régit l'entretien de cette même
partie publique. Modifier sans accord relève des deux : ce qu'on y ajoute, et qui en répond ensuite.

#### Et pour une fois, la majorité la pose

Après **trois** questions propres à T1 — Q019, Q014, Q011 —, celle-ci est posée par **onze** des
treize territoires de l'index, **mot pour mot** : T2, T4, T5, T6, T7, T8, T9, T11, T12, CPS, VGP.
C'est l'une des deux que les onze **gardent** quand ils laissent tomber celle de l'équipement. Onze
+ T1 + T10 font bien les treize, et le banc le vérifie.

#### Deux sources, deux libellés, deux différences dans un seul

| Source | Libellé |
|---|---|
| `questions_canoniques.md` | « Modification **de** la partie publique du branchement sans **accord** ? » |
| `constat_article_index.json` (les onze) | « Modification **sur** la partie publique du branchement sans **autorisation** ? » |
| T10 | « Modification **à effecteur** sur le branchement ? » |

La préposition change, et le mot de l'acte aussi. Les deux sont relevés, aucun n'est préféré en
silence — même discipline que pour les quatre mots de la boîte de branchement. Et la coquille de
T10 — « à effecteur » pour « à effectuer » — est reproduite **telle quelle** : un relevé ne corrige
pas sa source.

#### Le brouillon T3, troisième conséquence et la plus précise

`maj_classeur_T3_T5.md` dit de Q012 qu'elle « a R/S renseignés (**ARTICLE 18**) mais **G laissé
« à compléter »** (corps de l'article non recopié verbatim) ». Son article est donc **identifié** —
`ARTICLE 18 — Conditions de suppression ou de modification` — et son **texte** ne l'est pas.

Elle est l'une des **trois** cellules G à compléter de l'onglet, et la **seule** des trois à avoir
déjà son numéro d'article : les deux autres, Q007 et Q023, n'ont aucun équivalent GPSO. Mieux, la
liste des choses à faire par un humain la nomme explicitement — « **trancher Q007/Q023/Q012** ».
Troisième fois que ce brouillon pèse sur un contrôle, après
[`BOIte`](#boite--sept-noms-pour-un-ouvrage-et-le-code-nen-connaissait-quun) et
[`EQUipement`](#equipement--une-question-de-position-et-la-précondition-que-javais-manquée), et la
première où il **nomme la question en attente**.

#### Modifier et supprimer sont un seul article

C'est le brouillon T3 qui le montre : son article pour Q012 s'intitule « Conditions de
**suppression ou de modification** ». Et T10, qui pose son propre libellé de modification, pose
aussi dans la même liste « Suppression d'un branchement ? ».

Conséquence pour la lecture d'un plan : un branchement **supprimé** ne laisse rien — ni bloc, ni
annotation, ni repère — donc le dessin est **aveugle à la moitié de l'article**. Ce mode ne lit que
les raccordements présents, et son verdict « aucune trace » le dit.

Et ce passage ne dessine rien, **vingt-huitième** de suite : les annotations de branchement
existent **déjà** sur le calque des observations — c'est `BRANCHEMENT` qui les pose — et ce mode ne
fait que les **relire**. Y ajouter une mention serait doubler ce qui est écrit, et surtout ce serait
poser sur le plan un constat de modification non autorisée : la chose même que ce passage refuse de
conclure.

### `DEFauts` : la frontière décide si un désordre est chiffrable

```
COTATION DEFauts
  LA FRONTIERE DECIDE SI UN DESORDRE EST CHIFFRABLE, ET C'EST LA LE FOND
  DE Q013. [...]
    ONZE DES TREIZE DESORDRES SE LOCALISENT, UN NE PEUT PAS. [...]
  ✓ 3 desordre(s) du catalogue sur 5 ligne(s), dans 2 annotation(s)
    · dont 1 ABSENCE(S) de regard de limite -- la frontiere elle-meme
    2 desordre sur un parcours [...] (situable, si la limite etait appariee)
    1 absence d'ouvrage -- aucun metrage (non situable)
  Q013 : des desordres LUS, mais NON SITUES par rapport a la limite
```

#### Ce que l'article 10 décide vraiment

Q013 — « Défauts sur le branchement ? », défaut **Non**, **sans parent**, exclusivité
**Q008**, **Art. 10 — entretien partie publique** — ferme la chaîne des trois questions sans
parent : Q011 tient l'article 4.1, [`Q012`](#modification--huit-types-et-le-plus-suspect-est-le-défaut)
les deux, Q013 l'article 10 seul.

Et l'article 10 ne parle pas du désordre : il parle de **qui entretient**. D'où la conséquence
pratique, et c'est elle qui compte — **la même annotation « fissures » est une ligne de devis d'un
côté de la limite, et un signalement au service de l'autre.**

Le tableau des déclencheurs de `comprehension_devis_travaux.md` le confirme à l'envers : il porte
**neuf** lignes « élément du plan → poste du devis », et **aucune** n'est une réparation en partie
publique. Il chiffre le réseau **privatif**, et la **création** du regard de limite — qui est, elle,
du propriétaire. C'est le même constat que
[`RECTiligne`](#rectiligne--le-premier-qui-se-mesure-et-deux-autorités-pour-deux-objets) avait fait
sur l'absence de poste, vu cette fois **depuis le devis** plutôt que depuis le règlement.

#### Onze des treize désordres se localisent, un ne peut pas

Le vocabulaire contrôlé tient **treize** désordres, déjà au dépôt dans `DefautRules.Catalogue` —
une seule liste, que `ItvRules` lit déjà. Mais ils ne sont pas de même nature :

| Portée | Combien | Lesquels |
|---|---|---|
| **sur un parcours** — un métrage, donc une position | **onze** | fissures, casse, dépôt dur incrusté, rétention d'effluents, flache, corrosion, corrosion perforante, ovalisation, radicelles, racines, emboîtement incomplet |
| **liée à un ouvrage nommé** | **un** | té de visite fuyard |
| **absence non localisable** | **un** | absence de regard de limite de propriété |

Et le treizième est le plus intéressant : **l'absence de regard de limite de propriété n'a pas de
position, et c'est elle qui définit la frontière** par laquelle les onze autres deviendraient
situables. Quand elle est vraie, il n'y a plus de côté privé ni de côté public à distinguer — et la
question de savoir qui répare **perd son point d'appui**.

#### Pourquoi ce mode ne situe pas

Une annotation de `DEFAUT` est posée à un **métrage** sur un tronçon, et son texte ne **nomme pas**
ce tronçon. Les apparier demanderait une tolérance de proximité que le corpus ne donne pas — la
même qui manquait pour les pièces de pied. Le mode lit, classe par portée et par sévérité, et dit
que le côté de la limite reste **non déterminable**, plutôt que de le deviner.

Et il ne **remplace pas** la commande `DEFAUT`, qui pose les annotations : il les **relit**, comme
[`MODification`](#modification--huit-types-et-le-plus-suspect-est-le-défaut) relit celles de
`BRANCHEMENT`. Toute la lecture est déléguée à `ItvRules` — découpage des lignes `\P`, retrait de la
sévérité, appartenance au vocabulaire, familles — et rien n'en est réécrit. Il écarte au passage les
libellés de branchement, qui sont sur le **même** calque et ne sont pas des désordres.

#### Et un constat qui porte sur toute cette série : les clés `Qxxx` ne sont pas portables

C'est le relevé du T5 qui l'a fait surgir. `taxonomie_constats.py` l'écrit dans son en-tête :

> « les clés Qxxx ne sont **PAS alignées** entre territoires. On regroupe donc les questions par
> THÈME/CONSTAT en s'appuyant sur le **texte** de la question »

Et `maj_classeur_T3_T5.md` le montre. L'onglet **T5**, qui **existait déjà** avec 36 questions, a
ses propres clés :

| Clé T5 | Ce qu'elle désigne en T5 | Ce qu'elle désigne dans le modèle T1 |
|---|---|---|
| Q008 | **nombre** de branchements | EU non raccordées (assainissement autonome) |
| Q014 | dispositif **anti-retour** | branchement non rectiligne |
| Q018 / Q019 | contrebas, relevage | absences de dispositif et de matérialisation |

Tandis que l'onglet **T3**, lui, est « intégralement repris de T1 (**clés Qxxx**, sections,
libellés, réponses par défaut, **parents J/K/L**, **exclusivités M**) — recopiés verbatim ».

**Conséquence, et elle vaut rétroactivement pour les six modes précédents :** chaque fois qu'ils
citent un numéro — Q011, Q012, Q013, Q014, Q019 —, c'est celui du **modèle canonique T1**, qui vaut
aussi pour **T3** et pour personne d'autre à coup sûr. Ce qui identifie une question d'un territoire
à l'autre est son **texte**, et c'est précisément pourquoi le classifieur de la maison travaille par
mots-clés et non par clé.

**`MODification` est corrigé en conséquence** : il disait que onze territoires « posent Q012 mot
pour mot ». Ce qu'ils partagent est **le texte**, pas la clé — et T5 comme T12, tous deux dans ces
onze, ont leurs propres numérotations.

Et ce passage ne dessine rien, **vingt-neuvième** de suite, pour la même raison que `MODification` :
les annotations existent **déjà**, posées par `DEFAUT`, et le seul résultat qu'il produise est un
**classement** — qui se lit en console, pas sur un plan.

### `ETUde` : une question que le modèle T1 ne contient pas

```
COTATION ETUde
  UNE QUESTION SUR LE PERIMETRE, PAS SUR UN OUVRAGE. [...]
    SEPT MOTS, TROIS ORTHOGRAPHES. [...]
    ET LE LIBELLE DE T10 PORTE UN CARACTERE QUE LE GABARIT NE SAIT PAS RENDRE.
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T10
  ✓ 1 boite(s) · 1 repere(s) d'egout · 1 canalisation(s) vers l'egout, sur
    9 ouvrage(s) · le DESSIN va jusqu'a l'egout · T10 pose la question,
    « Etude jusqu'au branchement ? » ecrit sans accent et avec
    l'apostrophe COURBE U+2019 (ARTICLE 9.1)
```

#### Une question sur le périmètre, pas sur un ouvrage

« Étude jusqu'au branchement ? » ne porte sur aucun ouvrage : elle demande si l'investigation
**est allée jusque-là**. C'est la première question de cette série qui interroge **l'étude
elle-même** — et la première qui **n'existe pas dans le modèle canonique T1**. À sa place, T1 pose
« Branchement non accessible en tout temps ? ».

C'est la démonstration de ce que [`DEFauts`](#defauts--la-frontière-décide-si-un-désordre-est-chiffrable)
venait d'établir : les territoires ont leurs propres questions, et **le modèle T1 n'est pas leur
somme**. Trois territoires la posent, et aucun des trois n'est T1 — trois plus les dix autres font
bien les treize de l'index, et le banc le vérifie.

#### Sept mots, trois orthographes

| Territoire | Libellé, verbatim | Article |
|---|---|---|
| **T2** | `Etude jusqu'au branchement ?` — sans accent, apostrophe droite | ARTICLE 21 |
| **T10** | `Etude jusqu’au branchement ?` — sans accent, apostrophe **courbe U+2019** | ARTICLE 9.1 |
| **VGP** | `Étude jusqu'au branchement ?` — **É accentué**, apostrophe droite | ARTICLE 9 |

Le banc prouve les deux choses à la fois : les trois libellés **diffèrent** caractère pour
caractère, et ils **disent la même chose** une fois normalisés (minuscules, accents dépliés,
apostrophe courbe ramenée à la droite). C'est la **quatrième** divergence d'orthographe relevée dans
la série — après les quatre mots de la boîte, les deux longueurs du dispositif et les deux libellés
de la modification — et la plus nette, parce qu'ici **rien ne change que l'orthographe**.

#### Et le libellé de T10 porte un caractère que le gabarit ne sait pas rendre

Son apostrophe est l'**apostrophe courbe U+2019**, pas la droite : elle est **au-dessus du plafond
U+00FF** que tout le dépôt respecte et que le banc vérifie sur chaque texte produit. Deux mauvaises
issues se présentaient :

- l'imprimer tel quel, et **violer la règle** ;
- le réécrire avec une apostrophe droite, et **falsifier un relevé**.

Aucune n'est prise. Le libellé est gardé **verbatim dans la donnée** — là où le banc confronte les
trois — et **décrit** dans le texte produit : « sans accent et avec l'apostrophe courbe U+2019 ».
Ce qui dit mieux ce qui diffère que le caractère lui-même. Le banc vérifie que **aucun** texte
produit ne porte ces deux caractères, et le champ porte une note pour qu'on ne les « corrige » pas.

C'est le même plafond qui avait imposé `dH` au lieu de `ΔH` et le tiret ASCII au lieu du vrai signe
moins. La différence est qu'ici le caractère vient du **référentiel**, non de l'app.

#### Quatre autorités, et la réponse n'est pas dans le plan

| Où | Quoi | Source |
|---|---|---|
| **section I** — Objet de la demande | l'étendue **commandée** de l'ITV | le **devis**, poste 2.2 |
| **section II** — Positionnement | le parcours et le **branchement à l'égout** | rédaction + connaissance du site |
| **section V** — Conclusions | **interdit** d'y décrire le parcours ou l'arrivée à l'égout | `conclusions_style.md` |
| **le plan** | jusqu'où le **dessin** va | ce mode, et rien de plus |

Les deux interdits de style sont textuels, et ils visent précisément cette question :

> « **Ne décris pas le parcours** ni où le réseau commence dans les conclusions (ça va en
> II. Positionnement) : pas de […] « jusqu'au branchement à l'égout sous la rue… » »

> « **Pas de phrase** « L'inspection s'est poursuivie jusqu'à l'arrivée à l'égout, confirmant le
> raccordement… » »

Ce n'est donc **pas** interdit de le dire : c'est interdit de le dire **là**. La réponse va en
section II, où `sections_rapport_sources.md` place « le parcours du réseau, le branchement à
l'égout » ; et l'étendue commandée vient du devis, par la section I.

#### Et le dessin n'est pas l'étude

Le mode lit jusqu'où le **trait** va, en réutilisant deux reconnaisseurs déjà écrits —
`LimiteProprieteRules.EstLimite` pour la boîte,
[`BranchementRectiligneRules.EstEgout`](#rectiligne--le-premier-qui-se-mesure-et-deux-autorités-pour-deux-objets)
pour l'égout. Trois états, et chacun porte sa réserve :

- **jusqu'à l'égout** — mais un plan peut porter l'égout parce que le fond cadastral le donne, ou
  parce que le rédacteur l'a ajouté, sans que la caméra y soit allée ;
- **jusqu'à la limite** — le cas **le plus courant**, et il ne répond pas : un plan s'arrête souvent
  à la limite parce que c'est là que s'arrête la responsabilité du propriétaire, non parce que
  l'étude s'y serait arrêtée ;
- **en deçà** — et [`LIMite`](#limite--la-limite-nest-pas-dessinée-le-regard-oui) a déjà dit que
  l'absence de boîte **au plan** n'est pas une absence de boîte sur le terrain.

Le verdict porte sur le **trait**, la question porte sur l'**intervention**. L'écart est **nommé,
pas comblé** : le combler demanderait de savoir ce qui a été commandé, et ça n'est pas sur le plan.

Et ce passage ne dessine rien, **trentième** de suite, pour une raison qui lui est propre : il
mesure le **bord** du dessin, il serait absurde qu'il le déplace — et on n'annote pas une étendue
d'intervention sur un plan d'ouvrages.

### Le pseudo-séparatif : une valeur qu'on ne pouvait pas saisir

Le relevé des **33 constats types** de `constat_article_index.json` a livré autre chose qu'un
inventaire : un défaut. Le constat `systeme_reseau` montre que **T2** pose **trois** questions
exclusives sous un seul article — `ARTICLE 5.1`, titré « SYSTÈME SÉPARATIF », chapitre
« DISPOSITIONS GENERALES » :

| Question | Clé canonique |
|---|---|
| Réseau séparatif ? | `Q001` |
| Réseau unitaire ? | `Q002` |
| **Réseau pseudo-séparatif ?** | **aucune** |

Les douze autres territoires n'en posent que deux. L'énumération `ReseauPublic` n'avait que
`Inconnu`, `Unitaire`, `Separatif` — et le mot-clé de la troisième valeur **n'existait pas** :
`MotCle` rendait `null` hors des deux connues, donc l'invite affichait
`[Unitaire/Separatif]` et `ReseauDepuisMotCle` ne pouvait **jamais** produire la valeur. Sur un
plan T2 en pseudo-séparatif, l'opérateur avait deux issues : **mal déclarer** le réseau, ou le
laisser non renseigné.

> **Je me suis trompé en annonçant ce défaut.** J'avais dit que la valeur « tombait dans la branche
> unitaire — un ouvrage attendu au lieu de deux ». C'est faux : `QuantiteAttendue` rend `0` par son
> `default`, et `JugerQuantite` en fait un `NonDeterminee`. Le compte n'était donc **pas** mal jugé.
> Le défaut est plus étroit et porte ailleurs : la valeur était **inatteignable**, et le texte qui
> expliquait le silence donnait une **raison fausse**.

#### Les deux zéros qui ne disaient pas la même chose

`ExplicationQuantite` expliquait **tout** compte non jugé par une seule phrase : « Le type du reseau
PUBLIC n'est pas sur le plan ». Vraie du réseau non renseigné, **fausse** du pseudo-séparatif, où le
type est parfaitement su — c'est le **corpus** qui se tait. Les deux cas rendent `0`, et c'est
maintenant `PourquoiPasDAttendu` qui les sépare, chacun avec sa raison.

#### Ce qui n'a pas été inventé

Le corpus définit le pseudo-séparatif en **un seul endroit**, `vocabulaire_controle_arod.json`,
entrée n° 3, territoires `["T2"]` :

> « pseudo-séparatif : eaux usées et eaux pluviales **issues de la voiries** mélangées »

La faute de frappe est celle de la source ; la constante écrit « de la voirie », seule retouche, le
sens intact. Le mélange y est le fait de la **voirie**, du côté **public** — et le corpus n'en tire
**aucune** conséquence pour le branchement privatif. `regles_conception.md` §7 ne chiffre l'attendu
que pour deux types de réseau, `conclusions_style.md` n'écrit la portée de séparativité que pour
ces deux-là, et `questions_canoniques.md` donne à Q009 et Q010 le parent `Q001=Oui`, que le
pseudo-séparatif ne satisfait pas davantage que l'unitaire. Donc :

- **aucun attendu** de regards — et le banc le prouve par les deux cas qui auraient trahi une
  recopie : **un** regard n'est pas déclaré conforme comme il le serait en unitaire, **deux** ne
  le sont pas non plus comme en séparatif. Les deux rendent `NonDeterminee` ;
- **aucun minimum de diamètre**, avec une raison qui lui est propre — le pseudo-séparatif n'est pas
  `Q001`, et **aucune clé `Qxxx` ne lui est attribuée** ;
- **aucune portée de séparativité**, ce qui fait retomber le constat de mélange sur son plancher —
  « au moins jusqu'au regard de limite de propriété » — qui vaut dans tous les cas de figure.

L'absence, elle, reste constatée : zéro regard rend `Absent`, parce que Q017 et Q018 portent sur
l'**absence** de l'ouvrage et ne dépendent d'aucun compte attendu.

Ce qui reste ouvert est dit en clair dans le texte produit : **combien de regards sont attendus en
pseudo-séparatif est à trancher au règlement de T2.** Trente-sept vérifications nouvelles au banc,
dont celle qui relit l'énumération : elle porte désormais **quatre** valeurs.

### `CONtrebas` : une question, six intitules d'article

```
COTATION CONtrebas
  UNE SEULE QUESTION, 6 INTITULES D'ARTICLE. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T8
  T8 pose la question sous ARTICLE 40.4 (« INSTALLATION EN CONTREBAS DE LA
    VOIRIE », chapitre « VII - BRANCHEMENTS ») et la mesure par rapport a
    la voirie -- ce qui n'est pas la meme mesure
  T8 ET T9 NE POSENT PAS LA MEME QUESTION QUE LES ONZE AUTRES. [...]
  R1 contre Egout : denivelee 0.70 m -- EN CONTREBAS (T8, ARTICLE 40.4)
    Le point prive le plus profond est R1 : s'il s'ecoule, tous s'ecoulent.
```

C'est le constat `eu_contrebas_egout`, clé canonique **Q039**, et le premier de la série que
**les treize territoires** posent sans exception. C'est aussi le plus dispersé de tout
l'index.

#### Six intitulés pour une question

La même question est rangée sous six titres d'article différents :

| Intitulé de l'article | Territoires |
|---|---|
| OBLIGATION DE RACCORDEMENT | T1, T10, T11, T12, CPS |
| MODALITÉS PARTICULIÈRES DE RÉALISATION | T4, T5 |
| RACCORDEMENT NON GRAVITAIRE | T6, T7 |
| INSTALLATION EN CONTREBAS DE LA VOIRIE | T8, T9 |
| EU EN CONTREBAS DE L'ÉGOUT | T2 |
| STATION DE REFOULEMENT | VGP |

Le groupe le plus nombreux en compte **cinq sur treize** : il ne fait même pas la majorité, et
le banc le vérifie. Le chapitre varie autant — les eaux usées domestiques chez les uns, les
**branchements** chez d'autres, les **installations sanitaires privées** chez T7 et VGP. Et
T2 cite **deux articles** pour cette seule question, « ARTICLE 8 / ARTICLE 38 » : le seul
territoire de tout l'index à le faire. Le numéro d'article ne se devine donc jamais ; l'invite
le demande.

#### Deux territoires ne mesurent pas la même chose

Quatre libellés pour treize territoires, et **trois** points de référence :

- « en contrebas de **l'égout** » — neuf territoires (« contre bas » en deux mots chez T1 et T10) ;
- « en contrebas du **collecteur** » — CPS et VGP ;
- « en contrebas de la **voirie** » — T8 et T9.

Les deux premiers nomment la conduite publique, et je les traite comme une seule mesure —
en notant que le lexique contrôlé n'a **aucune** entrée « collecteur » : l'équivalence est ma
lecture, pas un fait du référentiel, et elle est écrite dans le code pour être discutable.

La voirie, elle, n'est pas une conduite : c'est le **sol**. Prise au mot, la question se
répondrait « oui » sur tout plan, puisque tout fil d'eau enterré est sous la chaussée — un
contrôle vide. Et leurs deux articles le confirment : `ARTICLE 40.4` et `ARTICLE 44.4` sont
tous deux titrés « INSTALLATION EN CONTREBAS DE LA VOIRIE ». Ce n'est donc pas le fil d'eau
qu'ils mesurent, c'est le niveau de l'**installation** — ce que le constat voisin
`anti_refoulement_contrebas` écrit en clair : « Absence de dispositif anti-reflux alors que le
fil d'eau est inférieur au niveau de la chaussée ? ». Le mode juge donc T8 et T9 par
l'**étage**, en déléguant la lecture du niveau à `EtageRules.NiveauDepuisNom`, qui connaît
déjà `SS`, `SSOL`, `sous-sol` et `R-n`.

#### Ce que le plan mesure, et ce qu'il suppose

La comparaison est une **différence de profondeurs**, pas d'altitudes. Le gabarit écrit le fil
d'eau en profondeur sous le terrain (`R1 80x80 Fe : 1.90`) et ne porte **aucun modèle de
terrain** : les seize calques n'ont ni courbes de niveau ni altimétrie, et
`methodes_conversion_plans.md` dit lui-même que la convention de fond lidar « n'est pas
normalisée côté AROD ». La seule altitude absolue du dessin est celle des **étages**, posée
par `ETAGE`, et elle ne porte pas sur l'égout.

Donc la comparaison ne vaut qu'à terrain naturel **égal aux deux points**. Sur une parcelle
plate c'est le cas usuel, mais le plan ne le dit pas, et une différence de terrain de l'ordre
de la dénivelée lue renverserait le verdict. L'écart est **nommé, pas comblé** : le combler
demanderait un levé de terrain.

Le point comparé est le **plus profond du côté privé** : s'il s'écoule, tous s'écoulent. Une
profondeur plus grande est un fil d'eau plus bas, donc la dénivelée est positive quand l'EU est
en contrebas. La résolution retenue est **0,01 m** — ce n'est pas un seuil réglementaire, c'est
la précision de ce qui est écrit au plan : deux décimales.

#### Aucun seuil au corpus, et aucun prix au bordereau

Les six fichiers de `arod-prescriptions` ne contiennent pas le mot « contrebas ». Le DTU 60.11
ne traite pas l'enterré sous voirie, le Fascicule 70 ne traite pas le privatif, et ni l'un ni
l'autre ne fixe de hauteur à partir de laquelle un relevage devient dû. La question est
**binaire** au règlement.

Et la réponse n'est pas tarifable. La question appariée est **Q022** (« Présence d'un relevage
pour les EU ? »), sous le même article 33 — VGP titre même son article « STATION DE
REFOULEMENT ». Or le bordereau n'a que trois postes voisins, tous des **clapets
anti-refoulement**. Un clapet n'est pas un relevage : le premier empêche l'eau de remonter, le
second la fait monter. Le chiffrage d'un poste de relevage est donc hors bordereau, comme
l'était le prix de la grille avaloir — à trancher au classeur de prix.

Et ce passage ne dessine rien, **trente et unième** de suite : les deux profondeurs qu'il
compare sont déjà cotées par `COTATION Profondeurs`, et son seul résultat propre est une
**comparaison**, qui n'a pas de place sur un plan d'ouvrages.

### `ANTirefoulement` : cinq questions, et un seul territoire les pose toutes

```
COTATION ANTirefoulement
  ONZE TITRES SUR 13 DISENT LA MEME CHOSE, ET C'EST L'INVERSE DU CONTREBAS. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T1
  T1 pose la question sous ARTICLE 33 (« INSTALLATIONS SITUEES A UN NIVEAU
    INFERIEUR A CELUI DU RESEAU ») et y met 3 des 5 questions de la famille.
  T1 NE POSE PAS LA QUESTION DE SON PROPRE TITRE. [...]
  2 niveau(x) declare(s), dont 1 sous la voirie - 1 ouvrage(s) de sol -
    0 annotation(s) de fuite (T1, ARTICLE 33)
    absence de dispositif anti-refoulement sous la chaussee -- non posee par
      ce territoire [12/13 territoires]
    presence d'un relevage pour les EU (Q022) -- AUCUN SYMBOLE AU GABARIT --
      constat sur site [12/13 territoires]
```

Le constat `anti_refoulement_contrebas` n'est pas une question mais **cinq**, et les treize
territoires n'en prennent pas le même sous-ensemble :

| Famille | Clé | Territoires |
|---|---|---|
| Absence de dispositif anti-refoulement sous la chaussée | — | **12** — tous sauf **T1** |
| Présence d'un relevage pour les EU | `Q022` | **12** — tous sauf T10 |
| Siphon ou appareil sanitaire en sous-sol | `Q036` | **12** — tous sauf CPS |
| Joint, té ou regard non étanche | `Q037` | **12** — tous sauf CPS |
| Défaut d'étanchéité des canalisations intérieures | — | **2** — CPS et VGP |

Aucune famille n'est posée par les treize, et **un seul territoire pose les cinq : VGP**. Le
banc recompte tout cela depuis la table.

#### T1 ne pose pas la question de son propre titre

L'`ARTICLE 33` de T1 est titré « INSTALLATIONS SITUEES A UN NIVEAU INFERIEUR A CELUI DU
RESEAU » — le sujet même du dispositif anti-refoulement. Et T1 est le **seul des treize** à ne
pas demander si ce dispositif est là. Les douze autres le demandent, dix mot pour mot.

C'est la **deuxième fois**, après [`ETUde`](#etude--une-question-que-le-modèle-t1-ne-contient-pas),
que le modèle canonique n'est pas le sur-ensemble des territoires. Transposer depuis T1 seul
ferait manquer cette question à douze territoires sur treize.

#### La cinquième question est celle d'un constat vide

« Défaut d'étanchéité des canalisations intérieures ? » est posée par CPS et VGP. Or l'index
porte un constat `etancheite_canalisations_interieures` avec **zéro** territoire et **zéro**
question. Le constat n'est pas absent du corpus : il est **mal classé**, sa question étant
rangée ici. C'est le trou de classement que le relevé des 33 constats avait signalé, confirmé
sur pièce — à corriger côté référentiel, ce mode ne peut que le dire.

#### Onze titres convergent, à l'inverse du contrebas

Là où [`CONtrebas`](#contrebas--une-question-six-intitules-darticle) trouvait **six** intitulés
d'article pour une question, celui-ci n'a que **deux exceptions** : onze des treize titres
portent le mot « REFLUX » — « ÉTANCHÉITÉ ET PROTECTION CONTRE LE REFLUX », avec ou sans « DES
INSTALLATIONS » et « DES EAUX ». Les deux exceptions sont T1, dont le titre nomme le niveau
inférieur au réseau, et T5, dont l'`ART 2.5` est un générique « CARACTÉRISTIQUES TECHNIQUES ».
Quand les titres convergent, le numéro d'article reste le seul inconnu — et il va de `ART 2.5`
à `ARTICLE 56`.

#### Deux familles ne se lisent pas, et pour deux raisons différentes

Le **relevage** n'a aucun symbole au gabarit : ses quatorze blocs réutilisables sont des
regards, des tés, des siphons, un départ de chute, un dauphin EP, une colonne, un BPE, une
flèche, un marqueur de défaut, une échelle et un nord — pas un poste de relevage, pas un
clapet. Sa présence se constate **sur site**, et le dire au plan demanderait d'abord un
symbole, qui est une décision de charte, pas une invention de ce passage.

L'**étanchéité**, elle, n'est pas un objet mais un **résultat** : elle se prouve par un essai
— NF EN 1610, dont [`ESSais`](#essais--pas-de-protocole-mais-la-chaîne-du-prix-en-entier) dit
déjà que le protocole n'est pas aux sources. Un plan peut montrer qu'un ouvrage **fuit**, quand
l'annotation est posée ; il ne peut jamais montrer qu'il est étanche.

#### Trois lectures, aucune réécrite

Le déclencheur du dispositif se lit à l'**étage**, par `ContrebasEgoutRules.JugerParLEtage`,
qui délègue lui-même à `EtageRules.NiveauDepuisNom`. Les **ouvrages de sol** se reconnaissent
par `SiphonSolRules.EstOuvrageDeSol`, et la liste des douze territoires qui interrogent le
sous-sol est celle que [`SOL`](#sol--la-maison-nen-prescrit-rien-les-territoires-si) avait déjà écrite,
réemployée telle quelle — le banc vérifie que ce sont les **mêmes codes dans le même ordre**.
Les **fuites** se lisent par le mot-clé de `TeVisiteRules`, `TeFuyard`, celui-là même que
[`DEFauts`](#defauts--la-frontière-décide-si-un-désordre-est-chiffrable) emploie.

Et ce passage ne dessine rien, **trente-deuxième** de suite : on ne dessine pas ce dont on n'a
pas le symbole, et son seul résultat propre est un **tableau** de ce que le territoire demande
face à ce que le plan peut en dire.

### `NOMbre` : huit unités de compte, et deux seulement au plan

```
COTATION NOMbre
  HUIT UNITES POUR UNE QUESTION, ET DEUX SEULEMENT SE LISENT. [...]
  TROIS FORMES DE QUESTION, ET ELLES NE DEMANDENT PAS LA MEME CHOSE. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T8
  T8 pose la question sous ARTICLE 41 (« OBLIGATION DE POSE D'UN BRANCHEMENT
    PARTICULIER ») en 1 libelle(s), et compte par le type d'effluent :
    « Plus d'un branchement par type d'effluent ? »
    le type d'effluent -- LISIBLE AU PLAN
    forme : l'EXCES (plus d'un)
  1 branchement(s) EU - 1 EP - 0 de nature non lue -- un branchement par
    nature (T8, ARTICLE 41, par le type d'effluent)
  LA TENSION QUE COTATION BPE AVAIT SIGNALEE SE DISSOUT [...]
```

Le constat `nombre_branchements`, clé **Q038**. Les treize territoires le posent, en **dix**
libellés distincts, et le relevé donne trois résultats.

#### Huit unités, et six ne sont pas au plan

| Unité | Territoires | Au plan ? |
|---|---|---|
| le type d'effluent | T6, T8, T9, T11, T12, CPS | **oui** — la nature est dans le calque |
| le type de réseau | T4, VGP | **oui** — idem |
| la copropriété | T1, T2 | non — personne morale et règlement |
| l'immeuble | T2, T5 | non — le bâti n'est pas découpé |
| le pavillon | T2 | non — idem |
| l'unité foncière | T6, T7 | non — **ce n'est pas la parcelle dessinée** |
| le bâtiment | VGP | non — idem immeuble |
| la propriété | T9, T10 | non — le titre n'est pas au dessin |

Le point le plus net est l'**unité foncière**. Le calque `A002-CADASTRE` existe —
[`MATerialisation`](#materialisation--le-calque-que-je-croyais-absent) l'a établi — mais une
unité foncière est un **ensemble de parcelles contiguës d'un même propriétaire**, et le
propriétaire n'est pas une donnée du dessin. Le fond cadastral donne des contours, pas des
titres de propriété.

D'où la conduite du mode : il **demande le territoire avant de compter**. Huit territoires ont
au moins une unité lisible, **cinq n'en ont aucune** — T1, T2, T5, T7, T10 — et pour ceux-là le
compte s'affiche quand même, suivi de « le compte ci-dessus est EXACT, et il ne répond pas à la
question de ce territoire ».

#### Trois formes, et T2 seul en pose deux

Douze territoires cherchent l'**excès** (« plus d'un branchement par X ? »). **T2 est le seul à
chercher aussi le défaut** : « ou **moins** d'un branchement par immeuble ou pavillon ». Chez
les douze autres, un branchement manquant ne déclenche pas cette question.

Et T9 et T10 posent une **troisième** question — la division de propriété sans branchement
individuel. Celle-là est un **événement dans le temps**, pas un état au plan : un dessin montre
l'état du jour, jamais qu'une parcelle a été divisée. T10 est d'ailleurs le **seul** à ne poser
que celle-ci, sans jamais chercher l'excès.

#### La tension que `BPE` avait signalée se dissout

[`BPE`](#bpe--le-regard-de-branchement-et-une-correction) écrivait, à juste titre, que
`Q038` fait de « plus d'un branchement » une anomalie alors que `regles_conception.md` §7
**prescrit** deux antennes en séparatif — et qu'il ne tranchait pas.

Le relevé tranche. Le libellé canonique de `Q038` compte **par copropriété**, et c'est celui de
**T1** : sous cette unité, deux branchements sont bien une anomalie. Mais pour les **huit**
territoires qui comptent par type d'effluent ou de réseau, deux branchements — un EU, un EP —
sont exactement ce que §7 prescrit, et il n'y a **aucune** anomalie. Les deux autorités ne se
contredisaient pas : **elles ne comptaient pas la même chose**. Le banc le mesure sur les deux
territoires, en montrant que `(1 EU, 1 EP)` est `Conforme` sous T8 et `UniteHorsDuPlan` sous T1.

> **Et le banc m'a corrigé deux fois sur ce mode.** J'avais écrit « neuf libellés » : il y en a
> **dix**, parce que T9 pose **deux** questions et que je les avais fusionnées en une chaîne qui
> n'existe dans aucune source. Le modèle porte désormais une collection de libellés, et le
> témoin vérifie que la seconde question de T9 n'est pas, mot pour mot, celle de T10 — presque,
> pas tout à fait. J'avais aussi écrit « onze cherchent l'excès » : ils sont **douze**.

Et ce passage ne dessine rien, **trente-troisième** de suite : les boîtes qu'il compte sont déjà
cotées par `BPE`, et une unité de compte ne se dessine pas — six des huit ne sont même pas des
objets du plan.

### `CLAndestin` : des candidats, jamais un verdict

```
COTATION CLAndestin
  « CLANDESTIN » N'EST PAS UNE GEOMETRIE, ET AUCUN PLAN NE LE DIRA. [...]
  DEUX CONSTATS POUR UNE MEME ABSENCE, A DEUX ECHELLES. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: CPS
  CPS pose « Branchement clandestin ? » sous ARTICLE 9 (« LES BRANCHEMENTS
    CLANDESTINS »).
  2 raccordement(s) au reseau public - 1 boite(s) - 1 sans boite a l'amont
    -- CANDIDAT A VERIFIER AU DOSSIER -- raccordement sans boite (CPS, ARTICLE 9)
  LA BOITE EST L'INDICE, PAS LA PREUVE. [...]
```

Le constat `branchement_clandestin` est l'un des plus rares de l'index : **deux** territoires
sur treize. Et les deux lui consacrent un article dont le **titre porte le mot** — CPS
`ARTICLE 9`, « LES BRANCHEMENTS CLANDESTINS » au pluriel, VGP `ARTICLE 26`, « BRANCHEMENT
CLANDESTIN » au singulier. Les onze autres ne posent pas la question, ce qui ne veut pas dire
qu'ils l'autorisent : leur règlement la traite ailleurs, hors du questionnaire.

#### Le plan ne peut pas répondre, et il ne le fera jamais

« Clandestin » ne décrit pas une géométrie mais l'**absence d'une autorisation**. Un
branchement clandestin et un branchement régulier peuvent être, au trait près, **le même
dessin** : la différence est dans un dossier — une demande, un accord, une convention —, jamais
dans un plan.

Le mode ne rend donc **aucun** verdict de clandestinité. Le banc le vérifie d'une façon
inhabituelle : il passe sur les quatre noms de verdict et exige qu'**aucun ne contienne le
mot**.

#### Ce qu'il peut faire : désigner des candidats

Un branchement régulier passe par la **boîte de branchement** — c'est l'ouvrage de la limite, et
cinq modes en ont déjà écrit la reconnaissance. Un raccordement qui atteint le réseau public
**sans boîte à son amont** est donc un candidat : l'ouvrage obligatoire manque. Un compte de
raccordements supérieur au compte de boîtes l'est aussi.

Mais l'indice se retourne de deux façons, et le texte produit le dit : une boîte peut exister
sur le terrain sans être au dessin — [`LIMite`](#limite--la-limite-nest-pas-dessinée-le-regard-oui)
l'a établi dès le départ — et un branchement régulier peut avoir été autorisé sans que le plan
le montre. **Un candidat n'est pas une anomalie : c'est une ligne de vérification.**

#### Deux échelles d'une même absence

[`MODification`](#modification--huit-types-et-le-plus-suspect-est-le-défaut) traite
« modification de la partie publique du branchement sans autorisation ? », posée par **onze**
territoires. Ce mode traite le branchement **entier** sans autorisation, posé par **deux**. Même
absence, deux échelles — donc les **huit** types de raccordement que `MODification` sait lire
servent ici aussi, et ce fichier les réemploie sans les réécrire : le banc vérifie que la
lecture et la force de trace sont identiques sur les huit types et sur sept libellés d'essai.

Et ce passage ne dessine rien, **trente-quatrième** de suite — ici pour une raison de fond :
annoter un raccordement « clandestin » sur un plan inscrirait au dessin une qualification que le
dessin ne peut pas établir, **et un plan annoté circule**.

### `EMPrise` : un tiers de question, et la charte ne classe pas par propriété

```
COTATION EMPrise
  LE CONSTAT LE PLUS RARE DE TOUT L'INDEX : UN territoire sur 13. [...]
  LA QUESTION A TROIS TERMES, ET UN SEUL SE LIT AU PLAN. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: CPS
  CPS pose « Reseaux publics sous emprise privee non proteges ? » sous
    ARTICLE 65 (« RESEAUX PUBLICS SOUS EMPRISE PRIVEE »).
  Egout tombe DANS l'emprise cadastrale.
  2 entite(s) au fond cadastral - 1 repere(s) du public, dont 1 dans
    l'emprise -- UN REPERE DU PUBLIC EST DANS L'EMPRISE CADASTRALE
    PREMIERE MOITIE DE LA QUESTION ETABLIE, et la seconde ne l'est pas [...]
```

Le constat `reseaux_publics_emprise_privee` est le **plus rare de tout l'index** : **un**
territoire sur treize. CPS, `ARTICLE 65`. Et la rareté n'est pas une faiblesse du constat — elle
dit qu'un réseau public passant sous une parcelle privée relève ailleurs d'une **servitude** ou
d'une convention plutôt que du questionnaire.

#### Trois termes, et un seul se lit

| Terme | Au plan ? |
|---|---|
| « réseaux publics » | **non** — aucun calque ne classe par propriété |
| « sous emprise privée » | **oui** — `A002-CADASTRE` porte l'emprise |
| « non protégés » | **non** — aucun symbole de protection |

Le terme lisible est celui que
[`MATerialisation`](#materialisation--le-calque-que-je-croyais-absent) avait établi : le calque
cadastral existe, et le mode y calcule une appartenance — un **lancer de rayon** sur les sommets
de la polyligne, écrit dans le fichier pur parce qu'un `Point2d` y ferait entrer un type
Autodesk. Le banc le vérifie sur un carré, sur une emprise **concave** en L — dont le creux doit
sortir, ce qu'un simple cadre englobant raterait — et sur les cas dégénérés : deux sommets, liste
vide, `null`, `NaN`, infini. Aucun ne rend « vrai par défaut ».

#### La charte ne classe jamais par propriété

C'est le fond de l'affaire, et c'est un résultat sur la charte elle-même. Ses **27** calques
classent par **nature d'effluent** (`A510` EU, `A530` EP, `A550` unitaire), par **situation**
(enterré, élévation, supposé), par bâti, par annotation — **jamais par propriété**. Le banc passe
sur les vingt-sept et compte **zéro** calque portant « public » ou « privé ».

Or ce constat porte précisément sur un réseau **public** : un réseau public dessiné sur `A510`
est, au dessin, indiscernable d'un réseau privé. Les seules marques du public sont le repère
`Egout` et le bloc `BPE` — des **points**, pas des linéaires. On peut donc dire qu'un point du
public tombe dans l'emprise ; jamais qu'un **tracé** la traverse sur tant de mètres. Un calque de
propriété serait une décision de charte, et ce mode ne l'invente pas.

#### Et « non protégés » ne s'écrira jamais

Une protection — fourreau, gaine, dalle de répartition — ne figure dans aucun des quatorze blocs
réutilisables, exactement comme le relevage de
[`ANTirefoulement`](#antirefoulement--cinq-questions-et-un-seul-territoire-les-pose-toutes). Le
mode établit la **première moitié** de la question et laisse la seconde à la visite. Le banc
l'impose d'ailleurs par construction : il passe sur les quatre noms de verdict et exige
qu'**aucun ne contienne le mot « protégé »**.

Et ce passage ne dessine rien, **trente-cinquième** de suite : il n'a qu'un tiers de question à
répondre, ce tiers est une appartenance — un point dans une emprise — qui ne se cote pas, et
annoter « sous emprise privée » laisserait croire que les deux autres tiers sont établis.

### `SYMbole` : les onze symboles que la charte n'avait pas

```
COTATION SYMbole
  CES 9 SYMBOLES SONT UNE DECISION DE CHARTE, PAS UN FAIT DU REFERENTIEL. [...]
  Symbole a poser [GRAisses/FECules/HYDrocarbures/BROyeur/SANibroyeur/BASsin/
    CUVe/CLApet/RELevage]: HYDrocarbures
  Separateur hydrocarbures (1 x 0.5 u) -- ouvre le constat
    parking_hydrocarbures, et il n'a AUCUN prix au classeur.
  Point d'insertion du symbole:
  ✓ Separateur hydrocarbures pose sur A600-ELEMENT ASSAINISSEMENT.
```

Sept constats étaient hors de portée pour une seule raison : **le gabarit n'a aucun symbole
pour l'objet qu'ils interrogent.** Neuf symboles d'abord, puis **deux que les modes eux-mêmes ont
réclamés** — voir plus bas. Ses quatorze blocs réutilisables sont des regards, des tés,
des siphons, un départ de chute, un dauphin EP, une colonne, un BPE, une flèche, un marqueur de
défaut, une échelle et un nord — et [`FOSSE`](#les-fosses-et-les-bassins--une-question-mal-posée)
avait déjà relevé qu'aucun des **138** blocs du gabarit ne porte de fosse ni de bassin.

> **C'est une décision, pas un relevé.** Ces neuf blocs sont la **seule** convention que ce code
> pose sans source, et elle est rassemblée dans un seul fichier pour être relisible, discutable
> et réversible. Le mode la dit en clair à chaque pose.

#### Ce sur quoi la décision s'appuie

Rien n'est inventé au-delà du nécessaire :

- **les noms** reprennent les mots du règlement — « séparateur à graisses » (T5, `ART 3.13.1`),
  « débourbeur - séparateur à hydrocarbures » (T5, `ART 3.13.3`), « broyeurs d'éviers » (T2,
  `ARTICLE 43`), « dispositif de broyage » (T10, `ARTICLE 48`), « bassins de natation » (T1,
  `ARTICLE 3`), « stockage avec rétention » (VGP, `ARTICLE 69`), « clapet anti retour PVC »
  (`prix_base.json`) ;
- **le calque** est celui que la charte donne déjà aux éléments ponctuels d'assainissement,
  `A600-ELEMENT ASSAINISSEMENT`. **Aucun calque nouveau** — le banc vérifie que la charte en
  compte toujours 27 ;
- **la géométrie** reste dans le registre des quatorze autres : segments, cercles, polylignes
  fermées, aucun texte à l'intérieur, dimensions entre 0,2 et 1,2 unité dessin ;
- **les prix** ne sont pas inventés.

#### Les onze

| Bloc | Encombrement | Constat ouvert | Prix |
|---|---|---|---|
| `Separateur graisses` | 0,8 × 0,5 u | `restaurant_graisses` | — |
| `Separateur fecules` | 0,6 × 0,4 u | `restaurant_graisses` | — |
| `Separateur hydrocarbures` | 1,0 × 0,5 u | `parking_hydrocarbures` | — |
| `Broyeur evier` | 0,3 × 0,3 u | `broyeurs` | — |
| `Sanibroyeur WC` | 0,3 × 0,3 u | `broyeurs` | — |
| `Bassin natation` | 1,2 × 0,6 u | `vidange_piscine_bassin` | — |
| `Cuve avec retention` | 0,7 × 0,7 u | `stockage_produits_liquides` | — |
| `Clapet anti-refoulement` | 0,25 × 0,25 u | `anti_refoulement_contrebas` | **220 €** |
| `Poste de relevage` | 0,6 × 0,6 u | `anti_refoulement_contrebas` | — |
| `Cuve sans retention` | 0,7 × 0,7 u | `stockage_produits_liquides` | — |
| `Fourreau` | 0,4 × 0,4 u | `reseaux_publics_emprise_privee` | **2 €** |

Trois constats reçoivent **deux** objets, et c'est le relevé qui le veut : le restaurant demande
un séparateur à graisses **et** — CPS seul, pour les éplucheuses à légumes — un séparateur à
fécules ; les broyeurs couvrent deux objets différents, le broyeur d'évier de T2/T4/T12 et le
**dispositif de broyage de toilettes** que VGP range sous « TOILETTES » ; le reflux demande le
clapet **et** le poste de relevage.

**Deux des onze ont un prix, pas plus.** `prix_base.json` porte « Clapet anti retour PVC » à
220 € — le même prix que [`SOL`](#sol--la-maison-nen-prescrit-rien-les-territoires-si) portait
déjà, donc une seule source — et « **Fourreau** » à 2 €. Tous deux **sans unité renseignée**, la
même lacune que le grillage avertisseur, tarifé 2 € sans dire s'il s'agit du mètre ou du rouleau.
Poser le symbole permet de **lire** l'ouvrage ; le **chiffrer** demande un prix, à trancher au
classeur.

#### La géométrie est une donnée, donc elle se vérifie

Les traits sont déclarés en coordonnées locales, et le code qui pose n'est qu'un rendu. C'est le
premier banc de ce code à vérifier une **géométrie** — parce que c'est la première fois qu'une
convention est posée sans source. Il tient : que chaque symbole a au moins deux traits, qu'aucune
coordonnée n'est `NaN` ni infinie, qu'un cercle a un rayon positif, qu'une polyligne fermée a
trois sommets au moins, que l'encombrement **réel** ne dépasse pas l'encombrement **déclaré** —
ni ne lui est inférieur de moitié, pour que le déclaré décrive au lieu de majorer —, et que les
neuf noms de bloc sont en **ASCII pur**, parce qu'ils s'écrivent dans le dessin et se tapent à la
main.

> **Le banc m'a corrigé trois fois sur ce fichier.** J'avais annoncé « cinq constats ouverts » en
> en énumérant six juste en dessous. Et mon témoin ASCII portait sur la prose produite au lieu des
> noms de bloc : il tombait sur ses propres guillemets français, que le gabarit admet pourtant.

#### Ce que les symboles n'ouvrent pas

Un symbole rend l'objet **lisible** ; il ne rend lisible ni l'activité qui l'exige (restaurant,
garage, station-service), ni l'ancienneté du bâtiment dont dépend l'interdiction des broyeurs, ni
la conformité de l'ouvrage, ni son entretien. Ces questions restent hors du dessin, et les six
modes qui suivent le disent chacun à sa place.

Et ce passage **dessine** — le premier depuis `FOSSE`, après trente-cinq contrôles qui ne
dessinaient rien. La raison est symétrique : les trente-cinq ne dessinaient pas parce que leur
objet était déjà au plan ; celui-ci dessine parce qu'il n'y était pas.

### `PREtraitement` : trois constats en un, parce que CPS les range ainsi

```
COTATION PREtraitement
  CPS RANGE QUATRE CONSTATS SOUS UN SEUL ARTICLE [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T2
    restaurant_graisses : ARTICLE 17 (« OBLIGATIONS D'ENTRETIEN
      PRETRAITEMENT »), sans seuil chiffre
    parking_hydrocarbures : ARTICLE 20 (« DISPOSITIFS DE PRETRAITEMENT ET
      DEPOLLUTION »), seuil « +20 places VL ou +10 places PL »
  DEUX SEUILS CHIFFRES AU CORPUS, ET ILS DIFFERENT D'UN FACTEUR CINQ. [...]
  1 separateur(s) a graisses - 0 a fecules - 2 a hydrocarbures (T2, ARTICLE 17)
```

Trois constats en un seul mode, et **c'est le référentiel qui les groupe**. CPS range quatre
constats de l'index sous son seul `ARTICLE 32`, avec quatre titres différents :
`restaurant_graisses`, `parking_hydrocarbures`, `entretien_pretraitement` et même
`stockage_produits_liquides`. VGP groupe de son côté les hydrocarbures et l'entretien sous
`ARTICLE 68`, mais sépare les graisses (`ARTICLE 62`). Le stockage reste traité à part ici,
parce que VGP l'isole et que la rétention n'est pas un prétraitement.

| Constat | Territoires |
|---|---|
| `restaurant_graisses` | **12** — tous sauf T10 |
| `parking_hydrocarbures` | **13** |
| `entretien_pretraitement` | **3** — T10, CPS, VGP |

#### Deux temps, et le premier ne se dessine pas

Partout la même structure : d'abord l'**activité** — « Restaurant, métiers de bouche ? »,
« Garage, station-service ? » —, ensuite le **dispositif** qu'elle exige, posé dans dix
territoires sous la forme laconique « **Associé à** …? » que CPS et VGP sont les seuls à écrire
en clair : « Séparateur à graisses associé présent **et conforme** ? », « Séparateur à graisses
absent **ou non conforme** ? ».

Une activité n'est pas une entité de dessin : aucun trait ne dit qu'un local est un restaurant.
Le **second** temps, lui, n'est plus hors de portée — le séparateur a désormais un symbole, et ce
mode le compte. C'est tout ce qu'il a gagné, et c'est la moitié de la question.

#### Deux seuils, et ils diffèrent d'un facteur cinq

C'est le résultat le plus net du relevé. T1 déclenche le séparateur à hydrocarbures à **« +100
places »**, T2 à **« +20 places VL ou +10 places PL »**. Le jeu canonique reprend celui de T1 —
`Q029` écrit « Parking > 100 places / station-service ». Donc **transposer depuis T1
appliquerait à T2 un seuil cinq fois trop haut**, et un parking de trente places y serait déclaré
hors sujet alors que son règlement l'exige.

Les **onze** autres territoires n'écrivent aucun chiffre : « parking couvert », « activité à
hydrocarbures », « lieu de stockage ». Et le compte de places n'est de toute façon pas au plan —
ce mode ne juge donc aucun seuil, il les **nomme**.

#### Ce que le symbole ne dit pas

Le symbole dit que l'ouvrage est là, **pas qu'il convient**. Trois questions restent entières :
la **conformité** (qui se juge sur un dimensionnement et une norme produit, pas sur un bloc),
l'**entretien** (dont trois territoires font un constat à part, et un plan ne porte pas de date
de vidange), et l'**activité**. Poser le symbole a levé **un** obstacle sur quatre — celui qui
empêchait de commencer.

Et ce passage ne dessine rien : c'est `SYMbole` qui pose, celui-ci qui compte. La séparation est
volontaire — mélanger les deux ferait qu'un contrôle créerait ce qu'il est censé constater.

### `BROyeur` : un constat, deux objets, et un critère hors du plan

```
COTATION BROyeur
  UN CONSTAT, DEUX OBJETS, ET LE RELEVE LE DIT DANS LES TITRES. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: VGP
  VGP pose « Dispositif de broyage interdit dans immeuble neuf ? » sous
    ARTICLE 33 (« TOILETTES - DISPOSITIF DE BROYAGE »), sur l'interdiction
    en IMMEUBLE NEUF.
  0 broyeur(s) d'evier - 1 sanibroyeur(s) WC -- PRESENCE CONSTATEE, mais
    l'age du batiment n'est pas au plan (VGP, ARTICLE 33, [...])
```

Le constat `broyeurs` : **six** territoires sur treize — et **T1 n'en est pas**, une troisième
fois après [`ETUde`](#etude--une-question-que-le-modèle-t1-ne-contient-pas) et
[`ANTirefoulement`](#antirefoulement--cinq-questions-et-un-seul-territoire-les-pose-toutes).

#### Un constat, deux objets

T2, T4 et T12 écrivent « broyeurs d'éviers » — l'appareil sous l'évier. **VGP range le sien sous
« TOILETTES - DISPOSITIF DE BROYAGE »** : c'est le broyeur sanitaire, un autre appareil, un autre
local, un autre effluent. T10 et CPS emploient le générique « dispositif de broyage », qui couvre
les deux.

D'où **deux** symboles à la charte et non un : `Broyeur evier` et `Sanibroyeur WC`. Un plan qui
ne porterait que le premier ne répondrait pas à la question de VGP.

#### L'interdiction dépend de l'âge du bâtiment

**Quatre des six** ne l'interdisent **que** dans un immeuble **neuf** — T4 « (interdit en neuf) »,
T10 « dans un immeuble neuf ? », CPS et VGP « interdit dans immeuble neuf ? ». T2 et T12
interrogent la simple présence.

Or un dessin ne porte ni date de construction, ni numéro de permis, ni millésime : le gabarit n'a
aucun attribut pour cela, et [`TAMpon`](#tampon--lorigine-de-toutes-les-profondeurs-et-sa-cote-nest-nulle-part) avait déjà
montré que même la cote d'un tampon n'est dans aucun des douze attributs connus. Sous une
question conditionnée au neuf, le mode constate donc la **présence** et s'arrête là. Le banc
l'impose par construction : **aucun** des trois noms de verdict ne contient le mot « interdit ».

#### Cinq titres pour six territoires

« BROYEURS D'ÉVIERS » (T2), « BROYEURS D'ÉVIER » au singulier (T4), « DISPOSITIF DE BROYAGE »
(T10 et T12), « DISPOSITIFS DE BROYAGE » au pluriel (CPS), « TOILETTES - DISPOSITIF DE BROYAGE »
(VGP). Seuls T10 et T12 partagent le même titre — **et ils ne posent pourtant pas la même
question**, T10 conditionnant au neuf et T12 non. Le titre ne prédit donc pas le libellé, et le
banc le vérifie sur cette paire.

### `PIScine` : cinq conditions qui ne s'impliquent pas, et une coquille d'OCR

```
COTATION PIScine
  CINQ CONDITIONS POUR UNE QUESTION, ET ELLES NE S'IMPLIQUENT PAS. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: T10
  T10 pose sous ARTICLE 2O (« CAS PARTICULIERS DES EAUX DE PISCINES PRIVEES
    (RESERVEES A L'USAGE FAMILIAL) ») la vidange UNE CLASSIFICATION, pas un
    reproche :
    « Piscine circuit ferme ? »
    « Piscine a evacuation ? »
    « Piscine public ? »
  T10 NE REPROCHE RIEN : IL CLASSE. [...]
  L'ARTICLE DE T10 PORTE UNE COQUILLE, ET ELLE EST RELEVEE TELLE QUELLE. [...]
```

Le constat `vidange_piscine_bassin`, clé **Q023** : **douze** territoires sur treize, T5 seul
absent.

#### Cinq conditions, et elles ne s'impliquent pas

| Condition | Territoires |
|---|---|
| interdite sans condition | T1, T2 |
| « au réseau d'**eaux usées** » | T6, T7, T8, T9 |
| « sans **autorisation** » | T4, T11 |
| « sans prétraitement (**déchloration**) » | T12 |
| « **non conforme** » | CPS, VGP |

Elles ne se déduisent pas l'une de l'autre : une vidange **autorisée mais non déchlorée** est en
défaut chez T12 et pas chez T4 ; une vidange **au réseau pluvial** est en défaut chez T1 et pas
chez T6. La condition se lit au territoire, jamais au plan — et le banc vérifie que la somme des
cinq groupes plus T10 retombe bien sur les douze.

#### T10 ne reproche rien : il classe

Ses trois questions — « Piscine circuit fermé ? », « Piscine à évacuation ? », « Piscine
public ? » — **trient** l'ouvrage au lieu de constater un déversement. Aucune ne contient le mot
« vidange », alors que les onze autres territoires n'ont qu'un libellé et que **tous les onze**
le portent : le banc le compte.

Et c'est le seul dont le plan puisse répondre à **une** des trois : l'évacuation se voit, si une
canalisation part du bassin. Les deux autres — mode d'exploitation, statut public — ne sont pas
des traits.

#### L'article de T10 porte une coquille, et elle est relevée telle quelle

L'index écrit **« ARTICLE 2O »** : la seconde lettre est un **O majuscule**, pas un zéro. Une
confusion de caractère, celle que fait un OCR. Et elle surprend d'autant plus que le journal des
territoires donne T10 pour l'**étalon** du corpus — 62 questions, « étalon (Besquel) » — là où
c'est l'onglet de T3 qu'il marque « brouillon (40q/38art, OCR) ». Une coquille se trouve donc
aussi dans la référence.

Le fichier ne la corrige **pas** : corriger « 2O » en « 20 » serait réécrire la source, et un
numéro d'article faux se signale mieux qu'il ne se devine. Le banc en fait une preuve — le
dernier caractère de l'article est une **lettre**, et un seul autre article du relevé finit par
une lettre, celui de T12, parce que c'est une annexe nommée.

#### Le symbole ouvre la précondition, pas la question

Une **vidange est un événement**, et un plan montre un **état**. Le bassin a désormais un
symbole, donc le plan peut dire qu'il y a un bassin et s'il en part une canalisation — en
réutilisant la tolérance de raccord de `FilEauRules`, sans en inventer une seconde. Il ne dira
jamais qu'on l'a vidangé, ni quand, ni vers quel réseau, ni si c'était autorisé — pas plus que
[`NOMbre`](#nombre--huit-unités-de-compte-et-deux-seulement-au-plan) ne pouvait voir une division
de propriété.

Dernier détail du relevé : **CPS et VGP partagent le numéro d'article** — tous deux `ARTICLE 60`
— et pas le titre, « PISCINES FAMILIALES » chez l'un, « CAS DES EAUX DE PISCINE » chez l'autre.
Le mot « familiales » n'est pas un ornement : CPS restreint sa question, VGP non, et T10 fait de
même dans son titre. Un bassin collectif relève donc ailleurs chez ces trois-là, et le plan ne
dit pas si un bassin est familial.

### `STOckage` : le symbole affirme ce que la question nie

```
COTATION STOckage
  DEUX TERRITOIRES, UN SEUL LIBELLE, DEUX RANGEMENTS. [...]
  Code du territoire (T1..T12, CPS, VGP) <non renseigne>: VGP
  VGP pose « Defaut de stockage produits liquides (absence retention) ? »
    sous ARTICLE 69 (« STOCKAGE AVEC RETENTION »).
  LE SYMBOLE AFFIRME EXACTEMENT CE QUE LA QUESTION NIE [...]
  1 cuve(s) au plan - 0 annotation(s) de retention -- CUVE AU PLAN, retention
    AFFIRMEE par le symbole (VGP, ARTICLE 69)
```

Le constat `stockage_produits_liquides` : **deux** territoires, et un **libellé identique** mot
pour mot. CPS le range dans son `ARTICLE 32` — ce fourre-tout qui porte quatre constats — et VGP
l'isole à l'`ARTICLE 69`, « STOCKAGE AVEC RÉTENTION ».

> **Et ce mode constate une limite de la charte que je venais de poser.** Le symbole
> `Cuve avec retention` porte **deux** enveloppes, la cuve et sa rétention, parce que la question
> porte sur la seconde. Mais le dessiner **affirme** que la rétention est là — et l'absence d'une
> enveloppe dans un symbole qui l'inclut n'est pas représentable. Les onze symboles ne suffisent
> donc **pas** à ce constat : il y manque un **dixième** symbole, « cuve sans rétention », ou une
> propriété dynamique sur celui-ci. C'est la décision de charte qu'il faudrait reprendre, pas le
> code.

En attendant, la seule voie du défaut est l'**annotation** sur `A700-OBSERVATIONS` — celle que
`DEFAUT` pose et que [`DEFauts`](#defauts--la-frontière-décide-si-un-désordre-est-chiffrable)
lit. Le mode y cherche les mots du libellé lui-même, et une annotation d'absence **l'emporte** sur
une cuve dessinée : l'opérateur a constaté sur site ce que le symbole ne sait pas dire, et c'est
son constat qui vaut.

### Le relevage est entré à la charte, et j'avais dit le contraire

[`ANTirefoulement`](#antirefoulement--cinq-questions-et-un-seul-territoire-les-pose-toutes)
écrivait que « deux des cinq ne se lisent pas au plan » et que le relevage n'avait aucun symbole
au gabarit. **C'était exact quand je l'ai écrit.** `SYMbole` a depuis posé le `Poste de relevage`
et le `Clapet anti-refoulement` : la famille `Q022` passe de « aucun symbole au gabarit » à « le
plan répond », dès que l'un des deux est dessiné.

Ce n'est pas le règlement qui a changé, **c'est la charte** — une question peut devenir
contrôlable sans qu'un seul article bouge. Les deux fichiers sont corrigés, et le banc atteste
désormais qu'il ne reste qu'**une** famille hors du plan : l'étanchéité, qui est un résultat
d'essai et qu'aucun symbole ne rendra lisible. C'est ce qui la distingue du relevage — le
relevage **manquait** au gabarit, l'étanchéité n'y a pas sa place.

La même correction valait pour [`EMPrise`](#emprise--un-tiers-de-question-et-la-charte-ne-classe-pas-par-propriété),
qui tirait un parallèle entre la protection d'un réseau sous emprise privée et le relevage. Le
parallèle est **retiré** : le relevage a reçu un symbole, la protection non — et il y faudrait un
symbole de plus.

### Les deux symboles que les modes ont réclamés

Neuf symboles ont levé sept constats. Puis **deux contrôles ont montré qu'il en manquait deux**,
et c'est la bonne façon de le découvrir : par un contrôle qui bute, pas par une relecture.

#### Le dixième : `Cuve sans retention`

[`STOckage`](#stockage--le-symbole-affirme-ce-que-la-question-nie) constatait que le symbole
`Cuve avec retention` **affirme** exactement ce que sa question nie, et concluait qu'il manquait
un dixième symbole. Il existe. Même encombrement que la cuve avec rétention — **c'est le même
ouvrage**, et le banc le vérifie sur les deux dimensions — mais le cercle de la cuve y est seul,
avec une croix qui marque l'absence pour qu'un symbole incomplet ne passe pas pour un dessin
inachevé.

**Trois voies coexistent maintenant**, de la plus directe à la plus faible : la cuve **sans**
rétention, que le symbole dit lui-même ; l'**annotation** sur `A700`, qui dit sur site ce que le
dessin ne portait pas ; et la cuve **avec** rétention, qui ne fait qu'affirmer. L'annotation
l'emporte toujours sur la cuve avec rétention — mais plus sur la cuve sans, puisque les deux
disent la même chose et que le symbole la dit au bon endroit.

#### Le onzième : `Fourreau`

[`EMPrise`](#emprise--un-tiers-de-question-et-la-charte-ne-classe-pas-par-propriété) établissait
qu'un seul de ses trois termes se lisait, « non protégés » n'ayant aucun objet au gabarit. Il en
lit **deux** désormais.

Et le nom n'est pas choisi : **« Fourreau » est la désignation du classeur de prix**, qui le
tarife à 2 €. Le banc exige que le nom du bloc soit **exactement** celle-là — sans quoi le
rapprochement entre le plan et le prix se perdrait.

> **Ce n'est surtout pas « gaine ».** Dans ce corpus, `GAINE` est un **matériau de canalisation**
> du vocabulaire contrôlé — tableau III, avec `FONTE`, `PVC`, `BÉTON`, `ACIER` —, c'est-à-dire un
> **chemisage**. L'employer pour une protection aurait créé un homonyme, comme celui de
> « branchement » entre l'ITV et le particulier.

Le fourreau est fait de **deux cercles concentriques** — le tuyau protégé et son enveloppe, en
coupe. Le banc vérifie qu'ils ont le même centre et des rayons différents : c'est ce qui le
distingue d'un regard rond.

Il reste **un** terme que `EMPrise` ne lira jamais : « réseaux publics », faute d'un classement
par propriété à la charte. Et c'est le seul des trois dont le remède ne soit pas un symbole mais
un **calque**.

#### Trois témoins que j'ai dû retourner

Chacun était exact quand je l'ai écrit, et chacun est devenu faux parce que la charte a changé —
pas le règlement :

- `SymbolesConstatsRules` : « un seul des neuf a un prix » → **deux des onze** ;
- `StockageRules` : « le symbole affirme ce que la question nie » → **la limite est levée** ;
- `EmprisePriveeRules` : « ce passage n'écrira **jamais** non protégé » → il l'écrit, et le témoin
  du banc exige maintenant que le mot « JAMAIS » **ait disparu** du texte.

Le troisième a eu trois états successifs, tous justes à leur heure : le parallèle avec le relevage
était **fait**, puis **retiré** quand le relevage seul a reçu un symbole, et il n'a plus lieu
d'être — les deux en ont un.

### `A590-CANA PUBLIC` : le critère que la charte n'avait pas

```
COTATION PUBlic
  LA CHARTE CLASSAIT PAR 4 CRITERES, ET LA PROPRIETE N'EN ETAIT PAS [...]
  UN SEUL CALQUE, ET NON DEUX : LE PUBLIC EST MARQUE, LE PRIVE NE L'EST PAS. [...]
  LE NUMERO SUIT LA REGLE DU GABARIT, LA COULEUR EST UNE DECISION. [...]
  LE RELEVE DU GABARIT RESTE A 27 CALQUES, ET CE CALQUE N'Y ENTRE PAS. [...]
  Choisir des objets: 3 trouve(s)
    Calque « A590-CANA PUBLIC » cree, ACI 252.
  ✓ 3 trace(s) declare(s) public(s).
  LE CALQUE DIT CE QUE L'OPERATEUR A DECLARE, PAS CE QUE LE CADASTRE ETABLIT. [...]
```

C'était le dernier obstacle de la série, et le seul dont le remède ne fût pas un symbole.
[`EMPrise`](#emprise--un-tiers-de-question-et-la-charte-ne-classe-pas-par-propriété) avait
établi que la charte classe par **quatre** critères — la nature de l'effluent, la situation, le
bâti, l'annotation — et **jamais par propriété**. Son banc le comptait : zéro occurrence des mots
« public » et « privé » sur les 27 calques.

#### Un seul calque, et non deux

Le public est marqué, le privé ne l'est pas. Ce n'est pas une économie : le gabarit est le relevé
d'un **branchement particulier**, donc tout ce qu'il porte est privé **par défaut**, et le public
n'y apparaissait que par le repère `Egout` et le bloc `BPE` — des **points**.

Marquer les deux côtés aurait doublé les huit calques de canalisation en **seize**, et aurait
demandé de reclasser tout plan existant. Marquer le seul côté exceptionnel ne demande rien : un
plan antérieur **reste juste**, et il dit ce qu'il a toujours dit. D'où deux états non
symétriques — `DeclarePublic` est une **déclaration** de l'opérateur, `PriveParDefaut` est un
**défaut** du gabarit — et un troisième, `NonClasse`, pour tout ce qui n'est pas une canalisation :
un texte ou une hachure sur `A590` ne voudraient rien dire, et le mode refuse de les y mettre.

#### Le numéro suit la règle, la couleur est une décision

`format_plan_arod.md` écrit « CANA : `A5x0` ; x0 pair = ELEV, impair = ENT ». **`A590` est donc
ENT** — ce qui convient, un réseau public d'assainissement étant enterré sous voirie, jamais en
élévation. Et il **épuise la série** : après lui, `A600` est déjà l'élément d'assainissement. Le
banc vérifie le chiffre des dizaines et sa parité.

La couleur, elle, n'avait pas de place libre. La charte veut que **la couleur porte le sens** et
elle a déjà EU 170, EP 140, unitaire 86, supposé 6, observations 1, cadastre 251, cotes 5. **ACI
252 est une décision**, prise sur un raisonnement : le réseau public appartient à la même
catégorie que le fond cadastral — un **contexte**, pas l'objet du relevé — donc il prend l'index
voisin du sien dans la même rampe de gris, lisible contre lui sans revendiquer une couleur de
nature. Le banc vérifie qu'il ne reprend aucune des sept.

#### Le relevé du gabarit ne gagne pas de calque

C'est la distinction la plus importante de ce travail. `CalquesArod.Tous` est un **relevé** — ce
que le gabarit contient — **pas une liste de permissions**. Y ajouter `A590` lui ferait dire que
le gabarit porte ce qu'il ne porte pas, et c'est exactement l'erreur que
[`LIMite`](#limite--la-limite-nest-pas-dessinée-le-regard-oui) avait commise en affirmant que le
calque cadastral n'existait pas.

Les calques que l'extension **crée** sont donc listés à part, dans `AjoutsDeLExtension` :
`A610-COTES OUVRAGES` y était depuis les premières cotations, `A590-CANA PUBLIC` s'y ajoute. Deux
listes, deux sens — et le banc vérifie que **les deux sont disjointes** et que la première est
toujours à 27.

#### Ce que le calque ne dit pas

Un tracé sur `A590` est public parce que **quelqu'un l'y a mis**. C'est une déclaration, et elle
vaut ce que vaut le relevé. Le plan ne la vérifie pas et ne peut pas : la domanialité se lit à un
acte, à une servitude ou au plan du concessionnaire, pas à un trait. Le calque rend donc la
question **contrôlable**, il ne la rend pas **vraie**.

#### `EMPrise` couvre maintenant ses trois termes

| Terme | Remède | Venu de |
|---|---|---|
| « sous emprise privée » | `A002-CADASTRE` | déjà là, établi par `MATerialisation` |
| « non protégés » | symbole `Fourreau` | `EMPrise`, qui butait dessus |
| « réseaux publics » | calque `A590-CANA PUBLIC` | `EMPrise`, qui butait dessus |

Le mode a commencé par répondre à **un tiers** de sa question ; il la couvre entière. Et il peut
dire ce qu'aucun plan ne pouvait dire avant : qu'un **tracé** traverse l'emprise, et non seulement
qu'un point y tombe. Ce qui reste n'est plus un terme sans objet mais une **réserve**.

> **Trois témoins retournés de plus.** « La charte ne distingue pas le public du privé » → elle le
> fait. « Deux termes sur trois » → **les trois**. Et le témoin qui comptait zéro calque de
> propriété compte toujours zéro **au relevé** — ce qui est juste — mais **un** si l'on compte les
> ajouts de l'extension. C'est la même distinction, et elle valait d'être écrite au banc.

### Les sept derniers : trois réponses différentes

J'avais rangé ces sept constats ensemble sous une même étiquette — « hors du plan ». Le relevé
l'a démentie une fois de plus : **l'un d'eux était mesurable depuis le début**.

#### `AEP` : le constat que j'avais mal rangé

`aep_eu`, **douze** territoires sur treize. Et la machinerie existait : `PipeType` porte une
valeur **`EauPotable`** depuis l'origine, et
[`BPE`](#bpe--le-regard-de-branchement-et-une-correction) l'écarte **explicitement** de ses deux
natures — « EauPotable et Reseau ne comptent dans aucune des deux : un réseau général est traité
en unitaire, et l'eau potable n'est pas un effluent ».

L'eau potable était donc **vue et mise de côté**, et personne n'avait posé la question qu'elle
rend possible : une canalisation d'eau potable qui arrive au **même ouvrage** qu'une canalisation
d'assainissement est exactement l'interconnexion que ces douze règlements interdisent. Le banc
mesure l'écart : le même couple `(EauPotable, EauxUsees)` donne `Separe` pour `Separativite` et
`interconnexion` pour ce mode-ci.

**T5 ne pose pas la même question** : onze écrivent « Raccordement AEP **EU** ? », T5 « AEP
**EP** interdit ? », sous « SÉPARATION DES EAUX PLUVIALES » là où sept autres disent
« INDÉPENDANCE DES RÉSEAUX INTÉRIEURS » mot pour mot. Le mode prend la nature confrontée **du
territoire**.

Réserve : l'eau potable n'a **aucun calque** dans la série assainissement — le commentaire de
`PipeType` le dit depuis l'origine. Elle ne se déclare que par la nature en XData, donc un plan
où personne ne les a renseignées ne porte aucune AEP, et c'est une absence de **donnée**, pas
d'eau potable.

#### `REJets` : le chiffre le plus stable du corpus

`rejets_interdits` : les **treize** territoires, **vingt** libellés — le constat le plus bavard
de l'index, quand T1 n'en pose que deux. La nature chimique d'un effluent ne se dessine pas, et
aucun symbole n'y changerait quelque chose : **un hydrocarbure n'est pas un ouvrage**. C'est la
différence exacte avec les sept constats que `SYMbole` a ouverts, qui avaient tous un objet.

Mais le relevé donne un chiffre remarquable : le seuil de **30 °C** est écrit par **douze
territoires sur treize, mot pour mot**. Dans un corpus où les seuils de parking diffèrent d'un
**facteur cinq** et où une question de vidange prend **cinq** conditions, c'est le nombre le plus
stable qu'on y ait rencontré — le seul endroit où transposer depuis T1 ne risque rien.

Et **une famille sur quatre laisse une trace** : les matières solides produisent un dépôt ou une
obstruction, que le vocabulaire contrôlé nomme et que `A700` porte déjà. Le mode ne lit pas le
rejet, il lit sa **trace**, quand quelqu'un l'a annotée.

#### `EUNd` : trois constats, et un remède que je ne prends pas

`eaux_claires` (9), `euind` (12) et `euap_assimilees_domestiques` (6) — leur union fait les
**treize**. Et c'est le référentiel qui les rapproche : **T2 range les eaux claires sous un
article intitulé « CONDITIONS DE RACCORDEMENT EUND »**. Détail du relevé : **CPS range `euind`
sous « LES SANCTIONS »**, seul territoire à classer une question d'admissibilité sous un article
de sanction.

Aucun des trois ne se lit, pour trois raisons distinctes : une **autorisation** (un document),
**sept paramètres analytiques** chez T2 — pH, température, MES, DCO, DBO5, azote, phosphore —, et
l'**activité** exercée.

> **Le remède des eaux claires serait une valeur de `PipeType`, et je ne la prends pas.** Pour
> les onze symboles, la décision était sans risque : un symbole s'**ajoute**, et un plan antérieur
> reste juste. Une valeur d'énumération, non — elle est écrite dans les XData de **chaque**
> canalisation déjà dessinée, et l'ajouter obligerait à relire toutes les natures existantes.
> Surtout, le corpus ne définit nulle part où l'exhaure s'arrête et où l'eau usée commence. C'est
> une décision de **charte de données**, et elle vous revient.

Ce mode est le seul de la série qui ne relève **rien** du dessin. Il dit quelles questions le
territoire pose, où est leur réponse, et ce qu'il faudrait décider — c'est plus utile qu'un mode
qui compterait n'importe quoi pour avoir l'air de répondre.

#### `MISe` : le seul constat qui soit une conclusion

`mise_en_conformite` : **huit** territoires, **un seul libellé**, mot pour mot. Après
`rejets_interdits` et ses vingt, c'est l'autre extrême du corpus — et les deux sont dans ce même
lot de sept.

C'est surtout le **seul constat de l'index qui soit une conclusion**. Les trente-deux autres
demandent une observation ; celui-ci demande une **conséquence** — une mise en conformité est
nécessaire *si* autre chose est en défaut. Il ne se mesure pas, il se **déduit**, et c'est la
seule question de tout ce travail que l'extension puisse calculer depuis ses propres résultats.

Le mode la déduit de la façon la plus prudente : un défaut **annoté** au plan l'appelle, et rien
d'autre. Il ne rejoue pas les trente-deux autres contrôles pour en faire la somme — ce serait
leur faire dire plus qu'ils ne disent, et chacun a ses réserves.

`obligation_alerte` (T10 seul) s'y ajoute : une de ses deux questions est lisible —
l'**accessibilité**, que `VISite`, `Espacement` et `Regards` jugent déjà, et ce mode y renvoie
sans écrire de règle nouvelle. L'autre, « modification du déversement », est un changement **dans
le temps**. C'est la **troisième** question de ce travail à buter sur cet obstacle, après la
division de propriété de `NOMbre` et la vidange de `PIScine` — et c'est le seul qu'aucun symbole,
aucun calque et aucune valeur d'énumération ne lèveront : **un dessin montre un état, jamais un
événement.**

### `MINi` : le diamètre au seuil du territoire, et la portée d'un nombre juste

Ce mode corrige un défaut que ce document avait lui-même signalé, deux sections plus haut.

`RegardBranchementRules` porte `DiametreMiniEuMm = 160` et `DiametreMiniEpMm = 200`. **Ces deux
nombres sont justes**, et leur source est citée : Q009, Q010, `Art. 4.1` — le règlement de
**T1**. Mais [`BPE`](#bpe--le-regard-de-branchement-et-une-correction) les appliquait à
n'importe quel plan, quel que soit son territoire. Sur un plan **T11**, dont l'`ARTICLE 20`
exige **300 mm** en eaux pluviales, un Ø 200 passait pour conforme alors que son règlement le
refuse. **Le défaut n'était pas le nombre, c'était sa portée** — et le banc le dit maintenant
dans les deux sens : le même Ø 200 EP est `Conforme` sous T1 et `SousLeMini` sous T11.

#### Neuf territoires, huit diamètres, cinq valeurs

`branchement_diametre_insuffisant` est posé par **neuf** territoires. **Huit** écrivent au moins
un diamètre : **T12 pose la question et n'écrit que la pente** — son `ARTICLE 49` ne demande que
« Pente de conduites enterrées insuffisante (< 3%) ? ». C'est le seul des neuf dont ce constat
ne se mesure pas au diamètre, ce qui n'est pas la même chose qu'un plan conforme.

Les valeurs distinctes sont **cinq**, et elles ne se répartissent pas par nature mais par
**objet** :

| Objet de la question | Seuils relevés | Territoires |
|---|---|---|
| branchement EU | 150 / 160 mm | 150 : T2, T11 — 160 : T1, T7, T10 |
| branchement EP | 150 / 200 / **300** mm | 150 : T2 — 200 : T1, T7, T10 — **300 : T11** |
| branchement unitaire | 200 mm | T7, T10 |
| conduites enterrées | **125** / 150 mm | **125 : T7** — 150 : T2, T4 |
| canalisations, sans autre mot | 150 mm | T5 |
| canalisations EU en domaine privé | 150 mm | CPS |

Deux choses que ce tableau rend visibles. **T7 écrit les deux extrêmes** : 160 mm dans le
branchement et **125 mm** en conduite enterrée, le seuil le plus bas du corpus — un même tuyau
d'un même plan y est jugé par deux nombres selon l'endroit où il passe, et c'est la `Situation`
de la canalisation qui le dit, pas sa nature. Et **T11 est seul à 300 mm**, une fois et demie le
seuil le plus répandu : c'est cet écart qui a rendu le défaut visible.

#### Trois réserves, écrites plutôt que corrigées

- **T10 n'écrit aucun comparateur.** Sa question est « Diamètre EP 200mm dans le branchement ? »
  — ni « inf à », ni « < », là où les *deux autres questions du même article* l'écrivent. Le
  sens « moins de 200 mm » est le seul qui s'accorde avec elles, mais il est **déduit** : le
  relevé le porte tel quel, avec sa réserve, et le classeur est à corriger à la source. C'est la
  deuxième coquille de ce type après l'`ARTICLE 2O` de T10 — le même territoire.
- **T2 met la pente et le diamètre dans la même question.** « Pente des conduites enterrées
  insuffisante (<3%) ou diamètre insuffisant (<150mm) ? » : un plan peut être en défaut par
  l'un sans l'autre, et le classeur ne les distingue pas.
- **T5 dit « canalisations » sans autre mot**, sous un article intitulé « CARACTÉRISTIQUES
  TECHNIQUES DES BRANCHEMENTS ». Le périmètre n'est pas écrit, et il n'est pas supposé.

#### Où le branchement commence n'est pas une donnée du dessin

Cinq territoires écrivent « dans le branchement ». Ce périmètre se lit à la **limite de
propriété**, que `MATerialisation` relève sur `A002-CADASTRE` et que `LIMite` dit souvent
absente. Le mode prend donc pour branchement les canalisations qui **aboutissent à un regard de
branchement** — la même définition que `BPE`, déléguée au même code — et juge les autres en
conduite enterrée quand leur `Situation` le déclare. Une limite dessinée rendrait ce partage
certain ; sans elle, c'est une convention, et elle est dite à chaque exécution.

#### La pente : trois autorités, et la plus exigeante est le règlement

**Six** territoires — T2, T4, T5, T7, T11, T12 — écrivent un plancher de **3 %** dans la même
question. Ce n'est ni la cible de conception AROD (2 à 3 %, une *bonne pratique*) ni le plancher
hydraulique du CEREMA (0,3 %) : c'est une **exigence réglementaire**, et elle est au-dessus des
deux. Une pente de 2 % est donc dans la cible AROD, largement au-dessus du plancher hydraulique,
et **en défaut réglementaire** chez ces six — le banc tient les trois verdicts à la fois.

Enfin, les **100 mm** de la colonne de chute (T4, CPS, VGP) **n'entrent dans aucun jugement
d'ici** : ils appartiennent à `colonnes_chute_eu` et à `descentes_gouttieres`. Deux constats
distincts ne se mélangent pas parce que leurs nombres se ressemblent, et le banc le vérifie.

#### Où en est la couverture des 33 constats

Avec `MINi`, **trente et un** des trente-trois constats de l'index sont traités. Les deux qui
restent le sont depuis par `INFiltration` et `REParation`, ci-dessous : **les trente-trois ont
leur mode**.

Ce qui ne veut pas dire que les trente-trois se mesurent. Trois d'entre eux ne relèvent
strictement rien du dessin — `EUNd`, et les deux derniers — et plusieurs autres n'en lisent
qu'une moitié. Chaque mode dit laquelle à l'exécution, et c'est le seul compte qui vaille.

### `INFiltration` et `REParation` : les deux derniers, et ce qu'ils ne mesurent pas

Ce sont les deux constats que j'avais donnés pour définitivement hors de portée. L'un l'était à
moitié seulement — et c'est la **cinquième** fois dans ce travail qu'un relevé dément une
impossibilité que j'avais déclarée.

#### `INFiltration` : la question a deux termes, et le second se dessine

`etude_sol_infiltration` : **CPS seul**, `ARTICLE 42` « ÉTUDE DE SOL ET TESTS D'INFILTRATION »,
une question — « Absence d'étude de sol / test d'infiltration ? ».

L'étude, elle, ne sera jamais au plan : une perméabilité mesurée, un sondage, un essai Porchet
ne sont pas des traits. Mais l'étude n'est exigible que **parce qu'on infiltre**, et l'ouvrage
qui infiltre, lui, se dessine. Il ne se dessinait pas : `GrilleAvaloirRules` l'écrivait noir sur
blanc dans son hors-contrôle, item (4) — « le DISPOSITIF DE GESTION EP — bassin, noue, puits
d'infiltration — qu'onze règlements demandent : **aucun bloc, aucun calque** ».

**La charte en porte trois désormais** : `Puits infiltration`, `Noue` et `Bassin retention`,
soit mot pour mot les trois objets de cette phrase. Elle passe de onze à **quatorze** symboles,
et l'item (4) est corrigé dans le code source — ce qui reste hors contrôle à cet endroit, c'est
le **dimensionnement** de ces ouvrages, qui demande une pluie de projet.

> **Le bassin ne déclenche pas l'étude, et c'est voulu.** Des trois, deux infiltrent par
> définition — le puits et la noue. Un bassin de **rétention** retient : il peut se vider par un
> ajutage vers le réseau sans qu'une goutte entre dans le sol. Le compter engagerait
> l'`ARTICLE 42` sur des plans qu'il ne vise pas. Le banc tient les trois cas, et le mode dit la
> réserve quand il ne voit qu'un bassin.

Dernier détail du relevé : CPS pose `gestion_ep_parcelle` à l'`ARTICLE 40` et celui-ci à
l'`ARTICLE 42`. Le premier impose le zéro rejet, le second demande de prouver que le sol
l'accepte — **la seule paire de constats de l'index dont les deux articles se suivent chez le
même territoire**.

#### `REParation` : un point d'exclamation, pas un point d'interrogation

`entretien_reparation` : **douze** territoires, et la question est « Entretien et réparation **!**
». Ce n'est pas une observation à faire, c'est une **obligation permanente** du propriétaire —
aucun état du plan ne la satisfait ni ne la viole.

C'est le **quatrième** constat de ce travail à buter sur le temps, après la division de
propriété de `NOMbre`, la vidange de `PIScine` et la modification du déversement de `MISe`. Et
le plus franc des quatre : il ne prétend pas se constater. Avec `mise_en_conformite`, c'est le
second qui ne demande rien au dessin, mais pas de la même façon — l'une est une **conclusion**,
qui se déduit des défauts relevés ; celle-ci est une **obligation**, qui ne se déduit de rien.

**Ce que ce mode apporte était écrit d'avance.** `EntretienRules.ObligationParTerritoire`
disait : « l'article dépend de la COMMUNE, donc du territoire, qui est une donnée du DOSSIER et
non du dessin. Ce passage nomme l'obligation et dit où trouver l'article ; **il ne le choisit
pas**. » `COTATION ENTretien` ne demande en effet pas le territoire. `COTATION REParation` le
demande, et choisit l'article parmi les douze relevés. C'est la seule chose vraiment neuve, et
elle comble un manque que le code avait lui-même documenté.


Et le référentiel le disait **avant** le libellé, dans une colonne que je n'avais pas lue. Des
**quarante** questions canoniques, `Q034` est la **seule** dont la réponse par défaut soit
« **Toujours** » — trente et une répondent « Non », six « Oui », deux « inconnu ». Une question
dont la réponse est toujours la même n'est pas une observation : c'est un rappel d'obligation.
Le point d'exclamation du libellé et cette colonne disent la même chose, et aucun des deux n'avait
été relevé.

Deux questions du classeur n'avaient par ailleurs **aucun constat** — « Présence d'EUND »
(T1, soit `Q025`) et « EUND ? » (T10) tombaient dans `_non_classes`. **La cause n'était pas le
classeur** : le classificateur de `taxonomie_constats.py` n'avait aucun motif pour l'**acronyme
seul**, ses motifs exigeant « eund » *plus* un autre mot. Le motif a été ajouté côté
référentiel, et les deux se classent désormais en `euind` — vérifié sur les **535** questions de
l'index, où un seul autre classement bouge, et vers le **même** constat, en gagnant en
confiance. Ce qui reste à trancher est leur **n° d'article**, et l'index le dit maintenant dans
un compartiment `_sans_article` au lieu d'écarter ces questions en silence.

Deux détails du relevé, portés tels quels :

- **Deux orthographes.** Dix territoires écrivent « Entretien et réparation **!** » avec une
  espace avant le point d'exclamation ; **T1 et T10** l'écrivent sans. Une question se cite,
  elle ne se corrige pas.
- **T6 et T7 citent trois articles** chacun — `ARTICLE 26 / 40 / 47` et `ARTICLE 33 / 48 / 56` —,
  les seuls du corpus pour une question unique. Et **T12 les écrit à l'envers** :
  `ARTICLE 51 / 33`.

Et une seconde affirmation du dépôt tombe au passage. `EntretienRules.PretraitementAbsentDuPlan`
disait : « le bac à graisse et le séparateur à hydrocarbures ont leur propre article d'entretien
dans chaque règlement — et **AUCUN SYMBOLE** dans le gabarit ». C'était vrai ; `COTATION SYMbole`
les pose depuis. Le mode les compte, et le texte est corrigé dans le code avec son témoin au
banc.

Pour le reste, **rien n'est recalculé** : l'ordre vient de `ENTretien`, l'auto-curage de
`CUrage`, les observations de `ITV`, les désordres de `DEFauts`. Et aucune fréquence n'est
inventée — le référentiel n'en porte aucune, et le dépouillement de `EntretienRules` l'avait
établi mot par mot.

### Le `Δ` est impossible

L'app écrit `ΔH = −0.45 m`. Le gabarit AROD ne porte **aucun caractère au-delà de U+00FF** :
`Δ` (U+0394) et le signe moins `−` (U+2212) en sont. Rien ne prouve que ses styles de texte
sauraient les rendre, donc l'extension écrit **`dH = -0.45 m`** — le `d` du calcul
différentiel, et le tiret ASCII. Troisième fois que ce plafond impose un écart, après les cotes
de profondeur et les changements de section.

### Deux détails qui se voient à l'usage

- **le zéro n'a pas de signe.** Un dénivelé de −0,001 m arrondi à deux décimales est nul : le
  signe se lit sur la valeur **arrondie**, sans quoi le libellé porterait `dH = -0.00 m` ;
- **le point décimal est imposé.** Un dessin partagé ne doit pas changer de libellé selon les
  réglages régionaux de qui l'ouvre. Le banc le prouve en plaçant une culture à virgule
  décimale, avec un témoin qui vérifie que la culture mord bien — sinon le test ne prouverait
  rien.

## Ouvertures : `PORTE` et `OUVERTURE`

La fonctionnalité qui sépare un outil de bâtiment d'un outil de dessin. Dans Revit comme
dans ArchiCAD, une porte est **hébergée** par son mur et le perce.

Sélection du mur → longueur (celle du bloc, ou saisie pour une baie) → position (métrage ou
point cliqué) → côté du débattement. Le mur est **retracé en deux tronçons** séparés par le
vide de l'ouverture, par le même code que la commande de tracé : les bouchons de contour des
deux bouts sont exactement les **jambages**. Pas de découpage de polygone, donc pas de
nouveau code géométrique — et les murs courbes sont percés aussi bien que les droits, les
deux morceaux restant des arcs du même cercle.

### Ce que j'ai dû mesurer, et pourquoi ça change tout

Les cinq blocs de porte du gabarit sont **définis mais jamais insérés** — comme
`R02Rectangle`. Le gabarit donne donc leurs noms, mais ni le calque ni la convention de pose.
Trois choses ont été relevées **directement sur leur géométrie** :

| Bloc | Nom du vantail | Percement **mesuré** |
|---|---|---|
| `Porte73 avec symétries` | 73 cm | **0,81 m** |
| `Porte83 avec symétries` | 83 cm | **0,91 m** |
| `Porte93 avec symétries` | 93 cm | **1,01 m** |
| `Porte double` | — | **1,54 m** |

- **la largeur n'est pas celle du nom** : c'est le vantail **plus 8 cm d'huisserie**. Déduire
  0,73 m du nom `Porte73` aurait percé 8 cm trop court, sur chaque porte du plan ;
- **l'origine du bloc est au jambage gauche**, pas au milieu (étendue X de 0 à la largeur).
  Insérer au milieu de l'ouverture décalerait la porte d'une demi-largeur ;
- **le Y va de 0 à 0,07** : l'huisserie est dessinée pour une **cloison de 7 cm**, ce que
  confirme la description du bloc (« Porte largeur 73 pour cloison de 7 »). Le Y=0 est donc
  une **face** du mur, pas son axe — d'où le décalage d'une demi-épaisseur à l'insertion.

**La limite, dite et non masquée.** Sur un mur plus épais que 7 cm, les traits d'huisserie du
bloc ne traversent pas l'épaisseur. La commande **le signale**, et ne redimensionne **pas** le
bloc : mettre une porte à l'échelle déformerait le vantail et son arc de débattement. Le
percement du mur, lui, est exact quelle que soit l'épaisseur.

`PORTE CF Ventousée` est **exclue** du placement automatique : son origine n'est pas à un
jambage et sa géométrie enjambe l'origine (X de −0,43 à 1,00, Y négatif). La placer
demanderait une convention que le gabarit ne donne pas.

**Le calque** est celui du mur percé — la charte n'a aucun calque de menuiserie, et une porte
appartient au plan de son mur. C'est un défaut raisonné, pas un calque inventé.

### Trois refus plutôt qu'un mur faux

1. **l'ouverture dépasse** d'un bout → refusée, et la commande annonce l'intervalle de
   métrage acceptable. On ne la recentre **pas** d'autorité : l'utilisateur a visé un endroit,
   et déplacer sa porte sans le dire serait pire que de refuser ;
2. **elle couvre tout le mur** → il ne resterait rien ;
3. **moins de 5 cm** → ce n'est plus une ouverture.

Une ouverture qui commence **exactement au bout** du mur est acceptée : il n'y a alors pas de
morceau amont, et c'est la bonne réponse — une porte en extrémité de mur existe.

## Aménagement extérieur : muret, clôture, bordure

Les trois natures que l'outil Mur de l'app porte en plus des murs
(`KIND_DEFAULTS` de `data/arod-wall-config.js`). **Toutes les valeurs viennent de là** —
aucune n'est de mon cru.

| Commande | Épaisseur | Hauteur | Matériau | Dessin |
|---|---|---|---|---|
| `MURET` | 0,20 m | 0,80 m | béton | **comme un mur** : contour en onglet, arcs, justification, largeur variable, guides |
| `CLOTURE` | 0,05 m | 1,50 m | grillage | **axe seul** + un poteau (cercle r 0,04 m) tous les 2,5 m |
| `BORDURE` | selon le type | selon le type | béton | **axe** + côté de chute décalé + le type écrit au milieu |

**Le calque : `A800-AMENAGEMENT EXTERIEUR`.** Ce n'est pas un choix de ma part — l'app
**exporte déjà** ces trois natures vers exactement cette chaîne (`DXF_LAYER_AMENAGEMENT`), et
elle fait partie des 27 calques du gabarit. Les trois partageant un seul calque, ce sont les
XData (`AUTOCADEXT_AMENAGEMENT` : nature, épaisseur, hauteur, type) qui permettent de les
distinguer ensuite. C'est le prix du choix de tout mettre sur `A800`.

**Pourquoi le muret est dans `WallCommands` et les deux autres non.** L'app rend la clôture et
la bordure en **axe simple**, pas en contour à deux faces (`_clotureOf` / `_bordureOf` de
`arod-elemlin-render.js`) — un grillage de 5 cm n'a pas d'épaisseur sur un plan, son épaisseur
sert au repérage. Le muret, lui, est bien un mur bas : il hérite donc gratuitement de tout
l'outil Mur.

### Les poteaux de clôture

Trois règles reprises de `_renderCloture`, et chacune a sa raison :

- la répartition suit la **longueur développée** — un arc compte pour son arc, pas pour sa
  corde, sinon les poteaux se resserreraient dans les virages. Le banc le vérifie sur un quart
  de cercle : le poteau du milieu tombe à 45° **sur le cercle**, là où une répartition sur la
  corde l'aurait mis en (0,5 ; 0,5) ;
- les abscisses valent `k · espacement` **exactement**, recalculées et non accumulées : une
  addition répétée dériverait sur une longue clôture. Sur 100 m tous les 10 cm, le 1001ᵉ
  poteau tombe pile à 100 ;
- sur un tracé **fermé**, le poteau de l'abscisse totale est celui du départ : il n'est pas
  doublé.

Un espacement absurdement fin rend **aucun** poteau plutôt que de noyer le dessin : c'est une
saisie fautive, pas une clôture.

### Le catalogue de bordures

Quatorze types (`T1`…`T4`, `A1`, `A2`, `P1`, `P2`, `CS1`…`CS4`, `I1`, `pierre`), avec leurs
épaisseurs et hauteurs.

> **Sur la norme.** L'app documente ces valeurs comme **indicatives**, reprises de la v1.31.
> La norme **NF P 98-302 est payante** : cette table ne la reproduit pas, elle est celle que
> l'écosystème porte déjà, et c'est à ce titre qu'elle est reprise. La commande le dit à
> l'écran. Pour un ouvrage à coter, c'est la norme qui tranche, pas cette table.

Le banc contrôle aussi que les quatorze codes sont **tapables** dans une invite AutoCAD — ni
espace, ni accent, et tous distincts. Un mot-clé fautif n'est refusé qu'à l'exécution.

## Ce que l'app fait et que l'extension ne fait pas

C'est ta liste. Chaque ligne existe **déjà** dans `arod-ecosystem` : le port est du travail
de transcription, pas de conception.

| Fonctionnalité | Où elle vit dans l'app | Ce qu'il faut porter |
|---|---|---|
| ~~Changer la **largeur** en cours de tracé~~ | — | ✅ **fait** — touche `L` |
| ~~**Justification** axe / intérieur / extérieur~~ | — | ✅ **fait** — touche `J`, et `I` pour inverser |
| ~~**Murs courbes**~~ | — | ✅ **fait** — touche `A`, arcs tangents, offset concentrique |
| ~~**Lignes de guidage**~~ | — | ✅ **fait** — touche `G`, aperçu dynamique |
| ~~**Changer Ø ou matériau en cours de route**~~ | — | ✅ **fait** — touches `D` et `M` |
| ~~**Défauts** (étiquette au clic ou à une distance donnée, plusieurs d'un coup)~~ | `modules/arod-defaut-severite.js`, `arod-obs-*` (catalogue, filtres, icônes) | ✅ **fait** — commande `DEFAUT`, calque `A700-OBSERVATIONS` |
| ~~**Offset** à 10 cm d'un mur ou d'une canalisation~~ | — | ✅ **fait** — commande `OFFSETAROD` |

Le HUD de l'app dit tout le modèle d'interaction en une ligne, et c'est la cible à viser :

```
[T]ype [W]largeur [F]2Faces [M]esurer [J]ustif [I]nverser [A]rc [C]Fermer [Bksp] [G]uides [Entrée]
```

Tout y est désormais couvert, **sans exception** : `[F]2Faces` et `[T]ype` étaient les deux
derniers, et ils sont portés — voir [`T` et `D`](#t-et-d--les-deux-dernières-touches-du-hud-de-lapp).
Le `[F]` devient `[D]` ici, `F` étant déjà `Fermer`.
`[M]esurer` est `COTATION`, qui en fait plus : une cote associative, et le triplet du réseau.

## Agents et skills de l'écosystème

`arod-ecosystem` compte **50 agents** (`agents/*.md`) et **23 skills** (`skills/*/`). Ceux qui
touchent au dessin :

| Rôle | Nom | Ce qu'il fait |
|---|---|---|
| Agent | `arod-plan-dessin` | dessin de plan, chef d'orchestre |
| Agent | `arod-plan-dessin-archi` | bâti : murs, cloisons, ouvertures |
| Agent | `arod-plan-dessin-reseaux` | canalisations et ouvrages |
| Agent | `arod-plan-dessin-vrd` | voirie et réseaux divers |
| Agent | `arod-3d-cao` · `arod-plan-3d` | volumes, iso |
| Agent | `arod-plan-dwg` · `arod-plan-pdf` · `arod-plan-image` · `arod-plan-lidar` | entrées de plan |
| Agent | `arod-biblio` | recherche normative et fabricants |
| Agent | `arod-pieces` | bibliothèque produits par matériau et diamètre |
| Agent | `arod-test` · `arod-mainteneur` | recette et dette |
| Skill | `arod-plan-cad` | logique métier du plan, scripts LISP/DXF |
| Skill | `arod-plan-genere` | génération de plan (`genere_plan.py`) |
| Skill | `arod-plan-lecture` | relecture (`profondeurs.py`, `lire_dxf.py`) |
| Skill | `arod-pieces` | référentiel produits (`bibliotheque_produits.json`) |
| Skill | `arod-conventions` | vocabulaire contrôlé, territoires |

**Où sont les diamètres.** Ce paragraphe citait `arod-ecosystem/data/diametres_canalisations.md`
comme leur référentiel. **Ce fichier n'existe pas** — vérifié dans le dépôt. Les séries sont
dans `DiametresRules`, chacune avec la norme qui la fonde ; les pièces du commerce sont dans
`skills/arod-pieces/references/bibliotheque_produits.json`.

## Le banc de test

```
dotnet run --project tools/Tests/Tests.csproj
```

**10641 vérifications**, code de sortie 1 dès qu'une échoue. La CI le lance à chaque poussée,
avant l'inventaire des commandes.

Il ne référence **pas** `AutoCADExtensions.dll` : il **compile directement** les fichiers de
règles, qui sont purs. C'est ce qui lui permet de tourner sur n'importe quelle machine — sans
AutoCAD — tout en testant le vrai code et non une copie qui pourrait dériver.

Ce qu'il couvre :

- **les calques** : toute combinaison effluent × situation tombe dans les 27 du gabarit, et
  les 20 noms inventés d'avant sont explicitement refusés ;
- **les étiquettes** : format `%%C` pour un attribut, caractère `Ø` pour un MTEXT, et la même
  convention entre `CANALISATION` et `COLONNE` ;
- **les tailles de bloc** : Ø → bloc de colonne, cote → bloc de regard, plafonnement signalé ;
- **les murs** : justification, cumul des changements de largeur, côté cliqué prioritaire,
  raccord en onglet, **contour d'un tronçon** (aire = longueur × largeur à l'onglet près),
  **découpage en tronçons**, **patchs de raccord** (patch à un angle, aucun patch sur un tracé
  droit, chanfrein quand l'onglet part trop loin), enveloppe convexe et ses dégénérescences,
  seuil d'angle ;
- **les murs courbes** : un quart de cercle unité dont le centre, le rayon et les tangentes sont
  connus d'avance sert de référence — bulge `tan(π/8)`, offset concentrique qui conserve ce bulge,
  rayons 0,9 et 1,1 pour un mur de 20 cm, bouchon de 0,20 m, arc par trois points, jonction
  tangente sans raccord, chanfrein sur un repli à 180°, et les offsets qui **n'existent pas**
  (rayon atteint, segment inversé) ; les 24 combinaisons forme × côté × distance où
  `MurArc.Offset` doit concorder avec `MurRules.DecalerTrace` ;
- **la géométrie à l'échelle d'une voirie** : un quart de cercle de rayon 50 avec une voie de
  7 m donne deux bords concentriques à 46,5 et 53,5 m, bulge conservé des deux côtés, contour
  fermé portant bien des arcs, longueur développée égale à 50·π/2 ; à rayon 3 le bord
  **intérieur n'existe pas** alors que l'extérieur existe toujours, et pile à la demi-largeur
  il dégénère — la base géométrique du refus opposé à la saisie ;
- **les lignes de guidage** : directions modulo 180°, dédoublonnage à 0,5° (y compris
  179,8° absorbée par l'horizontale), accrochage angulaire avec retournement vers l'arrière
  et distance conservée, alignements X et Y indépendants puis combinés en coin, prolongement
  seulement **au-delà** du bout d'une face, priorité du X sur le prolongement, intersection
  direction × alignement, le garde-fou des 3 × tolérance vérifié **des deux côtés** (écarté
  avec la tolérance réelle, accepté avec une tolérance énorme — ce qui prouve que la face
  était bien trouvée), plafond de récolte, et le geste complet de refermeture d'un rectangle
  sur son premier point ;
- **l'offset** : côté du clic (segment le plus proche, projection bornée), décalage en onglet,
  colinéaires, sommet double recopié, et **l'accord des deux offsets** du dépôt sur
  40 combinaisons ;
- **le profil en long** : le cheminement dans le réseau (l'ordre des étapes, la branche
  latérale, le chemin du moins de tronçons quand un raccourci existe, et l'**absence** de
  chemin à contre-courant — le sens des canalisations compte), la reconnaissance du regard de
  limite de propriété par type **et** par nom, les cotes sans caractère au-delà de U+00FF, la
  graduation qui ne dépasse jamais dix repères sur onze longueurs d'essai, les métrages
  cumulés, et la **pente réelle** — y compris négative, qui est tout l'intérêt du contrôle,
  et son accord avec la pente saisie sur un réseau calé à diamètre constant ;
- **la pente par tronçon** : le piège du NaN (`Math.Abs(NaN − 2) > 1e-9` vaut **faux**, donc
  une comparaison naïve manquerait la frontière entre « pas de pente » et 2 %), le changement
  de pente seul qui ouvre une portion, la pente apparue, la pente nulle distincte d'une pente
  absente, le cumul diamètre + pente en une seule frontière, et le fait qu'un changement de
  pente ne s'annote **pas** — l'app ne produit d'observation que pour la section et le
  matériau ;
- **le fil d'eau** : la formule du fascicule 70 (pente seule, diamètre seul, les deux), le
  raccord couronne contre couronne **dans les deux sens** (agrandir enfonce, réduire remonte),
  une branche de trois regards, le choix du **pire** amont et sa propagation au-delà,
  l'indépendance à l'ordre de déclaration, le verrou qui contraint l'aval sans être écrasé,
  les formes de réseau dégénérées (isolé, orphelin, bouclé, bout inconnu, longueur négative),
  l'insensibilité à la casse des repères, et la tolérance de raccord ;
- **les ouvertures** : les largeurs de percement **mesurées** (et l'écart constant de 8 cm
  d'huisserie, qui montre que la mesure est cohérente), les noms de bloc exacts, l'invariant
  « amont + ouverture + aval = le mur », la porte en extrémité qui ne laisse pas d'amont, le
  percement d'un mur **courbe** dont les deux morceaux restent sur le cercle, le point
  d'insertion décalé d'une demi-épaisseur de part et d'autre, et les dix refus de bornes ;
- **les sous-chemins** : la longueur de `[0 ; d]` vaut `d` pour sept valeurs de `d`, la
  portion centrale d'un arc reste sur son cercle, et la tangente au métrage (0°, 90°, puis
  90 / 135 / 180° le long d'un quart de cercle) ;
- **les canalisations courbes** : la longueur développée d'un collecteur droit-puis-courbe,
  le découpage qui **ne perd rien** (la somme des longueurs des portions redonne celle du
  tracé — et le même calcul en ignorant les bulges serait plus court, ce qui donne du mordant
  au contrôle), et un métrage en pleine courbe qui tombe bien **sur l'arc** ;
- **les changements en cours de route** : découpage en portions homogènes, frontière
  partagée par les deux portions, cumul de deux changements, dernier gagnant au même
  segment, et les trois cas qui **ne coupent pas** (valeurs identiques, changement vide,
  segment inexistant) ; les codes `AUG`/`RED`, les textes, l'ordre section-puis-matériau,
  et un contrôle qu'aucun caractère ne dépasse U+00FF ;
- **l'aménagement extérieur** : les valeurs des trois natures contre `KIND_DEFAULTS`, le
  calque contrôlé présent dans les 27 du gabarit, la répartition des poteaux sur un tracé
  droit / coudé / **en arc** (le poteau du milieu tombe sur le cercle, pas sur la corde),
  l'exactitude des abscisses sur 1001 poteaux, le non-doublement sur un tracé fermé, les
  refus (espacement absurde, longueur nulle), les 14 types de bordure et le fait que leurs
  codes soient tapables dans une invite ;
- **le métrage** : longueur développée, insertion dans un segment droit et **dans un arc**
  (les deux moitiés gardent le centre et le rayon), le sommet existant désigné au lieu d'être
  doublé, et les quatre refus de bornes ;
- **les défauts** : les treize libellés du vocabulaire contrôlé avec leurs accents, les
  mots-clés tapables dans AutoCAD (ni espace, ni accent, tous distincts), l'étiquette
  multiligne, la sévérité hors bornes ignorée, et le **métrage le long du tracé** avec son
  plafonnement signalé ;
- **les étages** : les niveaux lus dans les noms (`RDC`, `R+1`, `R-2`, le sous-sol, et les
  noms non reconnus qui ne rendent **aucune** altitude), le tri par altitude croissante avec
  les non-cotés en dernier et sa **stabilité**, les noms refusés (vides, trop longs, avec un
  caractère interdit dans un nom AutoCAD), le niveau de référence d'un profil (le RDC coté
  gagne même s'il n'est ni le plus bas ni le premier, sinon le plus bas coté, et `Rez` qui
  n'est **pas** `RDC`), les libellés relatifs de profil dans les deux sens avec leur tiret
  ASCII, et le niveau le plus proche d'une altitude ;
- **la cotation** : les quatre cas du banc de l'app rejoués tels quels (horizontale pure,
  pente 2 % descendante, vertical pur sans pente, refus), le seuil de portée de part et
  d'autre, le fait que le signe de la pente vienne du **dénivelé** et non du sens de cotation
  (coter vers la gauche en s'enfonçant descend quand même — sans la valeur absolue au
  dénominateur on lirait l'inverse), l'inversion de l'**ordre** qui, elle, oppose bien la
  pente, l'accord exact avec `CoupeRules.PenteReelle`, la courbe plus douce que la corde à
  dénivelé égal, les libellés dans les deux sens, le dénivelé nul écrit sans signe, la pente
  qui disparaît du libellé quand elle n'existe pas, l'absence de `Δ` et de `−`, le zéro
  négatif évité sur les deux nombres, et le point décimal tenu sous une culture à virgule ;
- **les branchements** : les 8 types dans l'ordre de `BRANCH_TYPES`, les 19 qualificatifs en
  5 groupes avec leurs libellés et leurs tailles, les 12 orientations, le code AROD rendu
  pour les deux culottes et **null** pour les six autres types (le catalogue n'en a pas),
  le numéro refusé au-delà de `z`, le libellé simple dans ses cinq formes de parties
  manquantes, **l'ordre différent du double sur le même jeu de données**, les deux libellés
  d'une culotte double à lettres consécutives dont chacun garde SON orientation et SES
  qualificatifs, la numérotation automatique (le plus grand gagne, la lettre ne compte pas,
  plusieurs branchements sur une seule étiquette `\P`, un défaut qui ne compte pas), le côté
  en plan pour les douze heures dont **12h et 6h qui n'en ont aucun**, et le plafond U+00FF
  tenu à la fois sur les libellés, les types et les qualificatifs — ces derniers devant
  rester accentués, ce que le banc vérifie aussi ;
- **le raccordement** : les quatre couples de bouts avec leurs retournements, le couple le
  plus proche qui gagne même s'il demande un retournement, la préférence pour celui qui n'en
  demande aucun à égalité, la tolérance pile dessus et juste au-delà (et son égalité avec
  celle du fil d'eau), les refus de données — Ø, matériau, pente dont **le piège du NaN**, et
  les trois à la fois — la fusion de deux droits qui n'écrit le joint **qu'une fois**, les
  **arcs conservés** de part et d'autre du joint avec leur signe, un second tronçon retourné
  dont les bulges sont **négués et renversés**, l'invariant de **longueur développée** (somme
  des deux plus l'écart) avec le contrôle qui prouve qu'ignorer les bulges raccourcirait, et
  les six refus de bornes ; et la **rotation des plaques** — l'étendue projetée à 0°, 90° (où
  les deux s'échangent) et 45°, ses bornes sur six angles, son indifférence au signe et au
  demi-tour, le jour qui **s'élargit** quand les plaques se mettent de travers dans le bon
  sens, le débord qui augmente dans les deux directions à 45° mais où 90° fait rentrer
  **mieux** dans l'axe et **moins bien** en travers, et l'invariant du débordement total qui
  tient encore avec une rotation ;
- **la voirie** : le calque des quatre natures appartient aux 27 et vaut `A800`, les six
  anciens noms restent refusés, et c'est bien le **même** calque que celui de `BORDURE` — le
  précédent qui a tranché ; le marquage admis sur une route et une rue, refusé sur un chemin
  et un parking ; les mots-clés tapables dans AutoCAD (ni espace, ni accent) et relisibles
  dans les deux sens, y compris le refus d'un mot-clé inconnu ;
- **les hachures de mur** : les deux motifs (`SOLID` du gabarit, `ANSI31` à 45°), la rotation
  **nulle** parce qu'`ANSI31` est déjà à 45°, l'espacement de base **3,175** vérifié contre
  les **deux** échelles observées dans le gabarit (0,05 → 0,159 m sur `A600` et 0,1 → 0,318 m
  sur `A002-CADASTRE`), le fait que l'espacement retenu soit plus large que le 0,12 de l'app
  — et que ce soit assumé — les trois calques présents dans les 27, distincts, différents de
  ceux des murs, avec l'**espace** d'`AH2` et les tirets d'`AH1` et `AH3`, les mots-clés
  tapables et relisibles, et le libellé qui donne l'espacement réel au point décimal ;
- **les fosses** : les 13 constats du classeur maître avec leurs articles, l'**absence de
  `T3`** qui est celle de la source, la forme `ART 2.5` gardée telle quelle, les **trois**
  formulations distinctes du constat, l'absence de repli sur un territoire par défaut, les
  emprises rectangle et ronde avec leurs surfaces et leurs six refus de côtes, l'étiquette
  avec et sans article, le bassin qui n'en porte **jamais** même avec un territoire, et les
  deux messages de refus qui citent bien les renvois de l'écosystème et les préfixes de repère
  existants ;
- **les diamètres** : les huit séries sourcées, chacune avec des DN, une source, un type de DN
  déclaré, **strictement croissante** et en millimètres entiers ; les `135` et `180` du relevé
  du gabarit que `NF EN 877` **n'a pas**, vérifié dans les deux sens ; le PP sous `1852-1` et
  **pas** sous `1451-1` ; les quatre matériaux sans série dont le message explique l'absence et
  dit que le Ø reste libre ; la **situation** qui change la série du PVC (le 32 réservé à
  l'élévation, le 630 à l'enterré) et qui ne change rien à la fonte ; le plus proche dans les
  deux sens, au-delà des bornes, pile au milieu, et chaque DN qui est son propre plus proche ;
- **la zone d'enrobage** : la hauteur comme somme des **trois** grandeurs connues — avec
  le témoin que le lit vient de `LitDePoseRules` et le remblai initial de
  `CouvertureRules`, sans redéclaration —, la section de tuyau **effectivement retirée**
  et vérifiée à `πr²` près sur deux diamètres, la section négative ramenée à zéro plutôt
  que propagée, le volume vérifié à la main sur un ordre de grandeur, la hauteur rendue
  **même sans volume** (les deux ne viennent pas des mêmes données), le seuil du remblai
  initial à la borne exacte avec l'**accord prouvé** avec `COTATION Couverture` de part et
  d'autre, le pluriel irrégulier de « remblais initiaux insuffisants », le zéro sans signe,
  le plafond U+00FF, la distinction **ignoré / déduit** vérifiée dans le texte lui-même, et
  le parallèle avec le grillage sur les deux manques de prix ;
- **le remblai proprement dit** : le **pavage** de la fouille prouvé sur un balayage de
  **60 cas** — enrobage plus remblai égale profondeur de fouille, au `1e-9` —, avec le
  contre-exemple qui le rend non trivial (le sol dur épaissit l'enrobage **et** approfondit
  la fouille du même montant, le remblai ne bouge pas), la hauteur négative **non corrigée
  en zéro** pour que le cas reste visible, la moyenne strictement **entre** les deux bouts
  et égale à leur demi-somme avec la preuve que chaque bout seul minorerait ou majorerait,
  la section **pleine** vérifiée à `πr²` près contre celle de l'enrobage, le déblai égal à
  la somme des deux zones en volumes, les **deux hauteurs** qui ne disent pas la même chose
  (suffisant en moyenne, trop mince à un bout), la place du grillage **constante** sur
  quatre couvertures et son seuil qui coïncide avec celui de `COTATION Grillage`, le volume
  rendu `NaN` et **jamais zéro** quand il n'y a pas de remblai, l'accord prouvé avec
  `COTATION ENrobage` de part et d'autre du remblai initial, les trois exigences de
  compactage nommées **comme non contrôlées ici**, le refus de chiffrer la réutilisation des
  déblais, et le plafond U+00FF ;
- **le compactage** : les **trente premiers multiples exacts** de 0,20 m qui ne produisent
  pas la couche de trop du `ceil` sur un flottant, l'arrondi au-dessus vérifié de part et
  d'autre d'un multiple, la dernière couche qui **refait la hauteur** avec les couches
  pleines sur six hauteurs, la dernière couche **pleine** et non nulle sur un multiple
  exact, le **balayage de 151 centimètres** prouvant que la méthode adaptée est déduite du
  verdict de couverture et coïncide exactement avec les 0,80 m, le seuil pris **pile** et à
  un centimètre près, les deux comptes de zone qui dépassent d'**au plus une couche** le
  compte d'un bloc, le blindage sans couche de remblai qui n'annonce **aucun** retrait, la
  dernière couche pleine **non écrite** parce qu'elle n'apprend rien, le singulier des
  retraits, la **source** des 20 cm nommée comme bordereau et **pas** comme F70-I avec son
  autorité relativisée, la correction de `REMblai` vérifiée **dans les deux sens** (l'ancien
  texte absent, le nouveau présent), et le plafond U+00FF ;
- **l'évacuation des déblais** : le **témoin de définition unique** — le terrassé est le même
  nombre que le déblai de `RemblaiRules` sur 27 combinaisons —, le **témoin d'arrondi** qui
  prouve dans les deux sens que 15 m³ donnent 17 m³ au devis chez Excel et 16 avec
  `Math.Round` nu, les **vingt-cinq** multiples exacts de 6 m³ sans benne de trop, l'écart de
  **7 bennes** sur 100 m³ entre terrassé et foisonné qui chiffre l'enjeu de l'ambiguïté de la
  source, les 27 % qu'une confusion des deux coefficients coûterait, la quantité du devis
  encadrée **entre** le terrassé et le foisonné, le coût pris sur la quantité du devis et non
  sur le foisonné, les jours **non arrondis** parce que le classeur ne les arrondit pas, le
  volume nul jugé `Indeterminee` et non `Calcule`, la ligne qui n'invente **ni foisonné ni
  benne** quand le volume manque, le singulier de « 1 benne », les deux **corrections**
  vérifiées dans leur texte (le réemploi tranché par le devis, les jours déduits de la
  cadence), la divergence de boisage **1,4 m / 1,30 m** signalée avec la preuve que
  `TrancheeRules` n'a pas bougé, et le plafond U+00FF ;
- **la réfection de surface** : les **trente et un** entiers exacts qui ne gagnent pas un
  mètre carré au `ROUNDUP`, les deux arrondis du classeur **opposés** sur un cas (au-dessus
  pour la surface, au plus proche pour le terrassement), le **témoin d'addition** des deux
  prix du pavé avec les deux erreurs chiffrées (−55 € en ne prenant que la fourniture,
  −100 € que la pose), les cinq finitions sans prix rendues `NaN` et **jamais zéro**, les
  deux ou trois passages au devis et le fait que le carrelage en ajoute **exactement un** à
  la dalle, les avertissements de divergence accordés en nombre (« les deux » / « les
  trois »), la surface × profondeur qui refait le **volume terrassé** de `DeblaiRules`,
  l'épaisseur manquante qui n'empêche **que** le béton, le défaut de finition qui n'est
  surtout **pas** la dalle, l'asphalte qui ne se laisse pas saisir comme finition,
  l'aller-retour des six mots-clés avec casse et espaces, leur unicité, et le plafond
  U+00FF ;
- **l'installation de chantier** : le **refus** vérifié dans son propre texte (la
  signalisation absente, le faux ami des « cônes » désamorcé, l'autorité réelle nommée), les
  trois habilitations déclenchées **une par une** puis ensemble et **dans l'ordre du nota**,
  le témoin que les seuils d'accès humain sont **empruntés** à `RegardCoteRules` et non
  redéfinis — vérifié à 1000, 800, pile 800, 799 et sur un 1200 × 600 où la **petite cote
  gouverne** —, le harnais compté comme descente confinée, `CATEC` et `SS4` qui **survivent**
  à un réseau tout en élévation là où `AIPR` tombe, un code matériau qui *contient* `FC` sans
  l'être, un matériau inconnu qui n'est **pas** une présomption d'amiante, les deux bornes de
  la fourchette **incluses**, le forfait non renseigné qui ne se commente pas, le pluriel
  accordé dans chaque explication, et le plafond U+00FF ;
- **le récolement** : le témoin du **type de ligne** — accordé pour `ByLayer`, `ByBlock` et
  un nom vide, refusé pour un enterré en trait plein *et* pour une élévation en `CACHE`,
  refusé aussi pour `CACHEX2` qui n'est pas le motif, et **les deux noms** de la ligne
  continue acceptés —, le tracé **supposé** qui n'attend rien quel que soit son motif, le
  motif attendu **emprunté** à `TypesDeLigneNoms` et non recopié, les huit pièces qui ont
  toutes un nom, une raison et un remède nommant une **vraie commande**, l'ordre de lecture
  qui met le raccordement en tête et la donnée avant son dessin, sans oubli ni doublon,
  les repères **tronqués à huit** avec le reste compté et accordé en nombre, un plan vide
  qui n'est **pas** « complet », un manque enregistré à **zéro** qui ne rend pas incomplet,
  un même repère compté deux fois mais listé une, un repère vide qui compte sans encombrer
  la liste, le « complet » qui **ne vaut pas quitus**, et le plafond U+00FF ;
- **les essais de réception** : le **facteur de chaîne** prouvé égal à **1,40 exactement**,
  les deux prix de devis calculés par la chaîne du classeur (1 300 → **1 820**, 732 →
  **1 030**), le multiple exact de dix qui **ne gagne pas** une dizaine et le revient voisin
  qui monte bien à la suivante, la marge en **division** chiffrée à 11,1 % contre le 10 %
  d'un `×1,10` et le 1 % que la confusion coûterait, le périmètre qui **n'invente pas** de
  mètres quand la longueur manque et ne mentionne CATEC que s'il y a une descente, les
  singuliers de « 1 tronçon » et « 1 ouvrage », la réserve « le nombre d'essais n'est pas
  déductible » vérifiée **dans le texte**, le désaccord d'arrondi de la source signalé avec
  ses deux formes, la **source tronquée** du nota météo dite sans être complétée, le témoin
  arithmétique du pavé à **223 €/m²** et de ses 44 % d'écart, et la preuve que les deux
  passages précédents **gardent** leurs chiffres de revient — seule l'étiquette était
  manquante ;
- **le vocabulaire d'ITV** : les **treize libellés et trois familles** confrontés **un par
  un** à la liste du référentiel recopiée au banc, dans son ordre, les seize mots-clés
  tapables et distincts, les libellés qui portent leurs accents **tout en** tenant sous
  U+00FF, la casse ignorée mais **pas les accents** (« depot dur incruste » refusé,
  « dépôt dur incrusté » accepté), le singulier « fissure » qui ne passe pas pour
  « fissures », la sévérité lue aux seules formes 1 à 5 et **toute autre parenthèse
  conservée** (`casse (amont)`, `casse (3/4)`), ce que `DEFAUT` pose vérifié **entièrement
  conforme** et sa sévérité relue, la découpe `\P` / retours / lignes vides, les six lignes
  fautives citées avant comptage avec les accords de nombre, le périmètre sans mètres
  inventés ;
- **le marquage des observations** : la couverture **fiable** quand tout est marqué et
  **incomplète** dès qu'**une seule** annotation ne l'est pas, les tronçons muets **nommés**
  et non seulement comptés, les six premiers cités avant comptage du reste, les accords de
  nombre sur les muets comme sur les non marquées, un compte incohérent (plus de couverts que
  de tronçons) qui **n'annonce aucun muet négatif**, le texte d'héritage qui dit les deux cas
  non marqués **comme non fautifs** et ne promet **aucun** rattrapage automatique, et la
  réserve capitale maintenue — « porter une observation » n'est pas « avoir été inspecté » ;
- **le curage** : la vitesse à pleine section vérifiée **à la main** sur quatre couples
  Ø/pente et **re-dérivée** depuis la formule, la croissance avec le diamètre *et* avec la
  pente, le **quadruplement de pente qui double la vitesse** (la racine carrée, prouvée), la
  pente nulle et la contre-pente rendues `NaN` et **jamais zéro**, le Ø 315 à 0,5 % qui bascule
  de **conforme en EU à sous le seuil en EP**, le Ø 125 à 1 % juste sous les 0,70 mais au-dessus
  du plancher, l'abrasion au-delà de 4 m/s qui **ne compte pas** comme un échec de curage,
  l'eau potable « sans objet » qui **prime** sur l'absence de données, les deux libellés de
  curage lus **par mot-clé** chez `DefautRules` avec la preuve qu'**aucun** des onze autres ni
  aucune famille ne déclenche la règle, les accents exigés et la casse ignorée, la liste des
  tronçons à curer dite **incomplète** dès qu'une observation n'est pas marquée — même quand
  elle est vide —, les 2 940 € de devis **calculés** par la chaîne de `EssaisRules`, le texte
  des trois unités qui **lit** ses quatre chiffres au lieu de les recopier, et le plafond
  U+00FF ;
- **l'ordre d'entretien** : les **trois témoins de concordance** — 80/50 m, 0,2 %/0,3 % et le
  regard à chaque changement — qui prouvent que le guide CEREMA tombe sur les mêmes nombres
  que trois contrôles déjà en place, la conversion `m/m` → `%` refaite à la main, le dépôt
  constaté qui **fait monter** un tronçon conforme mais **ne fait pas baisser** un tronçon
  soutenu, l'abrasion qui **ne monte pas** parce que l'écoulement nettoie, un dépôt sur un
  tronçon de géométrie inconnue qui classe quand même (le dépôt **est** un fait), l'ordre des
  priorités vérifié comparable, le soutenu affiché **avant** le renforcé, les lignes muettes
  pour l'entretien courant, les six tronçons nommés avant comptage, le classement dit
  **incomplet** dès qu'une observation de dépôt n'est pas marquée — avec le risque dit dans
  le bon sens, « classé trop bas » —, et l'inventaire de preuve du refus : les **trois seules**
  quantités de temps du corpus, dont le « tous les 80 m » désamorcé comme distance ;
- **la limite de propriété** : la **divergence d'appel** du recogniseur trouvée au banc et
  prouvée dans les deux sens (`RLP` reconnu comme **type** et pas comme **nom**, `BPE` par
  les deux voies), un nom qui *contient* `BPE` sans commencer par lui et qui est donc refusé,
  les deux voies essayées ici contre la seule de `COUPE`, le verdict « 0 ou 1 » du bordereau
  et le compte négatif qui ne plante pas, l'aval trouvé sur des listes parallèles avec casse
  et espaces ignorés, **sans doublon** quand deux canaux visent le même aval, des listes de
  longueurs différentes qui ne plantent pas, un aval vide non retenu, le RLP **terminus** qui
  n'a rien en aval — le cas attendu —, les **trois** cas du rapprochement plan/ITV dont la
  **contradiction** qui est signalée sans être tranchée, l'exception « un branchement et
  l'égout ne sont pas un équipement privé », le refus explicite de deviner la limite depuis
  une clôture, et le plafond U+00FF ;
- **le regard de branchement** : la reconnaissance **déléguée** reprouvée par ses trois voies
  (bloc `BPE`, repère `RLP`, nom « regard de limite de propriété ») et un `Regard 40x40` qui
  n'en est pas un, l'**exclusivité** des trois types rompue à deux comme à zéro — il en faut
  **exactement un** —, la précondition `Q004=Oui` vérifiée sur les quatre types dont
  l'inconnu qui ne suppose rien, les **deux regards en séparatif déclarés conformes** là où
  `LIMite` les condamnait, l'insuffisant quand il n'y en a qu'un, le compte **dit mais pas
  jugé** sans réseau public, le compte négatif qui ne plante pas, la séparativité où **la
  nature compte et non le nombre** (deux EU restent séparées), le mélange trouvé **dans les
  deux ordres d'arrivée**, l'eau potable et le réseau général qui n'en font **pas** un, la
  liste nulle qui ne plante pas, les deux seuils de diamètre avec le **pile au seuil** qui
  passe et le `NaN` qui rend « non contrôlable » et **jamais** « insuffisant », les quatre
  tailles tarifées toutes retrouvées au gabarit et le **compte de cinq sans prix**, le
  `100x100` qui ne prend **pas** les 700 € du `F1000` rond, le facteur de fourniture
  **1,53125** recalculé depuis `EssaisRules` et prouvé supérieur à celui d'un sous-traitant,
  le `ROUNDUP` qui ne majore pas un brut pile sur la dizaine, et le plafond U+00FF ;
- **le té de visite** : la reconnaissance qui passe **par les constantes** du gabarit et non
  par des chaînes retapées, le **siphon té compté dans les deux familles** et le siphon de
  **sol** dans aucune, la résolution des colonnes **par préfixe** avec un suffixe inventé qui
  passe quand même, les sept calques dont les **deux « supposé » qui ne donnent pas de
  nature** — ils disent que le tracé est supposé —, `EPM` lu comme EP **par son préfixe le
  plus long**, un 3-4-5 pour la distance et un `NaN` qui propage, la **pièce de la bonne
  famille préférée à la plus proche tout court**, le pile-à-la-tolérance qui passe, la
  tolérance négative ignorée, la descente sans nature qui **ne reçoit aucun verdict** mais dont
  la pièce la plus proche est dite quand même, les **quatre cellules vides du PVC CR8** et la
  ligne POLO 200 vide en entier, l'absence d'interpolation entre 100 et 125, `POLO / KAL XS`
  prouvé **inatteignable depuis les neuf codes de plan**, les **trois prix de fonte prouvés
  différents** pour le seul code `F`, la règle « aucune inversion » de la maison **rejouée sur
  les six colonnes**, le pas PP CR10 à **×6,5** mesuré contre ses voisins à moins de ×2, le
  devis **délégué** et prouvé identique à celui du regard, et le plafond U+00FF ;
- **le siphon de parcours** : la délégation **prouvée** plutôt que rejouée — la pièce attendue,
  le rapprochement, et le devis vérifiés identiques à ceux du té et du regard —, le té nu au pied
  d'une EP qui donne « mauvaise famille » et le siphon de **sol** qui ne compte pas, les
  **vingt-quatre lignes du Tableau 3** balayées et prouvées **strictement croissantes**,
  l'**aller-retour débit ↔ diamètre exact sur les vingt-quatre**, le pile-au-débit qui tient dans
  le même di, le `di 105` et le `di 210` hors tableau rendus en `NaN` et **jamais interpolés**,
  les 100 l/s au-delà du tableau **refusés plutôt qu'extrapolés**, le `0,05 × S` et les 2 000 m²
  qui débordent, les **cinq séries intérieures et les trois extérieures** lues chez
  `DiametresRules` avec le PP en élévation qui n'a aucune série, la réduction qui n'est **jamais**
  prononcée sur un diamètre manquant, l'étiquette `EU\PFØ100` relue **sur 5 codes × 6 diamètres**
  et le `P` de l'échappement MTEXT que le banc a attrapé, le `Ø0` refusé parce qu'un zéro n'est
  pas une mesure, la colonne POLO prouvée **vide en entier**, l'ordre des trois fontes prouvé
  **différent en Ø100 et en Ø125**, les trois siphons du bloc fourniture dont **aucun ne nomme le
  parcours**, et le plafond U+00FF ;
- **le siphon de sol** : les **quatre comptes de territoires** tenus au banc — 2 pour le
  raccordement EU, **12** pour le sous-sol, 3 pour le raccordement multiple, 2 pour le
  dispositif de retenue —, **VGP prouvé présent dans les quatre listes**, chaque entrée vérifiée
  porteuse de son article, la grille reconnue par ses blocs cotés **et** par son bloc dynamique
  mais le siphon de parcours **exclu** du relevé parce qu'il a son propre passage, le mélange
  EU/EP qui rend « Autre » et **jamais « EU »**, l'unitaire et l'eau potable qui rendent « Autre »
  aussi, l'EP dite **sous condition** d'intérieur et **jamais déclarée non conforme**, le
  raccordement multiple compté dès deux et le compte négatif qui ne plante pas, le panier haut
  prouvé plus cher que le bas, le clapet seul sur un siphon à 0 €, le devis **délégué** et prouvé
  identique à celui du té et du regard, et le plafond U+00FF ;
- **la grille avaloir** : **cinq délégations prouvées** plutôt que rejouées — reconnaissance,
  verdict de raccordement, fouille, barème d'accès et côté public —, le **20x20 de l'étiquette
  interne du bloc dynamique prouvé absent** du gabarit, le 70 écarté comme taille de *regard*,
  les **quatre tailles prouvées sans prix une par une** et le refus explicite de reprendre les
  100 € du regard 40x40, le 60 tarifé en regard **et pas** en grille, le barème d'accès rendu
  `SansObjet` sur les quatre tailles **et jusqu'à 120 cm** là où un *regard* de 120 est
  visitable, les **deux lectures de l'EU prouvées différentes** entre la grille et le siphon de
  sol, la descente lue différemment selon qu'elle est ou non en aval du RLP, les deux comptes de
  territoires — **2** et **11** — avec chaque entrée vérifiée porteuse de son article, T2 et VGP
  prouvés présents dans les **deux** listes, et le plafond U+00FF ;
- **la grille caniveau** : la longueur du bloc **2,4544 m** à l'échelle 1, doublée à 2, mise de
  moitié à 0,5, et **positive sur une échelle négative** — un miroir n'est pas une longueur
  négative —, l'échelle **nulle rendue en `NaN` et jamais en zéro**, les illisibles **exclues du
  total** et comptées à part, le `1 + 1e-12` qui ne déclenche pas l'alerte d'échelle, le **double
  comptage attrapé par le banc** — une insertion illisible ne figure plus aussi dans les échelles
  modifiées —, la pente **nulle comptée comme refoulement** et le signe prouvé identique à celui
  de `CoupeRules.PenteReelle`, les quatre données manquantes qui rendent « non contrôlable » et
  **jamais** un refoulement, le repère `C1` ambigu mais `C` seul, `C1b` et `Cave` refusés, les
  trois autres familles de repères non ambiguës, le prix **prouvé identique** à celui qu'`AValoir`
  avait relevé sans l'employer, le devis **délégué** et prouvé identique à celui du regard, et le
  plafond U+00FF ;
- **le regard de visite** : les **six contrôles déjà tenus vérifiés chez leurs propriétaires** —
  accès, 80 m, prix, RLP — plutôt que réécrits, la borne de cunette prise sur **la plus petite**
  des canalisations sortantes et l'ordre qui n'y change rien, un diamètre `NaN`, nul ou négatif
  **écarté et jamais compté à zéro**, un seul diamètre lisible sur deux qui reste « borne
  unique », l'absence de départ qui ne donne **aucune** borne, les cinq rôles dont **plusieurs
  départs qui l'emporte** même sans arrivée, les comptes négatifs ramenés à zéro, les **deux
  lectures du terminus prouvées différentes** selon qu'il est un RLP ou non, les **dix familles
  comptées et les deux orphelines nommées** — `tv` et `dauphin` —, les huit codes prouvés **tous
  distincts**, l'`OB05` du té prouvé appartenir à la famille `OB`, et le plafond U+00FF ;
- **le tampon** : les **douze attributs connus passés un par un** — trois au gabarit, neuf au
  LISP — et prouvés **tous sans tampon**, le reconnaisseur prouvé **non aveugle** sur `TAMPON`,
  `COTETAMPON`, `CTAMPON`, `TAMPONREGARD`, `TN` et `CT` mais fermé sur `FE` et `PROF`, le `FE` et
  le `PROF` prouvés **présents au LISP et absents du gabarit**, le « - » du gabarit compté comme
  **inconnu et non comme une valeur**, l'absence d'étiquette **distinguée** du « - » et
  prioritaire sur lui, la part de cotes en **`NaN` et non en zéro** quand il n'y a aucun regard,
  le constat central **présent dans le bilan même vide**, la virgule française **rejouée** sur
  `25,5` qui ne devient pas `2550`, le prix **délégué** et prouvé identique à celui du regard de
  branchement, et le plafond U+00FF ;
- **le pied de chute** : les **onze territoires comptés depuis les deux listes** — six « té »,
  cinq « dispositif » — et les **cinq articles « descentes de gouttières »** comptés comme preuve
  que la section EP est cohérente, le `Té pied de chute` **distingué** du té de visite et du
  siphon té alors que les trois satisfont la demande, la délégation à `TeVisiteRules` **prouvée
  identique** sur les trois blocs, le `sphParcours` nu et le siphon de sol **écartés**, le DN mini
  prouvé **pile au seuil conforme** à 100 et sous le seuil à 90, un diamètre `NaN`, nul ou négatif
  rendu « non contrôlable » et **jamais** un défaut, l'étiquette `FØ100` **relue et jugée** d'un
  bout à l'autre, les lectures EP et EU **prouvées différentes**, l'absence de nature qui
  n'attend **rien**, et la correction **vérifiée en place chez `TeVisiteRules`** ;
- **la boîte de branchement** : les **sept noms de l'ouvrage passés un par un** au recogniseur
  élargi — les quatre mots des règlements, le synonyme court, le repère `Brchmt` et l'étiquette
  « B.P.E. » ponctuée —, **dix-huit témoins de non-régression** qui prouvent que `Regard`,
  `boite`, `limite`, `facade`, `Egout`, `Amont` et `Aval` seuls ne suffisent toujours pas, le
  **faux positif antérieur** du « dispositif de limite de propriété » écarté **sans** écarter
  « regard de limite de propriété avec dispositif », les quatre mots **recomptés depuis la liste
  des treize territoires** avec la preuve que 3 + 7 + 1 + 2 fait bien treize, le mot d'un autre
  règlement jugé **mauvais mot** dans les deux sens (T7 qui dit « limite de propriété », T1 qui
  dit « boîte »), le dépliage d'accents prouvé sur « boîte », « façade » et « propriété » **et**
  sur ce qu'il ne doit pas toucher, les **deux échelles d'exclusivité confrontées sur les mêmes
  entrées** — trois combinaisons refusées par la canonique et admises par celle de T12 —, les
  deux absences qui coexistent **sous les deux**, les quatre états de l'essai à l'eau dont
  l'accès **non renseigné** qui ne vaut pas « inaccessible », la délégation du prix **prouvée
  identique** sur trois revients avec `NaN` qui reste `NaN`, le compte 14 − 13 = 1 **recalculé
  dans le texte** de T3, et les deux renvois croisés chez `RegardBranchementRules` vérifiés
  **depuis ce côté** ;
- **le dispositif de raccordement** : les **trois comptes du dépouillement recomptés depuis la
  liste** — 13 pour l'absence, 12 pour la non-étanchéité, 1 pour la matérialisation — avec la
  preuve que l'absence est **strictement** la plus universelle des trois, les **treize
  territoires confrontés un par un à ceux de `BoiteBranchementRules`** pour que les deux
  dépouillements du même constat ne puissent pas diverger, les **deux longueurs du même nom**
  prouvées différentes chez les dix du « raccordement » **et identiques** chez T1 et T2, T10
  prouvé **seul** sans question d'étanchéité par un comptage et non par une affirmation, les
  **quatre combinaisons ouvrage × dispositif** qui ne jugent **rien** sans la matérialisation —
  c'est la preuve que ce sont des alternatives —, les trois contradictions signalées et les trois
  cohérences admises chez T1, le barreau atteint sur les cinq cas, le prix prouvé **identique** à
  celui du regard **et** à celui de la boîte avec `NaN` qui reste `NaN`, le bilan qui dit « non
  étanchéité NON demandée » pour T10 et n'invente rien hors index, et les deux corrections
  apportées à `BOIte` vérifiées **dans son texte** ;
- **la matérialisation de la limite** : le calque `A002-CADASTRE` prouvé **présent dans la charte**
  par sa constante neuve **et** par son nom littéral, la liste des calques prouvée **toujours à
  27** — la constante remplace le littéral, elle ne s'ajoute pas —, les **trois sens du mot**
  passés un par un avec le comptage qui prouve qu'un seul est atteignable, les **quatre états du
  fond cadastral** dont la distinction entre calque **absent** et calque **vide**, le seuil de
  parcellaire éprouvé **juste en dessous, pile dessus et largement au-dessus**, le gabarit
  lui-même prouvé « trop peu pour un parcellaire » avec le seuil vérifié supérieur à son compte,
  les **quatorze codes de territoire** passés à Q019 pour prouver que T1 est bien le seul, le
  territoire **lu chez `DISpositif`** et non recopié, l'absence de boîte qui ne tranche **pas**
  Q019, le bilan qui ne montre aucun compte d'entités quand le calque manque, et les **trois
  passages corrigés chez `LimiteProprieteRules`** vérifiés depuis ce côté ;
- **le tracé du branchement** : la géométrie **rejouée sur des tracés construits à la main** — trois
  points alignés à déviation nulle, un coude mesuré à **90,000°**, un à **45,000°**, deux coudes
  dont la somme fait **180°**, six coudes à 45° qui donnent **zéro** au sens du DTU pour une somme
  **> 180°** —, le point double qui rend le sommet **indéterminé** et non nul, le tracé de deux
  points dont la déviation est **NaN** et non zéro, une tolérance nulle ou `NaN` prouvée **retomber
  sur** celle de `ChangementDirectionRules`, une déviation de 0,29° prouvée **non retenue**, les
  **neuf seuils du DTU éprouvés aux bornes** (9 / 10 / 10,01 m ; 2 / 3 / 4 coudes ; 0,80 / 1,0 /
  1,01 m) avec le signe de la chute qui n'importe pas, les **quatre valeurs du type** confrontées à
  `FamilleRlpActive` pour prouver que les deux préconditions **ne coexistent jamais**, les **dix
  noms** refusés par le reconnaisseur d'égout dont « Egoutier » et « R3 pres de l'egout », les deux
  reconnaisseurs prouvés **disjoints** dans les deux sens, la disjonction des six questions de T10
  et des deux communes **paire par paire**, et le bilan qui écrit « ? » plutôt que d'inventer un
  repère ;
- **l'équipement privatif** : les **quatre types de branchement** confrontés à la fois à
  `FamilleRlpActive`, à `QuestionActive` du rectiligne **et** à celle de Q011, pour prouver que
  Q011 est la seule des trois que **rien** ne désactive, l'exclusivité Q008 éprouvée sur les
  quatre, l'**ordre des reconnaissances** prouvé dans les deux sens — « R3 » n'est pas une boîte,
  « RLP » n'est pas un regard de visite, « R » seul sans numéro n'en est pas un —, les **sept
  familles** nommées et les **deux seules attendues** vérifiées une par une, le verdict prouvé
  « à soumettre » dès **une** famille inattendue même en présence de l'égout, les entrées nulles
  qui ne font pas un aval, un repère en doublon **compté deux fois mais listé une**, et la
  précondition des diamètres corrigée chez `RegardBranchementRules` — active en séparatif, muette
  en unitaire **avec sa raison**, inchangée sur les valeurs ;
- **la modification de la partie publique** : les **huit libellés du référentiel relus un par un**
  et prouvés rendre **huit types distincts** — aucun n'avale l'autre, « carottage avec tulipe »
  n'est pas « carottage avec joint », « culotte double » n'est pas « culotte » —, le rang hors
  bornes et le rang négatif qui rendent `Illisible`, le **piquage prouvé égal à
  `TypesRaccordement[0]`**, donc au défaut de l'app, les **trois forces de trace** vérifiées sur les
  neuf valeurs, les **cinq reprises recomptées** depuis la liste du référentiel, le verdict prouvé
  **forte au-dessus de faible** dans les deux ordres, un type illisible qui n'invente **pas** une
  reprise, les numéros nommés avec un doublon **compté trois et listé deux**, un numéro vide qui
  n'encombre pas, et l'ordre du bilan — reprise délibérée en capitales **avant** le piquage en
  minuscules ;
- **les défauts sur le branchement** : les **treize désordres du catalogue classés un par un** avec
  la preuve que 11 + 1 + 1 fait bien treize, chacun retrouvé **par son mot-clé et par son libellé**,
  le mot-clé prouvé **insensible à la casse**, les onze **nommés** et pas seulement comptés, la
  sévérité prouvée **retirée avant** le classement — sans quoi la portée tomberait —, les familles
  qui ne comptent **pas** comme désordres, le découpage `\P` délégué à `ItvRules`, les **treize
  relus un par un** sans retomber sur indéterminé, le verdict qui s'arrête à « non situés » avec son
  refus chiffré, l'absence de regard annoncée **à part** comme étant la frontière elle-même, et la
  correction apportée à `MODification` vérifiée **dans son texte** ;
- **l'étude jusqu'au branchement** : les **quatorze codes de territoire** passés à la question pour
  prouver que seuls trois la posent et que **T1 n'en est pas**, trois plus dix prouvés faire les
  treize de l'index, les **trois libellés confrontés caractère pour caractère** — prouvés tous
  différents **et** prouvés dire la même chose une fois normalisés —, l'apostrophe de T10 prouvée
  **exactement U+2019** et les deux autres prouvées **sous** le plafond, les descriptions prouvées
  **sous** le plafond là où le libellé le dépasse, la boîte prouvée **primer** le repère d'égout non
  raccordé, les comptes négatifs qui rendent « non contrôlable » plutôt que « en deçà », et chacun
  des **onze textes produits** passé au plafond un par un ;
- **la largeur de tranchée** : les **quinze valeurs du Tableau 11** une par une et ses
  **dix bornes** — hautes pour le Dext, basses pour la profondeur —, les deux cases vides
  rendues en `NaN` et **jamais en zéro**, la colonne du fond non blindé qui ne dépend pas de
  la profondeur, les **deux** conditions du décret avec le cas « profond mais large » qui
  n'est pas visé et la borne des deux tiers au près, le choix de colonne sans circularité,
  et surtout le **balayage de quinze diamètres par soixante profondeurs qui prouve que le
  tableau est complet** et que le verdict `hors tableau` est inatteignable — c'est mon
  attente qui était fausse, pas le code ; plus la fouille d'ouvrage à +0,50 m de part et
  d'autre, l'espace de travail de la pose multiple, et les deux mises en garde du
  référentiel reprises telles quelles ;
- **le grillage avertisseur** : la hauteur lue sur **la constante du contrôle de
  couverture** et non redéclarée, l'écart exact vérifié sur quatre couvertures, le
  **témoin d'accord** entre les deux passages sur les mêmes valeurs — de part et d'autre du
  seuil —, le grillage qui affleure à 0,30 m pile et n'a donc **pas** sa place, la longueur
  développée annoncée comme telle, le `(majorant)` hérité de la couverture, la mesure au
  centimètre contre le seuil en nombre rond, le zéro sans signe, le plafond U+00FF, les
  **trois** manques nommés un par un — conformité, couleur, coût — avec les trois unités
  possibles du prix énumérées, et les **deux** raisons de ne rien dessiner ;
- **le lit de pose** : les deux épaisseurs sourcées et leurs noms, le mot-clé inconnu qui
  retombe sur le sol normal **par prudence** (le lit le plus mince, donc la fouille qui ne
  surestime rien), la fouille toujours plus profonde que le fil d'eau sur quatre valeurs,
  l'écart de 5 cm entre les deux sols, le `mini` écrit sur la cote, l'épaisseur et le sol
  rendus **reproductibles** dans le libellé, le verdict « pas de pente à dresser » et la
  contre-pente qui n'est **pas** redite ici, la mesure au centimètre contre le seuil en
  nombre rond, le zéro sans signe, le plafond U+00FF, et le témoin que le lit **approfondit**
  la fouille là où la couverture **réduit** la profondeur — même valeur de 0,15 m des deux
  côtés, deux sens opposes.
- **le contrôle de la couverture** : le cas qui fonde le contrôle — un **500 à 0,90 m de
  fil d'eau** dont la profondeur passe le seuil et dont la couverture ne le passe pas —,
  les cinq tranches aux **bornes exactes** (0,80 / 0,60 / 0,30 / 0,15 comprises), la
  conduite à nu distinguée d'une couverture faible, les huit séries de `DiametresRules`
  passées une à une sur le type de DN — trois exactes, cinq majorantes, plus la série
  inconnue traitée **par prudence** comme majorante —, le `(majorant)` écrit sur la cote,
  la mesure au centimètre contre le seuil en nombre rond, le zéro sans signe, le plafond
  U+00FF, le témoin que le défaut de `FilEauRules` est bien le 0,80 du fascicule 70, et les
  **trois** diagnostics distincts de l'absence de cote ;
- **le contrôle des ruptures de pente** : l'appairage aval-sur-amont et le refus des trois
  autres configurations — bifurcation, confluence, tracé fermé —, la tolérance de
  raccordement avec sa borne **comprise**, la délégation à `CanalisationRules.MemePente`
  **prouvée par témoin** sur les pentes égales comme sur les deux absences, l'unique
  absence qui rend une jonction *indéterminée* plutôt qu'une rupture, le verdict
  indéterminé qui l'emporte même sur un regard présent, la garde où **la donnée a le
  dernier mot sur le verdict** (sans quoi un `? %` s'écrirait), l'ordre d'écoulement dans
  le libellé, le zéro sans signe, le plafond U+00FF, et les **trois** diagnostics distincts
  de l'absence de rupture ;
- **le contrôle des changements de direction** : la déviation prise sur les **tangentes** et
  non sur les cordes — l'arc prolongé tangentiellement qui ne fait **pas** un coude, celui
  prolongé dans l'axe de sa corde qui en fait un de 45° là où la comparaison de cordes
  aurait dit zéro, et le couple arc/contre-arc où **le banc a corrigé mon intuition** —, le
  NaN plutôt que zéro sur un sommet double ou non intérieur, le bulge aberrant traité comme
  un segment droit, le seuil borné à [1°, 180°] avec sa borne inférieure **comprise**,
  l'origine du seuil qui ne cite le catalogue que quand c'est bien le défaut qui
  s'applique, l'annotation nulle sur un coude conforme, le signe `°` vérifié sous le
  plafond U+00FF, et les deux diagnostics distincts « aucune canalisation » et « aucun
  coude au-dessus du seuil » ;
- **le contrôle de l'espacement des regards** : le parcours du réseau à travers les ouvrages
  qui ne sont pas des regards de visite — avec le cas qui fonde le contrôle, `R1 → G1 → R2`
  de 60 + 60 qui donne **une** portée de 120 m hors maximum et non deux de 60 conformes —,
  les embranchements qui donnent une portée par branche, la boucle coupée et signalée, le
  chemin sans regard aval, le `NaN` qui contamine un cumul plutôt que de sous-estimer, la
  longueur nulle acceptée, le parcours borné à 200 portées, les deux seuils aux bornes
  exactes (50 et 80 compris), la clé qui inclut les traversés et distingue deux chemins
  entre les mêmes regards, la citation de F70-I **conditionnelle** aux regards visitables,
  le seuil écrit en nombre rond là où la longueur mesurée va au centimètre, et le plafond
  U+00FF ;
- **la cotation des dimensions d'ouvrage** : la lecture d'un `A x B` sous ses six formes et
  son refus d'un `Ø 1000` qu'aucun regard du gabarit ne justifie, le petit côté gouvernant,
  les deux seuils de NF EN 476 à 100 et 80 cm pile — et les **neuf tailles du gabarit
  passées une à une**, avec le compte de celles qui demandent le harnais (une) et de celles
  qui sont visitables (deux) —, le rectangle long qui ne devient pas visitable, la grille
  hors barème quelle que soit sa taille, la dimension seule sous 800 mm, le `(symbole)` des
  cotes de second rang, le plafond U+00FF, et le témoin que la sélection est bien celle des
  cotes de profondeur ;
- **la cotation des pentes** : les quatre seuils sourcés et leur source rendue, les bornes
  exactes de la cible (2 % et 3 % compris), l'ordre des cas — une contre-pente avant un
  « sous le minimum » —, la **même** 0,5 % jugée différemment en élévation et enterrée,
  l'eau potable sans objet à toute valeur, les sept libellés, le plafond U+00FF sur chacun
  d'eux, le témoin que le triplet `L / dH / p` écrit la même pente que le passage
  automatique, le zéro sans signe, le seuil de divergence pris sur l'affichage et non
  inventé, et le `reel NaN %` que deux conditions confondues produisaient ;
- **la cotation des profondeurs** : le `Fe` au format du gabarit, le zéro coté là où le
  profil le refuse (avec le témoin qui le prouve), la formule de `--cote-ssol` bout à bout
  jusqu'au texte affiché, le « au-dessus de » plutôt qu'un nombre négatif, l'étage non
  coté qui le DIT, la casse ignorée sur les repères — avec le témoin que l'étiquetage des
  diamètres, lui, la distingue —, le plafond U+00FF vérifié caractère par caractère, et la
  direction de pose : l'opposé d'une branche unique, la perpendiculaire d'un regard de
  passage, le plus grand vide et non le premier, les directions confondues qui comptent
  pour une, le résultat toujours dans [0, 2π[, et les vides égaux qui ne dépendent plus du
  bruit flottant ;
- **l'étiquetage automatique** : les manquantes seules ou toutes, l'ordre de lecture conservé,
  les doublons écartés, la comparaison des handles **sensible à la casse** (AutoCAD les écrit
  en hexadécimal majuscule), l'invariant que « à faire » plus « déjà faites » redonne le total
  sur quatre répartitions, l'étiquette orpheline qui ne compte pas, le bilan qui ne dit **pas**
  les zéros et qui accorde ses pluriels, et les trois diagnostics des polylignes sans données —
  dont celui qui bascule dès qu'**une seule** canalisation est trouvée ;
- **les repères** : auto-incrément sur un plan mêlant `R`/`G`/`C`/`T`/`SPH`, avec les vraies
  chaînes MTEXT du gabarit, le padding dominant, et la non-interférence des préfixes.

Ce qu'il ne couvre pas, et ne peut pas : **le dessin**. Il faut AutoCAD. La frontière est
exactement celle entre `*Rules.cs` et `*Commands.cs` — un fichier de règles qui se mettrait à
référencer `Autodesk.*` casserait le banc, et c'est voulu : c'est le signal qu'une décision a
quitté la couche pure.

## Ajouter une commande : la liste de contrôle

1. Les **décisions** dans un `*Rules.cs` pur ; le **dialogue et le dessin** dans `*Commands.cs`.
2. Les calques via `CalquesArod`, jamais une chaîne littérale.
3. Ajouter la commande à **`AIDE`** et à la bannière (`ExtensionApplication.cs`).
4. Ajouter son nom à la liste **`--attendu`** du workflow, sinon elle n'est pas surveillée.
5. Ajouter ses cas au **banc de test**.
6. Si elle pose un bloc du gabarit : **relever** son nom, ses attributs et ses états de
   visibilité dans le DXF avant d'écrire. Un bloc dynamique peut embarquer sa propre étiquette.
7. Si elle touche à `SymbolesConstatsRules` : relancer
   `dotnet run --project tools/GuideSymboles -c Release -- <planche.html> <transcript.html>
   <tableau.md>` et réinjecter les trois fragments dans les deux documents. Le guide est
   **engendré** ; une géométrie modifiée à la main s'y verrait aussitôt démentie.

## Ce qui vient ensuite — ordre proposé

1. ~~**Refonder `CULOTTE`** et trancher les calques VRD~~ — **fait, les deux.** **Plus aucune
   commande de l'extension ne produit de dessin hors charte.**
2. ~~Justification, largeur en cours de tracé, patchs de raccord~~ — **fait**.
3. ~~**Offset**~~ — **fait**.
4. ~~Défauts~~ — **fait**.
5. ~~**Murs courbes**~~ — **fait**.
6. ~~**Lignes de guidage**~~ — **fait**.
7. ~~**Changer Ø ou matériau en cours de route**~~ — **fait**. **Ta liste d'origine est
   entièrement traitée.**
8. ~~**Modifier une canalisation DÉJÀ dessinée**~~ — **fait** (`CANALMODIF`).
9. ~~**Muret, clôture, bordure**~~ — **fait** (`MURET`, `CLOTURE`, `BORDURE`).
10. ~~**Étendre les guides et les arcs à `CANALISATION`**~~ — **fait**.
11. ~~**Ouvertures**~~ — **fait** (`PORTE`, `OUVERTURE`).
12. ~~**Les autres fonctionnalités de type Revit / ArchiCAD que l'app porte déjà**~~ —
    **fait, les cinq.** Établi par relevé des modules de l'app ; ce qui reste de ce côté ne
    tient pas à des fonctionnalités manquantes mais aux chantiers listés en 1. et dans
    *Ce qui reste faux*. Par ordre d'intérêt décroissant, tel qu'il avait été posé :
    - ~~**fil d'eau automatique**~~ — **fait** (`FILEAU`) ;
    - ~~**pente par tronçon**~~ — **fait** (touche `P` de `CANALISATION`, et `CANALMODIF`) ;
    - ~~**cotation**~~ — **fait** (`COTATION`) ;
    - ~~**étages**~~ — **fait** (`ETAGE`, et les niveaux apparaissent sur `COUPE`) ;
    - ~~**coupe verticale / profil en long**~~ — **fait** (`COUPE`).

### L'export IFC : écarté, et pourquoi

Demandé puis écarté après enquête. Le point de blocage n'était pas la difficulté mais la
**vérifiabilité** : IFC-SPF est un format **positionnel**, où `IfcWall(guid, hist, nom, desc,
type, placement, repr, tag, predefined)` ne tolère ni attribut en trop ni ordre approché. Un
fichier écrit de mémoire serait syntaxiquement plausible et refusé — ou mal interprété — à
l'import, c'est-à-dire le pire mode de panne : on croirait que l'export fonctionne.

Or la source autoritative n'était pas atteignable depuis le conteneur : le site
buildingSMART répond un **403 Cloudflare** aux clients automatisés, et les trois autres voies
(installer `ifcopenshell` depuis PyPI, attacher le dépôt du schéma, récupérer la page par un
agent) ont été refusées par les permissions de la session.

**Ce qui est déjà prêt** si la question revient : chaque élément porte en XData ce qu'un
export IFC demande — hauteur et épaisseur des murs, murets, clôtures et bordures ; diamètre,
matériau et situation par portion de canalisation ; contours exacts et arcs concentriques. Et
l'écosystème a déjà son vocabulaire IFC **en lecture** (`methodes_conversion_plans.md` §5 :
`IfcFlowSegment`, `IfcFlowFitting`, `IfcDistributionChamberElement`, `IfcBuildingStorey`,
`IfcUnitAssignment`), qui serait la cible naturelle de l'export pour que `arod-plan-3d`
relise ce que l'extension écrit. Il ne manque que la syntaxe, et un moyen de la vérifier.

**Fosses et bassins** restent bloqués, et pour deux raisons : le gabarit n'a aucun bloc pour
eux, et le vocabulaire contrôlé AROD n'a aucun code de repère (`R / T / SPH / G / C` seulement).
Les dessiner, ce serait inventer un symbole **et** une convention.
