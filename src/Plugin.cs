// Emeraude Faune — chasse et élevage sur Rêve Émeraude.
//
// Au chargement des prefabs vanilla :
// - Drops : tables de butin réglées par la liste Loot.Rules de la config (par défaut : plus de viande et de peaux sur
//   les lox et les loups, œil garanti sur les nains gris, poils de Fenris sur les Cultists, les Ulvs et les Fenrings) ;
// - Breeding : lox et loups apprivoisés rassasiés 5 min au lieu de 10 ;
// - LoxLooks : un lox étoilé est plus grand et plus sombre, comme le loup.
// Et à chaque naissance d'un lox ou d'un louveteau (Breeding) : une petite chance de naître étoilé.
// Le butin, la reproduction et la satiété sont calculés chez le propriétaire de la créature : tout le monde doit
// avoir le mod. La liste de butin est celle du serveur (Jotunn l'envoie aux joueurs) ; le serveur relit son fichier
// de config quand il change, sans redémarrage.
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;

namespace EmeraudeFaune
{
    [BepInPlugin(Guid, Name, Version)]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "emeraude.faune";
        public const string Name = "Emeraude Faune";
        public const string Version = "1.2.0";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> LootList;

        FileSystemWatcher watcher;
        volatile bool fileChanged;

        void Awake()
        {
            Log = Logger;
            LootList = Config.Bind("Loot", "Rules", LootRules.Default, new ConfigDescription(
                "Creature loot, comma separated. Creature:Item=4 or =8-10 sets the amount (both ends included), " +
                "Creature:Item@80% sets the chance, Creature:Item=4@50% sets both, a leading + adds an item the " +
                "creature does not drop (1 at 100% unless given). Prefab names. Stars still multiply amounts. " +
                "Removing a rule gives back the base game value. The server's list is sent to every player. / " +
                "Butin des créatures, séparé par des virgules. Créature:Objet=4 ou =8-10 règle la quantité (bornes " +
                "incluses), Créature:Objet@80% la chance, Créature:Objet=4@50% les deux, un + devant ajoute un objet " +
                "que la créature ne donne pas (1 à 100 % sauf indication). Noms de prefab. Les étoiles multiplient " +
                "toujours les quantités. Retirer une règle rend la valeur du jeu de base. La liste du serveur est " +
                "envoyée à tous les joueurs.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            LootList.SettingChanged += (_, __) => Drops.Apply(LootList.Value);

            PrefabManager.OnVanillaPrefabsAvailable += Setup;
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            WatchConfigFile();
            Logger.LogInfo($"{Name} {Version} loaded");
        }

        // Les prefabs vanilla restent les mêmes objets pendant toute la partie : une seule fois suffit.
        static void Setup()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Setup;
            Drops.Ready = true;
            Drops.Apply(LootList.Value);
            Breeding.RecordVanillaSatiety();
            LoxLooks.Apply();
        }

        void WatchConfigFile()
        {
            watcher = new FileSystemWatcher(Path.GetDirectoryName(Config.ConfigFilePath), Path.GetFileName(Config.ConfigFilePath))
            {
                NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size,
            };
            FileSystemEventHandler changed = (_, __) => fileChanged = true;
            watcher.Changed += changed;
            watcher.Created += changed;
            watcher.Renamed += (_, __) => fileChanged = true;
            watcher.EnableRaisingEvents = true;
        }

        // Le watcher prévient sur un autre fil : on relit ici, sur le fil du jeu. Un joueur connecté à un serveur
        // garde la liste du serveur (Jotunn) : son fichier local ne compte qu'en solo.
        void Update()
        {
            if (!fileChanged) return;
            fileChanged = false;
            if (ZNet.instance && !ZNet.instance.IsServer()) return;
            if (!File.Exists(Config.ConfigFilePath)) return;
            Config.Reload();   // Jotunn renvoie aux joueurs connectés les valeurs qui ont changé
        }

        void OnDestroy() => watcher?.Dispose();
    }
}
