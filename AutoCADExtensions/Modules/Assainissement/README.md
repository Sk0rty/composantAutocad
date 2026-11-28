# Module Assainissement

Éléments de colonne de chute et leurs étiquettes, pour les plans d'assainissement AROD.

## Commande `COLONNE`

Insère un élément de colonne (`C00`…`C04`) à la taille correspondant au diamètre, puis
son étiquette. Une seule transaction ⇒ **un seul Undo**.

Déroulé :

1. **Élément** — `COte` (C00) / `Raccord` (C01) / `Depart` (C02) / `COLonne` (C03) / `DAu` (C04).
2. **Diamètre** en mm (le diamètre RÉEL de la canalisation).
3. **Matériau** — `F`, `PVC`, `Cu`, `Pb`, `Zn`, `A`, `G`, `PP`.
4. **Variante hachurée** (`P`) — oui / non.
5. **Effluent** — `Aucun` / `EU` / `EP` / `EPM`.
6. **Point du bloc**, puis **point de l'étiquette**.

Chaque réponse est mémorisée pour l'appel suivant (`ColonneConfig`), comme le fait
`WallConfig` pour les largeurs de mur.

### Les trois règles

| Règle | Détail |
|---|---|
| **Taille du bloc** | Ø ≤ 75 → **75** · ≤ 100 → **100** · ≤ 125 → **125** · au-delà → **150** |
| **Au-delà de 150** | le symbole est plafonné au bloc 150, mais **l'étiquette porte le diamètre réel** (`FØ200`) — la commande le dit à l'écran |
| **Justification** | le texte **s'écarte** du symbole : symbole à gauche ⇒ `TopLeft`, symbole à droite ⇒ `TopRight` |

Étiquette : `FØ125`, ou `EPM` puis `GØ150` sur deux lignes quand un effluent est
précisé. MTEXT sur `A600-ELEMENT ASSAINISSEMENT`, hauteur `0.17`, style `Standard`.

### Résolution des blocs

Les noms exacts varient d'un gabarit à l'autre (`C00Cote`, `C00te`…). La commande ne
suppose rien : elle **cherche dans la table des blocs du dessin** le nom qui commence
par le préfixe (`C00`…`C04`), en préférant le plus court en cas d'homonymes. Si aucun
bloc ne correspond, elle le dit et n'écrit rien.

L'état de visibilité (`125`, `125P`) est cherché d'abord par nom de propriété
(`Visibilité`, `Visibility`…), puis — filet de sécurité — par la propriété dont les
**valeurs autorisées** contiennent l'état demandé. Un bloc non dynamique ou sans cet
état est inséré tel quel, avec un message.

## Commande `REGARD`

Pose un **regard de visite** à la taille du gabarit correspondant à la cote demandée, puis
son repère en étiquette. Une seule transaction ⇒ **un seul Undo**.

Déroulé :

1. La commande annonce les **tailles présentes dans le dessin** (lues dans la table des blocs).
2. **Cote intérieure** en cm (défaut = dernière saisie).
3. **Repère** — le suivant est proposé (`R01`, `R02`…), tu peux le remplacer ; Entrée accepte.
4. **Fil d'eau** (m), facultatif — Entrée le laisse vide, la virgule est acceptée.
5. **Point du regard**, puis **point de l'étiquette**.

### Les règles

| Règle | Détail |
|---|---|
| **Taille du bloc** | la plus petite taille **disponible ≥ la cote** — un regard ne rétrécit pas (cote 45 → `Regard 50x50`) |
| **Au-delà du plus grand bloc** | symbole **plafonné**, et la commande le dit à l'écran |
| **Repère** | `R01, R02` → `R03` · `R1, R9` → `R10` · dessin vierge → `R01`. Le padding suit celui du plan (une numérotation en `R1` reste en `R1`) |
| **Justification** | identique à `COLONNE` : le texte **s'écarte** du symbole |
| **Étiquette** | `R1` / `60x60` / `Fe : 0.85` — trois lignes, **hauteur 0,2** ; fil d'eau inconnu → `-`, comme le gabarit |

