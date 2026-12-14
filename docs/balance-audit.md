# Balance audit: the Amazon against every creature you can meet

**Second version, 2026-12-10** (branch `claude/admiring-faraday-8i6ekw`). The first version (2026-12-07) is withdrawn: it counted only each rip's waves (the biome boss's army raid), picked "typical" and "toughest" creatures crudely (Seeker Broods for the Mistlands, the Draugr for the Swamp) and matched creature attacks by name (Krogon's decision 21: "do not guess any information about creatures"). This version takes every creature fact from the game's own data.

- **The page:** [Balance audit: the Amazon against every creature you can meet](https://claude.ai/artifact/4QwRKaca4V9fUmEHzvJW7F): every creature per biome (where you meet it, health, resistances, strongest hit, hits to kill and to down her), a strip chart of hits to kill in rips and of hits that down her, the re-check of the elite decisions, her damage, draw times and skills.
- **The model:** [`tools/balance_audit/model.py`](../tools/balance_audit/model.py) and [`export.py`](../tools/balance_audit/export.py). Rerun: `python3 -I tools/balance_audit/model.py . <out>` then `python3 -I tools/balance_audit/export.py <out>`, and upload `<out>/files` to the page.

## Sources

| What | Where it comes from |
|---|---|
| Creatures | [`data/game-dump-1.0.32/`](../data/game-dump-1.0.32/README.md) (co_dump on 1.0.32, 2026-12-10): health, faction and resistances (`creature_details.csv`), the items each creature carries (`creature_attacks.csv`; attacks of type None deal no damage), locations, dungeon rooms, spawner objects and summons (`creature_spawners.csv`), attack types and multipliers (`weapon_attacks.csv`) |
| World spawns, raids, items | `data/game-dump-1.0.31/` (`spawns.csv`, `events.csv`, `event_spawns.csv`, `items.csv`, `item_details.csv`): unchanged in 1.0.32 |
| Who you meet in a biome | Its world spawns (with day, night, weather and unlock key), its rip waves (the raids that stop at the boss whose essence makes the map: `RipRules.ArmyRaids`, `essences.csv`), every location and dungeon room in it, and what its creatures summon. "At its stage" leaves out world spawns that need a later boss, the Fimbulvinter event (`jotun_invasion`) and Hildir's quest bosses; the page lists them all |
| Her | `Orlog/Data` (`biome_levels.csv` boss levels, `classes.csv`, skills and passives), `OrlogConfig` (5 points a level, +1% per Dexterity or Strength point), the biome's best bow, plain arrow and spear at full upgrade, best armour and three best foods |
| Game rules (decompiled, stand-in build 1.0.14) | `HitData.ApplyModifier` (resistant ½, very resistant ¼, weak 1½, very weak 2, immune and ignore 0), `HitData.ApplyArmor`, `Character.SetupMaxHealth`, `Attack.GetLevelDamageFactor`, `Skills.GetRandomSkillFactor`, `Humanoid.GetAttackDrawPercentage` (draw time from 2.5 s down to 0.5 s with skill), `Game.GetDifficultyDamageScaleEnemy`, `SE_Poison.AddDamage` |

**Assumptions about her** (on the page): she opens a biome's rips at its boss's level; half her attribute points in Dexterity or Strength, half in Vitality; her game weapon skill equals her level; average roll; Normal gear; no crit in a plain hit. **Not in the data:** which animation an attack plays and how fast, so spear speeds are counted in hits.

## What it found

1. **Rip waves are only a slice of each biome.** Creatures at each biome's stage, against those in its rip waves: Meadows 9 / 2, Black Forest 12 / 4, Swamp 12 / 2, Mountains 10 / 1, Plains 10 / 3, Mistlands 5 / 4, Ashlands 10 / 3, Deep North 13 / 4. The Swamp's waves have none of its abominations, wraiths, oozers, leeches or writhans; the Black Forest's no trolls or bears.
2. **Resistances decide the fights.** Her bow and spear deal pierce. The Abomination is very resistant (¼); bears, seekers, the Charred, Vile, Morgen, Barka, the Stone Golem, wraiths and blobs resistant (½). At 2 stars, the toughest creature takes 22 bow hits in the Meadows (a draugr village's Draugr Elite), 71 in the Black Forest (the bear), 135 in the Swamp (the Abomination), 35 in the Mountains (Stone Golem), 35 in the Plains (Vile), 27 in the Mistlands (Seeker Soldier), 20 in the Ashlands (Morgen) and 17 in the Deep North (Barka); the middle creature 1.4 (Deep North) to 7.8 (Black Forest).
3. **Her lightning, fire and frost** get past pierce resistance; a plain-arrow bow is weakest against each biome's toughest creatures.
4. **Danger everywhere:** at 2 stars, maddened, the deadliest creature downs her in 1.2 hits in the Meadows and Swamp (Draugr Elite, Oozer) up to 2.8 in the Mistlands (Gjall).
5. **The elite numbers decided on the first audit overshoot:** a champion Abomination (allowed by the health cap) takes 269 bow hits; elites down her in 0.7 hits (Swamp Oozer), 0.9 (Deep North Barka) and 1.0 (Ashlands Fallen Valkyrie). The health cap (decision 5) keeps trolls, bears and the Meadows' draugr out of both ranks, and the Abomination, Stone Golem, Vile, Gjall and Seeker Soldier out of the elite rank only. For scale, the biome bosses take 18 (Eikthyr) to 280 (Bonemass, very resistant to pierce) of her plain bow hits.
6. **Decision 16** (rip health × the tier's drop multiplier) doubles and more: a tier 5 Abomination goes from 135 to 303 bow hits.
7. **Her side, as the first audit found:** attribute points are her biggest damage source; bow affixes skip the arrow; Thunderstride and God's Rebuke skip Strength; poison doses never add up; Critical Strike is the strongest passive. **New:** a thrown spear deals 1.5× a thrust, so the javelin skills are 1.5× what the first audit showed; a full bow draw takes 2.4 s in the Meadows down to 0.7 s in the Deep North at her assumed skill.

## What Krogon decided from it (2026-12-10)

- **Decision 22 and 29:** rips get a wider variety of creatures: each rip's waves also draw from the biome's own world-spawn list at its stage, beside the boss's army raid.
- **Decision 26:** champions and elites keep ×6 and ×10 health but hit like a 2-star (×2), not the game's ×2.5 and ×3. The deadliest elite then downs her in 1.2 hits (Swamp Oozer) instead of 0.7.
- **Decision 27:** the boss health cap stays as it is (a champion Abomination at about 269 bow hits stays possible). **Replaced 2026-12-14 (decisions 33–34): no cap at all**, so an elite Abomination (about 449 bow hits) and elite bears, trolls, Stone Golems, Viles, Gjall and Seeker Soldiers are possible.
- **Decision 28:** rip creatures' health × the tier's drop multiplier stays (a tier 5 Abomination about 303 bow hits).
- Everything else of the elite design (ranks, packs, modifiers, names, look, loot, where they appear, roaming rare elites) held on the corrected numbers.
