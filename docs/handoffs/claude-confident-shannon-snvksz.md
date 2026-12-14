# Handoff: `claude/confident-shannon-snvksz`

Written 2026-12-14. Branch: started from `master` (PR #126 merged), no PR.

## Stage

Waiting for Krogon's playtest.

## Purpose

The elite core (#39, ROADMAP R2 + R3) in one round: everything in [`plan-elites.md`](../plan-elites.md), designed in [`corruption-design.md` → Elites and champions](../corruption-design.md#elites-and-champions) by Krogon's decisions 1–39 on `claude/admiring-faraday-8i6ekw`.

## Done

Nothing confirmed in game yet.

## Half-done and known issues

- Everything in `plan-elites.md` is built (not play-tested): ranks, stars and health bar, glow and size, the 18 modifiers, rip waves with the biome's own creatures, tier health, loot, boss summon packs, `co_elite`. 927 tests pass; Corruption builds. Reviewed by an Opus subagent; its fixes are in.
- Claude's choices (Krogon can change them): only creatures that fight (MonsterAI) join rips, as the corrected audit counts them (no deer or hares); unlock keys that aren't a boss's (`jotun_killed`) never count; packs aren't cut to an entry's room; at most one modifier per group (Jailer/Vortex, Brutal/Ruthless); an elite's guaranteed item replaces its gear roll; the borrowed modifiers' code is copied from Orlog, not shared; Plagued's and Molten's reach 15 m (Vortex's), Molten at most one patch a second (4 alive); the glow's light and particle numbers.
- Unknown until the play-test: the modifier line's position under the stars; the glow's strength; whether other players see Shielding's ward.
- Known limits: the clouds' and burning ground's damage comes through the game's poison and burning (poison replaces, never adds, as Orlog's clouds); Vortex has no visual; a creature ranked by `co_elite` after a friend loaded it shows its size and glow there once its health bar shows; Vampiric doesn't count the poison or fire share's damage over time; the guardian boss gets the tier health step (decision 16 says every rip creature).
- Installed outside the repository: `ilspycmd` (dotnet global tool); the group's three mods downloaded to the scratchpad for the compatibility check.

## Decisions

1. **2026-12-14, Process: the round and the branch.** Krogon: "Yes, go (Recommended)": the whole elite core from `plan-elites.md` (#39, R2 + R3) in one round with subagents, on `claude/confident-shannon-snvksz`; the preview picture of the blue and gold glow and the 3- and 4-star health bar first, for his OK before any UI code.
2. **2026-12-14, UI: the look (decision 9's preview).** Shown [`elites_preview.png`](../images/elites_preview.png) (a 2-star, a champion: blue name and glow, 3 stars, 10% larger, its modifier under the stars; an elite: yellow saga name, gold glow, 4 stars, 20% larger, its modifiers under the stars), Krogon: "The previews look fine. Continue if you don't need anything from me." Built as shown.
3. **2026-12-14, Rips: Shielding on bosses.** Asked whether an elite's Shielding ward (20% of each warded creature's max health, every 40 s) also goes on a boss fighting beside it (a corrupted boss's champion pack at the altar, a Guarded rip's guardian), with the note that it could be several thousand points with the tier's health step. Krogon: "Yes, bosses too" (over the recommended "No, never bosses"). Built as written: every creature on its side nearby, bosses included.

## Playtest

Waiting for Krogon's play-test: `el-1` … `el-24` in [`docs/playtests/claude-confident-shannon-snvksz.md`](../playtests/claude-confident-shannon-snvksz.md), on the phone page as "Elite core: champions and elites (solo)"; two-player steps in `PLAYTEST.md` → Session 2 → 2o (`mpe-el-1`, `mpe-el-2`).

## Open questions for Krogon

None.

## Next steps

1. Krogon's play-test (`el-1` … `el-24`); fix what fails, then a final play-test.
2. `/handoff`, then a pull request into `master` (Corruption version bump at merge).
3. Then roaming rare elites (#45), then the Amazon numbers round.

## Checks

Not run yet.

## Merge notes

Not ready.