### Deux chemins — et l'ordre a changé, pour une bonne raison

| Le dessin a… | Symbole posé | Étiquette posée |
|---|---|---|
| les blocs **par dimension** | `Regard 60x60` — **géométrie seule** | `txtRegard` (3 attributs), sinon MTEXT h 0,2 |
| seulement le bloc **dynamique** | `R01Carre`, état de visibilité = **le côté en cm** (`"50"`) | **aucune** — le bloc porte la sienne |
| ni l'un ni l'autre | — message clair, rien d'écrit | — |

#### Le bloc dynamique embarque une étiquette figée — corrigé

Les premières versions posaient `R01Carre` **puis** notre étiquette. C'était un défaut :
chaque état de visibilité de `R01Carre`, `R02Rectangle` et `G01grille` contient **son propre
MTEXT**, hauteur 0,2, du type `R1\P\pxql;20x20\PFe : 0.00`. Vérifié entité par entité —
à l'état par défaut, `R01Carre` n'affiche que 2 objets sur 20 : l'INSERT `Regard 20x20` et
ce MTEXT (les 18 autres portent le code DXF `60 = 1`, masqué).

Ce texte appartient à la **définition** du bloc : il n'est pas modifiable par instance. Poser
notre étiquette par-dessus donnait donc **deux étiquettes**, dont une fausse — mauvais repère,
mauvaise cote, `Fe : 0.00`.

D'où l'inversion : les blocs `Regard NxN` / `Grille NxN` d'abord, qui ne contiennent que de la
géométrie (`Regard 60x60` = 1 LWPOLYLINE + 3 CIRCLE, aucun texte). Le bloc dynamique n'est
plus qu'un repli, et dans ce cas la commande **n'ajoute rien** et le dit.

#### `R02Rectangle` ne dessine pas des rectangles

