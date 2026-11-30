// Tables de butin réglées par la liste Loot.Rules de la config (format et analyse : LootRules.cs).
// Avant chaque application, les créatures déjà touchées reprennent leur table du jeu de base : retirer une règle de
// la liste rend la valeur d'origine. Seules les créatures qui apparaissent ensuite prennent la nouvelle table ; celles
// déjà chargées gardent la leur jusqu'à ce que leur zone se recharge.
// Une entrée modifiée garde ses autres réglages (multiplicateur d'étoiles, une par joueur…).
using System.Collections.Generic;
using System.Linq;
using Jotunn.Managers;

namespace EmeraudeFaune
{
    static class Drops
    {
        // Table du jeu de base de chaque créature touchée au moins une fois, copiée avant la première modification.
        static readonly Dictionary<string, List<CharacterDrop.Drop>> Vanilla = new Dictionary<string, List<CharacterDrop.Drop>>();

        internal static bool Ready;   // prefabs du jeu de base chargés
        static string applied;        // dernière liste appliquée

        internal static void Apply(string text)
        {
            if (!Ready || text == applied) return;
            applied = text;

            var parsed = LootRules.Parse(text);
            foreach (var error in parsed.Errors) Plugin.Log.LogWarning($"Butin : règle ignorée {error}");

            foreach (var creature in Vanilla.Keys.ToList())
            {
                var drops = Find(creature);
                if (drops) drops.m_drops = Copy(Vanilla[creature]);
            }

            var touched = new List<string>();
            foreach (var group in parsed.Rules.GroupBy(r => r.Creature))
            {
                var drops = Find(group.Key);
                if (!drops)
                {
                    Plugin.Log.LogWarning($"Butin : créature {group.Key} introuvable, ignorée");
                    continue;
                }
                if (!Vanilla.ContainsKey(group.Key)) Vanilla[group.Key] = Copy(drops.m_drops);
                foreach (var rule in group) ApplyRule(drops, rule);
                touched.Add(group.Key);
            }

            Plugin.Log.LogInfo($"Butin : {parsed.Rules.Count} règle(s) lue(s), {parsed.Errors.Count} ignorée(s)");
            foreach (var creature in touched) Plugin.Log.LogInfo($"Butin {creature} : {Describe(Find(creature).m_drops)}");
            foreach (var creature in Vanilla.Keys.Except(touched))
                Plugin.Log.LogInfo($"Butin {creature} : table du jeu de base rendue");
        }

        static CharacterDrop Find(string creature)
        {
            var prefab = PrefabManager.Instance.GetPrefab(creature);
            return prefab ? prefab.GetComponent<CharacterDrop>() : null;
        }

        static List<CharacterDrop.Drop> Copy(IEnumerable<CharacterDrop.Drop> drops) => drops.Select(d => new CharacterDrop.Drop
        {
            m_prefab = d.m_prefab,
            m_amountMin = d.m_amountMin,
            m_amountMax = d.m_amountMax,
            m_chance = d.m_chance,
            m_onePerPlayer = d.m_onePerPlayer,
            m_levelMultiplier = d.m_levelMultiplier,
            m_levelMultiplierNotAmount = d.m_levelMultiplierNotAmount,
            m_dontScale = d.m_dontScale,
        }).ToList();

        static void ApplyRule(CharacterDrop drops, LootRule rule)
        {
            var drop = drops.m_drops.FirstOrDefault(d => d.m_prefab && d.m_prefab.name == rule.Item);
            if (drop == null)
            {
                if (!rule.Add)
                {
                    Plugin.Log.LogWarning($"Butin : {rule.Item} absent de {rule.Creature}, ignoré (écrire +{LootRules.Describe(rule)} pour l'ajouter)");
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
