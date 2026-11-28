using System;
using System.Collections.Generic;
using System.Globalization;

namespace ArodTests
{
    /// <summary>
    /// Banc minimal, sans dependance externe : un cadre de test qui demande lui-meme
    /// une restauration de paquets est un cadre qu'on finit par ne plus lancer.
    /// Chaque verification imprime son verdict ; le code de sortie vaut 1 des qu'une
    /// seule a echoue, ce qui suffit a faire rougir la CI.
    /// </summary>
    internal static class Banc
    {
        private static int _ok;
        private static int _ko;
        private static string _groupe = "";
        private static readonly List<string> _echecs = new List<string>();

        internal static void Groupe(string nom)
        {
            _groupe = nom;
            Console.WriteLine();
            Console.WriteLine("── " + nom + " " + new string('─', Math.Max(1, 60 - nom.Length)));
        }

        /// <summary>Verifie une egalite et rend le verdict lisible.</summary>
        internal static void Verifie(string quoi, object obtenu, object attendu)
        {
            string o = Texte(obtenu);
            string a = Texte(attendu);
            bool bon = string.Equals(o, a, StringComparison.Ordinal);

            if (bon)
            {
                _ok++;
                Console.WriteLine($"  ok     {quoi} -> {o}");
            }
            else
            {
                _ko++;
                string msg = $"{_groupe} · {quoi} -> OBTENU {o} · ATTENDU {a}";
                _echecs.Add(msg);
                Console.WriteLine($"  ECHEC  {quoi} -> obtenu {o}, attendu {a}");
            }
        }

        /// <summary>Verifie qu'une expression leve bien, et de la bonne famille.</summary>
        internal static void Leve<T>(string quoi, Action action) where T : Exception
        {
            try
            {
                action();
                _ko++;
                _echecs.Add($"{_groupe} · {quoi} -> aucune exception, attendu {typeof(T).Name}");
                Console.WriteLine($"  ECHEC  {quoi} -> aucune exception levee");
            }
            catch (T)
            {
                _ok++;
                Console.WriteLine($"  ok     {quoi} -> {typeof(T).Name}");
            }
        }

        private static string Texte(object v)
        {
            if (v == null) return "(null)";
            if (v is string s) return "\"" + s.Replace("\\", "\\\\") + "\"";
            if (v is double d) return d.ToString("0.####", CultureInfo.InvariantCulture);
            if (v is bool b) return b ? "vrai" : "faux";
            if (v is System.Collections.IEnumerable e && !(v is string))
            {
                List<string> parts = new List<string>();
                foreach (object x in e) parts.Add(Texte(x));
                return "[" + string.Join(", ", parts) + "]";
            }
            return v.ToString();
        }

        internal static int Bilan()
        {
            Console.WriteLine();
            Console.WriteLine(new string('═', 64));
            Console.WriteLine($"{_ok} PASS / {_ko} FAIL");
            if (_ko > 0)
            {
                Console.WriteLine();
                Console.WriteLine("Echecs :");
                foreach (string m in _echecs) Console.WriteLine("  · " + m);
                return 1;
            }
            return 0;
        }
    }
}
