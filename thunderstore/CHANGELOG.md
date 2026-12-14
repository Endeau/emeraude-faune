# Changelog

## 1.7.1 — 2026-12-14
- A tamed drake keeps its order after being ridden: it used to switch from "follow" to "wander" when the rider took over control of it.
- The drake command key (Y) now puts the drake straight into "stay"; pressed again on a drake that stays, it makes it follow. E still cycles follow, stay and wander.
- A ridden drake forgets the enemies it spots or that hit it, so it no longer chases them once the rider gets off.
- A drake told to stay (or to wander) now stays where its rider gets off, instead of walking back to the spot where it was first told to stay.

## 1.7.0 — 2026-12-10
- Lord Reto comes back 2 hours after being killed, including when killed before this version. The hilt is his loot and follows his delay. New settings `Bosses.Respawn minutes` (120) and `Bosses.Creatures`.
- The three Dyrnwyn locations are restored 2 hours after anything goes missing: the tip and blade on their altar, the elite Monument of Torment, the broken walls (not Lord Reto's dungeon). The count starts again after a server restart. Console command `faune_autels`.
- Dyrnwyn fragments are ordinary items: picked up more than once, dropped, stored in chests, left in the tombstone on death. Setting `Bosses.Fragments ordinary`.
- Drakes really breed up to 6: the game counted each drake twice (as parent and as offspring, same creature), so breeding stopped at 3 drakes.

## 1.6.1 — 2026-12-09
- A tamed drake told to stay no longer moves at all (it does not walk to food or chase enemies, but still bites what comes in reach): you find it where you left it.
- E on a tamed drake now cycles follow, stay and wander (walks around within 10 m of the spot where it was told to stay, never flies). New key `Drakes.Command key` (Y by default) does the same, for when E is taken by the saddle.
- A drake on the ground refills its saddle stamina in about 3 seconds, hungry or not, like the player's stamina.
- New option `Tamed.Silent` (on by default): tamed creatures (drakes, wolves, lox, hens...) no longer make their idle calls.
- Drakes stop breeding once 6 drakes are around (was 4, copied from the wolf).
- Tamed creatures heal from 0 to full in 2 minutes, hungry or not (vanilla: one hour, nothing while hungry). New option `Tamed.Regen seconds`.
- A tamed drake has 10 times the health of a wild one (stars still multiply it); wild drakes keep theirs. New option `Drakes.Tamed health multiplier`.

## 1.6.0 — 2026-12-09
- Drakes can be tamed: feed them raw meat (any kind) while they are not alerted, 10 minutes of taming. Tamed drakes follow commands and breed like wolves, with the same small chance of a starred offspring; a drake's offspring is a drake.
- Drakes look for meat up to 30 m away. A drake lands and stays on the ground, walking, when it goes for meat, while it is being tamed (fed) and once tamed, except when ridden (MountUp Restored: Jump takes off, Crouch lands).
- Tamed drakes no longer attack wild drakes.
- A ridden drake obeys its rider even when a monster is close: stopped, it hovers in place instead of attacking on its own. Sprint while flying ridden doubles its flying speed.

## 1.5.1 — 2026-12-05
- Fish traps that had already caught a fish no longer stay stuck after a server restart ("Waiting for fishing host or ledger recovery", server log "Trap receipt is newer than the world ledger"). Valheim renumbers objects when the world loads; the ledger now takes over the trap's receipt number instead of refusing it.

## 1.5.0 — 2026-12-05
- Fish Attractor & Traps cages try every 5 minutes instead of 15 (`Fish traps.Attempt minutes`, Fishing skill still shortens it by a third at level 100) and catch a fish one time in two (`Fish traps.Catch chance`, otherwise the bait is lost). The shared stock of 3 fish per 30 minutes within 20 m is unchanged.
- A cage only fishes while a player is close enough to load it: the attempts missed while nobody was there are now played when a player comes back, one every 15 seconds, until the bait runs out or the cage is full (`Fish traps.Catch up`).

## 1.4.0 — 2026-12-04
- Fish Attractor & Traps cages catch every fish that bites the loaded bait, in any biome, without having caught it with a rod first (`Fish traps.Bait only`, on by default). On a dedicated server the original rule left cages empty for undiscovered fish.

## 1.3.0 — 2026-12-03
- Traders buy iron bounty tokens (Epic Loot) for 50 coins each. Prices are a list in the config (`Trade.Prices`), sent by the server and reloaded without a restart like the loot list.

## 1.2.1 — 2026-11-30
- The server now really reloads the loot list when its config file changes (1.2.0 missed the change on the dedicated server).

## 1.2.0 — 2026-11-30
- Loot is now a list in the config (`Loot.Rules`), sent by the server to every player and reloaded when the server's file changes, without a restart. The default list keeps the 1.1.0 loot.

## 1.1.0 — 2026-11-30
- Greydwarfs always drop a Greydwarf eye (base game: 50%), two for one star, four for two.

## 1.0.0 — 2026-11-26
- Lox drop 8–10 meat and 4 hides; wolves drop 4 meat, 2 pelts and a fang 80% of the time.
- Cultists drop 2–4 Fenris hair, Ulvs and Fenrings 1–2 (doubled per star).
- Tamed lox and wolves stay fed for 5 minutes instead of 10.
- A lox or wolf born from an unstarred mother has a 5% chance of one star and 1% of two stars.
- Starred lox are bigger and darker, like starred wolves.
