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

### Deux chemins, selon ce que contient le dessin

| Le dessin a… | Symbole posé | Étiquette posée |
|---|---|---|
| le gabarit AROD | **`R01Carre`**, bloc dynamique, état de visibilité = **le côté en cm** (`"50"`) | **`txtRegard`**, trois attributs renseignés |
| seulement les blocs par dimension | `Regard 60x60` | MTEXT de même contenu, hauteur 0,2 |
| ni l'un ni l'autre | — message clair, rien d'écrit | — |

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
| `AssainissementDraw.cs` | Helpers **partagés** par tout le module : `EnsureLayer`, `ResolveBlockByPrefix`, `SetVisibiliteState` (avec orthographes candidates), `InsererBlocAvecAttributs`. |

Le projet est en SDK-style (`net48`) : **rien à ajouter au `.csproj`**, les fichiers sont
pris automatiquement.

## État

✅ **Compilé.** Le projet compile désormais **sans AutoCAD installé** : le `.csproj` détecte
une installation locale (AutoCAD 2021 → 2026) et, à défaut, retombe sur les assemblies de
référence publiées par Autodesk (paquet NuGet `AutoCAD.NET` 24.3.0 = AutoCAD 2024). Build
`Debug` et `Release` : **0 erreur, 0 avertissement**. L'inventaire des métadonnées de la DLL
produite confirme les 4 commandes du module — `COLONNE`, `REGARD`, `GRILLE`, `CANIVEAU` —
parmi les 16 de l'extension.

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

### Compiler

Depuis la racine du dépôt :

```
build.cmd              (Release, détection automatique d'AutoCAD)
build.cmd Debug
build.cmd Release "D:\Autodesk\AutoCAD 2024\"      (installation hors chemin standard)
```

Sans le script : `dotnet build AutoCADExtensions\AutoCADExtensions.csproj -c Release`.
Puis dans AutoCAD : commande **NETLOAD**, choisir
`AutoCADExtensions\bin\Release\net48\AutoCADExtensions.dll`, et taper **AIDE**.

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

**Grilles avaloirs, grilles caniveaux, fosses et bassins** — même moule que `REGARD`
(blocs `Grille 30x30` … `Grille 60x60` déjà repérés dans le gabarit, sur le même calque).
Livrés une famille à la fois : rien n'étant exécutable hors du poste, une famille validée
en deux minutes vaut mieux qu'un lot de cinq à déboguer d'un coup.

**Fosses, bassins, séparateurs, puisards** — et c'est un tout autre chantier : le dépôt les
modélise richement côté app (types, sous-types, multi-chambres, volumes) mais le gabarit
**n'a aucun bloc** pour eux, et aucune règle de dimensionnement n'existe. Il faudra
trancher ce qu'on dessine avant d'écrire quoi que ce soit.

Reste inexploité du même gabarit : **`R02Rectangle`** (regards rectangulaires — les
commandes ne posent que des carrés). Aucune doc ne le mentionne ; trouvé dans le DXF.

Sans objet depuis la bascule : le remplissage des **attributs** (`NOM, FORME, LEXT, lEXT, LINT,
lINT, FE, PROF, OBS` du bloc `AROD_REGARD` **du LISP**, qui n'est pas dans le gabarit) —
la commande renseigne les trois attributs de `txtRegard`, qui sont ceux du gabarit réel.

## Voir aussi

- Diamètres par matériau, sourcés : `data/diametres_canalisations.md` (dépôt `arod-ecosystem`)
- Étiquettes et blocs par matériau côté LISP : `skills/arod-plan-cad/scripts/txt_materiaux.lsp`
