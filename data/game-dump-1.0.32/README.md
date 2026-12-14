# Game data dump: Valheim 1.0.32 (creatures and combat)

Written by `co_dump` on 2026-12-10 16:53 (English) on Valheim 1.0.32, with Jötunn 2.30.2, Corruption 0.15.0, CraftingOverhaul 0.11.0 (with the five new combat files of `claude/admiring-faraday-8i6ekw`), Orlog 0.16.0, EquipmentAndQuickSlots 3.1.3 and AdventureBackpacks 2.4.6 loaded (`meta.txt`). Krogon's run for the corrected balance audit (decisions 21–25 on `claude/admiring-faraday-8i6ekw`; [`docs/balance-audit.md`](../../docs/balance-audit.md)).

**Only the new and changed files are here.** Every other file of the run (items, item_details, recipes, pieces, locations, spawns, events, event_spawns, containers, destructibles, altars, biome_items, biome_unresolved) is identical to [`../game-dump-1.0.31/`](../game-dump-1.0.31/README.md) apart from Windows line endings (compared 2026-12-10): the 1.0.32 patch changed none of the game's tables we dump. `biome_sources.csv` (6 MB) is left out, as before.

| File | What it holds |
|---|---|
| `meta.txt` | Game and mod versions, loaded plugins |
| `creatures.csv` | As 1.0.31's, plus Orlog's Valkyrie (`Orlog_Valkyrie`, faction Players) |
| `status_effects.csv` | As 1.0.31's, plus Orlog's Impaled, God's Rebuke and Sharpshooter and Corruption's rip curse; Corruption's old `SE_CorruptionRabid` is gone |
| `creature_details.csv` | **New.** Every creature: health, faction, its resistance or weakness to each damage type (`resist_blunt` … `resist_spirit`, `resist_nonPlayer`; the game's `m_damageModifiers`), then every simple field of the creature and of its AI (`ai_…`) |
| `creature_attacks.csv` | **New.** The items each creature carries: `defaultItems`, `randomWeapon`, `randomArmor`, `randomShield`, `randomSets` (one set is picked) and `randomItems` (each by `chance`). Damage and AI timing of each item: `items.csv` and `item_details.csv` of 1.0.31. An item whose primary attack type is `None` deals no damage (`Attack.DoNonAttack`) |
| `creature_spawners.csv` | **New.** Every spawner besides the world spawn table and raids: `prefab` (spawner objects such as nests, bone piles, spawner stones, and creature summons as `SpawnAbility`), `location` and `room` (every location and dungeon room, with its biome and, for rooms, the locations that use the room's theme), and per creature its weight, levels, level-up chance, interval, limits, day and night and required key. No `vegetation` rows: in 1.0.32 nests and spawner stones are placed through locations (e.g. `Greydwarf_camp1`), not vegetation |
| `weapon_attacks.csv` | **New.** Every weapon's and creature attack item's primary and secondary attack, field by field: type, animation, damage multiplier (a thrown spear 1.5), stamina, bow draw (`m_drawDurationMin` 2.5 s on every bow), reload, projectile speed and count |
| `player_animations.csv` | **New.** The player's 434 animation clips with length, frame rate, looping and events. The game can play a clip faster or slower, and which clip an attack plays isn't in the data, so these lengths aren't attack times |

This is Iron Gate's game data: fine in this private repository for development, but never ship it with a mod.
