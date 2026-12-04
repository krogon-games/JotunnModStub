# Handoff: `claude/trusting-tesla-f8nozb`

**Written:** 2026-11-29. Started from `master` (`ec7e8e5`). No pull request yet.

## Stage

Ready for `/handoff` once the last small change (sky strike shake back, Jab pace 0.6) is confirmed. Before that: fixing feedback: last round's 21 steps passed (2026-11-30) with three changes, made; their re-test and this round's 20 steps are waiting for Krogon.

## Purpose

C6 continued ([#41](https://github.com/krogon-games/JotunnModStub/issues/41)): the spear skills Krogon designed (`docs/class-design.md` §5b): Lightning Bolt's sky strike and Lightning Fury, with the Pierce passive. Also play-test last round's Jab, Impale and Rán's Hook (merged untested in PR #108) on this branch and fix what fails.

## Done

Nothing yet.

## Half-done and known issues

- **Built 2026-11-29, untested:** Lightning Bolt's sky strike, Lightning Fury and Pierce (detail: `FEATURES.md` → Sky strike, Lightning Fury and Pierce). Tests pass (836); Orlog builds.
- New patch: `Projectile.OnHit` prefix (`Priority.First`, can skip repeat hits) and finalizer (`Pierce.PassThrough`). New prefabs `Orlog_FurySpear_*` and `Orlog_FuryBolt` (the Dundr projectile, its own flight off).
- Claude's choices, open to change: the strike's look on every game, its sparks and Fury's flash of light on the thrower's only; a pierced Forked Lightning forks only once; a Fury bolt that misses its target by a hair still hits it; the strike's 0.5 s and 15 m are constants (every game draws the look).
- Not verified in game: the lightning-strike staff's impact effect is found by name (`StaffThunderBlood`), else the Dundr's; the log names what it found.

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
20. **2026-11-30: Jab held loops short pokes around full reach** (his play-test note on `jab-2`: "the animation should start and end as normal but the inbetween when the play is essentially channeling jab - the animation should loop where the spear is extended at its furthest to the target and short back and forth, like poking repeatedly instead of doing the full swing"). Claude's choice, open to change: the pace (and so damage a second) stays that of 2.5× thrusts.
21. **2026-11-30: Impale's red glow covers the whole spear** (`imp-1`: "the red glow is a sphere at the end of the spear. it honestly looks bad. lets change that completely to turning the entire spear to glowing red").
22. **2026-11-30: Rán's Hook's stun is doubled, 0.6 s → 1.2 s** (`hook-3`: "double stun length").
23. **2026-12-03: Lightning Fury's bolts catch more of a pack** (`ls-1`: "needs a wider cone of detection … Needs better detection or wider arc to hit more nearby enemies"). Claude's choice of how, open to change: each bolt strikes everything within 1 m of its line (was 0.35 m); the bolt count stays the design's rank + 1.
24. **2026-12-04: fix Jab's held loop before merging, with one more quick re-test** ("Fix it, one quick re-test", recommended), over merging with the loop as a known issue. His re-tests had all passed ("i think everything is good"), but his log showed the loop ran once in about 40 held thrusts.
25. **2026-12-04: Jab's held pokes about 15% slower** ("looks really good. feels maybe a touch too fast"). Claude's reading of "a touch": 15%; damage per poke unchanged, so damage a second is 15% lower. Open to change.
26. **2026-12-04: no screen shake from our skills** ("the screen shake is really annoying. please remove screen shake"). Reverses decision 8: the sky strike no longer shakes, and every game impact effect our skills play (Jab's hits, Lightning Fury's and Forked Lightning's lightning, the blasts, the strike's thunder) has its camera shake taken off. Vanilla hits (a plain poke, the game's own throw) are unchanged.
27. **2026-12-04: Jab's held-poke pace is 0.6** (phone page `rt6-pace`: "0.6 default", picked in game with `orlog_jabpace` after 0.3, 0.5, 0.55, 0.6 and 0.65): 0.6 of one poke per old 2.5× thrust (animation speed 0.27 while poking). Replaces decision 25's 0.85. Damage per poke unchanged, so damage a second is 40% below the old thrusts'. `orlog_jabpace` stays as a dev command.
28. **2026-12-04: the sky strike shakes the camera again** ("lightning bolt has no screen shake now when bolt lands. it deminishes the feeling of weigh of the skill"): decision 8's shake within 15 m and the lightning-strike staff's own thunder impact (with its shake) are back, for the sky strike only. Every other skill effect stays without shake (decision 26); the shake on any weapon hit, vanilla included, is the game's and stays ("thats fine").
29. **2026-12-04: the sky strike's shake made stronger** ("screenshake is back, but super weak"). Claude's numbers, open to change: strength 1.5 → 2.5 (about a 6° jolt a few metres away, fading over about 2 s), range 15 → 20 m; `orlog_strikeshake` to try others.

## Playtest

`docs/playtests/claude-trusting-tesla-f8nozb.md`: 20 steps (`sky-1` … `sky-6`, `fury-1` … `fury-8`, `prc-1` … `prc-5`, `ls-1`), also the phone page's second section, under last round's 21 (`docs/playtests/claude-friendly-feynman-wfriwf.md`). **2026-11-30:** Krogon played last round's 21 steps on this branch: **all passed**; changes asked on `jab-2`, `imp-1` and `hook-3` (decisions 20-22), made the same day; `sp-2` (verdict) "see other notes". This round's 20 steps not played yet. Re-test steps `rt-jab`, `rt-imp`, `rt-hook` now head the phone page.

**2026-12-03:** this round's 20 steps: all marked passed except the verdict (`ls-1`, a note: Fury's bolts should catch more of a pack); `rt-imp` and `rt-hook` passed; `rt-jab` not marked (the loop didn't seem to work). Notes on F2 (the stats window opens again) and the shake (at the hit, not the strike). All four fixed the same day (decision 23 for Fury); re-test steps `rt2-f2`, `rt2-shake`, `rt2-jab`, `rt2-fury` on the phone page.

## Open questions for Krogon

1. None open; the verdict steps (`ls-1`, `sp-2`) ask for changes.

## Next steps

1. Krogon play-tests both rounds (41 steps) from this branch's DLLs; fix what fails here.
2. Two-player steps for Session 2 at merge (coordinator).
3. Later round: Odin's Dance and God's Rebuke (`docs/class-design.md` §5b). **Planned 2026-11-29 at Krogon's request, nothing decided:** `docs/plan-odins-dance-gods-rebuke.md` (game facts read from the decompiled game, 18 questions with recommended answers, prototypes, build steps) and the preview `docs/images/odins_dance_gods_rebuke_preview.png` (God's Rebuke's look drawn both ways).

## Checks

Not run yet.

## Merge notes

Not ready.
