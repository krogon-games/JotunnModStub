# Handoff: `claude/trusting-tesla-f8nozb`

**Written:** 2026-11-29. Started from `master` (`ec7e8e5`). No pull request yet.

## Stage

Building.

## Purpose

C6 continued ([#41](https://github.com/krogon-games/JotunnModStub/issues/41)): the spear skills Krogon designed (`docs/class-design.md` §5b): Lightning Bolt's sky strike and Lightning Fury, with the Pierce passive. Also play-test last round's Jab, Impale and Rán's Hook (merged untested in PR #108) on this branch and fix what fails.

## Done

Nothing yet.

## Half-done and known issues

Nothing built yet.

## Decisions

1. **2026-11-29: this round builds Lightning Bolt's sky strike and Lightning Fury** ("Sky lightning bolt added to lightning bolt skill and Lightning Fury"), over all four §5b skills and over the sky strike with Odin's Dance. Odin's Dance and God's Rebuke wait for a later round.
2. **2026-11-29: the Pierce passive is built in this round too** ("Yes, this round"), so Lightning Fury's javelin can pass through creatures and burst again, over Pierce in its own round later.
3. **2026-11-29: Lightning Bolt's sky strike hits everything within 4 m** (recommended; Plague Javelin's cloud size), over 3 m (Immolation Arrow's) and 5 m. Diablo 2's Lightning Bolt has no area, so no Diablo 2 source.
4. **2026-11-29: the sky strike deals 25% of the throw's damage at skill level 1, 100% at 20, even steps, as lightning, to every enemy in the area, the one the javelin struck included** ("25% → 100%"; Immolation Arrow's blast share), over 50% → 150% and 75% → 200%. The javelin's own hit stays 75% → 200%, all lightning.
5. **2026-11-29: the sky strike falls wherever the javelin hits, an enemy or the ground** (recommended; like Immolation Arrow's blast), over only on an enemy.
6. **2026-11-29: Lightning Bolt's eitr stays Diablo 2's 6 → 10.75 plus the throw's stamina** (recommended), over raising it.
7. **2026-11-29: the sky strike's look: the ghost javelin is the lightning's conductor** (his own answer: "I like how you described the recommended option, only do not add the ring. Maybe a cloud of static crackling energy as the vfx before the strike. Can use a ghost spear as the conductor for the lightning bolt. Have it stick in the target and glow brighter and brighter until it is struck by lightning"). The ghost javelin sticks where it hits (in the enemy or the ground), a cloud of crackling static gathers round it and it glows brighter for about half a second, then a bolt from the sky strikes it: a bright flash, thunder, scorched ground and blue sparks to each enemy hit. No ground ring. Not limited to vanilla effects ("Does not need to be limited to vanilla effects only"). A preview picture comes first.
8. **2026-11-29: a sky strike shakes the camera a little for players within about 15 m** (recommended; the game's own camera shake), over no shake.
9. **2026-11-29 (replaced by decision 18): Lightning Fury's javelin looks like Lightning Bolt's, thicker and brighter** ("Lightning Bolt's, thicker"): the gold ghost wrapped in lightning, over an all blue-white javelin.
10. **2026-11-29: Lightning Fury's bolts are the game's Dundr staff bolts** (recommended): each one the staff's flying lightning projectile, with the lightning hit flash on every enemy it passes through, over thin jagged streaks.
11. **2026-11-29: each Lightning Fury burst flashes blue-white with a sharp crack of thunder where the javelin hits** (recommended), smaller than the sky strike's, over no extra effect. A preview picture comes first.
12. **2026-11-29: Pierce's chance is Diablo 2's, 23% at skill level 1 to 85% at 20** (recommended; `data/d2-reference/amazon_levels.csv`, `pierce_chance`), rolled again at each enemy, so a shot can pass through several. Over half of it.
13. **2026-11-29: plain hits pierce** (recommended): normal arrows, Multishot, Strafe, Snipe, Forked Lightning, Gungnir's Throw and Lightning Fury. Freezing Arrow, Immolation Arrow, Venom Strike, Shackle Shot, Plague Javelin, Lightning Bolt (and its sky strike) and Rán's Hook stop at the first enemy as now; Wind Lance already passes through everything. Over every shot (a blast again at each enemy) and skill shots only.
14. **2026-11-29: a shot that passes through keeps its full damage** (recommended; Diablo 2's rule), over less each time.
15. **2026-11-29: Lightning Fury's javelin flies straight, with no arc, and looks quite distinct, as in Diablo 2** ("The lightning fury initial throw should not have an arc, but fly straight and be quite distinct like in Diablo 2"; his change to the preview). Replaces the design's "Gungnir's Throw at normal speed and its trajectory".
16. **2026-11-29: Lightning Fury's javelin flies at twice a thrown spear's speed** (recommended; Lightning Bolt's), over a normal throw's and Wind Lance's.
17. **2026-11-29: it flies up to 50 m, then ends with a final burst if it has hit nothing** (recommended; Wind Lance's range and Rán's Hook's reach at level 20), over 30 m.
18. **2026-11-29: in flight it is Diablo 2's blue-white bolt: the javelin becomes a thick, crackling, flickering blue-white bolt of lightning with no gold and a bright straight trail** (recommended). Replaces decision 9 (Lightning Bolt's gold ghost, thicker).
19. **2026-11-29: the redrawn preview is approved** ("Approved, build it"; `docs/images/lightning_skills_preview.png`, drawn by `tools/preview_lightning_skills.py`).

## Playtest

Not written yet. Last round's 21 steps (`docs/playtests/claude-friendly-feynman-wfriwf.md`, the phone page's first section) are play-tested together with this round's.

## Open questions for Krogon

1. The sky strike's numbers and look, Lightning Fury's details, Pierce's numbers (being asked).

## Next steps

1. Ask the open points one skill at a time.
2. Preview pictures, then build.

## Checks

Not run yet.

## Merge notes

Not ready.
