// Prix de revente réglés par la liste Trade.Prices de la config (format et analyse : ItemPrices.cs).
// Un marchand (Haldor, Hildir…) rachète tout objet dont m_value est au-dessus de 0, au prix m_value × la pile.
// m_shared est commun au prefab et à tous les exemplaires de l'objet : changer le prefab change aussi les objets
// déjà dans les sacs et les coffres. Avant chaque application, les objets déjà touchés reprennent leur prix du jeu
// de base : retirer une entrée rend la valeur d'origine.
using System.Collections.Generic;
using System.Linq;

namespace EmeraudeFaune
{
    static class Prices
    {
        // Prix d'origine de chaque objet touché au moins une fois, noté avant la première modification.
        static readonly Dictionary<string, int> Vanilla = new Dictionary<string, int>();

        internal static void Apply(string text)
        {
            if (!ObjectDB.instance) return;   // menu principal : rien à vendre, appliqué à l'entrée en jeu

            var parsed = ItemPrices.Parse(text);
            foreach (var error in parsed.Errors) Plugin.Log.LogWarning($"Prix : entrée ignorée {error}");

            foreach (var name in Vanilla.Keys.ToList())
            {
                var shared = Find(name);
                if (shared != null) shared.m_value = Vanilla[name];
            }

            foreach (var entry in parsed.Prices)
            {
                var shared = Find(entry.Key);
                if (shared == null)
                {
                    Plugin.Log.LogWarning($"Prix : objet {entry.Key} introuvable, ignoré");
                    continue;
                }
                if (!Vanilla.ContainsKey(entry.Key)) Vanilla[entry.Key] = shared.m_value;
                shared.m_value = entry.Value;
                Plugin.Log.LogInfo($"Prix {entry.Key} : {entry.Value} pièce(s) l'unité (jeu de base : {Vanilla[entry.Key]})");
            }
            foreach (var name in Vanilla.Keys.Except(parsed.Prices.Keys))
                Plugin.Log.LogInfo($"Prix {name} : valeur du jeu de base rendue ({Vanilla[name]})");
        }

        static ItemDrop.ItemData.SharedData Find(string name)
        {
            var prefab = ObjectDB.instance.GetItemPrefab(name);
            var drop = prefab ? prefab.GetComponent<ItemDrop>() : null;
            return drop ? drop.m_itemData.m_shared : null;
        }
    }
}
