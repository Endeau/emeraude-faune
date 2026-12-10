// Miniboss des Terres de cendres et fragments de Dyrnwyn qui reviennent (demande des joueurs, décembre 2026).
//
// - Lord Reto : le jeu le fait apparaître une seule fois (délai de son point d'apparition à 0). On règle ce délai à
//   Bosses.Respawn minutes pour les créatures de la liste Bosses.Creatures. Le point d'apparition tourne chez le
//   joueur propriétaire de la zone : tout le monde doit avoir le mod. Un Lord Reto tué depuis plus longtemps que le
//   délai revient à la prochaine visite. La garde est son butin : elle suit son délai.
// - Lieux mystérieux (PlaceofMystery1 à 3) : le serveur les remet en état. Au premier passage, il lit le plan du lieu
//   dans le jeu (chaque objet réseau du lieu, sa place et sa rotation). Chaque minute, pour chaque lieu déjà généré, un
//   objet du plan absent depuis Bosses.Respawn minutes est recréé : la pointe et la lame sur leur autel, le Monument
//   de tourment élite qui garde l'autel, les murs cassés pour entrer. Le donjon de Lord Reto n'en fait pas partie.
//   Le jeu ne garde pas l'orientation d'un lieu : on la retrouve à partir des supports de cœur de magma autour de
//   l'autel. Le moment où un objet a été vu absent n'est gardé qu'en mémoire : après un redémarrage, le compte repart
//   de zéro.
// - Bosses.Fragments ordinary : les trois fragments ne sont plus des objets de quête (plusieurs par joueur, on peut
//   les jeter, les ranger dans un coffre, ils restent dans la tombe à la mort).
using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace EmeraudeFaune
{
    public static class Gardiens
    {
        public const string DefaultCreatures = "Charred_Melee_Dyrnwyn";

        static readonly string[] Fragments = { "DyrnwynTipFragment", "DyrnwynBladeFragment", "DyrnwynHiltFragment" };

        static readonly string[] Lieux = { "PlaceofMystery1", "PlaceofMystery2", "PlaceofMystery3" };
        const string SupportPrefab = "Pickable_MoltenCoreStand";

        // Un objet réseau du lieu, à sa place dans le lieu (lieu au point zéro, sans rotation).
        sealed class Piece
        {
            public string Prefab;
            public int Hash;
            public Vector3 Local;
            public Quaternion Rot;
        }

        const float CheckEverySeconds = 60f;
        const float FoundRadius = 0.3f;
        const float SupportRadius = 4f;
        const float SupportTolerance = 0.1f;
        static float nextCheck;
        static readonly Dictionary<string, List<Piece>> plans = new Dictionary<string, List<Piece>>();
        static readonly Dictionary<string, double> emptySince = new Dictionary<string, double>();
        static readonly List<ZDO> sectorObjects = new List<ZDO>();
        static readonly SimulationDistance OneSector = new SimulationDistance(0, 0, classic: false);

        static HashSet<string> Creatures()
        {
            var set = new HashSet<string>();
            foreach (var part in Plugin.BossCreatures.Value.Split(','))
            {
                var name = part.Trim();
                if (name.Length > 0) set.Add(name);
            }
            return set;
        }

        internal static void ApplyFragments()
        {
            foreach (var name in Fragments)
            {
                var drop = PrefabManager.Cache.GetPrefab<ItemDrop>(name);
                if (drop == null) { Plugin.Log.LogWarning($"Fragment introuvable : {name}"); continue; }
                drop.m_itemData.m_shared.m_questItem = !Plugin.FragmentsOrdinary.Value;
            }
        }

        // Avant Awake : vaut pour les points d'apparition déjà dans le monde comme pour ceux d'un lieu qui se génère.
        [HarmonyPatch(typeof(CreatureSpawner), "Awake")]
        static class SpawnerAwake
        {
            static void Prefix(CreatureSpawner __instance)
            {
                var minutes = Plugin.BossRespawnMinutes.Value;
                if (minutes <= 0f || !__instance.m_creaturePrefab) return;
                if (Creatures().Contains(__instance.m_creaturePrefab.name)) __instance.m_respawnTimeMinuts = minutes;
            }
        }

        // Plan du lieu, lu une fois dans le prefab du lieu, comme ZoneSystem.SpawnLocation le pose. Sont laissés de
        // côté : les objets tirés au hasard (RandomSpawn, RandomObject), le donjon et son intérieur, les créatures et
        // les objets au sol.
        static List<Piece> Plan(ZoneSystem.ZoneLocation location)
        {
            if (plans.TryGetValue(location.m_prefabName, out var plan)) return plan;
            plan = new List<Piece>();
            location.m_prefab.Load();
            try
            {
                var root = location.m_prefab.Asset;
                var component = root.GetComponent<Location>();
                var interior = component ? component.m_interiorTransform : null;
                foreach (var view in root.GetComponentsInChildren<ZNetView>(false))
                {
                    var go = view.gameObject;
                    if (go == root || !view.m_persistent) continue;
                    if (go.GetComponentInParent<RandomSpawn>(true) || go.GetComponentInParent<RandomObject>(true)) continue;
                    if (go.GetComponentInParent<DungeonGenerator>(true) || (interior && go.transform.IsChildOf(interior))) continue;
                    if (go.GetComponent<Character>() || go.GetComponent<ItemDrop>()) continue;
                    var name = Utils.GetPrefabName(go);
                    if (!ZNetScene.instance.GetPrefab(name)) continue;
                    plan.Add(new Piece
                    {
                        Prefab = name,
                        Hash = name.GetStableHashCode(),
                        Local = root.transform.InverseTransformPoint(go.transform.position),
                        Rot = Quaternion.Inverse(root.transform.rotation) * go.transform.rotation,
                    });
                }
            }
            finally { location.m_prefab.Release(); }
            plans[location.m_prefabName] = plan;
            Plugin.Log.LogInfo($"Plan de {location.m_prefabName} : {plan.Count} objets, " +
                $"{plan.FindAll(p => p.Prefab == SupportPrefab).Count} supports de cœur de magma");
            return plan;
        }

        // Une pièce du lieu et sa place dans le monde.
        struct Place
        {
            public Piece Piece;
            public Vector3 Pos;
            public Quaternion Rot;
            public bool Present;
            public string Key;
        }

        // Les pièces du lieu avec leur place dans le monde. Faux si l'orientation du lieu est introuvable.
        static bool Places(Vector2s zone, ZoneSystem.LocationInstance instance, List<Place> result)
        {
            result.Clear();
            var plan = Plan(instance.m_location);
            var centre = instance.m_position;
            if (!Orientation(plan, centre, out var lieu)) return false;
            var parSecteur = new Dictionary<Vector2s, List<ZDO>>();
            foreach (var piece in plan)
            {
                var pos = centre + lieu * piece.Local;
                var secteur = ZoneSystem.GetZone(pos);
                if (!parSecteur.TryGetValue(secteur, out var objets))
                {
                    objets = new List<ZDO>();
                    ZDOMan.instance.FindSectorObjects(secteur, OneSector, objets);
                    parSecteur[secteur] = objets;
                }
                var present = objets.Exists(z => z.GetPrefab() == piece.Hash &&
                    (z.GetPosition() - pos).sqrMagnitude < FoundRadius * FoundRadius);
                result.Add(new Place
                {
                    Piece = piece, Pos = pos, Rot = lieu * piece.Rot, Present = present,
                    Key = $"{zone.x},{zone.y}:{piece.Prefab}:{piece.Local.x:0.00},{piece.Local.y:0.00},{piece.Local.z:0.00}",
                });
            }
            return true;
        }

        // Pour chaque support trouvé près du centre, on essaie chacun des supports du plan : l'orientation qu'il
        // donne doit remettre le support exactement à sa place. Un support ramassé reste en place (seul le cœur part).
        static bool Orientation(List<Piece> plan, Vector3 centre, out Quaternion lieu)
        {
            lieu = Quaternion.identity;
            var hash = SupportPrefab.GetStableHashCode();
            sectorObjects.Clear();
            ZDOMan.instance.FindSectorObjects(ZoneSystem.GetZone(centre), OneSector, sectorObjects);
            foreach (var zdo in sectorObjects)
            {
                if (zdo.GetPrefab() != hash) continue;
                var p = zdo.GetPosition();
                var offset = new Vector2(p.x - centre.x, p.z - centre.z);
                if (offset.sqrMagnitude > SupportRadius * SupportRadius) continue;
                foreach (var support in plan)
                {
                    if (support.Hash != hash) continue;
                    var candidat = Quaternion.Euler(0f, zdo.GetRotation().eulerAngles.y - support.Rot.eulerAngles.y, 0f);
                    var attendu = candidat * support.Local;
                    if ((new Vector2(attendu.x, attendu.z) - offset).sqrMagnitude > SupportTolerance * SupportTolerance) continue;
                    lieu = candidat;
                    return true;
                }
            }
            return false;
        }

        static readonly List<Place> places = new List<Place>();

        // Appelé à chaque image par Plugin.Update ; ne travaille qu'une fois par minute, sur le serveur.
        internal static void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckEverySeconds;
            var minutes = Plugin.BossRespawnMinutes.Value;
            if (minutes <= 0f || !ZNet.instance || !ZNet.instance.IsServer() || !ZoneSystem.instance || ZDOMan.instance == null
                || !ZNetScene.instance) return;

            var now = ZNet.instance.GetTimeSeconds();
            foreach (var pair in ZoneSystem.instance.m_locationInstances)
            {
                var instance = pair.Value;
                if (!instance.m_placed || instance.m_location == null) continue;
                if (System.Array.IndexOf(Lieux, instance.m_location.m_prefabName) < 0) continue;
                if (!Places(pair.Key, instance, places)) continue;
                var recrees = 0;
                foreach (var place in places)
                {
                    if (place.Present) { emptySince.Remove(place.Key); continue; }
                    if (!emptySince.TryGetValue(place.Key, out var since)) { emptySince[place.Key] = now; continue; }
                    if (now - since < minutes * 60.0) continue;
                    if (Recreer(place)) { emptySince.Remove(place.Key); recrees++; }
                }
                if (recrees > 0)
                    Plugin.Log.LogInfo($"{instance.m_location.m_prefabName} en {instance.m_position} : {recrees} objet(s) remis en place");
            }
        }

        // faune_autels : l'état de chaque lieu mystérieux, et dans combien de temps ce qui manque revient.
        // N'a de sens qu'en solo ou sur la console du serveur : un joueur connecté ne voit pas tous les lieux.
        internal static void RegisterCommand()
        {
            new Terminal.ConsoleCommand("faune_autels", "Emeraude Faune : lieux de Dyrnwyn et ce qui y revient",
                (Terminal.ConsoleEvent)(args =>
                {
                    if (!ZoneSystem.instance || ZDOMan.instance == null || !ZNetScene.instance)
                    {
                        args.Context.AddString("Pas de monde chargé.");
                        return;
                    }
                    var now = ZNet.instance.GetTimeSeconds();
                    var minutes = Plugin.BossRespawnMinutes.Value;
                    foreach (var pair in ZoneSystem.instance.m_locationInstances)
                    {
                        var instance = pair.Value;
                        if (instance.m_location == null) continue;
                        if (System.Array.IndexOf(Lieux, instance.m_location.m_prefabName) < 0) continue;
                        var c = instance.m_position;
                        var debut = $"{instance.m_location.m_prefabName}  goto {c.x:0} {c.z:0}  : ";
                        if (!instance.m_placed) { args.Context.AddString(debut + "pas encore généré"); continue; }
                        if (!Places(pair.Key, instance, places))
                        {
                            args.Context.AddString(debut + "supports de cœur de magma introuvables, orientation inconnue");
                            continue;
                        }
                        var manquants = places.FindAll(p => !p.Present);
                        if (manquants.Count == 0) { args.Context.AddString(debut + $"complet ({places.Count} objets)"); continue; }
                        var noms = new Dictionary<string, int>();
                        var reste = double.MaxValue;
                        foreach (var m in manquants)
                        {
                            noms[m.Piece.Prefab] = noms.TryGetValue(m.Piece.Prefab, out var n) ? n + 1 : 1;
                            var attente = emptySince.TryGetValue(m.Key, out var since) ? minutes - (now - since) / 60.0 : minutes;
                            reste = System.Math.Min(reste, attente);
                        }
                        var liste = string.Join(", ", System.Linq.Enumerable.Select(noms, kv => $"{kv.Key} ×{kv.Value}"));
                        args.Context.AddString(debut + $"{manquants.Count} manquant(s) : {liste} ; " +
                            $"premier retour dans {System.Math.Max(0, reste):0} min");
                    }
                }));
        }

        // Comme ZNetView.Awake pour un objet neuf : le joueur qui charge la zone crée l'objet à partir de ce ZDO.
        static bool Recreer(Place place)
        {
            var prefab = ZNetScene.instance.GetPrefab(place.Piece.Prefab);
            var view = prefab ? prefab.GetComponent<ZNetView>() : null;
            if (!view) { Plugin.Log.LogWarning($"Prefab introuvable : {place.Piece.Prefab}"); return false; }
            var zdo = ZDOMan.instance.CreateNewZDO(place.Pos, place.Piece.Hash);
            zdo.Persistent = view.m_persistent;
            zdo.Type = view.m_type;
            zdo.Distant = view.m_distant;
            zdo.SetPrefab(place.Piece.Hash);
            zdo.SetRotation(place.Rot);
            if (prefab.GetComponent<WearNTear>()) zdo.Set(ZDOVars.s_preSnow, true);
            return true;
        }
    }
}
