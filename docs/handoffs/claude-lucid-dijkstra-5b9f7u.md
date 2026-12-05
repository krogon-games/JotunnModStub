# Handoff: `claude/lucid-dijkstra-5b9f7u`

**Written:** 2026-12-05 (during the round, not by `/handoff`). Started from `master` (`8da986a`, which already has `6fcb8cc`). No PR.

## Stage

*Waiting for Krogon's playtest* (the skill built from decisions 2-11; movement steps `st-*` and skill steps `ts-*`).

## Purpose

C7 part 1 ([#44](https://github.com/krogon-games/JotunnModStub/issues/44)): **Thunderstride**, which replaces Lightning Strike on the Amazon's spear tab: a lightning dash. You become a bolt, streak along a line hitting every enemy you pass through, and come out at the far end (`docs/class-design.md` §5).

## Done

Nothing confirmed in game yet.

## Half-done and known issues

- **Thunderstride built, untested** (`FEATURES.md` → Thunderstride): a tap of the skill button with a spear dashes 6 → 12 m where the camera faces, untouchable, through creatures; stops at walls, steep ground, cliff edges and deep water, never ends inside a creature; every enemy within 0.75 m of the path struck once for 110% → 225% of a thrust as lightning; 9 → 28 eitr, a thrust's stamina, 10 s cooldown; the spear wears once per dash that hits; you vanish into a bolt and reappear in a lightning burst, sent to every player. New icon. Pure path rules in `Orlog/Rules/StridePath.cs` and the table numbers tested (16 tests).
- Claude's choices inside the decisions (to confirm in the play-test): the speed stays 32 m/s, so a 12 m dash takes 0.375 s; the hit band is 0.15–1.65 m above the ground (high flyers aren't struck); the spear wears and the Spears skill rises only when the dash hits something; up to 3 m past the end is looked at to come out past a creature.
- The three new patches (`Humanoid.CustomFixedUpdate`, `Player.IsDodgeInvincible`, `Game.Start`) aren't checked against the group's other mods' code (installing the decompiler was refused in this session).
- Not tested with two players: others seeing the bolt and you vanishing, hits on creatures another player's game runs. For the group evening.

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

Checklist: `docs/playtests/claude-lucid-dijkstra-5b9f7u.md`: the movement prototype (`st-1`…`st-11`) and the skill (`ts-1`…`ts-14`), both on the phone page. No feedback yet.

## Open questions for Krogon

None open; T1–T10 answered (decisions 2-11).

## Next steps

1. Krogon play-tests `st-*` and `ts-*`; fix what he reports.
2. Check the three new patches in the group's mods' code.
3. After his final play-test: `/handoff`, then a PR into `master`; add a two-player step for the group evening (`PLAYTEST.md` → Session 2, 2j).

## Checks

Not run yet (`/handoff` runs them). Build (Orlog, CraftingOverhaul) and `dotnet test` (863 passed) passed in the session (2026-12-05).

## Merge notes

Not ready: the skill isn't built or play-tested. Gameplay changed: version bump needed at merge (Orlog: the skill and tables; CraftingOverhaul: the new icon). Shares `FEATURES.md`, `docs/mod-compatibility.md`, `docs/CURRENT_STATE.md`, `docs/GAME_DESIGN.md`, `docs/class-design.md`, `docs/PLAYTEST.md` and `docs/images/skill_icons_preview.png` with other branches (added to, nothing rewritten).
