# Balance audit: the Amazon against rip creatures (2026-12-07)

> **Withdrawn for a redo (2026-12-09, Krogon's decision 21):** this audit counted only each rip's waves (the biome boss's army raid), picked "typical" and "toughest" creatures from them crudely (Seeker Broods for the Mistlands, the Draugr for the Swamp) and matched creature attacks by name. It is being redone with every creature you can meet in each biome (world spawns, rip waves, dungeons), from a `co_dump` of 1.0.32 that records attacks and resistances. Don't balance from the numbers below.

Made on branch `claude/admiring-faraday-8i6ekw` before the elite design ([`corruption-design.md` → Elites and champions](corruption-design.md#elites-and-champions)). Krogon's brief: numbers only, from the data, every source written down, nothing changed without his decision.

- **The page with the charts:** [Balance audit: the Amazon against rip creatures](https://claude.ai/artifact/4QwRKaca4V9fUmEHzvJW7F) (hits to kill per biome and tier, her hit per biome, her skills against a plain hit, Critical Strike and Sharpshooter, how many hits down her, the inputs).
- **The model:** [`tools/balance_audit/model.py`](../tools/balance_audit/model.py) reads the data tables and the game dump; [`export.py`](../tools/balance_audit/export.py) writes the page's data files. Rerun after a balance change: `python3 -I tools/balance_audit/model.py . <out>` then `python3 -I tools/balance_audit/export.py <out>`, and upload the files in `<out>/files` to the page.

## Sources

| What | Where it comes from |
|---|---|
| Her level per biome | The biome boss's level (`Orlog/Data/biome_levels.csv`, the levelling guide): 5, 11, 20, 35, 50, 62, 76, 90 |
| Attribute points, health, damage per point | `OrlogConfig` (5 points a level, +1% physical per Dexterity or Strength point), `Orlog/Data/classes.csv` (Amazon life 2 a level, 3 a Vitality point, ×0.5) |
| Skills | `Orlog/Data/amazon_skill_values.csv`, `amazon_passives.csv`, `amazon_skills.csv`; formulas from `ActiveSkillRules.Describe`, `Thunderstride.cs` (no Strength), `PassiveRules.CritMultiplier` (×2 physical), `SharpshooterRules` |
| Gear affixes | `Corruption/Data/affixes.csv` ranges; `AFFIX_RULES.md` twin resonance (+25%); `LootStatEffects` changes the item's own damage only (a bow's, never its arrow's) |
| Weapons, arrows, armour, food | `data/game-dump-1.0.31/items.csv`, `item_details.csv` (damage per upgrade level): the biome's best, fully upgraded |
| Rip creatures | The biome boss's army raid (`events.csv`, `event_spawns.csv`, as `RipRules.ArmyRaids` picks them), health from `creatures.csv`, strongest attack from the attack items in `items.csv` (matched by name: the dump has no creature-to-attack list) |
| Tiers and affixes | `Corruption/Data/map_tiers.csv`, `map_affixes.csv`, the game's 10% second-star chance |
| Game rules | Decompiled from the stand-in `assembly_valheim` (build 1.0.14): `Skills.GetRandomSkillFactor`, `Attack.FireProjectileBurst`, `Attack.GetLevelDamageFactor`, `Character.SetupMaxHealth`, `Game.GetDifficultyDamageScaleEnemy/Player`, `HitData.ApplyArmor`, `SE_Poison.AddDamage`, `SE_Burning.AddFireDamage` |

**Assumptions** (shown on the page): half her attribute points in the weapon's damage attribute, half in Vitality; her game weapon skill equals her character level; the average roll; a plain hit without crits. **Not counted:** creature resistances, a bow's draw time and attack speeds (so the audit counts hits, not seconds), the spear throw's own multiplier, blocking and dodging. None of these are in the game dump; `co_dump` gets them in the Amazon numbers round (decision 20).

## What it found

1. **Typical wave creatures die in one to three plain hits at every tier.** Map tiers changed only the share of 2-stars: 2.1× base health on average at tier 1, 3.0× at tier 5, nothing more at tier 6. The Mountains' waves are hatchlings only.
2. **Sponges in three biomes with a group:** the toughest wave creature at tier 5 with four players takes about 20 bow hits in the Black Forest (Greydwarf Brute), 22 in the Plains (Fuling Berserker) and 25 in the Mistlands (Gjall).
3. **Ironskin walls off a physical-only bow** (a tier 5 Gjall: about 220 plain hits alone); elemental skills, arrows and affixes are the way through.
4. **Rocket tag:** the hardest hitter of a tier 5 wave downs her in 2–3 hits; Brutal 100% makes it about one from the Swamp on; 3 stars would make it about 1.5.
5. **Attribute points outweigh everything:** a Deep North bow hit is 315 with no points in Dexterity, 786 with half and 1,256 with all; the best Rare bow takes the half-points hit only to 1,119.
6. **Bow affixes are weak:** they change only the bow's part of the shot, never the arrow's.
7. **Skills:** Impale (4.4 thrusts for 3 eitr at level 20) and Wind Lance (2.3 piercing shots for 3.2 eitr) outclass the rest; Multishot clears packs. Thunderstride skips Strength (0.9 of a thrust in the Deep North at level 20), as does God's Rebuke's bash; Lightning Fury hits its target for only one throw; the poison clouds' "again each second" doesn't add up, because the game's poison doses replace each other.
8. **Critical Strike is the strongest passive:** with Sharpshooter at level 20, about 80% of hits crit at one hit a second.

## What Krogon decided from it

- Elites and champions bring toughness and danger (decisions 2–17; the design).
- Rip creatures' health rises with the tier's drop multiplier, ×1.25 … ×2.5 (decision 16).
- An Amazon numbers round after the elite build, carrying Dexterity and Strength, bow affixes counting the arrow, Strength for Thunderstride and God's Rebuke, and the poison clouds (decisions 18–19), with `co_dump` extended for draw times, attack multipliers, resistances and attack lists (decision 20).
