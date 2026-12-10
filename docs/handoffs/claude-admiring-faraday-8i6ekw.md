# Handoff: `claude/admiring-faraday-8i6ekw`

Written 2026-12-07, updated 2026-12-10. Branch: from `master` at `916b731`, 0 behind (checked at the end of the round); no PR yet.

## Stage

Waiting for Krogon's review: the audit is redone (2026-12-10, from his 1.0.32 dump) and the re-check answered (decisions 26–29); the design, tables and build plan follow them.

## Purpose

A design round, no game code: first a balance audit (how hard the Amazon hits per biome against how tough and dangerous rip creatures are per map tier), then the design of elites, champions and 3-star creatures ([#39](https://github.com/krogon-games/JotunnModStub/issues/39), ROADMAP R2 + R3), one system that also serves the heart's champion ([#97](https://github.com/krogon-games/JotunnModStub/issues/97)), corrupted bosses' summons and the roaming rare elites ([#45](https://github.com/krogon-games/JotunnModStub/issues/45)). Ends with the design in `docs/corruption-design.md`, its numbers drafted as data tables and a build plan for the next session.

## Done

- The extended `co_dump` ran on Krogon's game (1.0.32, 2026-12-10): all five new files written (`data/game-dump-1.0.32/`).
- Written, not yet reviewed by Krogon: the corrected balance audit ([chart page](https://claude.ai/artifact/4QwRKaca4V9fUmEHzvJW7F), [`balance-audit.md`](../balance-audit.md), `tools/balance_audit/`); the design ([`corruption-design.md` → Elites and champions](../corruption-design.md#elites-and-champions)); draft tables `Corruption/Data/elite_*.csv`, `roaming_elites.csv` (not embedded); the build plan [`plan-elites.md`](../plan-elites.md).

## Half-done and known issues

- The first audit (2026-12-07) is withdrawn (decision 21). The corrected one counts every creature you can meet from the game's data; her side rests on stated assumptions (level, points, weapon skill); spear attack times aren't in the data (hits, not seconds). Formulas come from the 1.0.14 stand-in assembly; the dumped 1.0.32 data agrees with it where both hold a number.
- `plan-elites.md`, the draft tables and the design's numbers still follow decisions 3, 5 and 16, which are being re-asked.
- The phone page's dump steps reused October ids (`dump-1` … `dump-3`); they came off the page after the upload (playtest file).
- Installed outside the repository: `ilspycmd` 8.2 (global .NET tool, `DOTNET_ROLL_FORWARD=Major`) to read the game's formulas.

## Decisions

1. **2026-12-07, Process: the round and the branch.** Krogon confirmed: "Yes, go (Recommended)". Part 1 a balance audit shown on a page with charts (no numbers changed without his decision), Part 2 the design of elites, champions and 3-star creatures (#39) with roaming rare elites (#45) and the heart's champion (#97); design only, no game code; on this branch, `claude/admiring-faraday-8i6ekw`.

2. **2026-12-07, Rips: elite ranks (E1).** "Two ranks (Recommended)": **Champion** = 3 stars, blue name, comes in a pack of one creature sharing 1 modifier (Diablo 3's blue packs); **Elite** = 4 stars, yellow name, a named leader with 2–3 modifiers and minions (Diablo 3 / Path of Exile rares). The colours match Magic blue and Rare yellow loot. Over "one rank" (every 3-star a champion, no 4 stars) and "Path of Exile style" (both at 3 stars).
3. **2026-12-07, Rips: how tough and how hard they hit (E2).** "More health and more damage", over the recommended "health, not damage" and "the game's own star scaling". Health: champion ×6 base (3 stars ×4, then +50%), elite ×10 (4 stars ×5, then ×2). Damage: the game's star scaling on top (`Attack.GetLevelDamageFactor`: 3 stars ×2.5, 4 stars ×3). The audit's numbers he chose against: in the Plains a 3-star hit downs her in about 1.6 hits (the hardest hitter, tier 5 waves 2.1), a 4-star in about 1.3.
4. **2026-12-07, Rips: pack sizes (E3).** "2–4 and 1+2–4 (Recommended)": a champion pack is 2–4 champions of one creature; an elite comes with 2–4 of its own kind at 2 stars as minions. The same size solo or in a group (the game already adds 30% health per extra player within 100 m).
5. **2026-12-07, Rips: which creatures can be champions or elites (E4).** "Weighted, capped (Recommended)": picked as the waves pick (common creatures most often), and never one whose elite health would pass the biome's own boss's health. Data-driven, no hand list.
6. **2026-12-07, Rips: the modifier pool (E5).** "Reuse, then borrow (Recommended)": champions share 1 modifier, elites roll 2–3. 18 modifiers: 12 from the map affixes, whose code exists (Fleet, Frenzied, Unyielding, Venomous, Searing, Stormcalled, Thorns, Rimeburst, Brutal, Ruthless, and Stoneskin and Spellwarded: 50% less physical or elemental damage, the elite cousins of Ironskin and Warded), plus 6 borrowed from Orlog and vanilla code: Jailer (Shackle Shot's stun), Vortex (Rán's Hook's pull), Plagued (a poison cloud), Molten (a burning trail), Shielding (the Dvergr staff's ward bubble), Vampiric (heals off its hits). Over "map affixes only" and "bigger, Diablo 3 style". Numbers come as a data table.
7. **2026-12-07, Rips: map affixes on elites (E6).** "Yes, no damage mods twice (Recommended)": a rip's map affixes act on its champions and elites too, as on the guardian boss (rips decision 17); an elite never rolls a modifier the map already has, and never Brutal or Ruthless on a map that has either.
8. **2026-12-07, Rips / UI: names (E7).** "Saga names (Recommended)": champions keep the creature's name in blue, with the modifiers on a line under it (Diablo 3); elites get a Norse name and byname in yellow from two data tables ("Hrafn the Unbowed", "Ulf Bone-Gnawer"); roaming rare elites get fixed hand-written names per biome (the design's Grimbark the Elder Greydwarf, Svartbristle the Boar).
9. **2026-12-07, Rips / UI: the look (E8).** "Glow, size, coloured bar (Recommended)": the body stays as it is (red in rips); a soft blue (champion) or gold (elite) glow and light, 10% / 20% larger, and the name and health bar in blue or yellow with 3 or 4 stars. A preview picture before building.
10. **2026-12-07, Loot: champion and elite loot (E9).** "x3, and elites guarantee (Recommended)": a champion multiplies each player's Magic, Rare, unique and orb chances by 3 (the approved `star_3` row of `drop_modifiers.csv` raised from ×2 to ×3); an elite gives each player near it one guaranteed item, at least Magic (Rare 1 in 3), orb chances ×5, and 1 shard dealt to the group. Roaming rare elites keep the design's guaranteed Rare and ×2 unique chance. Over "chances only" (×2, ×4) and "generous".
11. **2026-12-07, Rips: champions and elites in the waves (E10).** "A chance per wave group", over the recommended "map rarity = monster rarity" (a fixed count per rip) and "only the top tiers": every wave group may come as a champion pack, with a chance of the tier × 4% (8% at tier 2 … 24% at tier 6), and from tier 4 as an elite, tier × 1% (4% at tier 4 … 6% at tier 6). More waves mean more of them; the number varies from run to run. Tier 1 has none (tier × 4% applies from tier 2, as offered).
12. **2026-12-07, Rips: what the charged heart calls up (E11).** "An elite and its minions (Recommended)": the corrupted affix's full charge (#97, built in a later round) brings a yellow named elite with its 2–4 minions, once per full charge, and the charge starts again.
13. **2026-12-07, Bosses: corrupted bosses' summons (E12).** "Every 4th summon a pack (Recommended)": at an altar every 4th summon comes as one champion pack instead (about one every 2 minutes at the 30 s interval); a Guarded rip's guardian follows the rip's tier rule instead; summons are never elites.
14. **2026-12-07, World: roaming rare elites (E13, #45).** "WoW rares (Recommended)": 3 hand-named elites per biome, built on the biome's own creatures; one alive per biome at a time, world-wide, alone (no minions) with 3 modifiers; it wanders a 150 m area and comes back 3 in-game days after it dies (the scars' 3 days); a minimap ping within 50 m (the design); only once the biome's boss is beaten. Over "with a warband" and "more of them".
15. **2026-12-07, Process: when roaming rare elites are built (E14).** "Right after the elite core (Recommended)": the 3-star health bar and the elite system in rips first, then roaming rare elites as their own round, before scars (the design and the phone page had them after scars, but they need nothing from scars).
16. **2026-12-07, Rips: map tiers once elites exist (E15).** "Health follows the loot", over the recommended "keep six, elites are the step" and "add a tier 7": every rip creature's health rises with its tier's drop multiplier from `drop_modifiers.csv` (`rip_tier_1` … `rip_tier_6`: ×1.25 at tier 1 … ×2.5 at tier 6). Risk buys reward, one number for both. No new tier.
17. **2026-12-07, Rips: other routes to 3 stars (E16).** "It becomes a lone champion (Recommended)": any creature that reaches 3 stars by any route (the design's terror zones, a later affix) becomes a champion with 1 random modifier, blue name and glow, alone. Nothing above 2 stars is ever plain.
18. **2026-12-07, Process / Classes: when the Amazon numbers round runs (A1).** "After the elite build", over the recommended "before the elite build" and "not now": the elite core is built first; the Amazon round follows, and elites are re-tuned after it if needed.
19. **2026-12-07, Classes: what the Amazon numbers round carries (A2).** All four offered: Dexterity and Strength's +1% damage a point (lower it or make it fade; that round proposes numbers), bow affixes counting the arrow's damage too, Strength for Thunderstride and God's Rebuke's bash, and the poison clouds (Plague Javelin, Venom Strike: make each second's dose add up in our clouds, or change their text to match the game's poison). Each is decided properly in that round.
20. **2026-12-07, Process: extend `co_dump` (A3).** "Yes, in the Amazon round (Recommended)": each weapon's draw time and attack multipliers, creature resistances and each creature's attack list, so the next audit counts seconds and resistances; Krogon runs `co_dump` once on his PC when he tests that round.

21. **2026-12-09, Process: the audit was wrong about creatures; no balancing until it is redone.** Krogon: "I really think you need to revisit which creatures you used for your audit work … I think the audit is inconsistent and until the correct data is used, we should not do any further balancing work. please go through the audit with a finetooth comb and do not guess any information about creatures, use whatever tools you need to get up-to-date info on biome creatures." What was wrong (Claude's own review): the audit counted only each rip's waves (the biome boss's army raid), not the biome's own creatures; "typical" was the wave entry with the most alive at once (so Seeker Broods for the Mistlands), "toughest" the most health among the wave creatures (so the Draugr for the Swamp, never the Abomination); creature attacks were matched to creatures by name (a guess); world spawns (`spawns.csv`) and dungeon creatures were not used.
22. **2026-12-09, Process / Rips: which creatures the corrected audit counts.** "Use everything you can meet for the audit": each biome's world spawns, the rip waves and dungeon and location creatures, shown separately with their day, night and boss-unlock conditions. **And a design change:** "This is something I overlooked. We will need to include a wider variety of creatures in the rips. … We will add more creatures to rips." Rip waves today are only the boss's army raid; how more of the biome's creatures join is to be designed once the corrected audit is in.
23. **2026-12-09, Process: where creature data comes from.** "Extend co_dump, you run it (Recommended)": Claude extends `co_dump` to record each creature's attacks, its damage modifiers (resistances) and what dungeons and locations spawn; Krogon runs it once on his game and pushes the files. Nothing about creatures is estimated: until then those columns stay empty.
24. **2026-12-09, Process: the elite decisions made on the first audit.** "Keep, flag for re-check (Recommended)": decisions 2–17 stand, marked "made on the first audit, re-check after the corrected one"; after the new audit Claude shows which still hold and asks again only where the numbers change the picture.
25. **2026-12-09, Process: game version for the dump.** 1.0.32 (the dump in the repository is 1.0.31; the new one is compared with it).

26. **2026-12-10, Rips: re-check of decision 3, champion and elite damage.** "Keep health, 2-star damage (Recommended)": champions keep 6 times their health and elites 10 times, but both hit like a 2-star (the game's ×2), not the game's 3- and 4-star ×2.5 and ×3; their modifiers bring the extra danger. **Replaces decision 3's damage.** The corrected audit behind it: with the game's star damage, elites would down her in 0.7 hits (Swamp Oozer), 0.9 (Deep North Barka), 1.0 (Ashlands Fallen Valkyrie); at 2-star damage the deadliest elite downs her in 1.2, as a 2-star Oozer in a rip does today. Over "keep as decided" and "lower health too" (×4 / ×6).
27. **2026-12-10, Rips: re-check of decision 5, the cap.** "Keep the health cap only", over the recommended "also no 'very resistant'" (which would have kept the Abomination from both ranks) and "cap by hits": a champion Abomination (4,800 health, under Bonemass's 5,000) stays possible at 269 bow hits (Bonemass himself takes 280). Decision 5 stands as it was.
28. **2026-12-10, Rips: re-check of decision 16, tier health.** "Keep it", over the recommended "drop it" and "only from tier 4": every rip creature's health × the tier's drop multiplier (×1.25 … ×2.5) stands, with the corrected numbers in view (a tier 5 Abomination 135 → 303 bow hits, a Plains Fuling 2.5 → 5.6).
29. **2026-12-10, Rips: how more creatures join rips (decision 22).** "Waves mix in the biome (Recommended)": each rip's waves also draw from the biome's own world-spawn list at its stage (the game's creatures and settings: abominations, wraiths, leeches and oozers in the Swamp; trolls and bears in the Black Forest), alongside the boss's army raid. Over "army plus big creatures", "biome creatures only" and "design it later".

## Playtest

**Now:** run the extended `co_dump` on 1.0.32 and send the files (`docs/playtests/claude-admiring-faraday-8i6ekw.md`, phone page `dump-1` … `dump-3`). The design round's review checklist waits for the corrected audit.

## Open questions for Krogon

The re-check is answered (decisions 26–29). Left for the build round: `plan-elites.md` → Ask first, and for decision 29 whether the biome's spawn entries keep their day, night and weather conditions inside a rip.

## Next steps

1. Krogon answers the re-check; Claude updates the design, the draft tables and `plan-elites.md` to match.
2. Design how more of each biome's creatures join rips (decision 22).
3. Krogon reviews the audit page and the design, then `/handoff` and the merge.
4. Then the elite core round (`plan-elites.md`), roaming rare elites, and the Amazon numbers round.

## Checks

- Tests: `dotnet test CraftingOverhaul.Tests` PASS (882, 2026-12-09, after the `co_dump` change). Build: CraftingOverhaul builds against the stand-in (2026-12-09). The new dump files: needs Krogon's run.

## Merge notes

Not ready: the audit is being redone. **Code changed: CraftingOverhaul (`co_dump` writes five more files; a dev command, no gameplay change)**, so the coordinator decides whether it needs a version bump. Shared files: `FEATURES.md` (the dump's section and changelog), `docs/PLAYTEST.md` (the phone page note), `docs/CURRENT_STATE.md`, `docs/GAME_DESIGN.md`, `docs/ROADMAP.md`, `docs/corruption-design.md`, `Corruption/Data/README.md`; not `STATUS.md` or `DECISIONS.md`. For the coordinator: decisions 1–25; the "still to build" page: r1 and r2 designed (re-check pending), r13 before scars, a new rips task for more creature variety in rips, a classes task for the Amazon numbers round.
