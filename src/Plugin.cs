// Emeraude Faune — chasse et élevage sur Rêve Émeraude.
//
// Au chargement des prefabs vanilla :
// - Drops : tables de butin réglées par la liste Loot.Rules de la config (par défaut : plus de viande et de peaux sur
//   les lox et les loups, œil garanti sur les nains gris, poils de Fenris sur les Cultists, les Ulvs et les Fenrings) ;
// - Breeding : lox et loups apprivoisés rassasiés 5 min au lieu de 10 ;
// - LoxLooks : un lox étoilé est plus grand et plus sombre, comme le loup ;
// - Drakes : les drakes s'apprivoisent avec de la viande crue et se reproduisent.
// - Gardiens : les fragments de Dyrnwyn ne sont plus des objets de quête.
// Sur tous : Lord Reto revient après Bosses.Respawn minutes ; sur le serveur, les lieux mystérieux de Dyrnwyn sont
// remis en état après le même délai : fragments, Monuments de tourment élite, murs cassés (Gardiens).
// Et à chaque naissance d'un lox ou d'un louveteau (Breeding) : une petite chance de naître étoilé.
// Sur le serveur, FishTraps fait attraper aux cages de Fish Attractor & Traps tout poisson qui mord à l'appât
// (réglage Fish traps.Bait only).
// En jeu, Prices règle le prix de revente aux marchands avec la liste Trade.Prices (par défaut : jeton de prime en fer
// à 50 pièces).
// Le butin, la reproduction et la satiété sont calculés chez le propriétaire de la créature : tout le monde doit
// avoir le mod. Les listes de butin et de prix sont celles du serveur (Jotunn les envoie aux joueurs) ; le serveur
// relit son fichier de config quand il change, sans redémarrage.
using System;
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
    // Chargé après Fish Attractor pour que FishTraps trouve ses classes ; facultatif.
    [BepInDependency("OctoberJemini.FishAttractor", BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Minor)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "emeraude.faune";
        public const string Name = "Emeraude Faune";
        public const string Version = "1.7.1";

        internal static ManualLogSource Log;
        internal static ConfigEntry<string> LootList;
        internal static ConfigEntry<string> PriceList;
        internal static ConfigEntry<bool> TrapsBaitOnly;
        internal static ConfigEntry<float> TrapMinutes;
        internal static ConfigEntry<float> TrapCatchChance;
        internal static ConfigEntry<bool> TrapCatchUp;
        internal static ConfigEntry<KeyboardShortcut> DrakeCommandKey;
        internal static ConfigEntry<bool> TamedSilent;
        internal static ConfigEntry<float> TamedRegenSeconds;
        internal static ConfigEntry<float> DrakeHealthMultiplier;
        internal static ConfigEntry<float> BossRespawnMinutes;
        internal static ConfigEntry<string> BossCreatures;
        internal static ConfigEntry<bool> FragmentsOrdinary;

        // FileSystemWatcher ne voit rien dans le conteneur du serveur (dossier config en lien symbolique, Mono) : on
        // compare la date du fichier toutes les quelques secondes, ce qui ne coûte presque rien.
        const float CheckEverySeconds = 2f;
        float nextCheck;
        DateTime lastWrite;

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

            PriceList = Config.Bind("Trade", "Prices", ItemPrices.Default, new ConfigDescription(
                "Price paid by traders (Haldor, Hildir…) for one item, comma separated: Item=coins. Prefab names. " +
                "0 makes an item unsellable. Removing an entry gives back the base game value. The server's list " +
                "is sent to every player. / Prix payé par les marchands (Haldor, Hildir…) pour un exemplaire, " +
                "séparé par des virgules : Objet=pièces. Noms de prefab. 0 rend l'objet invendable. Retirer une " +
                "entrée rend la valeur du jeu de base. La liste du serveur est envoyée à tous les joueurs.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            PriceList.SettingChanged += (_, __) => Prices.Apply(PriceList.Value);
            TrapsBaitOnly = Config.Bind("Fish traps", "Bait only", true, new ConfigDescription(
                "Fish Attractor & Traps cages catch every fish that bites the loaded bait, in any biome, without " +
                "having caught it with a rod first. Off gives back the original rule. Read by the server. / Les " +
                "cages de Fish Attractor & Traps attrapent tout poisson qui mord à l'appât chargé, dans n'importe " +
                "quel biome, sans l'avoir pêché à la canne avant. Désactivé rend la règle d'origine. Lu par le serveur.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            TrapMinutes = Config.Bind("Fish traps", "Attempt minutes", 5f, new ConfigDescription(
                "Minutes between two attempts of a Fish Attractor & Traps cage at Fishing 0 (original: 15). Fishing " +
                "skill still shortens it by up to a third at level 100. Read by the server. / Minutes entre deux " +
                "tentatives d'une cage de Fish Attractor & Traps au niveau 0 de Pêche (d'origine : 15). La compétence " +
                "Pêche le raccourcit toujours, jusqu'à un tiers au niveau 100. Lu par le serveur.",
                new AcceptableValueRange<float>(0.5f, 60f), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            TrapCatchChance = Config.Bind("Fish traps", "Catch chance", 50f, new ConfigDescription(
                "Percent chance that an attempt catches a fish; otherwise the bait is lost (original: 75 at Fishing " +
                "0, 95 at 100). Read by the server. / Chance en pourcentage qu'une tentative prenne un poisson ; " +
                "sinon l'appât est perdu (d'origine : 75 au niveau 0, 95 au niveau 100). Lu par le serveur.",
                new AcceptableValueRange<float>(0f, 100f), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            TrapCatchUp = Config.Bind("Fish traps", "Catch up", true, new ConfigDescription(
                "A cage only fishes while a player is close enough to load it. On, the attempts missed while nobody " +
                "was there are played when a player comes back, one every 15 seconds, until the bait runs out or the " +
                "cage is full. Off gives back the original rule. Read by the server. / Une cage ne pêche que si un " +
                "joueur est assez proche pour la charger. Activé, les tentatives manquées pendant l'absence sont " +
                "jouées au retour d'un joueur, une toutes les 15 secondes, jusqu'à épuiser l'appât ou remplir la " +
                "cage. Désactivé rend la règle d'origine. Lu par le serveur.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            DrakeCommandKey = Config.Bind("Drakes", "Command key", new KeyboardShortcut(UnityEngine.KeyCode.Y),
                "Key that puts the tamed drake you look at straight into stay (does not move); if it already stays, it " +
                "follows you. E keeps cycling follow, stay and wander. / Touche qui met directement le drake apprivoisé " +
                "visé en « reste ici » (il ne bouge plus) ; s'il reste déjà, il vous suit. E garde le cycle suis-moi, " +
                "reste ici, promène-toi.");
            TamedSilent = Config.Bind("Tamed", "Silent", true,
                "Tamed creatures (drakes, wolves, lox, hens...) no longer make their idle calls. / Les créatures " +
                "apprivoisées (drakes, loups, lox, poules...) ne poussent plus leurs cris d'ambiance.");
            TamedRegenSeconds = Config.Bind("Tamed", "Regen seconds", 120f, new ConfigDescription(
                "Seconds for a tamed creature to heal from 0 to full health, hungry or not (vanilla: one hour, and " +
                "none while hungry). 0 keeps the vanilla rule. / Secondes pour qu'une créature apprivoisée passe de 0 " +
                "à toute sa vie, affamée ou non (vanilla : une heure, et rien quand elle a faim). 0 rend la règle " +
                "d'origine. Lu par le serveur.",
                new AcceptableValueRange<float>(0f, 3600f), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            DrakeHealthMultiplier = Config.Bind("Drakes", "Tamed health multiplier", 10f, new ConfigDescription(
                "Health of a tamed drake, as a multiple of the wild drake's health (stars still multiply it). Wild " +
                "drakes keep their health. / Vie d'un drake apprivoisé, en multiple de celle du drake sauvage (les " +
                "étoiles la multiplient encore). Les drakes sauvages gardent leur vie. Lu par le serveur.",
                new AcceptableValueRange<float>(1f, 100f), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            BossRespawnMinutes = Config.Bind("Bosses", "Respawn minutes", 120f, new ConfigDescription(
                "Minutes after which a killed boss of the Creatures list comes back, and an empty Dyrnwyn fragment " +
                "altar (tip, blade) gets a new fragment; destroyed parts of the Dyrnwyn locations (elite Monument of Torment, walls) come back too. 0 gives back the base game rule (once per world). / Minutes " +
                "après lesquelles un miniboss tué de la liste Creatures revient, et un autel de fragment de Dyrnwyn " +
                "vide (pointe, lame) reçoit un nouveau fragment ; ce qui a été détruit dans les lieux de Dyrnwyn (Monument de tourment élite, murs) revient aussi. 0 rend la règle du jeu de base (une fois par monde).",
                new AcceptableValueRange<float>(0f, 10080f), new ConfigurationManagerAttributes { IsAdminOnly = true }));
            BossCreatures = Config.Bind("Bosses", "Creatures", Gardiens.DefaultCreatures, new ConfigDescription(
                "Creatures that come back after Respawn minutes, comma separated prefab names. Default: Lord Reto. " +
                "/ Créatures qui reviennent après Respawn minutes, noms de prefab séparés par " +
                "des virgules. Par défaut : Lord Reto.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            FragmentsOrdinary = Config.Bind("Bosses", "Fragments ordinary", true, new ConfigDescription(
                "Dyrnwyn fragments are ordinary items: picked up more than once, dropped, stored in chests, left in " +
                "the tombstone on death. Off gives back quest items. / Les fragments de Dyrnwyn sont des objets " +
                "ordinaires : ramassés plusieurs fois, jetés, rangés dans un coffre, laissés dans la tombe à la mort. " +
                "Désactivé rend les objets de quête.",
                null, new ConfigurationManagerAttributes { IsAdminOnly = true }));
            FragmentsOrdinary.SettingChanged += (_, __) => { if (Drops.Ready) Gardiens.ApplyFragments(); };
            // Après chaque création de l'ObjectDB en jeu, une fois les objets des autres mods (Epic Loot) ajoutés.
            ItemManager.OnItemsRegistered += () => Prices.Apply(PriceList.Value);

            PrefabManager.OnVanillaPrefabsAvailable += Setup;
            Gardiens.RegisterCommand();
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            lastWrite = LastWrite();
            Logger.LogInfo($"{Name} {Version} loaded");
        }

        // Les prefabs vanilla restent les mêmes objets pendant toute la partie : une seule fois suffit.
        static void Setup()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Setup;
            Drops.Ready = true;
            Drops.Apply(LootList.Value);
            Drakes.Apply();
            Breeding.RecordVanillaSatiety();
            LoxLooks.Apply();
            Gardiens.ApplyFragments();
        }

        DateTime LastWrite() => File.Exists(Config.ConfigFilePath) ? File.GetLastWriteTimeUtc(Config.ConfigFilePath) : DateTime.MinValue;

        // Un joueur connecté à un serveur garde la liste du serveur (Jotunn) : son fichier local ne compte qu'en solo.
        void Update()
        {
            DrakeOrdres.Update();
            Gardiens.Update();
            if (UnityEngine.Time.unscaledTime < nextCheck) return;
            nextCheck = UnityEngine.Time.unscaledTime + CheckEverySeconds;
            var write = LastWrite();
            if (write == lastWrite || write == DateTime.MinValue) return;
            lastWrite = write;
            if (ZNet.instance && !ZNet.instance.IsServer()) return;
            Log.LogInfo("Config modifiée, relecture");
            Config.Reload();   // Jotunn renvoie aux joueurs connectés les valeurs qui ont changé
        }
    }
}
