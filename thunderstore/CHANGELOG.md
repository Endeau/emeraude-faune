# Changelog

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
