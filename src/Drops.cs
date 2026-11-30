// Tables de butin des lox, des loups, des nains gris et des monstres des montagnes qui donnent des poils de Fenris.
// Les quantités sont écrites bornes incluses ; Rules.AmountMax ajoute le +1 qu'exige CharacterDrop.
// Une entrée modifiée garde ses autres réglages (multiplicateur d'étoiles, une par joueur…).
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;

namespace EmeraudeFaune
{
    static class Drops
    {
        class Rule
        {
            public string Creature, Item;
            public int? Min, Max;       // null : quantité inchangée
            public float? Chance;       // null : chance inchangée
            public bool AddIfMissing;   // entrée créée si la créature ne l'a pas (poils de Fenris)
        }

        static Rule Amount(string creature, string item, int min, int max) =>
            new Rule { Creature = creature, Item = item, Min = min, Max = max };

        static Rule Chance(string creature, string item, float chance) =>
            new Rule { Creature = creature, Item = item, Chance = chance };

        static Rule Added(string creature, string item, int min, int max) =>
            new Rule { Creature = creature, Item = item, Min = min, Max = max, Chance = 1f, AddIfMissing = true };

        static readonly Rule[] Table =
        {
            Amount("Lox", "LoxMeat", 8, 10),
            Amount("Lox", "LoxPelt", 4, 4),
            Amount("Wolf", "WolfMeat", 4, 4),
            Amount("Wolf", "WolfPelt", 2, 2),
            Chance("Wolf", "WolfFang", 0.8f),
            Chance("Greydwarf", "GreydwarfEye", 1f),
            Added("Fenring_Cultist", "WolfHairBundle", 2, 4),
            Added("Ulv", "WolfHairBundle", 1, 2),
            Added("Fenring", "WolfHairBundle", 1, 2),
        };

        internal static void Apply()
        {
            foreach (var group in Table.GroupBy(r => r.Creature))
            {
                var prefab = PrefabManager.Instance.GetPrefab(group.Key);
                var drops = prefab ? prefab.GetComponent<CharacterDrop>() : null;
                if (!drops)
                {
                    Plugin.Log.LogWarning($"Butin : créature {group.Key} introuvable, ignorée");
                    continue;
                }
                foreach (var rule in group) ApplyRule(drops, rule);
                Plugin.Log.LogInfo($"Butin {group.Key} : {Describe(drops.m_drops)}");
            }
        }

        static void ApplyRule(CharacterDrop drops, Rule rule)
        {
            var drop = drops.m_drops.FirstOrDefault(d => d.m_prefab && d.m_prefab.name == rule.Item);
            if (drop == null)
            {
                if (!rule.AddIfMissing)
                {
                    Plugin.Log.LogWarning($"Butin : {rule.Item} absent de {rule.Creature}, ignoré");
                    return;
                }
                var item = PrefabManager.Instance.GetPrefab(rule.Item);
                if (!item)
                {
                    Plugin.Log.LogWarning($"Butin : objet {rule.Item} introuvable, pas ajouté à {rule.Creature}");
                    return;
                }
                drop = new CharacterDrop.Drop { m_prefab = item, m_levelMultiplier = true };
                drops.m_drops.Add(drop);
            }
            if (rule.Min.HasValue)
            {
                drop.m_amountMin = rule.Min.Value;
                drop.m_amountMax = Rules.AmountMax(rule.Max.Value);
            }
            if (rule.Chance.HasValue) drop.m_chance = rule.Chance.Value;
        }

        // « LoxMeat 8–10 100 % ×étoiles, … » : quantités telles que le joueur les verra, max inclus.
        static string Describe(IEnumerable<CharacterDrop.Drop> drops) => string.Join(", ", drops.Select(d =>
        {
            int max = Rules.DisplayMax(d.m_amountMin, d.m_amountMax);
            string amount = max > d.m_amountMin ? $"{d.m_amountMin}–{max}" : $"{d.m_amountMin}";
            string name = d.m_prefab ? d.m_prefab.name : "?";
            return $"{name} {amount} {d.m_chance * 100:0} %" + (d.m_levelMultiplier ? " ×étoiles" : "");
        }));
    }
}
