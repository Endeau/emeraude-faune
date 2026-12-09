// Reproduction des lox, des loups et des drakes apprivoisés.
//
// Satiété : Tameable.m_fedDuration (600 s en vanilla) passe à 300 s, mais seulement pour les animaux apprivoisés.
// Le patch sur Tameable.IsHungry choisit la durée selon IsTamed() à chaque appel. Le prefab garde sa valeur vanilla :
// l'apprivoisement (TamingUpdate) exige aussi !IsHungry(), un animal sauvage garde donc la durée vanilla et ne
// demande pas deux fois plus de nourriture. Un animal apprivoisé affamé ne gagne plus de points d'amour : il faut le
// nourrir deux fois plus souvent.
//
// Petits étoilés : Procreation.Procreate (chez le propriétaire, toutes les m_updateInterval secondes) fait naître
// le petit quand la gestation est finie, au niveau Max(m_minOffspringLevel, niveau de la mère). À cet appel-là
// seulement, on remplace m_minOffspringLevel par le niveau tiré, puis on remet la valeur d'origine : un seul tirage
// par naissance.
using System;
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;

namespace EmeraudeFaune
{
    static class Breeding
    {
        internal static readonly HashSet<string> Species = new HashSet<string> { "Lox", "Wolf", Drakes.Prefab };
        internal const float FedDuration = 300f;
        internal static readonly Dictionary<string, float> VanillaFedDuration = new Dictionary<string, float>();

        // Ne modifie pas le prefab : garde la durée vanilla par espèce, pour le patch de IsHungry.
        internal static void RecordVanillaSatiety()
        {
            foreach (var name in Species)
            {
                var prefab = PrefabManager.Instance.GetPrefab(name);
                var tameable = prefab ? prefab.GetComponent<Tameable>() : null;
                if (!tameable)
                {
                    Plugin.Log.LogWarning($"Satiété : {name} sans Tameable, ignoré");
                    continue;
                }
                VanillaFedDuration[name] = tameable.m_fedDuration;
                Plugin.Log.LogInfo($"Satiété {name} : {tameable.m_fedDuration:0} s sauvage, {FedDuration:0} s apprivoisé");
            }
        }
    }

    // La satiété courte ne vaut que pour les animaux apprivoisés : l'apprivoisement (TamingUpdate) exige aussi
    // !IsHungry(), un animal sauvage garde donc la durée vanilla.
    [HarmonyPatch(typeof(Tameable), nameof(Tameable.IsHungry))]
    static class TamedHungerPatch
    {
        static void Prefix(Tameable __instance)
        {
            if (!Breeding.VanillaFedDuration.TryGetValue(global::Utils.GetPrefabName(__instance.gameObject), out float vanilla)) return;
            __instance.m_fedDuration = __instance.IsTamed() ? Breeding.FedDuration : vanilla;
        }
    }

    [HarmonyPatch(typeof(Procreation), "Procreate")]
    static class ProcreatePatch
    {
        static readonly Func<Procreation, bool> IsPregnant =
            AccessTools.MethodDelegate<Func<Procreation, bool>>(AccessTools.Method(typeof(Procreation), "IsPregnant"));
        static readonly Func<Procreation, bool> IsDue =
            AccessTools.MethodDelegate<Func<Procreation, bool>>(AccessTools.Method(typeof(Procreation), "IsDue"));

        static void Prefix(Procreation __instance, Character ___m_character, ZNetView ___m_nview, out int __state)
        {
            __state = __instance.m_minOffspringLevel;
            if (!___m_character || !___m_nview || !___m_nview.IsValid() || !___m_nview.IsOwner()) return;
            string species = global::Utils.GetPrefabName(__instance.gameObject);
            if (!Breeding.Species.Contains(species) || !IsPregnant(__instance) || !IsDue(__instance)) return;

            int motherLevel = ___m_character.GetLevel();
            int level = Rules.OffspringMinLevel(motherLevel, UnityEngine.Random.value, __state);
            __instance.m_minOffspringLevel = level;
            int born = Math.Max(level, motherLevel);
            Plugin.Log.LogInfo($"Naissance {species} : mère niveau {motherLevel}, petit niveau {born} ({born - 1} étoile(s))");
        }

        // Finalizer plutôt que Postfix : la valeur d'origine revient même si Procreate lève une exception.
        static void Finalizer(Procreation __instance, int __state) => __instance.m_minOffspringLevel = __state;
    }
}
