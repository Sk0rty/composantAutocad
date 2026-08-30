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

## Fichiers

| Fichier | Rôle |
|---|---|
| `ColonneRules.cs` | **Logique pure**, aucune dépendance AutoCAD : taille du bloc, texte de l'étiquette, justification. C'est ici que se relisent les décisions. |
| `ColonneConfig.cs` | Charte de dessin (calque, hauteur, style), préfixes de blocs, vocabulaire, mémoire de session. |
| `ColonneCommands.cs` | Dialogue et dessin. Ne décide de rien. |

Le projet est en SDK-style (`net48`) : **rien à ajouter au `.csproj`**, les fichiers sont
pris automatiquement.

## État

⚠ **Non compilé, non exécuté.** Écrit hors poste AutoCAD (pas de `acdbmgd` / `accoremgd`,
pas de toolchain .NET). Contrôlé : structure équilibrée, et les décisions de
`ColonneRules` rejouées sur les cas du tableau ci-dessus (Ø 60/75/76/100/101/125/126/150/160/200/300
→ 75/75/100/100/125/125/150/150/150/150/150, étiquettes et justification conformes).

Le premier build et le premier essai sont à faire sur le poste. Points à regarder en
priorité au premier passage :

- le nom réel des blocs `C00`…`C04` et de leurs états de visibilité (`75`, `75P`…) ;
- le nom de la propriété dynamique de visibilité dans ton gabarit ;
- l'ancrage du MTEXT après changement de justification (`Attachment` puis `Location`).

## À suivre

Commande **REGARD** (regards de visite tous types, grilles avaloirs, grilles caniveaux,
fosses, bassins) — non commencée, volontairement remise à plus tard.

## Voir aussi

- Diamètres par matériau, sourcés : `data/diametres_canalisations.md` (dépôt `arod-ecosystem`)
- Étiquettes et blocs par matériau côté LISP : `skills/arod-plan-cad/scripts/txt_materiaux.lsp`
