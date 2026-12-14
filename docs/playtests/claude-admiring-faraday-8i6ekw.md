# Play-tests: `claude/admiring-faraday-8i6ekw`

## Round: a new game dump for the corrected audit (2026-12-09)

**Why:** the first audit used the wrong creatures (decision 21); the corrected one counts every creature you can meet, from the game itself (decisions 22–23). `co_dump` now also writes each creature's attacks and resistances, every spawner (nests, locations, dungeon rooms, summons), weapon attack timings and the player's animation clips.
**Build:** from this branch; only CraftingOverhaul changed (a dev command; nothing in the game changes). The log line names the branch and commit.
**Setup:** Valheim 1.0.32, your usual mods, any world. On the phone page as `dump-1` … `dump-3`.

### Checklist
1. [ ] F5, `co_dump` → a longer pause than before (it opens every location and dungeon room); the console ends with "Dump written to …\dump-<date>-<time>" and no line saying a file "was not written".
2. [ ] In that folder (`BepInEx/CraftingOverhaul/`): `meta.txt` says 1.0.32; the five new files are there and not empty: `creature_details.csv`, `creature_attacks.csv`, `creature_spawners.csv`, `weapon_attacks.csv`, `player_animations.csv`.
3. [ ] Send the folder: on GitHub, branch `claude/admiring-faraday-8i6ekw`, Add file → Upload files into `data/game-dump-1.0.32/`, every file except the big `biome_sources.csv`; or attach them in the chat.

### Your feedback
- 2026-12-10: Krogon uploaded the dump (`dump-20261210-165241.zip`): `meta.txt` says 1.0.32 and all five new files are there and filled, so steps 1–3 are done (no file failed). Kept in `data/game-dump-1.0.32/`.
- Note: the phone page steps used ids `dump-1` … `dump-3`, which an October round had already used (its marks "worked" and Pass are on `dump-1` and `dump-2`); the section came off the page on 2026-12-10 once the upload arrived. Later rounds: check an id isn't taken before adding it.


## Round: balance audit and the elite design (2026-12-07)

**Build:** none. A design round: no game code changed, so there is nothing to test in the game and nothing on the phone play-test page this round.
**What to look at instead:** the audit page and the written design.

### Review checklist
1. [x] Open the [audit page](https://claude.ai/artifact/4QwRKaca4V9fUmEHzvJW7F) (rewritten 2026-12-10 for the corrected audit) → the summary shows numbers (not dashes); the creature table, the two dot charts, the re-check table, her inputs, the skills chart and the crit table draw; the selects (biome, show, weapon, tier, rip health, players, creature as) change them.
2. [x] Read [`corruption-design.md` → Elites and champions](../corruption-design.md#elites-and-champions) → it says what you decided (ranks, toughness, packs, modifiers, names, look, loot, where they appear, the tier health step).
3. [x] Skim the drafted names in `Corruption/Data/roaming_elites.csv` and `elite_names.csv` → keep, change or replace any (they are Claude's proposals; the roaming round confirms them).
4. [x] Read the build plan [`plan-elites.md`](../plan-elites.md) → the order and the split of the core round look right.

### Your feedback
- 2026-12-14: Krogon answered the build round's open questions early (decisions 30–39), then approved the review: "Approved. Continue." Steps 1–4 passed. The drafted names stay as they are; the roaming round still confirms the roaming elites (with no health cap since decision 34, it may pick bigger creatures).
