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
4. **Point du regard**, puis **point de l'étiquette**.

### Les règles

| Règle | Détail |
|---|---|
| **Taille du bloc** | la plus petite taille **disponible ≥ la cote** — un regard ne rétrécit pas (cote 45 → `Regard 50x50`) |
| **Au-delà du plus grand bloc** | symbole **plafonné**, et la commande le dit à l'écran |
| **Repère** | `R01, R02` → `R03` · `R1, R9` → `R10` · dessin vierge → `R01`. Le padding suit celui du plan (une numérotation en `R1` reste en `R1`) |
| **Justification** | identique à `COLONNE` : le texte **s'écarte** du symbole |

### Rien n'est supposé du gabarit

Les tailles ne sont **pas figées dans le code** : la commande balaie la table des blocs à la
recherche des noms `Regard NxN` (lecture tolérante : `Regard60X60`, espaces multiples ; les
rectangles sont ignorés, les blocs du gabarit sont carrés) et retient le **nom exact** trouvé.
Aucun bloc de regard dans le dessin → message clair, rien d'écrit.

Les repères déjà posés sont lus dans les MTEXT et TEXT du calque des ouvrages ; un texte qui
n'est pas un repère est simplement ignoré.

## Fichiers

| Fichier | Rôle |
|---|---|
| `ColonneRules.cs` | **Logique pure**, aucune dépendance AutoCAD : taille du bloc, texte de l'étiquette, justification. C'est ici que se relisent les décisions. |
| `ColonneConfig.cs` | Charte de dessin (calque, hauteur, style), préfixes de blocs, vocabulaire, mémoire de session. |
| `ColonneCommands.cs` | Dialogue et dessin de `COLONNE`. Ne décide de rien. |
| `RegardRules.cs` | **Logique pure** de `REGARD` : taille du bloc, lecture d'un nom `Regard NxN`, repère suivant. |
| `RegardConfig.cs` | Préfixes (bloc, repère) et mémoire de session du regard. La charte de plan reste celle de `ColonneConfig`. |
| `RegardCommands.cs` | Dialogue, lecture du dessin et dessin de `REGARD`. |
| `AssainissementDraw.cs` | Helpers **partagés** par toutes les commandes du module : `EnsureLayer`, `ResolveBlockByPrefix`, `SetVisibiliteState`. |

Le projet est en SDK-style (`net48`) : **rien à ajouter au `.csproj`**, les fichiers sont
pris automatiquement.

## État

⚠ **Non compilé, non exécuté.** Écrit hors poste AutoCAD (pas de `acdbmgd` / `accoremgd`,
pas de toolchain .NET). Contrôlé : structure équilibrée, et les décisions des deux modules
de règles rejouées sur un miroir — `ColonneRules` (Ø 60/75/76/100/101/125/126/150/160/200/300
→ 75/75/100/100/125/125/150/150/150/150/150, étiquettes et justification conformes) et
`RegardRules` (cotes 15/20/45/60/100/120/130/200 → 20/20/50/60/100/120/**120**/**120**,
6 lectures de nom de bloc, 7 cas de repère dont `R1,R9` → `R10` et `R1,R2,R03` → `R4`).

Le premier build et le premier essai sont à faire sur le poste. Points à regarder en
priorité au premier passage :

- le nom réel des blocs `C00`…`C04` et de leurs états de visibilité (`75`, `75P`…) ;
- le nom de la propriété dynamique de visibilité dans ton gabarit ;
- l'ancrage du MTEXT après changement de justification (`Attachment` puis `Location`).

## À suivre

**Grilles avaloirs, grilles caniveaux, fosses et bassins** — même moule que `REGARD`
(blocs `Grille 30x30` … `Grille 60x60` déjà repérés dans le gabarit, sur le même calque).
Livrés une famille à la fois : rien n'étant exécutable hors du poste, une famille validée
en deux minutes vaut mieux qu'un lot de cinq à déboguer d'un coup.

Non traité non plus : le remplissage des **attributs** (`NOM, FORME, LEXT, lEXT, LINT,
lINT, FE, PROF, OBS` du bloc dynamique `AROD_REGARD`) — la commande pose le bloc du
gabarit et une étiquette, comme `COLONNE`.

## Voir aussi

- Diamètres par matériau, sourcés : `data/diametres_canalisations.md` (dépôt `arod-ecosystem`)
- Étiquettes et blocs par matériau côté LISP : `skills/arod-plan-cad/scripts/txt_materiaux.lsp`
