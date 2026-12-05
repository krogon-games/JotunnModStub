# Handoff: `claude/lucid-dijkstra-5b9f7u`

**Written:** 2026-12-05 (during the round, not by `/handoff`). Started from `master` (`8da986a`, which already has `6fcb8cc`). No PR.

## Stage

*Building* (Krogon answered T1–T10 on 2026-12-05, decisions 2-11).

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
2. **2026-12-05 (T1): tap to dash** ("★"): right click and you dash straight away where the camera faces, along the ground; no aiming line.
3. **2026-12-05 (T2): the length grows with level** ("Make length grow with level"), over the recommended fixed 8 m: **6 m at skill level 1 → 12 m at 20**, evenly (the option offered with the question). Speed kept from the prototype (8 m in 0.25 s, 32 m/s), so a longer dash takes longer (Claude's choice, tunable). Enemies within 0.75 m either side of the line, counting their body size, are hit (Wind Lance's gust width, "★").
4. **2026-12-05 (T3): untouchable during the dash itself** ("★"), through the game's own dodge invincibility.
5. **2026-12-05 (T4): what stops it** ("All ★"): creatures and players never, bosses included; ending inside one, you come out just past it, else just short of it; buildings, trees, rocks, ground too steep to walk, swimming-deep water and cliff edges stop it at the last safe spot; ground only (not jumping, falling or swimming).
6. **2026-12-05 (T5): damage** ("All ★"): every enemy passed through is hit once for **110% → 225% of a thrust** (Odin's Dance's numbers), **all lightning**, creatures only (never players, trees or buildings), bosses full damage; no extra effect; the spear wears once per dash.
7. **2026-12-05 (T6): cost and cooldown** ("9 eitr + 1 per level. 10 sec cooldown."), over the recommended 9 flat and no cooldown: **9 eitr + 1 per skill level (9 → 28)**, plus one thrust's stamina ("★" part, not changed), and a **10 s cooldown**.
8. **2026-12-05 (T7): the look** ("All ★"): you vanish for the dash; a blue-white bolt streaks along the line with a crackling trail fading over about half a second; you reappear in a lightning burst (the sky strike's flash) at the far end; the burst is for show only; no camera shake.
9. **2026-12-05 (T8): other players see the same** ("Same. ★"): you vanish, the bolt, trail, burst and sound, drawn by each player's own game.
10. **2026-12-05 (T9): no special rules in rips or against bosses** ("★").
11. **2026-12-05 (T10): Claude draws the icon** ("★ draw it"): a spear inside a zig-zag bolt, in `tools/make_skill_icons.py`; Lightning Strike's icon goes.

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
