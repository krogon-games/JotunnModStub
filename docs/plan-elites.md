# Build plan: elites and champions (#39, R2 + R3)

Written 2026-12-07 at the end of the design round on `claude/admiring-faraday-8i6ekw`. The design is [`corruption-design.md` → Elites and champions](corruption-design.md#elites-and-champions); Krogon's decisions 1–29 are in [`handoffs/claude-admiring-faraday-8i6ekw.md`](handoffs/claude-admiring-faraday-8i6ekw.md); the numbers are drafted in `Corruption/Data/elite_*.csv` and `roaming_elites.csv` (not read by the game yet). The balance audit behind it: [`balance-audit.md`](balance-audit.md).

## The order (decisions 15 and 18)

1. **The elite core** (next round, #39): ranks, 3 and 4 stars on the health bar, the look, modifiers, rip waves (now mixing in the biome's own spawn list, decision 29), corrupted bosses' summons, the tier health step, loot.
2. **Roaming rare elites** (#45, its own round): right after the core, before scars.
3. **The Amazon numbers round** (classes): Dexterity and Strength, bow affixes counting the arrow, Strength for Thunderstride and God's Rebuke, the poison clouds (decision 19); `co_dump` was extended early, in this round (decisions 20, 23). Elites re-tuned after it if needed.
4. Later: the charged heart's elite comes with #97's corrupted-only affix (decision 12).

The core is big. **Recommended split, to offer Krogon at the start:** core A = ranks, health bar, look, the 12 reused modifiers, rip waves, tier health, loot; core B = the 6 borrowed modifiers (Jailer, Vortex, Plagued, Molten, Shielding, Vampiric) and the boss summons.

## Ask first (the design's open questions)

W1 whether the biome's spawn entries keep their day, night and weather conditions in a rip (decision 29) · U1 an elite's unique chance · M1 Stoneskin with Spellwarded · M2 how often Jailer, Vortex and Plagued act · M3 which ward Shielding uses, and its size · M4 Vampiric's share · K1 Kall's health for the Deep North cap. Then **a preview picture** of the blue and gold glow and the health bar with 3 and 4 stars, the coloured name and the modifier line (decision 9), drawn by a script in `tools/`, before any UI code.

## Steps (core A)

1. **Pure rules, tested first** (`Corruption/Rules/`, linked into `CraftingOverhaul.Tests`): `EliteTable` loads the five tables (embed them in `Corruption.csproj` then); `EliteRules` picks the rank per wave group from `elite_spawns.csv`, the creature (weighted as the wave, capped by the boss's health per rank: health × `health_x` ≤ the boss's, decision 5), the modifiers (counts per rank; no modifier the map has, Stoneskin as Ironskin, Spellwarded as Warded, never Brutal or Ruthless on a map with either: decision 7), the name (`elite_names.csv`) and the loot multipliers. Tests: the caps per biome (a Gjall can be a champion, never an elite), the exclusions, the tables' sources and statuses.
2. **The stamp:** a creature's rank, modifiers and name seed on its ZDO, like the map affix stamp (`CreatureAffixes` in `MapAffixEffects.cs`). The owner rolls; every game reads the stamp. `Character.SetLevel(rank's stars + 1)` gives the game's own star health; **damage stays at the 2-star level (decision 26)**, so a ranked creature's `Attack.GetLevelDamageFactor` (×2.5 at 3 stars, ×3 at 4) is held at ×2: a postfix on it, or the same factor applied in the existing `Character.RPC_Damage` hook. Check `docs/mod-compatibility.md` first.
3. **Health:** extend `MapAffixEffects.RaiseHealth` (postfix of `Character.SetupMaxHealth`): base × level × the map's health affixes × the rank's `extra_health_x` × the rip tier's `drop_modifiers.csv` multiplier (decision 16; for every rip creature, ranked or not).
4. **Modifiers:** the 12 reused ones run through the map affix effects per creature (they already read a per-creature stamp: damage, speed, shares, thorns, rimeburst, no stagger); Stoneskin and Spellwarded at 50% beside Ironskin's and Warded's 95%.
5. **Spawns:** the rip also runs the biome's own world-spawn entries at its stage (decision 29): they are the same `SpawnSystem.SpawnData` the army raid's are, so `RipWaves` takes them beside the raid's, from the game's spawn lists filtered by biome, unlock key (bosses up to the biome's) and no event, with the tier's wave multiplier. `RipWaves.UpdateEntry` then rolls each group: a champion pack (2–4 of that entry's creature) or an elite with 2–4 minions at 2 stars, by the tier's chances (decision 11). A creature that reaches 3 stars any other way becomes a lone champion (decision 17).
6. **Look and health bar:** size (`transform.localScale`, set on every game from the stamp), a blue or gold light and glow (a vanilla effect, chosen with the preview), and an `EnemyHud` patch: 3rd and 4th star icons (the bar has `m_level2` and `m_level3` only: review point 5), the name in blue or yellow, the modifier line under it.
7. **Loot:** champion ×3 on Magic, Rare, unique and orbs (`drop_modifiers.csv` `star_3` to ×3), elite: one guaranteed item per nearby player, at least Magic, Rare 1 in 3, through personal loot; orbs ×5; 1 shard dealt to the group (decision 10).
8. **Dev command:** `co_elite <champion|elite> [modifier …]` stamps the nearest creature (or the training dummy), like `co_stamp`; `co_stamp` lists elite modifiers too.
9. **Docs:** `FEATURES.md` (a new feature section with its exact Harmony targets), `docs/mod-compatibility.md` checked first for `EnemyHud` and `Character.SetupMaxHealth` (EquipmentAndQuickSlots, PlantEasily, AdventureBackpacks), `CURRENT_STATE.md`, the playtest file and the phone page.

## Core B and the boss summons

The 6 borrowed modifiers come from Orlog's code (`ShackleShot.cs`, `RansHook.cs`, `GroundArea.cs`) and the game's `SE_Shield`. Corruption can't call Orlog, so move what both need into `Shared/` (as `ConfigWatcher.cs` is) or copy the small parts; decide in the round. `CorruptedSummons.Summon`: every 4th summon a champion pack at an altar; a Guarded rip's guardian rolls by the rip's tier chances (decision 13).

## Play-test outline

On the training dummy and in rips, with `devcommands`: a champion and an elite stamped by `co_elite` (bar, stars, name, glow, size, health from the log); each modifier alone; tier 2, 4 and 6 rips (packs appear, elites from tier 4, creatures tougher by tier); loot from a champion and an elite (each player's guaranteed item, the shard); a corrupted boss's 4th summon. Two-player steps go to `PLAYTEST.md` → Session 2: everyone sees the same stars, name, glow and size; the elite's guaranteed item for each player.
