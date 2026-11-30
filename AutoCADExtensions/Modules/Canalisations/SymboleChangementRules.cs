using System.Collections.Generic;
using System.Collections.ObjectModel;
using AutoCADExtensions.Modules.Assainissement;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// **Le symbole de changement de diamètre / matériau**, demandé à l'essai : un
    /// BLOC posé sur le tracé, et non une étiquette en ligne de repère.
    ///
    /// ## Pourquoi un bloc plutôt qu'un texte
    ///
    /// Une frontière de portion était annotée par un MULTILEADER sur `A700` — « Ø110 →
    /// Ø125 ». C'est une **observation**, et une observation se range avec les défauts.
    /// Un changement de diamètre n'est pas un défaut : c'est un **ouvrage**, au même
    /// titre qu'un té ou qu'un siphon, et il se lit au symbole.
    ///
    /// ## Le nom est celui que vous donnez
    ///
    /// Le bloc s'appelle <see cref="NomDuBloc"/>. **S'il existe déjà dans le dessin —
    /// parce que le gabarit le porte — c'est LUI qui sert, tel quel.** La géométrie
    /// ci-dessous n'est créée que lorsqu'il manque, pour que la commande ne reste pas
    /// muette faute de bloc.
    ///
    /// Elle est donc une **décision de charte**, comme les quatorze symboles de constat,
    /// et elle est réversible d'un seul fichier : le jour où le vrai bloc arrive, il
    /// prend la place sans qu'une ligne de commande change.
    ///
    /// ## Ce que la géométrie dit
    ///
    /// Un **cône de réduction vu en plan** : un trapèze, large d'un côté, étroit de
    /// l'autre. C'est ce que l'ouvrage est, et il se lit dans le sens du tracé — posé
    /// avec la rotation de la portion, le large regarde l'amont.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class SymboleChangementRules
    {
        /// <summary>Le nom du bloc, tel que vous l'avez nommé.</summary>
        public const string NomDuBloc = "chgmtDnMat";

        /// <summary>Largeur hors tout, en unités dessin.</summary>
        public const double LargeurU = 0.30;

        /// <summary>Hauteur hors tout, en unités dessin.</summary>
        public const double HauteurU = 0.20;

        /// <summary>Le calque de pose : celui des éléments ponctuels d'assainissement.</summary>
        public static string Calque() { return CalquesArod.ElementAssainissement; }

        /// <summary>
        /// La spécification, au format de la charte des symboles — mêmes primitives,
        /// même contrôle au banc.
        /// </summary>
        public static SpecSymbole Spec()
        {
            return new SpecSymbole
            {
                NomDuBloc = NomDuBloc,
                MotCle = "CHGmt",
                LargeurU = LargeurU,
                HauteurU = HauteurU,
                Constat = "changement_diametre_materiau",
                Traits = new ReadOnlyCollection<TraitDuSymbole>(
                    new List<TraitDuSymbole>
                    {
                        // Le cone de reduction, vu en plan : large a gauche (amont),
                        // etroit a droite.
                        new TraitDuSymbole
                        {
                            Type = PrimitiveSymbole.PolyligneFermee,
                            Coords = new[] { -0.15, -0.10, -0.15, 0.10,
                                              0.15, 0.05, 0.15, -0.05 }
                        }
                    })
            };
        }

        /// <summary>Ce que ce symbole remplace, et pourquoi.</summary>
        public static string PourquoiUnBlocEtPasUneEtiquette()
        {
            return "UN CHANGEMENT DE DIAMETRE EST UN OUVRAGE, PAS UNE OBSERVATION. Il"
                + " etait annote par une ligne de repere sur A700 -- le calque des"
                + " defauts --, ce qui le rangeait avec les desordres. Il se pose"
                + " desormais comme un BLOC, " + NomDuBloc + ", sur "
                + Calque() + ", au meme titre qu'un te ou qu'un siphon, et avec la"
                + " rotation de la portion : le large du cone regarde l'amont.";
        }

        /// <summary>D'où vient la géométrie, et ce qui la remplacera.</summary>
        public static string LeBlocDuDessinPrimeSurLaCharte()
        {
            return "SI LE DESSIN PORTE DEJA « " + NomDuBloc + " », C'EST LUI QUI SERT."
                + " La geometrie de charte -- un cone de reduction vu en plan -- n'est"
                + " creee que lorsque le bloc manque, pour que la commande ne reste pas"
                + " muette. Elle est une DECISION, pas un releve : le bloc n'est ni dans"
                + " les 138 du gabarit, ni dans les 92 du plan fourni. Le jour ou le vrai"
                + " bloc arrive dans le dessin, il prend la place sans qu'une ligne de"
                + " code change.";
        }
    }
}
