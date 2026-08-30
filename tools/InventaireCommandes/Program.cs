using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

namespace InventaireCommandes
{
    /// <summary>
    /// Liste les commandes AutoCAD reellement enregistrees dans une DLL compilee,
    /// et verifie qu'aucune n'a disparu.
    ///
    /// Pourquoi cet outil : le compilateur ne voit pas la difference entre une
    /// commande enregistree et une commande dont on a perdu l'attribut. Une
    /// [CommandMethod] supprimee par megarde compile parfaitement -- et la
    /// commande n'existe plus dans AutoCAD. C'est exactement le genre de
    /// regression qu'on ne decouvre qu'en tapant le nom dans la ligne de
    /// commande, trop tard.
    ///
    /// Usage :
    ///     InventaireCommandes &lt;chemin.dll&gt; [--attendu NOM1,NOM2,...]
    ///
    /// Sans --attendu : affiche l'inventaire, code de sortie 0.
    /// Avec --attendu : code de sortie 1 si une commande attendue manque.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            if (args.Length == 0)
            {
                Console.Error.WriteLine("Usage : InventaireCommandes <chemin.dll> [--attendu NOM1,NOM2,...]");
                return 2;
            }

            string chemin = args[0];
            if (!File.Exists(chemin))
            {
                Console.Error.WriteLine($"Introuvable : {chemin}");
                return 2;
            }

            string[] attendues = Array.Empty<string>();
            int i = Array.IndexOf(args, "--attendu");
            if (i >= 0)
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("--attendu veut une liste de noms separes par des virgules.");
                    return 2;
                }
                attendues = args[i + 1]
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim())
                    .Where(s => s.Length > 0)
                    .ToArray();
            }

            var trouvees = Lire(chemin);

            Console.WriteLine($"Commandes enregistrees dans {Path.GetFileName(chemin)} :");
            Console.WriteLine();
            foreach (var (cmd, ou) in trouvees.OrderBy(t => t.Item1, StringComparer.Ordinal))
                Console.WriteLine($"  {cmd,-16} <- {ou}");
            Console.WriteLine();
            Console.WriteLine($"{trouvees.Count} commande(s).");

            if (attendues.Length == 0) return 0;

            var noms = new HashSet<string>(trouvees.Select(t => t.Item1), StringComparer.OrdinalIgnoreCase);
            var manquantes = attendues.Where(a => !noms.Contains(a)).ToArray();

            Console.WriteLine();
            if (manquantes.Length > 0)
            {
                Console.Error.WriteLine("MANQUANTES : " + string.Join(", ", manquantes));
                Console.Error.WriteLine("Une [CommandMethod] a disparu, ou son nom a change.");
                return 1;
            }

            Console.WriteLine($"Les {attendues.Length} commandes attendues sont toutes presentes.");
            return 0;
        }

        /// <summary>Parcourt les metadonnees et releve chaque [CommandMethod("NOM")].</summary>
        private static List<(string, string)> Lire(string chemin)
        {
            var resultat = new List<(string, string)>();

            using var fs = File.OpenRead(chemin);
            using var pe = new PEReader(fs);
            var md = pe.GetMetadataReader();

            foreach (var th in md.TypeDefinitions)
            {
                var td = md.GetTypeDefinition(th);
                string ns = md.GetString(td.Namespace);
                string tn = md.GetString(td.Name);

                foreach (var mh in td.GetMethods())
                {
                    var methode = md.GetMethodDefinition(mh);
                    foreach (var ah in methode.GetCustomAttributes())
                    {
                        var attr = md.GetCustomAttribute(ah);
                        if (NomAttribut(md, attr) != "CommandMethodAttribute") continue;

                        string nom = PremiereChaine(md, attr);
                        string ou = string.IsNullOrEmpty(ns)
                            ? $"{tn}.{md.GetString(methode.Name)}"
                            : $"{ns}.{tn}.{md.GetString(methode.Name)}";
                        resultat.Add((nom, ou));
                    }
                }
            }

            return resultat;
        }

        private static string NomAttribut(MetadataReader md, CustomAttribute attr)
        {
            // L'attribut vient d'une autre assembly (acmgd) : son constructeur est
            // une MemberReference dont le parent est la TypeReference cherchee.
            if (attr.Constructor.Kind != HandleKind.MemberReference) return "";
            var mr = md.GetMemberReference((MemberReferenceHandle)attr.Constructor);
            if (mr.Parent.Kind != HandleKind.TypeReference) return "";
            return md.GetString(md.GetTypeReference((TypeReferenceHandle)mr.Parent).Name);
        }

        /// <summary>
        /// Le blob d'un attribut : prologue 0x0001, puis les arguments fixes serialises.
        /// Le premier de [CommandMethod] est le nom de la commande, en SerString
        /// (longueur compressee + UTF-8).
        /// </summary>
        private static string PremiereChaine(MetadataReader md, CustomAttribute attr)
        {
            var br = md.GetBlobReader(attr.Value);
            if (br.ReadUInt16() != 1) return "?";
            return br.ReadSerializedString() ?? "?";
        }
    }
}
