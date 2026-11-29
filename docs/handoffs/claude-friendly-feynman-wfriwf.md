# Handoff: `claude/friendly-feynman-wfriwf`

**Written:** 2026-11-29 by `/handoff`. Started from `master` (`f750993`); 11 commits ahead with this one, 0 behind. No pull request yet.

## Stage

**Merged untested** (PR #108, 2026-11-29), on Krogon's word.

**Coordinator update (2026-11-29):** merged into `master` as **PR #108** on Krogon's word ("Merge this branch into master using a pull request … The testing for this build will be done after the next session builds the three skills we planned"). The branch was level with `master` (no conflicts). The coordinator raised **Orlog to 0.12.0 and CraftingOverhaul to 0.8.0** (on this branch, before the PR), copied decisions 1–27 and the merge into `docs/DECISIONS.md`, kept #41 open, told #44 that Fend and Charged Strike are replaced, and raised the phone page's build checks. The round's 21 solo steps stay on the phone page, to be played with the next round's; no two-player step is added until they pass alone.

## Purpose

C6 continued ([#41](https://github.com/krogon-games/JotunnModStub/issues/41)): the Amazon's Jab and Impale, and a new spear-tab skill in Poison Javelin's place (dropped: too like Plague Javelin).

## Done

Nothing play-tested yet.

## Half-done and known issues

- **Built 2026-11-28, untested:** Jab, Impale and Rán's Hook (detail: `FEATURES.md` → Jab, Impale and Rán's Hook). Tests pass (829), all three plugins build.
- New patches: `CharacterAnimEvent.Speed` (prefix, postfix), `CharacterAnimEvent.CustomFixedUpdate` (postfix, last), `Attack.GetAttackStamina` (postfix), `Attack.DoMeleeAttack` (prefix, postfix, finalizer), `Character.Damage` (prefix, reads only), `Character.RPC_Stagger` (prefix), `Game.Start` (postfix, registers the `Orlog_RansHook` message). None of the group's three mods patches them (read 2026-11-28).
- Claude's choices, open to change: Impale fires once per click; Jab stops when eitr runs out; the dragged creature is held still and stunned wherever the pull ends (a wall too); Impale's flash and haze and the hook's line, spray and swirls show on the thrower's game only. Poison Javelin's points are refunded automatically (removed skill).
- Limits: the pull doesn't steer a creature in mid-air; the hook's reach counts from where you stand when it hits.
- Two players untested: add to `PLAYTEST.md` → Session 2 (2j) at merge (coordinator).
- Found in the game code (1.0.14, decompiled): a player's animation speed is saved on the player's network object and copied to every other game (`ZSyncAnimation.SyncParameters`), so a faster thrust shows for other players with no message of our own. Corruption's Swift already relies on this. `docs/class-design.md` §5 said the opposite; corrected on this branch.

## Decisions

1. **2026-11-28: this round is Jab, then Impale, then a new skill in Poison Javelin's place chosen from Claude's ideas, on this branch** ("Yes, go ahead").
2. **2026-11-28: Jab keeps thrusting while right click is held, paying eitr per thrust** ("Keep jabbing while held"), like Strafe; over 3 thrusts, 5 thrusts, and 3 rising to 5.
3. **2026-11-28: Jab's thrusts play at 2.5× the spear thrust's speed** ("2.5× speed"), over 2× and 1.5×. No source in Diablo 2's data; Krogon's feel.
4. **2026-11-28: each Jab thrust deals 85% of the spear's thrust at skill level 1, 142% at 20, even steps** ("85% → 142%"): Diablo 2's −15% → +42% damage (`amazon_skill_values.csv` `damage_pct`). Over 50% → 100% and Strafe's 25% → 50%.
5. **2026-11-28: each Jab thrust costs 1 eitr at skill level 1, +0.125 per level (1 → 3.375 at 20)** ("1 → 3.4 each"): half of Diablo 2's Jab mana (2 + 0.25 per level, `amazon_skill_values.csv`), paid per thrust. Over Diablo 2's full cost per thrust.
6. **2026-11-28: each Jab thrust costs half the spear thrust's own stamina** ("Half per thrust"; the game's `attack_stamina`: flint 6, bronze 8, ancient bark 10, wolf fang 12, carapace and splitner 16, so 3 → 8 a thrust). Over the full thrust's stamina and none.
7. **2026-11-28: Jab shows a faint, short gold streak along each thrust** (recommended), Gungnir's Throw's gold, so others see it is a skill. A preview picture comes first. Over nothing extra.
8. **2026-11-28: attack-speed bonuses multiply with Jab's 2.5×** (recommended): Corruption's Swift, Skald's and Fenrir (capped at +30% together, `affix_caps.csv`), so up to 3.25×. Over Jab always 2.5×.
9. **2026-11-28: Impale deals 200% of the spear's thrust at skill level 1, 438% at 20, even steps** ("200% → 438%"): half of Diablo 2's +300% → +775% (`amazon_skill_values.csv` `damage_pct`, read as 400% → 875% of the weapon). Over Diablo 2's own and Snipe's 150% → 300%.
10. **2026-11-28: Impale slows the creature it hits by 11% at skill level 1, 63% at 20, for 12 s, bosses included** (recommended; Diablo 2 Resurrected's `slow_pct` and `slow_duration_s`): it moves and attacks slower. Over "not bosses" and no slow.
11. **2026-11-28: Impale has Diablo 2's chance of double wear** ("D2's chance of double wear"): 46% at skill level 1, 25% at 20 (`durability_loss_chance`), of wearing the spear by 2 instead of the game's 1. Over wear worth its damage and no extra wear.
12. **2026-11-28: Impale's thrust plays at 0.6× speed and can't be cancelled** (his own answer: "Plays at 0.6x speed. Heavy deliberate and committed. Cannot cancel animation."), over 0.7× and normal speed. The game already holds a dodge until an attack ends (`Player.Update`: a queued dodge waits for `!InAttack()`).
13. **2026-11-28: nothing interrupts Impale once it starts** ("Unstoppable"): an enemy's hard hit or a broken block still deals its damage but doesn't stagger the player out of the thrust. Over "can still be staggered".
14. **2026-11-28: Impale costs Diablo 2's 3 eitr at every level plus twice the spear thrust's stamina** ("3 eitr + double stamina"; flint 12, bronze 16, ancient bark 20, wolf fang 24, carapace and splitner 32). Over the thrust's own stamina and eitr only.
15. **2026-11-28: Impale's spearhead glows red as it winds up, and the hit bursts with a red flash and the game's heavy hit sound; a slowed creature shows a faint dark-red haze while slowed** (his own answer: "Red glow, burst on hit … Only change the colour to red glow"), Claude's gold version in red. A preview picture comes first.
16. **2026-11-28: attack-speed bonuses multiply with Impale's 0.6× too** (recommended; up to 0.78× with +30%), one rule for every spear skill. Over always 0.6×.
17. **2026-11-28: Rán's Hook takes Poison Javelin's place on the spear tab** (recommended): a ghost javelin on a line drags the creature it hits to the thrower; a boss pulls the thrower to it instead. Over Lunge (a dash thrust) and Returning Javelin (out through a line and back).
18. **2026-11-28: only bosses pull the thrower to them** (recommended; the game harpoon's own rule, `SE_Harpooned.SetAttacker` refuses bosses); every other creature, trolls and lox included, is dragged. Over "bosses and creatures with more health than you" and "nothing pulls you".
19. **2026-11-28: Rán's Hook's hit deals 75% of the throw's damage at skill level 1, 200% at 20, even steps** ("75% → 200%", Lightning Bolt's share). Over 50% → 100% and 100% at every level.
20. **2026-11-28: Rán's Hook reaches 15 m at skill level 1, 50 m at 20, growing with level** (his own answer: "15-50m growing with levels"), over the game harpoon's 30 m, the Abyssal Harpoon's 40 m and 15 → 30 m. Even steps (Claude's assumption, as the other skills' tables).
21. **2026-11-28: Rán's Hook costs 9 eitr, +0.25 per level, plus the throw's stamina** ("9 + 0.25 eitr + throw stamina"; Shackle Shot's cost, 9 → 13.75), no cooldown. Over Poison Javelin's 4 + 0.25 and adding a cooldown.
22. **2026-11-28: Rán's Hook flies the throw's own arc** ("The throw's arc"); its reach (decision 20) only limits how far a hit can still pull. Over straight and fast with no drop.
23. **2026-11-28: the pull is fast, about 20 m a second, and stops about 2 m in front of the thrower** (recommended): walls, trees and rocks stop the creature where it hits them; a boss pulls the thrower to about 2 m in front of it at the same speed. Over 10 m a second and instant. The speed and the 2 m are Claude's proposal (no source in the data).
24. **2026-11-28: a creature pulled in is stunned briefly on arrival** ("Stunned briefly"): Shackle Shot's 0.6 s stun with its swirls (Dota 2's fail stun, decision 13 of the Snipe and Shackle Shot round); bosses are not stunned (Claude's reading of Shackle Shot's "bosses only slowed": a boss isn't pulled, so it gets nothing). Over the game's stagger and nothing.
25. **2026-11-28: Rán's Hook looks sea-green** (recommended): the ghost javelin glows sea-green instead of gold, trailing a thin, wet-looking sea-green line back to the thrower's hand, with a little water spray where it hits and along the drag. A preview picture comes first. Over the gold ghost with a gold line and the game's harpoon rope.
26. **2026-11-28: the preview of the three looks is approved** ("Approved, build it"; `docs/images/spear_skills_preview.png`, drawn by `tools/preview_spear_skills.py`).
27. **2026-11-29: the next spear round's design, made with ChatGPT, is saved as instructions, not built** ("Don't start building all of that just yet, add it to instructions for the next round/session"): Odin's Dance replaces Fend, God's Rebuke replaces Charged Strike, Lightning Fury is built, and Lightning Bolt gets a sky strike; Krogon's full text and Claude's open points are in `docs/class-design.md` §5b. More skill designs are still coming.

## Playtest

`docs/playtests/claude-friendly-feynman-wfriwf.md`: 21 steps (`jab-1` … `jab-5`, `imp-1` … `imp-7`, `hook-1` … `hook-7`, `sp-1`, `sp-2`), also the first section of the phone page. Waiting for Krogon.

## Open questions for Krogon

1. None open; the play-test's verdict step (`sp-2`) asks for anything to change.

## Next steps

1. ~~Pull request into `master`~~ Done (PR #108, untested).
2. Next classes round (new branch from `master`): `docs/class-design.md` §5b (Odin's Dance, God's Rebuke, Lightning Fury, Lightning Bolt's sky strike); ask its open points first. Then play-test this round's 21 steps (phone page) together with it, and fix what fails on that branch.

## Checks

- Build: PASS (`dotnet test CraftingOverhaul.Tests`: 829 passed; Orlog and CraftingOverhaul build, 0 errors). Corruption not changed.
- Version: gameplay changed: version bump needed at merge (Orlog; CraftingOverhaul for Rán's Hook's icon). The branch changed no version.
- Multiplayer sync: PASS, read in code, not tested. No new settings. New message `Orlog_RansHook` registered on `Game.Start` on every game (every player has Orlog); the spear-skill look on the player's own ZDO (`orlog_spear_skill`); status effect `Orlog_Impaled` and the hook ghosts registered through Jötunn when the game's prefabs load; tables sync through the version bump.
- Assets and names: PASS (`RansHook.rgba` and the CSVs embedded by wildcard; Poison Javelin's icon removed; `SledgeIron`, `SpearChitin` in the game dump; no new `$` tokens).
- FEATURES.md: PASS (row, section, changelog).
- In-game: NEEDS KROGON'S PLAYTEST.

## Merge notes

**Merged untested** (PR #108) on Krogon's word; the play-test comes with the next round. **Gameplay changed: version bump needed at merge: Orlog, CraftingOverhaul.** Level with `master` (0 behind); no other remote branch has unmerged commits. Shared docs touched (add-only): `FEATURES.md`, `docs/CURRENT_STATE.md`, `docs/ARCHITECTURE.md`, `docs/GAME_DESIGN.md`, `docs/ROADMAP.md`, `docs/class-design.md` (incl. §5b, the next round's design), `docs/mod-compatibility.md`.
