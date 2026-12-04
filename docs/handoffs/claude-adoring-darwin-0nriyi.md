# Handoff: `claude/adoring-darwin-0nriyi`

**Written:** 2026-12-04 (started). Started from `master` (`98c78c3`). No pull request yet.

## Stage

Asking Krogon questions.

## Purpose

C6 continued ([#41](https://github.com/krogon-games/JotunnModStub/issues/41)): **Odin's Dance** (replaces Fend) and **God's Rebuke** (replaces Charged Strike), Krogon's design in `docs/class-design.md` §5b, from the plan `docs/plan-odins-dance-gods-rebuke.md`.

## Done

Nothing yet.

## Half-done and known issues

- Nothing built yet.

## Decisions

1. **2026-12-04: this round builds Odin's Dance and God's Rebuke, Odin's Dance first, on `claude/adoring-darwin-0nriyi`** ("Yes"; plan B1). God's Rebuke may still move to its own round if its prototype fails or the round gets long.
2. **2026-12-04: Odin's Dance wears the spear once per spin** (plan D1: "Once per spin", the game's own rule), over the recommended once per enemy hit. Changes the design's "Normal durability wear per enemy hit".
3. **2026-12-04: holding right click keeps Odin's Dance spinning** (plan D2: "Repeat while held", like Jab), over the recommended one spin per click. Each spin pays its own eitr and stamina.
4. **2026-12-04: attack-speed bonuses (Swift, Skald's, Fenrir) multiply with the spin's 1.1×** (plan D3: "Yes", recommended).
5. **2026-12-04: Odin's Dance hits creatures only** (plan D4: "Creatures only", recommended): trees, rocks and buildings round you are untouched, over everything like the atgeir.
6. **2026-12-04: Odin's Dance's look is the amber-and-red streak only, no ground ring** (plan D5: "Streak only"), over the recommended short thin ring. Changes the design's "a brief glowing ground ring at the sweep's edge".
7. **2026-12-04: if the atgeir spin doesn't play with a spear in hand, Claude picks the closest other vanilla animation** (plan D6: "You pick for me"), over a test command for Krogon to choose.
8. **2026-12-04: God's Rebuke's look is B, a golden glow on the shield you hold** (plan R1: "B: gold glow", recommended), brightening as the bash charges, over A, a spectral shield copy.
9. **2026-12-04: during the stance, guarded hits fill the stagger bar as much as an unguarded hit would (before the 50% and armour), and the bar doesn't empty during the stance** (plan R2: "Full fill, no emptying", recommended), over only "no emptying" and the game's own rule.
10. **2026-12-04: the bash's charge counts the half cut off, before armour** (plan R3: "The half cut off", recommended); full charge at 35% of max health, over what armour would have let through.
11. **2026-12-04: no dodging during the stance** (plan R4: "No dodging"), over the recommended "dodging ends the stance early".

## Playtest

Not written yet: `docs/playtests/claude-adoring-darwin-0nriyi.md`.

## Open questions for Krogon

1. The rest of the plan's questions (R5–R10, B2).

## Next steps

1. Finish the questions.
2. Prototypes: `orlog_anim`, the atgeir spin with a spear, walking through creatures, logging the missing numbers.
3. Build Odin's Dance, then God's Rebuke.

## Checks

Not run yet.

## Merge notes

Not ready: nothing built.
