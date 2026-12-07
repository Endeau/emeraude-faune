// Cages de Fish Attractor & Traps : les tentatives manquées en l'absence des joueurs sont rattrapées au retour.
//
// Une cage ne tente sa chance que si un joueur a sa zone chargée (le Tick tourne chez le propriétaire de l'objet) ;
// le serveur dédié ne charge pas ces zones et ne peut pas la faire pêcher seul. Le mod fixe la tentative suivante à
// « maintenant + délai » quand la prise est ramassée, donc rien ne s'accumule pendant l'absence. Ici la tentative
// suivante part de l'heure prévue de la précédente : au retour, la cage enchaîne les tentatives en retard, une par
// Tick (15 s), jusqu'à rattraper l'heure, vider l'appât ou remplir la cage. Chaque prise est datée de son heure
// prévue, pour que le stock partagé (3 poissons par 30 min dans 20 m) compte les prises là où elles auraient eu lieu.
// Sans appât, rien n'est dû : l'heure repart de maintenant.
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;

namespace EmeraudeFaune
{
    [HarmonyPatch]
    static class FishTrapCatchUp
    {
        const string EconomyType = "OctoberJemini.FishAttractor.TrapEconomy";

        static bool Prepare()
        {
            var economy = AccessTools.TypeByName(EconomyType);
            if (economy != null && AccessTools.Method(economy, "Step") != null && AccessTools.Method(economy, "Interval") != null) return true;
            if (economy != null) Plugin.Log.LogWarning("Fish Attractor : TrapEconomy.Step introuvable, pas de rattrapage des cages");
            return false;
        }

        static System.Reflection.MethodBase TargetMethod() => AccessTools.Method(AccessTools.TypeByName(EconomyType), "Step");

        // __0 ledger, __1 id, __2 ack, __6 now, __7 skill, __9 bait.
        static void Prefix(object __0, string __1, long __2, double __6, float __7, out State __state)
        {
            __state = null;
            var traps = Traverse.Create(__0).Field("Traps").GetValue<IDictionary>();
            if (traps == null) return;
            Recover(traps, __1, __2);
            if (!Plugin.TrapCatchUp.Value || !traps.Contains(__1)) return;
            var attempt = Traverse.Create(traps[__1]);
            bool pending = attempt.Field("Pending").GetValue<bool>();
            long sequence = attempt.Field("Sequence").GetValue<long>();
            double due = attempt.Field("Due").GetValue<double>();
            if (pending && __2 == sequence)
            {
                // Le mod ferait Due = now + délai : on part de l'heure prévue de la tentative ramassée.
                due = Rules.TrapNextDue(due, FishTrapPace.Interval(__7), __6);
                attempt.Field("Pending").SetValue(false);
                attempt.Field("Due").SetValue(due);
                attempt.Field("Fish").SetValue("");
                attempt.Field("Bait").SetValue("");
                attempt.Field("Lost").SetValue(false);
            }
            __state = new State
            {
                Attempt = traps[__1],
                Due = due,
                Harvests = Traverse.Create(__0).Field("Harvests").GetValue<IList>().Count,
            };
        }

        // Valheim renumérote les objets à chaque chargement du monde : après un redémarrage, le registre ne connaît
        // plus la cage sous son nouvel identifiant (numéro 0), alors que la cage garde le numéro de sa dernière prise.
        // Le mod refuse alors pour toujours (« Trap receipt is newer than the world ledger »). On reprend le numéro
        // de la cage : la prise qu'elle a déjà reçue est soldée, la suivante part de là.
        static void Recover(IDictionary traps, string id, long ack)
        {
            if (ack <= 0) return;
            if (!traps.Contains(id))
                traps[id] = System.Activator.CreateInstance(traps.GetType().GetGenericArguments()[1]);
            var attempt = Traverse.Create(traps[id]);
            long sequence = attempt.Field("Sequence").GetValue<long>();
            if (ack <= sequence) return;
            attempt.Field("Sequence").SetValue(ack);
            attempt.Field("Pending").SetValue(false);
            attempt.Field("Fish").SetValue("");
            attempt.Field("Bait").SetValue("");
            attempt.Field("Lost").SetValue(false);
            Plugin.Log.LogInfo($"Fish Attractor : cage {id} resynchronisée (registre {sequence} → cage {ack})");
        }

        static void Postfix(object __0, double __6, string __9, State __state)
        {
            if (__state == null) return;
            var attempt = Traverse.Create(__state.Attempt);
            var harvests = Traverse.Create(__0).Field("Harvests").GetValue<IList>();
            if (harvests.Count > __state.Harvests && __state.Due > 0)
                Traverse.Create(harvests[harvests.Count - 1]).Field("Time").SetValue(System.Math.Min(__state.Due, __6));
            if (string.IsNullOrEmpty(__9) && !attempt.Field("Pending").GetValue<bool>())
            {
                double due = attempt.Field("Due").GetValue<double>();
                if (due > 0 && due < __6) attempt.Field("Due").SetValue(__6);
            }
        }

        internal sealed class State
        {
            internal object Attempt;
            internal double Due;
            internal int Harvests;
        }
    }
}
