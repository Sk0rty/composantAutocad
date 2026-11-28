using System;
using System.Collections.Generic;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Une donnée que le référentiel exige d'un plan AROD, et dont l'absence rend le plan
    /// inutilisable comme récolement.
    /// </summary>
    public enum PieceRecolement
    {
        /// <summary>Nature d'effluent : EU / EP / unitaire.</summary>
        NatureEffluent,
        /// <summary>Position : enterré / en élévation / supposé.</summary>
        Position,
        /// <summary>Type de ligne accordé à la position.</summary>
        TypeDeLigne,
        /// <summary>Matériau de la canalisation.</summary>
        Materiau,
        /// <summary>Diamètre de la canalisation.</summary>
        Diametre,
        /// <summary>Étiquette de diamètre posée sur le tronçon.</summary>
        Etiquette,
        /// <summary>Raccordement du tronçon à deux ouvrages.</summary>
        Raccordement,
        /// <summary>Fil d'eau ou profondeur calé sur l'ouvrage.</summary>
        FilEau
    }

    /// <summary>Ce qu'un passage de contrôle de récolement a trouvé.</summary>
    public sealed class BilanRecolement
    {
        /// <summary>Canalisations examinées.</summary>
        public int Canaux;
        /// <summary>Ouvrages examinés.</summary>
        public int Ouvrages;
        /// <summary>Manques par pièce.</summary>
        public Dictionary<PieceRecolement, int> Manques =
            new Dictionary<PieceRecolement, int>();
        /// <summary>Repères concernés, par pièce, dans l'ordre de lecture.</summary>
        public Dictionary<PieceRecolement, List<string>> Reperes =
            new Dictionary<PieceRecolement, List<string>>();

        /// <summary>Enregistre un manque sur un repère.</summary>
        public void Manque(PieceRecolement piece, string repere)
        {
            int n;
            Manques[piece] = Manques.TryGetValue(piece, out n) ? n + 1 : 1;
            List<string> l;
            if (!Reperes.TryGetValue(piece, out l))
            {
                l = new List<string>();
                Reperes[piece] = l;
            }
            string r = (repere ?? string.Empty).Trim();
            if (r.Length > 0 && !l.Contains(r)) l.Add(r);
        }
    }

    /// <summary>
    /// Le dossier de récolement : ce que le référentiel en dit, et ce que le plan doit
    /// porter pour en tenir lieu.
    ///
    /// **Le contenu d'un dossier de récolement n'est pas spécifié dans les sources.** Le
    /// référentiel ne le mentionne qu'une fois, comme la septième ligne du Poste 0 du
    /// bordereau : « **Fourniture de dossier de récolement sur support informatique** »,
    /// au forfait, quantité 1. Pas de liste de pièces, pas de format, pas d'échelle, pas
    /// de nomenclature. La NF EN 1610, qui régit la mise en œuvre et les essais, est
    /// **nommée** dans le cadre normatif (`regles_conception.md` §12) et nulle part
    /// développée — c'est une norme payante, et elle n'est pas reproduite ici.
    ///
    /// **Ce qui est spécifié, en revanche, c'est ce qu'un plan AROD doit porter.** Et
    /// comme le récolement *est* le plan, c'est là que le contrôle est possible.
    /// `arod-plan-cad/references/logique_metier_plan_arod.md` §2.2 à §2.4 énumère les
    /// données du tracé, avec le marquage de confiance d'AROD lui-même :
    ///
    /// | Donnée | Source | Confiance AROD |
    /// |---|---|---|
    /// | **nature d'effluent** EU / EP / unitaire | légende du gabarit | ✅ vérifié |
    /// | **position** enterré / élévation / supposé | légende du gabarit | ✅ vérifié |
    /// | le **type de ligne** qui en découle (enterré = pointillé `CACHE`) | §2.2 et §7 | ✅ vérifié |
    /// | **matériau et diamètre**, en **étiquette** sur le tronçon (`F%%C100` → « F Ø100 ») | gabarit | ✅ vérifié |
    /// | **sens d'écoulement**, par une **flèche** vers l'aval | blocs du gabarit | ✅ vérifié / 🟡 déduit pour le sens |
    /// | **fils d'eau** sur les regards, attributs `FE` ou `PROF` | gabarit | ✅ vérifié |
    ///
    /// **Ce passage contrôle sept de ces huit points.** Le huitième — la **flèche de sens
    /// d'écoulement** — ne l'est pas, et il faut dire pourquoi plutôt que de le passer
    /// sous silence : les noms de blocs flèche du gabarit (`Flèche canalisation`,
    /// `Flèche Dynamique`, `TxT_Flèche_Fonte`) sont documentés dans la logique métier mais
    /// **absents de l'extrait de gabarit** que l'extension peut vérifier. Chercher un bloc
    /// dont je n'ai pas pu confirmer le nom reviendrait à inventer un nom de bloc, ce que
    /// la maison s'interdit. Le **sens**, lui, n'est pas en cause : il vient de l'ordre du
    /// tracé, et `COTATION Canalisation` l'écrit déjà.
    ///
    /// **Le type de ligne est le seul contrôle vraiment nouveau.** Les six autres manques
    /// sont déjà signalés, chacun par son passage ; celui-ci confronte deux sources qui
    /// peuvent se contredire — la **situation** enregistrée en XData et le **type de
    /// ligne** effectivement porté par la polyligne. Un tronçon déclaré enterré mais tracé
    /// en trait plein est un plan qui se contredit lui-même, et aucun autre passage ne le
    /// voit.
    ///
    /// **Ce passage ne dessine rien**, huitième de suite : un inventaire de manques n'est
    /// pas une cote. Il **nomme la commande** qui comble chaque manque — c'est sa seule
    /// raison d'être, et c'est pour cela qu'il arrive en dernier.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RecolementRules
    {
        /// <summary>
        /// Le constat qui précède le contrôle : le contenu du dossier n'est pas dans les
        /// sources.
        /// </summary>
        public const string ContenuNonSpecifie =
            "LE CONTENU D'UN DOSSIER DE RECOLEMENT N'EST PAS SPECIFIE DANS LES SOURCES. Le"
            + " referentiel ne le mentionne qu'une fois, comme la septieme ligne du Poste 0"
            + " du bordereau : « Fourniture de dossier de recolement SUR SUPPORT"
            + " INFORMATIQUE », au forfait, quantite 1. Pas de liste de pieces, pas de"
            + " format, pas d'echelle, pas de nomenclature. La NF EN 1610, qui regit la"
            + " mise en oeuvre et les essais, est NOMMEE dans le cadre normatif"
            + " (regles_conception.md S12) et nulle part developpee : c'est une norme"
            + " payante, elle n'est pas reproduite ici. Ce qui est specifie, en revanche,"
            + " c'est CE QU'UN PLAN AROD DOIT PORTER -- et comme le recolement EST le plan,"
            + " c'est la que le controle est possible (logique_metier_plan_arod.md S2.2"
            + " a S2.4).";

        /// <summary>
        /// Le point que ce passage ne contrôle pas, et pourquoi.
        /// </summary>
        public const string FlecheNonControlee =
            "UN POINT SUR HUIT N'EST PAS CONTROLE : la FLECHE DE SENS D'ECOULEMENT, que le"
            + " gabarit exige (logique_metier_plan_arod.md S2.2, fleche vers l'aval). Les"
            + " noms de blocs fleche y sont documentes -- « Fleche canalisation »,"
            + " « Fleche Dynamique », « TxT_Fleche_Fonte » -- mais ils sont ABSENTS de"
            + " l'extrait de gabarit que l'extension peut verifier. Chercher un bloc dont"
            + " le nom n'a pas ete confirme reviendrait a inventer un nom de bloc, ce que la"
            + " maison s'interdit. Le SENS lui-meme n'est pas en cause : il vient de l'ordre"
            + " du trace, et COTATION Canalisation l'ecrit deja. A verifier a l'oeil, ou"
            + " donnez-moi le nom de bloc exact et je l'ajoute.";

        /// <summary>Le nom d'une pièce du récolement, en clair.</summary>
        public static string NomPiece(PieceRecolement piece)
        {
            switch (piece)
            {
                case PieceRecolement.NatureEffluent: return "nature d'effluent (EU/EP/unitaire)";
                case PieceRecolement.Position: return "position (enterre/elevation/suppose)";
                case PieceRecolement.TypeDeLigne: return "type de ligne accorde a la position";
                case PieceRecolement.Materiau: return "materiau";
                case PieceRecolement.Diametre: return "diametre";
                case PieceRecolement.Etiquette: return "etiquette de diametre sur le troncon";
                case PieceRecolement.Raccordement: return "raccordement a deux ouvrages";
                case PieceRecolement.FilEau: return "fil d'eau de l'ouvrage";
                default: return null;
            }
        }

        /// <summary>
        /// La commande qui comble ce manque. C'est la seule raison d'être de ce passage :
        /// un inventaire qui ne dit pas quoi faire ne sert à rien.
        /// </summary>
        public static string Remede(PieceRecolement piece)
        {
            switch (piece)
            {
                case PieceRecolement.NatureEffluent:
                case PieceRecolement.Position:
                case PieceRecolement.Materiau:
                case PieceRecolement.Diametre:
                    return "CANALMODIF -- enregistre type, situation, materiau et diametre"
                         + " sur le trace.";
                case PieceRecolement.TypeDeLigne:
                    return "CANALMODIF -- reappliquer la situation repose le type de ligne"
                         + " du gabarit (enterre = " + TypesDeLigneNoms.Cache + ", elevation ="
                         + " trait plein).";
                case PieceRecolement.Etiquette:
                    return "COTATION Diametres -- etiquette tout le plan d'un coup"
                         + " [Manquantes/Toutes].";
                case PieceRecolement.Raccordement:
                    return "RACCORDER, ou corriger le trace : un troncon doit joindre deux"
                         + " ouvrages pour que le reseau se calcule.";
                case PieceRecolement.FilEau:
                    return "FILEAU -- cale les fils d'eau en remontant depuis l'egout ;"
                         + " COTATION Profondeurs les cote ensuite.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Pourquoi cette pièce est exigée, et par quelle source.
        /// </summary>
        public static string Pourquoi(PieceRecolement piece)
        {
            switch (piece)
            {
                case PieceRecolement.NatureEffluent:
                    return "La legende du gabarit distingue « canalisation eaux usees /"
                         + " eaux pluviales / unitaire » (S2.2, verifie). Sans elle, la"
                         + " separation EU/EP -- interdiction de reseau mixte -- n'est pas"
                         + " lisible sur le plan.";
                case PieceRecolement.Position:
                    return "La legende distingue « canalisation enterree / en elevation /"
                         + " trace approximatif ou suppose » (S2.2, verifie). La position"
                         + " pilote le calque ET le type de ligne, et tout le metre"
                         + " enterre en depend.";
                case PieceRecolement.TypeDeLigne:
                    return "La position pilote le TYPE DE LIGNE : enterre = pointille "
                         + TypesDeLigneNoms.Cache + ", elevation = trait plein (S2.2 et S7,"
                         + " verifie). Un troncon declare enterre mais trace en trait plein"
                         + " est un plan qui se CONTREDIT, et c'est le seul point de ce"
                         + " controle qu'aucun autre passage ne voit.";
                case PieceRecolement.Materiau:
                case PieceRecolement.Diametre:
                    return "Materiau et diametre sont portes en etiquette sur le troncon,"
                         + " au format du gabarit « F%%C100 » soit « F " + "Ø"
                         + "100 » (S2.2, verifie). Sans eux, ni serie de diametres, ni"
                         + " largeur de tranchee, ni volume.";
                case PieceRecolement.Etiquette:
                    return "La donnee enregistree et l'etiquette DESSINEE sont deux choses"
                         + " differentes : un plan de recolement se lit a l'oeil, pas en"
                         + " interrogeant les XData. Le gabarit exige l'etiquette sur le"
                         + " troncon (S2.2, verifie).";
                case PieceRecolement.Raccordement:
                    return "Un troncon qui ne joint pas deux ouvrages sort du calcul de"
                         + " reseau : ni profondeur, ni pente, ni volume. Ce n'est pas une"
                         + " exigence de gabarit, c'est la condition de tout le reste.";
                case PieceRecolement.FilEau:
                    return "Les fils d'eau sont cotes sur les regards via les attributs FE"
                         + " ou PROF (S2.1 et S2.3, verifie). C'est l'altitude du radier au"
                         + " droit du regard, et l'ecart entre deux regards donne la pente.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// L'ordre de lecture des pièces : la donnée avant son dessin, le raccordement
        /// avant ce qu'il conditionne.
        /// </summary>
        public static PieceRecolement[] Ordre()
        {
            return new[]
            {
                PieceRecolement.Raccordement,
                PieceRecolement.NatureEffluent,
                PieceRecolement.Position,
                PieceRecolement.TypeDeLigne,
                PieceRecolement.Materiau,
                PieceRecolement.Diametre,
                PieceRecolement.Etiquette,
                PieceRecolement.FilEau
            };
        }

        /// <summary>
        /// Le type de ligne attendu pour une situation, selon le gabarit : pointillé
        /// <c>CACHE</c> pour l'enterré, trait plein pour l'élévation.
        ///
        /// Rend **null** pour un tracé supposé : le référentiel n'en fixe pas le type de
        /// ligne, et la légende le range à part (« tracé approximatif ou supposé »). Ne
        /// rien attendre vaut mieux qu'attendre à tort.
        /// </summary>
        public static string TypeDeLigneAttendu(Situation situation)
        {
            if (situation == Situation.Enterree) return TypesDeLigneNoms.Cache;
            if (situation == Situation.Elevation) return TypesDeLigneNoms.Continu;
            return null;
        }

        /// <summary>
        /// Le type de ligne porté est-il accordé à la situation ?
        ///
        /// Vrai quand rien n'est attendu — tracé supposé — et vrai pour un type hérité du
        /// calque (<c>ByLayer</c>), puisque c'est alors le calque qui porte le motif et
        /// que le gabarit le prévoit ainsi. Un nom vide est traité comme hérité : c'est ce
        /// que rend une polyligne qui n'a jamais été touchée.
        ///
        /// Pour l'élévation, **les deux noms** de la ligne continue du gabarit sont
        /// acceptés — « Continuous » et « CONTINU » : ce sont le même motif sous deux
        /// langues, et n'en accepter qu'un signalerait à tort tous les tracés de l'autre.
        /// </summary>
        public static bool TypeDeLigneAccorde(Situation situation, string porte)
        {
            string attendu = TypeDeLigneAttendu(situation);
            if (attendu == null) return true;

            string p = (porte ?? string.Empty).Trim();
            if (p.Length == 0) return true;
            if (string.Equals(p, "ByLayer", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(p, "ByBlock", StringComparison.OrdinalIgnoreCase)) return true;

            if (string.Equals(attendu, TypesDeLigneNoms.Continu,
                              StringComparison.OrdinalIgnoreCase))
            {
                // Le gabarit porte la ligne continue sous DEUX noms, « Continuous » et
                // « CONTINU », selon la langue du dessin d'origine. N'en accepter qu'un
                // signalerait a tort tous les traces de l'autre.
                return string.Equals(p, TypesDeLigneNoms.Continu,
                                     StringComparison.OrdinalIgnoreCase)
                    || string.Equals(p, TypesDeLigneNoms.ContinuAlias,
                                     StringComparison.OrdinalIgnoreCase);
            }
            return string.Equals(p, attendu, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Le plan est-il complet au sens de ce contrôle ? Vrai quand aucun manque n'a été
        /// relevé **et** qu'il y avait quelque chose à relever.
        /// </summary>
        public static bool Complet(BilanRecolement b)
        {
            if (b == null) return false;
            if (b.Canaux == 0) return false;
            foreach (KeyValuePair<PieceRecolement, int> kv in b.Manques)
            {
                if (kv.Value > 0) return false;
            }
            return true;
        }

        /// <summary>
        /// Le nombre de pièces où il manque quelque chose.
        /// </summary>
        public static int PiecesIncompletes(BilanRecolement b)
        {
            if (b == null) return 0;
            int n = 0;
            foreach (KeyValuePair<PieceRecolement, int> kv in b.Manques)
            {
                if (kv.Value > 0) n++;
            }
            return n;
        }

        /// <summary>
        /// Une ligne d'inventaire pour une pièce. Rend null quand rien ne manque.
        /// </summary>
        public static string Ligne(PieceRecolement piece, int manques, int total,
                                   IList<string> reperes)
        {
            if (manques <= 0) return null;

            string t = NomPiece(piece) + " " + Separateur + " "
                     + manques.ToString(CultureInfo.InvariantCulture) + " sur "
                     + total.ToString(CultureInfo.InvariantCulture);

            if (reperes != null && reperes.Count > 0)
            {
                int montre = reperes.Count > MaxReperes ? MaxReperes : reperes.Count;
                string[] vus = new string[montre];
                for (int i = 0; i < montre; i++) vus[i] = reperes[i];
                t += " (" + string.Join(", ", vus);
                if (reperes.Count > montre)
                {
                    t += " et " + (reperes.Count - montre).ToString(
                        CultureInfo.InvariantCulture) + " autre"
                       + (reperes.Count - montre > 1 ? "s" : "");
                }
                t += ")";
            }
            return t;
        }

        /// <summary>Le bilan en clair.</summary>
        public static string Bilan(BilanRecolement b)
        {
            if (b == null) return null;
            if (b.Canaux == 0)
                return "Rien a controler : aucune canalisation sur ce plan.";

            int incompletes = PiecesIncompletes(b);
            if (incompletes == 0)
            {
                return "Les SEPT points controles sont complets sur "
                     + b.Canaux.ToString(CultureInfo.InvariantCulture)
                     + " canalisation" + (b.Canaux > 1 ? "s" : "") + " et "
                     + b.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage" + (b.Ouvrages > 1 ? "s" : "")
                     + ". Reste la fleche de sens, non controlee.";
            }
            return incompletes.ToString(CultureInfo.InvariantCulture) + " point"
                 + (incompletes > 1 ? "s" : "") + " incomplet"
                 + (incompletes > 1 ? "s" : "") + " sur les sept controles.";
        }

        /// <summary>
        /// Ce qu'il reste à faire, dit en une phrase. Null quand il n'y a rien à dire.
        /// </summary>
        public static string Conclusion(BilanRecolement b)
        {
            if (b == null || b.Canaux == 0) return null;
            if (Complet(b))
            {
                return "Ce plan porte les donnees qu'un recolement demande, au sens des"
                     + " sept points controles. Cela ne vaut PAS quitus du dossier : son"
                     + " contenu n'est pas specifie dans les sources, et la fleche de sens"
                     + " n'est pas verifiee ici.";
            }
            return "Chaque point incomplet est suivi de la commande qui le comble. Les"
                 + " reprendre dans l'ordre donne : le raccordement conditionne les"
                 + " profondeurs, qui conditionnent le reste.";
        }

        /// <summary>Ce que ce contrôle ne dit pas.</summary>
        public const string HorsControle =
            "Hors de portee. Ce passage controle les DONNEES DU TRACE, pas le dossier : ni"
            + " le format de remise, ni l'echelle, ni le cartouche, ni la nomenclature des"
            + " fichiers, ni les essais de reception (NF EN 1610, nommee et non"
            + " developpee), ni l'inspection televisee, ni les photos. Il ne verifie pas"
            + " non plus que les donnees enregistrees sont JUSTES -- seulement qu'elles"
            + " sont PRESENTES : un diametre faux passe ce controle, et seul le releve sur"
            + " site le corrigera.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, huitieme de suite : un inventaire de manques n'est"
            + " pas une cote. Il nomme la COMMANDE qui comble chaque manque -- c'est sa"
            + " seule raison d'etre, et c'est pourquoi il arrive en dernier dans la liste"
            + " des modes.";

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        /// <summary>Combien de repères sont nommés avant de compter le reste.</summary>
        private const int MaxReperes = 8;
    }
}
