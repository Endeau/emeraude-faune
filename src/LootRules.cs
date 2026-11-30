// Liste de butin réglable (Loot.Rules dans la config), sans dépendance à Unity, testée dans tests/.
//
// Une règle par créature et par objet, séparées par des virgules ou des retours à la ligne :
//   Créature:Objet=quantité     quantité fixe (« 4 ») ou intervalle bornes incluses (« 8-10 »)
//   Créature:Objet@chance       chance en pourcentage (« 80% », le % est facultatif)
//   Créature:Objet=4@50%        les deux, la quantité d'abord
//   +Créature:Objet...          ajoute l'objet si la créature ne le donne pas (1 à 100 % par défaut)
// Les noms sont ceux des prefabs du jeu. Une règle mal écrite est rejetée avec un message ; les autres s'appliquent.
using System;
using System.Collections.Generic;
using System.Globalization;

namespace EmeraudeFaune
{
    public sealed class LootRule
    {
        public string Creature, Item;
        public int? Min, Max;     // null : quantité inchangée (bornes incluses)
        public float? Chance;     // null : chance inchangée (0 à 1)
        public bool Add;          // entrée créée si la créature n'a pas l'objet
    }

    public static class LootRules
    {
        // CharacterDrop plafonne la quantité à 100.
        public const int MaxAmount = 100;

        // Tables de la 1.1.0, réglées dans le code avant que la liste existe.
        public const string Default =
            "Lox:LoxMeat=8-10, Lox:LoxPelt=4, Wolf:WolfMeat=4, Wolf:WolfPelt=2, Wolf:WolfFang@80%, " +
            "Greydwarf:GreydwarfEye@100%, +Fenring_Cultist:WolfHairBundle=2-4, +Ulv:WolfHairBundle=1-2, " +
            "+Fenring:WolfHairBundle=1-2";

        public sealed class Result
        {
            public readonly List<LootRule> Rules = new List<LootRule>();
            public readonly List<string> Errors = new List<string>();
        }

        public static Result Parse(string text)
        {
            var result = new Result();
            foreach (var raw in (text ?? "").Split(new[] { ',', '\n', '\r', ';' }))
            {
                string entry = raw.Trim();
                if (entry.Length == 0) continue;
                string error = TryParseEntry(entry.Replace(" ", "").Replace("\t", ""), out var rule);
                if (error == null) result.Rules.Add(rule);
                else result.Errors.Add($"« {entry} » : {error}");
            }
            return result;
        }

        static string TryParseEntry(string entry, out LootRule rule)
        {
            rule = new LootRule();
            if (entry.StartsWith("+"))
            {
                rule.Add = true;
                entry = entry.Substring(1);
            }

            string chancePart = null, amountPart = null;
            int at = entry.IndexOf('@');
            if (at >= 0)
            {
                chancePart = entry.Substring(at + 1);
                entry = entry.Substring(0, at);
                if (chancePart.Contains("=")) return "la quantité (=) s'écrit avant la chance (@)";
                if (chancePart.Contains("@")) return "une seule chance (@) par règle";
            }
            int eq = entry.IndexOf('=');
            if (eq >= 0)
            {
                amountPart = entry.Substring(eq + 1);
                entry = entry.Substring(0, eq);
                if (amountPart.Contains("=")) return "une seule quantité (=) par règle";
            }

            int colon = entry.IndexOf(':');
            if (colon <= 0 || colon == entry.Length - 1 || entry.IndexOf(':', colon + 1) >= 0)
                return "écrire Créature:Objet";
            rule.Creature = entry.Substring(0, colon);
            rule.Item = entry.Substring(colon + 1);

            if (amountPart != null)
            {
                string error = ParseAmount(amountPart, out int min, out int max);
                if (error != null) return error;
                rule.Min = min;
                rule.Max = max;
            }
            if (chancePart != null)
            {
                string percent = chancePart.EndsWith("%") ? chancePart.Substring(0, chancePart.Length - 1) : chancePart;
                if (!float.TryParse(percent, NumberStyles.Float, CultureInfo.InvariantCulture, out float value))
                    return "chance illisible (ex. @80%)";
                if (value < 0 || value > 100) return "chance entre 0 et 100 %";
                rule.Chance = value / 100f;
            }

            if (rule.Add)
            {
                rule.Min = rule.Min ?? 1;
                rule.Max = rule.Max ?? 1;
                rule.Chance = rule.Chance ?? 1f;
            }
            else if (amountPart == null && chancePart == null)
                return "donner une quantité (=4, =8-10) ou une chance (@80%)";
            return null;
        }

        static string ParseAmount(string text, out int min, out int max)
        {
            min = max = 0;
            int dash = text.IndexOf('-', 1);   // un « - » en tête serait un nombre négatif
            string low = dash < 0 ? text : text.Substring(0, dash);
            string high = dash < 0 ? text : text.Substring(dash + 1);
            if (!int.TryParse(low, NumberStyles.Integer, CultureInfo.InvariantCulture, out min) ||
                !int.TryParse(high, NumberStyles.Integer, CultureInfo.InvariantCulture, out max))
                return "quantité illisible (ex. =4 ou =8-10)";
            if (min < 1) return "quantité d'au moins 1 (pour couper un objet : @0%)";
            if (max > MaxAmount) return $"quantité d'au plus {MaxAmount}";
            if (min > max) return "intervalle à l'envers";
            return null;
        }

        // Règle réécrite au format de la liste (journal).
        public static string Describe(LootRule rule)
        {
            string text = (rule.Add ? "+" : "") + rule.Creature + ":" + rule.Item;
            if (rule.Min.HasValue)
                text += "=" + (rule.Max > rule.Min ? $"{rule.Min}-{rule.Max}" : $"{rule.Min}");
            bool defaultAddChance = rule.Add && rule.Chance == 1f;
            if (rule.Chance.HasValue && !defaultAddChance)
                text += "@" + (rule.Chance.Value * 100f).ToString("0.##", CultureInfo.InvariantCulture) + "%";
            return text;
        }
    }
}
