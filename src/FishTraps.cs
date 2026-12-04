// Cages de Fish Attractor & Traps (OctoberJemini) : le poisson ne dépend plus que de l'appât.
//
// Le mod d'origine n'accepte dans une cage qu'un poisson de son biome natif, sauf si le propriétaire de la cage l'a
// déjà pêché à la canne. Sur le serveur dédié le biome lu vaut toujours None (aucun Heightmap chargé au village),
// donc seules les espèces déjà pêchées passaient. Le serveur choisit les poissons possibles dans
// FishTrap.Eligible(appât, biome, poissons connus) : on y ajoute aux poissons connus tous ceux qui mordent à l'appât.
// TrapEconomy.Eligible, plus direct, est trop court : Mono peut le recopier dans l'appelant et ignorer le patch.
// Plugin dépend en douce de Fish Attractor pour être chargé après lui. Sans Fish Attractor, rien ne s'applique.
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace EmeraudeFaune
{
    [HarmonyPatch]
    static class FishTraps
    {
        const string TrapType = "OctoberJemini.FishAttractor.FishTrap";

        static FieldInfo catalogField;
        static MethodInfo buildCatalog;

        static MethodBase Target() => AccessTools.Method(AccessTools.TypeByName(TrapType), "Eligible");

        static bool Prepare()
        {
            var type = AccessTools.TypeByName(TrapType);
            if (type == null) return false;
            catalogField = AccessTools.Field(type, "Catalog");
            buildCatalog = AccessTools.Method(type, "BuildCatalog");
            if (Target() != null && catalogField != null && buildCatalog != null) return true;
            Plugin.Log.LogWarning("Fish Attractor : FishTrap.Eligible ou Catalog introuvable, cages laissées telles quelles");
            return false;
        }

        static MethodBase TargetMethod() => Target();

        static void Prefix(string __0, ref HashSet<string> __2)
        {
            if (!Plugin.TrapsBaitOnly.Value) return;
            var catalog = (IDictionary)catalogField.GetValue(null);
            if (catalog.Count == 0) buildCatalog.Invoke(null, null);
            if (__0 == null || !(catalog[__0] is IEnumerable catches)) return;
            var fish = new List<string>();
            foreach (var c in catches) fish.Add(Traverse.Create(c).Field("Fish").GetValue<string>());
            __2 = Rules.TrapKnownFish(__2, fish, true);
        }
    }
}
