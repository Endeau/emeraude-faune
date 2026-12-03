// Prix de revente aux marchands (Trade.Prices dans la config), sans dépendance à Unity, testé dans tests/.
//
// Une entrée par objet, séparées par des virgules ou des retours à la ligne : Objet=pièces (nom de prefab).
// Le prix est celui d'un exemplaire ; 0 rend l'objet invendable. Une entrée mal écrite est rejetée avec un
// message ; les autres s'appliquent. Si un objet revient deux fois, la dernière entrée compte.
using System.Collections.Generic;
using System.Globalization;

namespace EmeraudeFaune
{
    public static class ItemPrices
    {
        // Demande des joueurs du 2026-12-03 : revendre les jetons de prime en fer à Haldor.
        public const string Default = "IronBountyToken=50";

        public sealed class Result
        {
            public readonly Dictionary<string, int> Prices = new Dictionary<string, int>();
            public readonly List<string> Errors = new List<string>();
        }

        public static Result Parse(string text)
        {
            var result = new Result();
            foreach (var raw in (text ?? "").Split(new[] { ',', '\n', '\r', ';' }))
            {
                string entry = raw.Trim().Replace(" ", "").Replace("\t", "");
                if (entry.Length == 0) continue;
                string error = TryParseEntry(entry, out string item, out int price);
                if (error == null) result.Prices[item] = price;
                else result.Errors.Add($"« {raw.Trim()} » : {error}");
            }
            return result;
        }

        static string TryParseEntry(string entry, out string item, out int price)
        {
            item = null;
            price = 0;
            string[] parts = entry.Split('=');
            if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length == 0) return "écrire Objet=pièces";
            if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out price))
                return "prix illisible (un nombre entier de pièces, 0 ou plus)";
            item = parts[0];
            return null;
        }
    }
}
