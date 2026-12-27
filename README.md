# Boss Gated Portals Lite

Portal progression for items: ores and metals start teleporting once their biome's boss is beaten.
A lightweight version of [**BossGatedPortals**](https://valheim.thunderstore.io/package/BarryWhite/BossGatedPortals/) (BarryWhite) — the item gate only, no portals, companions or limits.

## What it does

- **Tiers T0–T7, one per boss.** Each boss unlocks its biome's items: Eikthyr → nothing, Black Forest → copper and tin, Swamp → iron, and so on. The final tier unlocks everything blocked.
- **Unlock rule** (`UnlockWhen`): the boss killed on this world (default), or every player having picked up the boss's drop at least once, or only the player's own drop counting.
- **Everything you carry counts:** your inventory, backpacks (AdventureBackpacks, Backpacks, RustyBags), and carts and tame saddlebags when another mod brings them through with you.
- **Hints at the portal:** why the item won't teleport and where it is ("in your cart", "in your backpack"), without naming bosses.
- **Accurate tooltips and icons:** they show whether the item can teleport right now, using the same check the portal uses.
- **Announcements** to everyone on a boss's first kill: the portals accept more goods now.
- **For admins:** the `itemgate status` console command (tiers for the world and for you), `AdminBypass`, and startup checks (item typos, duplicates, conflicting mods).

## Differences from the original

| | BossGatedPortals Plus | Boss Gated Portals Lite |
|---|---|---|
| Item gate by tiers | ✅ | ✅ (1:1) |
| Hints, tooltips, announcements | ✅ | ✅ |
| `UnlockWhen`, `CumulativeTiers`, `NeverTeleport` | ✅ | ✅ |
| Hildir's chests, `LockListedItemsAlways` | ✅ | ✅ |
| **World portal limit** (grows with bosses) | ✅ | ❌ |
| **Companions travel with you** (riding, carts, tames) | ✅ | ❌ |
| **Faster portals** | ✅ | ❌ |
| Console commands | `portalgate status` + `portalgate limit` | `itemgate status` |

If **both** mods are installed, Lite stands down by itself: it shows a notice in the middle of the screen and patches nothing — the full version keeps priority.

## Installation

**Requires:** BepInExPack_Valheim 5.4.23, Jotunn 2.30.3+.

- Install on the server and on clients.
- **Gale / r2modman:** install as usual.
- **Manual:** copy `BossGatedPortalsLite.dll` to `BepInEx\plugins\LCKR.boss-gated-portals-lite\`.

**Multiplayer:** install on both sides. The server enforces the gate (it runs the portal check); clients show hints, tooltips and icons. Server only = the gate works but without explanations; client only = hints but the server teleports everything anyway.

Config: `BepInEx\config\LCKR.BossGatedPortalsLite.cfg`. Every setting except the client ones (`HintPosition`, `HintCooldownSeconds`) is server-synced and editable live with F1.

## Tiers (defaults)

| Tier | Biome | Unlocks |
|---|---|---|
| T0 | Meadows | — |
| T1 | Black Forest | copper and tin ore, copper, tin, bronze + scraps |
| T2 | Swamp | iron ore, iron, Ironpit + scrap |
| T3 | Mountains | silver ore, silver, DragonEgg |
| T4 | Plains | black metal + scrap |
| T5 | Mistlands | MechanicalSpring, DvergrNeedle |
| T6 | Ashlands | Flametal (both ore variants), CharredCogwheel |
| T7 | Deep North | gold + **everything blocked** |

Item lists, boss keys, hints and messages — all configurable in the `T0`–`T7` config sections.

## Settings (brief)

- **1 - General:** `Enabled`, `UnlockWhen`, `CumulativeTiers`
- **2 - Item Rules:** `NeverTeleport`, `HildirChestsByTier`, `LockListedItemsAlways`, `FinalTierIncludesCheatTier`, `RespectVanillaAllowAll` (Stone Portals)
- **3 - Messages:** `HintFormat`, `AnnounceTierUnlock`, `AccurateTooltips`
- **6 - Compatibility:** `GateCompanionCargo`, `WarnOnConflictingMods`
- **7 - Admin:** `AdminBypass`, `StatusCommand`, `LogItemChecks`
- **8 - Client:** `HintPosition`, `HintCooldownSeconds`

## Compatibility

- **BossGatedPortals (the original):** don't install both — with both present, Lite yields automatically.
- **Mods that change item teleport rules** (Waystones, AzuMiscPatches, TargetPortal, TeleportEverything, …): the mod checks the list at startup and logs which setting of the other mod gets in the way.
- **Tames and carts:** when another mod brings them through with you, their cargo is gated like your own inventory (`GateCompanionCargo`).

## Credits

- **BarryWhite** — the original [BossGatedPortals](https://github.com/skatefast29/BossGatedPortals) this is based on (MIT license; this mod is a derivative, also MIT).
- **BepInEx**, **Jotunn** — the toolchain.
- Port and lite version — **LCKR**.