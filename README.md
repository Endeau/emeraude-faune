# Emeraude Faune — sources

Mod BepInEx (Harmony + Jötunn pour EveryoneMustHaveMod) pour Valheim. À `PrefabManager.OnVanillaPrefabsAvailable`,
une seule fois : `Drops.cs` règle les tables `CharacterDrop` d'après la liste `Loot.Rules` (format et analyse dans `LootRules.cs`, max écrit + 1, le jeu l'exclut ; table vanilla gardée et rendue avant chaque application, relancée par `SettingChanged`, donc par la synchro Jotunn et par le rechargement du fichier sur le serveur), `Breeding.cs`
raccourcit la satiété des lox et loups apprivoisés à 300 s (patch de `Tameable.IsHungry` ; le prefab garde 600 s, donc un animal sauvage s'apprivoise au même rythme), `LoxLooks.cs` ajoute un `LevelEffects` au lox. `Breeding.cs` patche aussi
`Procreation.Procreate` : à la naissance, le petit d'une mère sans étoile tire son niveau (`Rules.OffspringMinLevel`).
Le journal liste les tables finales (`Butin …`), la satiété, l'emplacement du `LevelEffects` et les propriétés du
matériau du lox.
Règles pures dans `src/Rules.cs` et `src/LootRules.cs`, testées par `tests/` (xunit, lancé par build.sh).
Description publique : [thunderstore/README.md](thunderstore/README.md). Build : `./build.sh` ; publication :
`./publish.sh` (jeton Thunderstore dans `.env`).
