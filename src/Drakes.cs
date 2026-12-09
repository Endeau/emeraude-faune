// Drakes apprivoisables : le drake (prefab « Hatchling ») n'a ni Tameable ni Procreation en vanilla.
//
// On lui ajoute ceux du loup (mêmes effets, commandable, reproduction), avec 10 min d'apprivoisement au lieu de 30
// et les viandes crues comme nourriture (MonsterAI.m_consumeItems). Un drake vole : BaseAI.MoveTo monte le point
// visé au-dessus du sol et RemoveOne ne vérifie pas la distance, il mange donc la viande en vol stationnaire.
// Comme le loup, il ne s'apprivoise que s'il n'est pas en alerte (TamingUpdate) : il faut rester hors de sa vue.
// Le petit d'un drake est un drake (pas de forme bébé).
//
// Un drake sauvage vole presque tout le temps (BaseAI.UpdateTakeoffLanding). Il se pose et reste au sol quand il va
// manger, rassasié pendant l'apprivoisement et une fois apprivoisé, sauf quand on le monte (MountUp Restored).
// Son animateur a un clip « Walk » sans état : DrakeMarche le joue à la place du vol quand il est au sol.
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace EmeraudeFaune
{
    static class Drakes
    {
        internal const string Prefab = "Hatchling";
        const string Model = "Wolf";
        const float TamingSeconds = 600f;
        // Le loup cherche à quelques mètres ; un drake vole à 3-10 m et erre loin : il ne trouverait jamais la viande.
        const float MeatSearchRange = 30f;
        const string Group = "EmeraudeDrakes";

        static readonly string[] RawMeats =
        {
            "RawMeat", "DeerMeat", "NeckTail", "WolfMeat", "LoxMeat", "SerpentMeat", "BugMeat", "HareMeat",
            "ChickenMeat", "BjornMeat", "BoneMawSerpentMeat", "VoltureMeat", "AsksvinMeat",
        };

        internal static void Apply()
        {
            var drake = PrefabManager.Instance.GetPrefab(Prefab);
            var wolf = PrefabManager.Instance.GetPrefab(Model);
            var ai = drake ? drake.GetComponent<MonsterAI>() : null;
            var wolfTameable = wolf ? wolf.GetComponent<Tameable>() : null;
            var wolfProcreation = wolf ? wolf.GetComponent<Procreation>() : null;
            var wolfAI = wolf ? wolf.GetComponent<MonsterAI>() : null;
            if (!ai || !wolfTameable || !wolfProcreation || !wolfAI)
            {
                Plugin.Log.LogWarning("Drakes : prefab Hatchling ou Wolf incomplet, pas d'apprivoisement");
                return;
            }
            if (drake.GetComponent<Tameable>())
            {
                Plugin.Log.LogInfo("Drakes : déjà apprivoisables (autre mod), rien à ajouter");
                return;
            }

            drake.AddComponent<DrakeMarche>();

            var tameable = CopyOf(wolfTameable, drake);
            tameable.m_tamingTime = TamingSeconds;
            tameable.m_randomStartingName = new List<string>();

            var procreation = CopyOf(wolfProcreation, drake);
            procreation.m_offspring = drake;
            procreation.m_noPartnerOffspring = null;
            procreation.m_seperatePartner = null;

            // Un drake apprivoisé attaquerait les drakes sauvages qu'on veut apprivoiser (BaseAI.IsEnemy) :
            // le même groupe passe avant la faction, apprivoisés et sauvages s'ignorent.
            var character = drake.GetComponent<Character>();
            if (character && character.m_group.Length == 0) character.m_group = Group;

            ai.m_consumeItems = new List<ItemDrop>();
            foreach (var name in RawMeats)
            {
                var item = PrefabManager.Instance.GetPrefab(name);
                var drop = item ? item.GetComponent<ItemDrop>() : null;
                if (drop) ai.m_consumeItems.Add(drop);
                else Plugin.Log.LogWarning($"Drakes : viande {name} introuvable");
            }
            ai.m_consumeRange = wolfAI.m_consumeRange;
            ai.m_consumeSearchRange = MeatSearchRange;
            ai.m_consumeSearchInterval = wolfAI.m_consumeSearchInterval;

            Plugin.Log.LogInfo($"Drakes apprivoisables : {TamingSeconds / 60f:0} min, {ai.m_consumeItems.Count} viandes, " +
                $"groupe {(character ? character.m_group : "")}, vol au hasard {ai.m_randomFly}, animations [{Clips(drake)}], viande cherchée à {MeatSearchRange:0} m toutes les {ai.m_consumeSearchInterval:0} s, satiété {tameable.m_fedDuration:0} s, reproduction comme le loup");
        }

        static string Clips(GameObject prefab)
        {
            var animator = prefab.GetComponentInChildren<Animator>();
            var controller = animator ? animator.runtimeAnimatorController : null;
            if (!controller) return "";
            var names = new List<string>();
            foreach (var clip in controller.animationClips)
                if (!names.Contains(clip.name)) names.Add(clip.name);
            return string.Join(", ", names);
        }

        // Les champs publics suffisent : les privés sont remplis par Awake sur chaque instance.
        static T CopyOf<T>(T source, GameObject target) where T : Component
        {
            var copy = target.AddComponent<T>();
            foreach (var field in typeof(T).GetFields(BindingFlags.Public | BindingFlags.Instance))
                field.SetValue(copy, field.GetValue(source));
            return copy;
        }
    }

    // Par instance, sur chaque client (chacun anime sa copie avec les paramètres reçus de ZSyncAnimation).
    // Au sol (paramètre « flying » faux), l'animateur reste dans ses états de vol : le drake glisse en battant
    // des ailes. Son contrôleur contient un clip « Walk » sans état propre : un AnimatorOverrideController
    // remplace FlyForward et SoarForward par Walk tant qu'il est au sol, et les rétablit en vol.
    // Monté, la course (Maj) en vol double la vitesse : Character.UpdateFlying prend m_flyFastSpeed quand m_run.
    class DrakeMarche : MonoBehaviour
    {
        static readonly int Flying = Animator.StringToHash("flying");
        const float RiddenFastFactor = 2f;
        static bool logged;

        Animator animator;
        AnimatorOverrideController overrides;
        AnimationClip walk, flyForward, soarForward;
        bool walking;
        Character character;
        Sadle saddle;
        float flySlow, flyFast;
        bool ridden;

        void Start()
        {
            character = GetComponent<Character>();
            saddle = GetComponentInChildren<Sadle>(true);
            flySlow = character.m_flySlowSpeed;
            flyFast = character.m_flyFastSpeed;

            animator = GetComponentInChildren<Animator>();
            var controller = animator ? animator.runtimeAnimatorController : null;
            if (controller)
            {
                foreach (var clip in controller.animationClips)
                {
                    if (clip.name == "Walk") walk = clip;
                    else if (clip.name == "FlyForward") flyForward = clip;
                    else if (clip.name == "SoarForward") soarForward = clip;
                }
                if (walk && flyForward)
                {
                    overrides = new AnimatorOverrideController(controller);
                    animator.runtimeAnimatorController = overrides;
                }
            }
            if (!logged)
            {
                logged = true;
                Plugin.Log.LogInfo($"Drake : marche au sol {(overrides ? "active" : "impossible")} (Walk {(bool)walk}, FlyForward {(bool)flyForward}, SoarForward {(bool)soarForward}), vol {flySlow:0.#} / {flyFast:0.#} m/s, monté avec Maj {flyFast * RiddenFastFactor:0.#} m/s");
            }
        }

        void Update()
        {
            bool nowRidden = saddle && saddle.HaveValidUser();
            if (nowRidden != ridden)
            {
                ridden = nowRidden;
                character.m_flyFastSpeed = ridden ? flyFast * RiddenFastFactor : flyFast;
            }

            if (!overrides) return;
            bool ground = !animator.GetBool(Flying);
            if (ground == walking) return;
            walking = ground;
            overrides[flyForward] = ground ? walk : null;
            if (soarForward) overrides[soarForward] = ground ? walk : null;
        }
    }

    // Vanilla : Sadle.UpdateRiding renvoie false quand le cavalier a arrêté la monture (touche Arrière) ;
    // MonsterAI.UpdateAI reprend alors la main et le drake attaque le monstre en vue, sans obéir.
    // Monté, il reste sur place et ne prend aucune décision seul.
    [HarmonyPatch(typeof(Sadle), nameof(Sadle.UpdateRiding))]
    static class DrakeMontePatch
    {
        static void Postfix(Sadle __instance, Character ___m_character, MonsterAI ___m_monsterAI, ref bool __result)
        {
            if (__result || !__instance.isActiveAndEnabled || !__instance.HaveValidUser()) return;
            if (!___m_character || !___m_monsterAI || !___m_character.GetComponent<DrakeMarche>()) return;
            ___m_monsterAI.StopMoving();
            __result = true;
        }
    }

    [HarmonyPatch(typeof(BaseAI), "UpdateTakeoffLanding")]
    static class DrakeAuSolPatch
    {
        static readonly AccessTools.FieldRef<MonsterAI, ItemDrop> ConsumeTarget =
            AccessTools.FieldRefAccess<MonsterAI, ItemDrop>("m_consumeTarget");

        static bool Prefix(BaseAI __instance)
        {
            if (!__instance.GetComponent<DrakeMarche>()) return true;
            // Monté (MountUp Restored) : le cavalier décolle avec Saut et se pose avec Accroupi, sans vol au hasard.
            var saddle = __instance.GetComponentInChildren<Sadle>();
            if (saddle && saddle.HaveValidUser()) return false;
            var character = __instance.GetComponent<Character>();
            var tameable = __instance.GetComponent<Tameable>();
            var ai = __instance as MonsterAI;
            bool auSol = character.IsTamed() || (tameable && !tameable.IsHungry()) || (ai && ConsumeTarget(ai));
            if (!auSol) return true;
            if (character.IsFlying() && !character.InAttack()) character.Land();
            return false;
        }
    }
}
