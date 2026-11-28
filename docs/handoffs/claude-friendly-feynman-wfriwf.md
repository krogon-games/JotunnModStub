# Handoff: `claude/friendly-feynman-wfriwf`

**Written:** 2026-11-28, during the round. Started from `master` (`f750993`); no pull request yet.

## Stage

Asking Krogon questions.

## Purpose

C6 continued ([#41](https://github.com/krogon-games/JotunnModStub/issues/41)): the Amazon's Jab and Impale, and a new spear-tab skill in Poison Javelin's place (dropped: too like Plague Javelin).

## Done

Nothing play-tested yet.

## Half-done and known issues

- Found in the game code (1.0.14, decompiled): a player's animation speed is saved on the player's network object and copied to every other game (`ZSyncAnimation.SyncParameters`), so a faster thrust shows for other players with no message of our own. Corruption's Swift already relies on this. `docs/class-design.md` §5 said the opposite; corrected on this branch.

## Decisions

1. **2026-11-28: this round is Jab, then Impale, then a new skill in Poison Javelin's place chosen from Claude's ideas, on this branch** ("Yes, go ahead").
2. **2026-11-28: Jab keeps thrusting while right click is held, paying eitr per thrust** ("Keep jabbing while held"), like Strafe; over 3 thrusts, 5 thrusts, and 3 rising to 5.
3. **2026-11-28: Jab's thrusts play at 2.5× the spear thrust's speed** ("2.5× speed"), over 2× and 1.5×. No source in Diablo 2's data; Krogon's feel.
4. **2026-11-28: each Jab thrust deals 85% of the spear's thrust at skill level 1, 142% at 20, even steps** ("85% → 142%"): Diablo 2's −15% → +42% damage (`amazon_skill_values.csv` `damage_pct`). Over 50% → 100% and Strafe's 25% → 50%.

## Playtest

Not written yet (`docs/playtests/claude-friendly-feynman-wfriwf.md`).

## Open questions for Krogon

1. Jab: stamina, eitr per thrust, look, the Abyssal Harpoon.
2. Impale: all of it.
3. Poison Javelin's replacement: Claude's ideas to come.

## Next steps

1. Finish Jab's questions, then Impale's, then the replacement's.
2. Build, test, write the checklist (also on the phone page).

## Checks

Not run yet.

## Merge notes

Not ready: still asking questions.
