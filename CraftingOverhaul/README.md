# CraftingOverhaul

Makes crafting stations less of a chore.

## Features

### Organised recipe list
- **Collapsible categories.** Recipes are grouped under headers you can click to collapse or expand. Each header shows how many recipes you can craft right now, e.g. `[-] Armor (3/11)`.
- **Group by item type or biome.** The button next to the search box cycles between:
  - **By type**: Melee Weapons, Bows & Crossbows, Magic, Ammo, Shields, Armor, Tools, Utility & Trinkets, Food & Potions, Materials, Other.
  - **By biome**: Meadows through the Deep North, based on the most advanced material in the recipe. Each material's biome is worked out from the game's own world data (where it grows, spawns or drops, what it's smelted or crafted from, and which tool it needs), so modded items are placed too.
  - **No groups**: the vanilla list.
- **Search.** Type in the box above the recipe list to filter it. Search matches recipe names, category names and (optionally) ingredients, so typing `silver` lists everything made with silver. While you are typing, your keys go to the search box only.

### Craft from nearby containers
- Materials in chests near the crafting station count towards recipes, and are used when you craft. Your own inventory is used first, then the nearest chests.
- Works for building with the hammer, hoe and cultivator too (optional).
- Skips chests you can't open: other players' private chests, chests inside wards you don't have access to, and chests someone else currently has open. Ships, carts and tombstones are never used.

## Configuration

Settings are in `BepInEx/config/com.krogongames.craftingoverhaul.cfg`, or in game with a configuration manager mod.

| Setting | Default | Description |
|---|---|---|
| Recipe List / Grouping | ItemType | `None`, `ItemType` or `Biome` |
| Recipe List / StartCollapsed | false | Start every session with all categories collapsed |
| Recipe List / HeaderFontSize | 0 | Category header font size; 0 matches the recipe names |
| Recipe List / ShowSearchBar | true | Show the search box |
| Recipe List / SearchIngredients | true | Search also matches ingredient names |
| Recipe List / ClearSearchOnClose | true | Clear the search when the inventory closes |
| Recipe List / BiomeMaterialOverrides | | Corrections for biome grouping as `PrefabName:Biome` pairs. Only needed if an item is placed wrongly (see `co_biome`) |
| Nearby Containers / Enabled | true | Use materials from nearby containers |
| Nearby Containers / Range | 20 | Search radius in metres |
| Nearby Containers / UseForBuilding | true | Also use containers when building |
| Nearby Containers / ExcludedContainers | | Container prefab names to never use |

The container settings are admin-only: when the mod is installed on a server, the server's values apply to everyone.

## Console commands

Open the console with F5 while in a world (start the game with `-console` if it doesn't open).

- `co_biome <item prefab>`: shows how an item's biome was worked out, e.g. `co_biome Bronze`. `co_biome refresh` recalculates.
- `co_dump`: writes items, recipes, pieces, creatures, locations and biome data as CSV files to `BepInEx/CraftingOverhaul/`.

## Installation (manual)

1. Install [BepInExPack Valheim](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/) and [Jötunn](https://valheim.thunderstore.io/package/ValheimModding/Jotunn/).
2. Copy `CraftingOverhaul.dll` into `<Valheim>/BepInEx/plugins/`.

## Known issues
- Working out biomes loads every location once (when biome grouping is on). Since 0.4.0 this runs in the background after you spawn and the result is saved, so there is no freeze; the recipe list keeps the game's order until it's ready. `co_biome refresh` and `co_dump` still pause the game for about 14 seconds.
- Items the game data doesn't explain (e.g. quest rewards) go under Other; `co_dump` lists them so they can be added to `BiomeMaterialOverrides`.
- If two players take from the same unopened chest in the same instant, the last write wins.

## Changelog
- 0.12.0 (2026-12-14): `co_dump` writes five more files for the balance audit: each creature's resistances and fields, the items it attacks with, every spawner (nests, locations, dungeon rooms, summons), weapon attack timings and the player's animation clips (PR #126). A developer command; nothing in the game changes.
- 0.11.0 (2026-12-06): Valkyrie's new icon (a white horned helmet, after Diablo 2's) and Sharpshooter's (a gold eye in a crosshair); Decoy's removed (PR #122). Needs Orlog 0.16.0.
- 0.10.0 (2026-12-06): Thunderstride's skill icon (Lightning Strike's removed) (PR #118). Needs Orlog 0.15.0.
- 0.9.0 (2026-12-05): Odin's Dance's and God's Rebuke's skill icons (Fend's and Charged Strike's removed) (PR #115).
- 0.8.0 (2026-11-29): Rán's Hook's skill icon (Poison Javelin's removed) (PR #108).
- 0.7.0 (2026-11-28): the skills panel's Basic card above the tabs and Gungnir's Throw's icon (PR #106).
- 0.6.0 (2026-11-26): works with Valheim 1.0.30. The game removed `SoftReference.Name`, which stopped biome detection's Locations collector (the other collectors carried on); it now uses the loaded prefab's own name. No other change.
- 0.5.0 (2026-11-15): the skills panel shows skill cards (#66, PR #68): nine cards per tab with icon, name, rank and a rank bar, a gold glow on the selected card, the Learn button beside the skill slots, and icons on the four attributes. The old tree view with its tiers and arrows is gone. Needs Orlog 0.4.0.
- 0.4.0 (2026-11-15): biome grouping no longer freezes the game for about 20 seconds after spawning: the result is saved to `BepInEx/cache/CraftingOverhaul.biomes.txt` and reused while the game and mods are unchanged, and is otherwise worked out in the background. The classes UI's sample ("demo") data, its `Demo` setting and the `co_classes_stone` command are removed; the screens show Orlog's answers. The skills panel is larger (`SkillsPanelSize` fixes a size); right-click a skill cross slot to toggle quick cast.
- 0.3.0 (2026-11-10): UI round (#30): the Skills button above the inventory is removed (it pushed the sixth inventory tab out of view); the skills panel still opens with its key (K).
- 0.2.0 (2026-11-08): everything merged into `master` since 0.1.0, up to the code-review fixes (PR #53): one player at a time takes from a chest when crafting or building from chests.
- Unreleased (now in 0.2.0): biome grouping now uses the game's own data instead of a built-in list; added `co_dump` and `co_biome` commands.
- 0.1.0: First version: search, collapsible categories, type/biome grouping, crafting and building from nearby containers.
