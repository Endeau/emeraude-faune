// Cages de Fish Attractor & Traps : délai entre deux tentatives et chance de prise réglables.
//
// Le mod fixe ces valeurs dans TrapEconomy.Interval(skill) (900 s au niveau 0 de Pêche) et TrapEconomy.Loss(skill)
// (25 % de perte d'appât au niveau 0). Ces méthodes sont trop courtes pour un Postfix fiable (Mono peut les recopier
// dans l'appelant), donc on réécrit leurs appels dans TrapEconomy.Step (le calcul du serveur) et FishTrap.Hover
// (le texte affiché sur la cage).
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace EmeraudeFaune
{
    [HarmonyPatch]
    static class FishTrapPace
    {
        const string EconomyType = "OctoberJemini.FishAttractor.TrapEconomy";
        const string TrapType = "OctoberJemini.FishAttractor.FishTrap";

        static MethodInfo interval;
        static MethodInfo loss;

        static bool Prepare()
        {
            var economy = AccessTools.TypeByName(EconomyType);
            if (economy == null) return false;
            interval = AccessTools.Method(economy, "Interval");
            loss = AccessTools.Method(economy, "Loss");
            if (interval != null && loss != null && AccessTools.Method(economy, "Step") != null
                && AccessTools.Method(AccessTools.TypeByName(TrapType), "Hover") != null) return true;
            Plugin.Log.LogWarning("Fish Attractor : TrapEconomy.Interval, Loss, Step ou FishTrap.Hover introuvable, rythme des cages laissé tel quel");
            return false;
        }

        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(AccessTools.TypeByName(EconomyType), "Step");
            yield return AccessTools.Method(AccessTools.TypeByName(TrapType), "Hover");
        }

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code, MethodBase original)
        {
            int swapped = 0;
            foreach (var op in code)
            {
                if (op.Calls(interval)) { op.operand = AccessTools.Method(typeof(FishTrapPace), nameof(Interval)); swapped++; }
                else if (op.Calls(loss)) { op.operand = AccessTools.Method(typeof(FishTrapPace), nameof(Loss)); swapped++; }
                yield return op;
            }
            Plugin.Log.LogInfo($"Fish Attractor : {swapped} calcul(s) de rythme remplacé(s) dans {original.DeclaringType.Name}.{original.Name}");
        }

        internal static double Interval(float skill)
            => Rules.TrapInterval((double)interval.Invoke(null, new object[] { skill }), Plugin.TrapMinutes.Value);

        static double Loss(float skill) => Rules.TrapLoss(Plugin.TrapCatchChance.Value);
    }
}
