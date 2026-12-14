# Handoff: `claude/confident-shannon-snvksz`

Written 2026-12-14. Branch: started from `master` (PR #126 merged), no PR.

## Stage

Building.

## Purpose

The elite core (#39, ROADMAP R2 + R3) in one round: everything in [`plan-elites.md`](../plan-elites.md), designed in [`corruption-design.md` → Elites and champions](../corruption-design.md#elites-and-champions) by Krogon's decisions 1–39 on `claude/admiring-faraday-8i6ekw`.

## Done

Nothing confirmed in game yet.

## Half-done and known issues

- Building.

## Decisions

1. **2026-12-14, Process: the round and the branch.** Krogon: "Yes, go (Recommended)": the whole elite core from `plan-elites.md` (#39, R2 + R3) in one round with subagents, on `claude/confident-shannon-snvksz`; the preview picture of the blue and gold glow and the 3- and 4-star health bar first, for his OK before any UI code.
2. **2026-12-14, UI: the look (decision 9's preview).** Shown [`elites_preview.png`](../images/elites_preview.png) (a 2-star, a champion: blue name and glow, 3 stars, 10% larger, its modifier under the stars; an elite: yellow saga name, gold glow, 4 stars, 20% larger, its modifiers under the stars), Krogon: "The previews look fine. Continue if you don't need anything from me." Built as shown.
3. **2026-12-14, Rips: Shielding on bosses.** Asked whether an elite's Shielding ward (20% of each warded creature's max health, every 40 s) also goes on a boss fighting beside it (a corrupted boss's champion pack at the altar, a Guarded rip's guardian), with the note that it could be several thousand points with the tier's health step. Krogon: "Yes, bosses too" (over the recommended "No, never bosses"). Built as written: every creature on its side nearby, bosses included.

## Playtest

Not yet.

## Open questions for Krogon

None.

## Next steps

1. Pure rules and tables (`EliteTable`, `EliteRules`) with tests.
2. The stamp, health, damage held at 2 stars, the modifiers.
3. Rip waves with the biome's creatures; the look and the health bar; loot; boss summons; `co_elite`.
4. Docs, the play-test checklist and the phone page.

## Checks

Not run yet.

## Merge notes

Not ready.
