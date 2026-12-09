using HarmonyLib;

namespace EmeraudeFaune
{
    // Les créatures apprivoisées ne poussent plus leurs cris d'ambiance (Tamed.Silent) : un enclos plein devenait
    // insupportable. Le son de caresse et les bruits de combat restent.
    [HarmonyPatch(typeof(BaseAI), "DoIdleSound")]
    static class SilencePatch
    {
        static readonly AccessTools.FieldRef<BaseAI, Character> CharacterOf =
            AccessTools.FieldRefAccess<BaseAI, Character>("m_character");

        static bool Prefix(BaseAI __instance)
        {
            if (!Plugin.TamedSilent.Value) return true;
            var character = CharacterOf(__instance);
            return !character || !character.IsTamed();
        }
    }
}
