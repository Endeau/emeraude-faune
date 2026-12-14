# Emeraude Faune

Hunting and breeding tweaks made for the Rêve Émeraude server.

## Loot

| Creature | Drops (no star) |
|---|---|
| Lox | 8–10 lox meat, 4 lox pelts (base game: 4–5 and 2) |
| Wolf | 4 wolf meat, 2 wolf pelts, wolf fang 80% (base game: 1, 1, 40%) |
| Greydwarf | Greydwarf eye 100% (base game: 50%) |
| Cultist | 2–4 Fenris hair (new) |
| Ulv | 1–2 Fenris hair (new) |
| Fenring | 1–2 Fenris hair (new) |

Stars multiply these amounts as in the base game (×2 for one star, ×4 for two). Trophies are unchanged.

These are the defaults of the `Rules` setting in the `[Loot]` section of `emeraude.faune.cfg`, a comma separated list
with one rule per creature and item (prefab names):

```
Lox:LoxMeat=8-10, Lox:LoxPelt=4, Wolf:WolfMeat=4, Wolf:WolfPelt=2, Wolf:WolfFang@80%, Greydwarf:GreydwarfEye@100%, +Fenring_Cultist:WolfHairBundle=2-4, +Ulv:WolfHairBundle=1-2, +Fenring:WolfHairBundle=1-2
```

- `Creature:Item=4` or `=8-10` sets the amount (both ends included), `@80%` sets the chance, `=4@50%` sets both.
- A leading `+` adds an item the creature does not drop (1 at 100% unless given). `@0%` stops an item from dropping.
- Removing a rule gives back the base game value. A wrong rule is skipped with a warning in the log, which also lists
  the final tables (`Butin …`).
- The server's list wins: it is sent to every player when they connect. When the server's file changes, the server
  reloads it and sends it again, without a restart. Creatures already loaded keep their old loot until their area
  reloads.

## Trade

Iron bounty tokens (Epic Loot) sell to Haldor, Hildir and the other traders for **50 coins** each (base game: they
cannot be sold).

This is the default of the `Prices` setting in the `[Trade]` section of `emeraude.faune.cfg`, a comma separated list
of `Item=coins` (prefab names, price of one item): `IronBountyToken=50`. `0` makes an item unsellable, removing an entry
gives back the base game value. The server's list is sent to every player and reloaded like the loot list.

Note: the trader's Sell button sells the whole stack of the first valuable item in your inventory. Put away the tokens
you want to keep before selling something else.

## Drakes

Drakes can be tamed. Drop raw meat (any kind) near a drake that has not spotted you: it flies down to eat it, and
is tamed after **10 minutes** fed and calm (wolves take 30). A tamed drake follows commands like a wolf and breeds
like one: two fed drakes close together make a new drake.

Look at a tamed drake and press **E** to cycle follow, stay and wander. Told to stay, it does not move at all: it
does not walk to food or chase enemies, so drop meat at its feet. Wandering, it walks around within 10 m of the spot
where it was told to stay, without flying. **Y** (`Drakes.Command key`) tells it to stay right away; press it again on a drake that stays and it follows you (useful on a saddled drake, whose E mounts it). On the ground, a ridden drake refills its stamina in about 3 seconds. A tamed drake has 10 times the health of a wild one (`Drakes.Tamed health multiplier`).

## Breeding

- Tamed creatures (drakes, wolves, lox, hens...) no longer make their idle calls (`Tamed.Silent`, on by default).
- Tamed creatures heal from 0 to full in 2 minutes, even when hungry (`Tamed.Regen seconds`).
- Tamed lox, wolves and drakes stay fed for **5 minutes** instead of 10: feed them more often.
- A calf or cub born from an unstarred mother has a **5%** chance to be born with one star and **1%** with two.
  A starred mother passes on her stars, as in the base game.
- Starred lox are bigger and darker: one star ×1.1, two stars ×1.2.

Faster breeding itself (more animals per pen, shorter growth) comes from the server's ValheimPlus settings, not from
this mod.

## Fish traps

With [Fish Attractor & Traps](https://thunderstore.io/c/valheim/p/OctoberJemini/Fish_Attractor_And_Traps/), a cage
catches every fish that bites the bait it holds, wherever it stands, even if its owner never caught that fish with a
rod. The original mod only accepted fish of the cage's native biome or fish already caught; on a dedicated server the
biome always reads as none, so cages stayed empty.

Setting `Bait only` in the `[Fish traps]` section of `emeraude.faune.cfg` (on by default, read by the server). The
other cage rules (water depth, catch time, shared stock) stay those of Fish Attractor.

## Bosses and Dyrnwyn fragments

- Lord Reto comes back **2 hours** after being killed, the next time a player is near his spawn point. A Lord Reto
  killed before installing the mod comes back too. The hilt is his loot and follows his delay.
- The three Dyrnwyn locations are restored by the server: anything missing for 2 hours comes back in place. That is
  the tip and blade on their altar, the elite Monument of Torment guarding the altar and the walls broken to get in
  (not Lord Reto's dungeon itself). The time an object was seen missing is kept in memory only, so the count starts
  again after a server restart.
- The three fragments are ordinary items: picked up more than once, dropped, stored in chests, left in the tombstone
  on death.

Settings in the `[Bosses]` section: `Respawn minutes` (120, 0 gives back the base game rule), `Creatures` (prefab
names) and `Fragments ordinary` (on). The `faune_autels` console command lists the locations, what is missing and when it comes back.

## Installation

Install it on **every player's game and on the server**: loot, breeding and hunger are computed on the game of
whoever owns the creature. Jötunn refuses to connect players whose version differs from the server's (major and minor numbers, e.g. 1.0.x).
