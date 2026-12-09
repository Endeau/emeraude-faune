using System;
using HarmonyLib;

namespace EmeraudeFaune
{
    // Vie des créatures apprivoisées.
    //
    // Régénération : BaseAI.UpdateRegeneration (chez le propriétaire, dans UpdateAI) soigne toutes les 2 s de
    // GetMaxHealth() / m_regenAllHPTime par seconde, soit le plein en une heure, et rien du tout quand l'animal
    // apprivoisé a faim. Quand le minuteur vient de repartir de 0 (un passage de 2 s), on ajoute de quoi faire le
    // plein en Tamed.Regen seconds, faim ou pas.
    //
    // Vie des drakes : Character.SetupMaxHealth (Awake et SetLevel) fixe la vie maximale à GetMaxHealthBase() × niveau.
    // GetMaxHealthBase est multiplié pour un drake apprivoisé seulement ; Tameable.Tame refait le calcul au moment
    // où le drake devient apprivoisé, et le soigne entièrement.
    [HarmonyPatch(typeof(BaseAI), "UpdateRegeneration")]
    static class TamedRegenPatch
    {
        const float TickSeconds = 2f;

        static void Postfix(Character ___m_character, float ___m_regenTimer)
        {
            float seconds = Plugin.TamedRegenSeconds.Value;
            if (seconds <= 0f || ___m_regenTimer != 0f || !___m_character || !___m_character.IsTamed()) return;
            float max = ___m_character.GetMaxHealth();
            if (___m_character.GetHealth() >= max) return;
            ___m_character.Heal(max / seconds * TickSeconds, false);
        }
    }

    [HarmonyPatch(typeof(Character), "GetMaxHealthBase")]
    static class DrakeHealthPatch
    {
        internal static bool IsDrake(Character character)
            => global::Utils.GetPrefabName(character.gameObject) == Drakes.Prefab;

        static void Postfix(Character __instance, ref float __result)
        {
            if (__instance.IsPlayer() || !IsDrake(__instance) || !__instance.IsTamed()) return;
            __result *= Plugin.DrakeHealthMultiplier.Value;
        }
    }

    [HarmonyPatch(typeof(Tameable), "Tame")]
    static class DrakeTamedHealthPatch
    {
        static readonly Action<Character> SetupMaxHealth =
            AccessTools.MethodDelegate<Action<Character>>(AccessTools.Method(typeof(Character), "SetupMaxHealth"));

        static void Postfix(Tameable __instance)
        {
            var character = __instance.GetComponent<Character>();
            if (!character || !DrakeHealthPatch.IsDrake(character) || !character.IsTamed()) return;
            SetupMaxHealth(character);
            character.Heal(character.GetMaxHealth(), false);
        }
    }
}