Son nom trompe. Mesuré sur ses polylignes : **dix paires de carrés concentriques**
(extérieur = la cote, intérieur = cote × 0,9167 — l'épaisseur de paroi), pour 20, 30, 40, 50,
60, 70, 80, **90**, 100 et 120 cm. C'est donc une seconde *représentation* du regard carré,
à double contour — et **le seul bloc du gabarit qui offre le 90x90**, absent des neuf
`Regard NxN`. Une cote de 90 prend donc aujourd'hui le bloc 100 ; le 90 n'est atteignable
qu'en posant `R02Rectangle` à la main, avec l'étiquette figée que cela implique.

Relevé de première main dans `app/ui-v2/data/_trame-arod-extrait.dxf` :

- le XRecord de propriété dynamique porte `300 Visibilité1` / `1 50` → **les états sont
  nommés par le seul côté en centimètres**, pas `50x50` ni `CARRE`. La commande essaie
  quand même `50`, `50x50` puis `Regard 50x50` et **dit lequel a pris** — un gabarit plus
  ancien pourrait nommer autrement ;
- `txtRegard` ne contient **que trois ATTDEF** (`NOM` défaut `R1`, `DIMENSIONREGARD` défaut
  vide, `FILEAUREGARD` défaut `-`), **aucun texte statique** : chaque attribut porte donc
  tout son contenu, `Fe :` compris. Hauteur relevée : **0,2**.

Le bloc dynamique imbrique les `Regard NxN` : les tailles disponibles restent donc lisibles
dans la table des blocs. Si un dessin n'a que `R01Carre` sans eux, la cote arrondie au cm
supérieur sert d'état candidat — on essaie plutôt que de refuser.

### L'étiquette suit le gabarit, pas une invention

Relevé dans le gabarit réel (`app/ui-v2/data/_trame-arod-extrait.dxf`) : un MTEXT
`\pxql;R1\P\pq*;120x120\P\pql;Fe : 0.85`, **code 40 = 0.2**, code 71 = 1 (haut-gauche), sur
`A600-ELEMENT ASSAINISSEMENT`. C'est aussi la forme que relit la chaîne de production
`skills/arod-plan-lecture/scripts/profondeurs.py` (`R<n> <NxN> Fe : <prof>`) : écrire le
repère seul rendrait le plan **muet pour la relecture**.

⚠ Deux valeurs de la doc sont fausses et ont été écartées : la hauteur de texte annoncée
0,35–0,6 (`rendu-plans-arod-extraction.md`) — le gabarit dit **0,2** ; et le calque
`A600-REGARDS` (`genere_plan.py`, `format_plan_arod.md`) — aucun INSERT ne l'utilise, tout
est sur `A600-ELEMENT ASSAINISSEMENT`.

La **cote écrite est celle que tu saisis**, pas la taille du bloc : cote 45 → bloc
`Regard 50x50`, étiquette `45x45`. Même principe que `COLONNE`, où un Ø 200 prend le bloc
150 mais s'écrit `FØ200`.

Les repères déjà posés sont lus en **début de première ligne**, après retrait des codes
MTEXT : `\pxql;R1\P…` comme `R13 - 30x30 Fe : 0.65` comptent tous les deux. Comparer la
chaîne entière à `R\d+` n'aurait jamais rien trouvé sur un plan réel — la numérotation
serait restée bloquée sur `R01`.

### Rien n'est supposé du gabarit

Les tailles ne sont **pas figées dans le code** : la commande balaie la table des blocs à la
recherche des noms `Regard NxN` (lecture tolérante : `Regard60X60`, espaces multiples ; les
rectangles sont ignorés, les blocs du gabarit sont carrés) et retient le **nom exact** trouvé.
Aucun bloc de regard dans le dessin → message clair, rien d'écrit.

Les repères déjà posés sont lus dans les MTEXT et TEXT du calque des ouvrages ; un texte qui
n'est pas un repère est simplement ignoré.

## Commandes `GRILLE` et `CANIVEAU`

Les deux familles d'eaux pluviales. Elles n'ont **pas** la même nature, et le code le dit :

### `GRILLE` — grille avaloir (repère `G`)

Une grille avaloir est un ouvrage **carré**, exactement comme un regard : même déroulé,
mêmes règles, mêmes deux chemins (bloc dynamique `G01grille` + `txtRegard`, ou `Grille NxN`
+ MTEXT). Seuls changent les noms de blocs et le préfixe de repère — d'où un **corps
commun** (`OuvrageCarre.Poser`) appelé par deux commandes minces, plutôt que 250 lignes
recopiées.

Relevé dans le DXF : `G01grille` imbrique `Grille 30x30`, `40x40`, `50x50`, `60x60` —
**quatre tailles, pas de 20x20**, alors que l'étiquette interne du bloc en montre une. La
découverte à l'exécution encaisse l'écart toute seule.

### `CANIVEAU` — grille caniveau (repère `C`)

Un caniveau est **linéaire**, et le code ne fait pas semblant du contraire. Vérifié dans le
DXF : `G00caniveau` mesure 2,4544 × 0,25 m, contient une LWPOLYLINE et un MTEXT statique
« caniveau-grille » (hauteur 0,12), et n'a **aucune propriété dynamique** — ni état de
visibilité, ni paramètre d'étirement.

La commande demande donc une **direction** (deux points, Entrée = horizontal) au lieu d'une
cote, et **n'applique aucune mise à l'échelle** : étirer ce bloc déformerait le dessin de la
grille. L'étiquette laisse `DIMENSIONREGARD` **vide** — un caniveau n'a pas de cote `NxN`,
et c'est la valeur par défaut du gabarit comme celle de l'instance relevée dans le DXF.

⚠ Le repère `C` est ambigu côté import Canalyse (caniveau vs colonne) — ambiguïté connue et
tracée dans l'app, sans effet ici.

## Commandes `TE` et `SIPHON` — ouvrages ponctuels

Ces blocs du gabarit sont **statiques** : aucune propriété dynamique, donc aucune taille à
choisir. Le geste est court — variante, repère, point du symbole, point de l'étiquette.

| | `TE` | `SIPHON` |
|---|---|---|
| Blocs | `Té de visite` · `Té pied de chute` | `Siphon de sol` · `Siphon Té` |
| Contenu relevé | 2 LWPOLYLINE · 3 LINE + 1 CIRCLE | 2 CIRCLE + 4 LINE · 2 ARC + 5 LINE |
| Calque du symbole | **celui de la canalisation** (voir ci-dessous) | `A600-ELEMENT ASSAINISSEMENT` |
| Repère | `T1`, `T2`… | `SPH1`, `SPH2`… |

Une seule variante présente dans le dessin ⇒ **aucune question** : le geste le plus court
reste le meilleur.

### Le té de visite ne vit pas sur le calque des ouvrages

C'est le relevé qui le dit, pas une préférence : dans le gabarit, `Té de visite` apparaît sur
`A510-CANA EU ENT`, `A520-CANA EU ELEV`, `A530-CANA EP ENT` et `A540-CANA EP ELEV` — il suit
la canalisation à laquelle il appartient. Tous les autres symboles d'ouvrage (`Té pied de
chute`, `Siphon de sol`, `Siphon Té`, `EP Dauphin`, `Départ de chute`) sont bien sur
`A600-ELEMENT ASSAINISSEMENT`.

La commande demande donc **réseau** (EU / EP / Unitaire) puis **situation** (enterré /
élévation) et en déduit le calque, par `AssainissementRules.CalqueCanalisation` — qui reprend
`choisir_calque` du générateur maison (`skills/arod-plan-genere/scripts/genere_plan.py`),
**étendu à l'élévation** : le générateur ne connaît que l'enterré, parce qu'il ne dessine que ça.

⚠ **Preuve partielle** : une seule instance réelle en espace objet (`A520-CANA EU ELEV`), plus
les quatre noms de calques trouvés dans les définitions. Fort, pas démontré.

### L'étiquette suit la charte des canalisations, pas celle des regards

Le seul précédent sourcé est le bloc `SphD` du gabarit : MTEXT « SPH » en **hauteur 0,17 sur
`AT1-TEXTE`**, attachement haut-gauche. C'est la charte des *canalisations* — les regards et
les grilles, eux, écrivent en 0,2 sur `A600`. Deux chartes cohabitent dans le même plan.

⚠ Aucune étiquette de **té** n'existe dans l'extrait du gabarit : on lui applique la convention
du siphon faute de mieux. À confirmer sur un plan réel.

### Le repère se cherche dans trois sources

`OuvrageCarre.ReperesExistants` lit désormais aussi les **attributs des blocs**, pas seulement
les MTEXT/TEXT d'un calque. C'était un manque : les regards étiquetés avec le bloc `txtRegard`
(2 instances dans le gabarit) étaient **invisibles** à l'auto-incrément, qui serait resté
bloqué sur `R01` sur un plan pourtant plein de regards.

## Fichiers

| Fichier | Rôle |
|---|---|
| `ColonneRules.cs` | **Logique pure**, aucune dépendance AutoCAD : taille du bloc, texte de l'étiquette, justification. C'est ici que se relisent les décisions. |
| `ColonneConfig.cs` | Charte de dessin (calque, hauteur, style), préfixes de blocs, vocabulaire, mémoire de session. |
| `ColonneCommands.cs` | Dialogue et dessin de `COLONNE`. Ne décide de rien. |
| `RegardRules.cs` | **Logique pure** des ouvrages carrés : taille du bloc, lecture d'un nom `<Préfixe> NxN`, repère suivant, valeurs d'étiquette. |
| `OuvrageCarre.cs` | **Corps commun** de `REGARD` et `GRILLE` (`Poser(spec)`) + la description d'une famille (`OuvrageCarreSpec`) et sa mémoire de session. |
| `RegardConfig.cs` / `GrilleConfig.cs` | Ce qui distingue les deux familles : noms de blocs, préfixe de repère. Plus les tags d'attributs et la hauteur 0,2, côté regard. |
| `RegardCommands.cs` / `GrilleCommands.cs` | Deux lignes chacun : le nom de la commande et la famille. |
| `CaniveauConfig.cs` / `CaniveauCommands.cs` | Le caniveau, **à part** : linéaire, non dynamique, avec un angle et sans cote. |
| `AssainissementRules.cs` | **Logique pure** partagée : réseau + situation → calque de canalisation. Et `EtiquetteConfig`, la charte des étiquettes ponctuelles (0,17 sur `AT1-TEXTE`). |
| `OuvragePonctuel.cs` | **Corps commun** de `TE` et `SIPHON` (`Poser(spec)`) + la description d'une famille (`OuvragePonctuelSpec`). |
| `TeConfig.cs` / `SiphonConfig.cs` | Les variantes de bloc, le préfixe de repère, et le calque — ou son absence, qui déclenche la question du réseau. |
| `TeCommands.cs` / `SiphonCommands.cs` | Deux lignes chacun. |
| `AssainissementDraw.cs` | Helpers **partagés** par tout le module : `EnsureLayer`, `ResolveBlockByPrefix`, `SetVisibiliteState` (avec orthographes candidates), `InsererBlocAvecAttributs`. |

Le projet est en SDK-style (`net48`) : **rien à ajouter au `.csproj`**, les fichiers sont
pris automatiquement.

## État

✅ **Compilé.** Le projet compile désormais **sans AutoCAD installé** : le `.csproj` détecte
une installation locale (AutoCAD 2021 → 2026) et, à défaut, retombe sur les assemblies de
référence publiées par Autodesk (paquet NuGet `AutoCAD.NET` 24.3.0 = AutoCAD 2024). Build
`Debug` et `Release` : **0 erreur, 0 avertissement**. L'inventaire des métadonnées de la DLL
produite confirme les 6 commandes du module — `COLONNE`, `REGARD`, `GRILLE`, `CANIVEAU`,
`TE`, `SIPHON` — parmi les 18 de l'extension, et la CI le revérifie à chaque poussée.

⚠ **Non exécuté** : compiler n'est pas dessiner. Rien de ce qui dépend du **contenu de ton
gabarit** (noms de blocs, orthographe des états de visibilité, tags d'attributs) n'est
vérifiable par un compilateur — d'où la liste de points à regarder plus bas.

Contrôlé par ailleurs : structure équilibrée, et les décisions des deux modules
de règles rejouées sur un miroir — `ColonneRules` (Ø 60/75/76/100/101/125/126/150/160/200/300
→ 75/75/100/100/125/125/150/150/150/150/150, étiquettes et justification conformes) et
`RegardRules` (cotes 15/20/45/60/100/120/130/200 → 20/20/50/60/100/120/**120**/**120**,
6 lectures de nom de bloc, 7 cas de repère dont `R1,R9` → `R10` et `R1,R2,R03` → `R4`,
puis 5 extractions de repère et 4 étiquettes rejouées sur les **chaînes réelles du
gabarit**, 2 jeux d'états candidats, 4 jeux d'attributs `txtRegard`, 8 lectures de nom de
bloc **par famille** — `Regard 60x60` n'est pas une grille, `G01grille` n'est pas une
taille — et 3 numérotations sur un plan mélangé `R`/`G`/`C`, qui ne se marchent pas dessus).

### Compiler et charger

Le projet vise **trois socles .NET**, parce qu'AutoCAD en a changé : `net48` (2021-2024),
`net8.0-windows` (2025.0), `net10.0-windows` (2025.1 et 2026). Charger la DLL du mauvais
socle donne exactement le symptôme « NETLOAD passe, aucune commande ».

```
build.cmd                                        les trois cibles, Release
build.cmd Release "D:\Autodesk\AutoCAD 2024\"    contre une installation locale
```

Quelle DLL ? `(getvar "ACADVER")` dans AutoCAD, puis le tableau du
[README racine](../../../README.md#1-quelle-version-dautocad). Et si la DLL vient d'un ZIP
téléchargé : **la débloquer** (clic droit → Propriétés → Débloquer), sinon .NET refuse de la
charger.

Le premier essai reste à faire sur le poste. Points à regarder en priorité au premier
passage :

- le nom réel des blocs `C00`…`C04` et de leurs états de visibilité (`75`, `75P`…) ;
- le nom de la propriété dynamique de visibilité dans ton gabarit ;
- l'ancrage du MTEXT après changement de justification (`Attachment` puis `Location`) ;
- les tailles réellement présentes : **9** pour les regards (20, 30, 40, 50, 60, 70, 80,
  100, 120 — ni 90 ni 110) et **4** pour les grilles (30, 40, 50, 60), d'où la découverte à
  l'exécution plutôt qu'une série figée ;
- le **message d'état de visibilité** : il dit quelle orthographe a pris (`50`, `50x50`…).
  Je n'ai vu qu'une seule valeur dans le DXF (`50`, sur un regard) — c'est lui qui
  confirmera que la convention vaut pour toutes les tailles et pour `G01grille`.

## À suivre

**Fosses, bassins, séparateurs, puisards** — bloqués, et pour **deux** raisons, pas une :

1. le gabarit **n'a aucun bloc** pour eux — vérifié sur les 144 noms de sa table
   `BLOCK_RECORD` ;
2. le **vocabulaire contrôlé AROD** n'a pas de code de repère pour eux non plus. Il fixe
   `R / T / SPH / G / C / Amont / Aval / Égout / Brchmt` (`vocabulaire_controle_arod.md` §2) :
   fosse et bassin n'y figurent pas. Ils n'existent dans le dépôt que comme *constats* de
   rapport (« ancienne fosse d'aisance à supprimer ») et comme objet riche de l'app.

Les dessiner aujourd'hui, ce serait inventer **un symbole et une convention de repère** —
ce que la règle maison interdit sans source.

Approche retenue le jour où la convention existera : **dessin paramétrique**, sans bloc. Le
modèle est déjà là côté app (`buildOFosse` / `buildOBassin`) : cadre / tampon / chambre
intérieure, chacun avec sa forme (ronde, carrée, rectangulaire, spéciale) et ses cotes, plus
des chambres multiples avec `offsetX/Y` et `entreChambres`. La commande tracerait cette
géométrie en LWPOLYLINE / CIRCLE, aux vraies dimensions.

**Le 90x90** n'est atteignable par aucune commande : les neuf `Regard NxN` s'arrêtent à 80
puis sautent à 100, et seul `R02Rectangle` porte un état 90 — au prix de son étiquette figée.

**Autres blocs du gabarit sans commande** : `EP Dauphin`, `depf`, `deps`, `Départ de chute`,
`sphParcours`, `BPE`. Repérés, non traités.

Sans objet depuis la bascule : le remplissage des **attributs** (`NOM, FORME, LEXT, lEXT, LINT,
lINT, FE, PROF, OBS` du bloc `AROD_REGARD` **du LISP**, qui n'est pas dans le gabarit) —
la commande renseigne les trois attributs de `txtRegard`, qui sont ceux du gabarit réel.

## Voir aussi

- Diamètres par matériau, sourcés : `../Canalisations/DiametresRules.cs` (chaque série porte
  sa norme). Cette ligne citait `data/diametres_canalisations.md` du dépôt `arod-ecosystem` :
  **ce fichier n'existe pas**, vérifié.
- Étiquettes et blocs par matériau côté LISP : `skills/arod-plan-cad/scripts/txt_materiaux.lsp`
