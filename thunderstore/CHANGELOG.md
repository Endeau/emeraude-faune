# Changelog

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
