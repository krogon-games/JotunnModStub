# Handoff: `claude/lucid-dijkstra-5b9f7u`

**Written:** 2026-12-05 (during the round, not by `/handoff`). Started from `master` (`8da986a`, which already has `6fcb8cc`). No PR.

## Stage

*Asking Krogon questions* (design questions T1–T10 sent 2026-12-05), with the movement prototype built while he thinks.

## Purpose

C7 part 1 ([#44](https://github.com/krogon-games/JotunnModStub/issues/44)): **Thunderstride**, which replaces Lightning Strike on the Amazon's spear tab: a lightning dash. You become a bolt, streak along a line hitting every enemy you pass through, and come out at the far end (`docs/class-design.md` §5).

## Done

Nothing confirmed in game yet.

## Half-done and known issues

- **Movement prototype built, untested** (`orlog_stride`, `FEATURES.md` → Thunderstride): it dashes along the ground through creatures and players, stops before solid things, steep slopes, cliff edges, no ground and deep water, and never ends inside a creature. Pure rules in `Orlog/Rules/StridePath.cs`, 13 tests. Its numbers are the recommended answers to T2 (8 m in 0.25 s, 0.75 m either side), not decisions.
- The new patch (`Humanoid.CustomFixedUpdate` postfix) isn't checked against the group's other mods' code (installing the decompiler was refused in this session).
- Not built yet: the skill on the skill button, damage, cost, untouchability, the look, icon. They wait for the answers.

## Decisions

1. **2026-12-05 (before the round, in the round's brief):** Thunderstride is a lightning dash: you become a bolt, streak along a line hitting every enemy you pass through, and come out at the far end; it should change how a fight plays, like Odin's Dance. Built on `claude/lucid-dijkstra-5b9f7u`.

## Playtest

Checklist: `docs/playtests/claude-lucid-dijkstra-5b9f7u.md` (`st-1`…`st-11`, the movement prototype).

## Open questions for Krogon

The design questions T1–T10 sent 2026-12-05, with recommended answers (★): T1 tap or hold to aim (★ tap, the camera's direction); T2 length and speed (★ 8 m in 0.25 s, hits 0.75 m either side); T3 untouchable during the dash (★ yes, the game's dodge rule); T4 what stops it (★ creatures never, bosses included; buildings, trees, rocks, steep ground, deep water and cliff edges do; ground only); T5 damage (★ 110% → 225% of a thrust per enemy, all lightning, creatures only, no extra effect, spear wears once per dash); T6 cost (★ 9 eitr, D2's Lightning Strike, plus a thrust's stamina, no cooldown); T7 look (★ you vanish, a blue-white bolt and crackling trail, a lightning burst on arrival, for show only, no camera shake); T8 others see the same (★); T9 no special rules in rips or against bosses (★); T10 icon drawn by Claude (★).

## Next steps

1. Record Krogon's answers to T1–T10 as decisions.
2. Krogon play-tests the movement prototype (`st-1`…`st-11`).
3. Build the skill on the skill button: aim, cost, damage along the line, untouchability.
4. The look (bolt, trail, arrival burst, others' view) and the icon.
5. Check the new patch in the group's mods' code.

## Checks

Not run yet (`/handoff` runs them). Build and `dotnet test` passed in the session (2026-12-05).

## Merge notes

Not ready: the skill isn't built or play-tested. Gameplay changed: version bump needed at merge (Orlog). Shares `FEATURES.md` and `docs/mod-compatibility.md` with other branches (added to, nothing rewritten).
