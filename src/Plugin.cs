// Emeraude Faune — chasse et élevage sur Rêve Émeraude.
//
// Au chargement des prefabs vanilla, une seule fois :
// - Drops : plus de viande et de peaux sur les lox et les loups, poils de Fenris (WolfHairBundle) sur les Cultists,
//   les Ulvs et les Fenrings ;
// - Breeding : lox et loups apprivoisés rassasiés 5 min au lieu de 10 ;
// - LoxLooks : un lox étoilé est plus grand et plus sombre, comme le loup.
// Et à chaque naissance d'un lox ou d'un louveteau (Breeding) : une petite chance de naître étoilé.
// Le butin, la reproduction et la satiété sont calculés chez le propriétaire de la créature : tout le monde doit
// avoir le mod.
using BepInEx;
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
        public const string Version = "1.0.0";

        internal static ManualLogSource Log;

        void Awake()
        {
            Log = Logger;
            PrefabManager.OnVanillaPrefabsAvailable += Setup;
            new Harmony(Guid).PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo($"{Name} {Version} loaded");
        }

        // Les prefabs vanilla restent les mêmes objets pendant toute la partie : une seule fois suffit.
        static void Setup()
        {
            PrefabManager.OnVanillaPrefabsAvailable -= Setup;
            Drops.Apply();
            Breeding.RecordVanillaSatiety();
            LoxLooks.Apply();
        }
    }
}
