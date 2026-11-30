# Play-tests: `claude/trusting-tesla-f8nozb`

## Round: Lightning Bolt's sky strike, Lightning Fury and Pierce (2026-11-29)

**Play this together with last round's 21 steps** (Jab, Impale and Rán's Hook, merged untested in PR #108): `docs/playtests/claude-friendly-feynman-wfriwf.md`, the phone page's first section. Both rounds are tested on this branch's DLLs, and whatever fails in either is fixed here.

**Build:** the three DLLs from this branch. The log should read `Orlog 0.12.0 loaded (build: claude/trusting-tesla-f8nozb <commit>)`, and early on `Orlog: Lightning Fury's bolts copy …` (the Dundr staff's projectile) and `Orlog: made the ghost javelins for N more spear throws` (N about a fifth bigger than before: each spear gets a fifth ghost, Lightning Fury's).
**Setup:** single player, a test world, the group's mods loaded. F5, `devcommands`. `orlog_class Amazon` if the character has no class, then `orlog_level 70` (eitr, and points for three skills at rank 20), `orlog_respec` if your points are spent. `spawn SpearBronze`, equip it. `spawn TrainingDummy` about 10 m in front of you.

**What's new:**
- **Lightning Bolt's sky strike:** wherever the lightning javelin hits (an enemy or the ground), it sticks, static crackles round it and it glows brighter for half a second, then a bolt from the sky strikes it: a flash, thunder, a dark scorch on the ground, sparks to each enemy hit, and your camera shakes if you're within about 15 m. Every enemy within 4 m (the one the javelin hit included) takes 25% of the throw's damage as lightning (100% at rank 20). The javelin's own hit is unchanged (75% → 200%). Eitr unchanged.
- **Lightning Fury:** a thick, crackling blue-white lightning javelin (no gold) flies **straight**, no drop, twice as fast as a throw, up to 50 m. The enemy it hits takes 100% of the throw's damage. Every impact (an enemy, the ground, a wall, or the end of its 50 m) flashes with a crack and sends one Dundr lightning bolt at each enemy within 9 m, closest first: 2 bolts at rank 1, 6 at 5, 11 at 10, 21 at 20. Each bolt flies straight 9 m **through** creatures (hitting each once) and stops at the ground or a wall, dealing 25% of the throw's damage as lightning (60% at rank 20). Eitr 10 (19.5 at rank 20) plus the throw's stamina.
- **Pierce** (Passive tab): a chance for an arrow or javelin to pass through the enemy it hits and fly on, at full damage: 23% at rank 1, 85% at 20, rolled again at each enemy. Works for normal arrows, Multishot, Strafe, Snipe, Forked Lightning, Gungnir's Throw and Lightning Fury. Freezing, Immolation, Venom Strike, Shackle Shot, Plague Javelin, Lightning Bolt and Rán's Hook stop at the first enemy as before. `orlog_passive pierce 100` makes every shot pierce until you quit (`orlog_passive off` to stop).

If something looks wrong, tell me what you saw and send `BepInEx/LogOutput.log`: each skill writes a line with its numbers ("Lightning Bolt's sky strike (rank 1): 25% of the throw … on 3 enemies within 4 m", "Lightning Fury burst (rank 1) on …: 2 bolt(s)", "Pierce: … passes through …").

**My own choices, open to change:** the strike's bolt, flash, scorch and shake are drawn on every player's game; the sparks to each enemy and Fury's burst flash of light only on yours (the game's own lightning impacts show for everyone). A Forked Lightning arrow that pierces forks only at its first enemy. The javelin's own hit and the strike are separate: the enemy it struck takes both. A Lightning Fury bolt that misses its target by a hair still hits it when it reaches it.

**Phone page:** the same steps are the second section of the [Corruption Play-test Log](https://claude.ai/artifact/PyN39Y8QGCDPVJA8mrxjht), "This round: sky strike, Lightning Fury and Pierce (#41)" (step ids `sky-1` … `sky-6`, `fury-1` … `fury-8`, `prc-1` … `prc-5`, `ls-1`), under last round's steps.

### Checklist

**Lightning Bolt's sky strike**

1. [ ] (`sky-1`) Press `K`, javelin tab, click **Lightning Bolt** → the text now ends "… Where it sticks, a bolt from the sky strikes it 0.5 s later: 25% of the throw's damage as lightning to every enemy within 4 m". Learn a rank (`orlog_skill LightningBolt 1`), drag it to F1, press F1.
2. [ ] (`sky-2`) Right click at the dummy → the gold lightning javelin **sticks in it**, **static crackles** round it and it **glows brighter and brighter** for about half a second, then a **bolt from the sky** hits it: a big **flash**, **thunder**, a **dark scorch** on the ground, and your **camera shakes** a little.
3. [ ] (`sky-3`) Damage: the dummy shows two numbers: the javelin's hit (as before) and then the strike's, about **a third** of the javelin's at rank 1 (25% against 75%). `orlog_skill LightningBolt 19` (rank 20) → the strike's number is **half** the javelin's (100% against 200%).
4. [ ] (`sky-4`) Area: `spawn TrainingDummy` two more, each about 2–3 m from the first. Hit the middle one → **all three** take the strike's damage, with **sparks** running to each. A dummy 6 m away takes nothing.
5. [ ] (`sky-5`) Miss on purpose, into the ground a metre from a dummy → the javelin sticks in the ground and the strike still falls there and **hits the dummy**.
6. [ ] (`sky-6`) Shake range: throw at something about 30 m away → the strike falls but **your camera doesn't shake**; at 10 m it does.

**Lightning Fury**

7. [ ] (`fury-1`) Click **Lightning Fury** (no longer "Coming later") → "Throws a blue-white lightning javelin straight ahead at 2× a thrown spear's speed, up to 50 m: 100% of the throw's damage … up to 2 enemies within 9 m …". Learn a rank, drag it to F2, press F2.
8. [ ] (`fury-2`) Right click → a **thick, crackling blue-white** javelin (no gold) flies **dead straight**, no drop, clearly **faster** than Gungnir's Throw, with a bright trail. Your spear stays in your hand.
9. [ ] (`fury-3`) Lone target: throw at one dummy → it takes the javelin's hit (about **Gungnir's Throw's** number), a **flash and crack**, and **one Dundr bolt** flies into it for about **a quarter** of that.
10. [ ] (`fury-4`) Pack: put 5 dummies close together (within a few metres), `orlog_skill LightningFury 4` (rank 5: 6 bolts). Throw at the front one → **a spray of bolts**, one at each dummy, all at once. Visibly more than at the lone dummy.
11. [ ] (`fury-5`) Through creatures: line two dummies up behind each other as seen from the burst. The bolt aimed at the far one passes **through** the near one and hits **both** (the near one shows an extra number).
12. [ ] (`fury-6`) Wall: throw into a wall or rock beside the pack → it bursts **on the wall** and the bolts still reach the dummies within 9 m. A bolt doesn't go through the wall.
13. [ ] (`fury-7`) Range: throw at nothing, level, over open ground → it flies about **50 m** and ends with a **final burst** in the air (a flash; bolts only if enemies are within 9 m).
14. [ ] (`fury-8`) Costs: about 10 eitr at rank 1 (19.5 at 20) and a throw's stamina. With too little eitr: "Not enough eitr" and a plain Gungnir's Throw instead.

**Pierce**

15. [ ] (`prc-1`) Passive tab, click **Pierce** (no longer "Coming later") → "23% chance for an arrow or javelin to pass through an enemy and fly on to the next". Learn a rank.
16. [ ] (`prc-2`) `orlog_passive pierce 100`. Line up three dummies one behind the other. Shoot a normal arrow along the line → it passes through **all three**, **full damage** each (same number on each), "Pierce" shows top-left.
17. [ ] (`prc-3`) Gungnir's Throw along the line → the gold ghost passes through all three too. Then **Lightning Fury** along the line, with a wall behind → **a burst at each dummy and one at the wall** (four bursts).
18. [ ] (`prc-4`) Stoppers: Freezing Arrow, Lightning Bolt and Rán's Hook along the line → each **stops at the first dummy** as before.
19. [ ] (`prc-5`) `orlog_passive off`. With Pierce at rank 1, shoot 10 normal arrows along the line → **about 2 of them** pass the first dummy (23%). `orlog_skill Pierce 19` → most of them do (85%).

**Verdict**

20. [ ] (`ls-1`) Your verdict: how the sky strike, Lightning Fury and Pierce feel and look. Anything to change?

## Last round's steps, played on this branch (2026-11-30)

Jab, Impale and Rán's Hook (`docs/playtests/claude-friendly-feynman-wfriwf.md`, merged untested in PR #108), played by Krogon on this branch's DLLs.

### Your feedback (2026-11-30)
- `jab-1`, `jab-3` … `jab-5`, `imp-2` … `imp-7`, `hook-1`, `hook-2`, `hook-4` … `hook-7`, `sp-1`: passed.
- `jab-2`: passed. "This does pass, HOWEVER - the animation loop feels bad. Jab plays out and loops the entire thrust animation from start to finish. And because its going so fast it make the character look super unnatural. The animation should start and end as normal but the inbetween when the play is essentially channeling jab - the animation should loop where the spear is extended at its furthest to the target and short back and forth, like poking repeatedly instead of doing the full swing."
- `imp-1`: passed. "the red glow is a sphere at the end of the spear. it honestly looks bad. lets change that completely to turning the entire spear to glowing red"
- `hook-3`: passed. "double stun length"
- `sp-2` (verdict): failed, "see other notes".

### What changed after the feedback
- `jab-2`: held Jab now loops the stretch around full reach (short pokes); the thrust starts and ends as normal. Same pace and damage a second as before (one poke per old thrust). Re-test: `rt-jab`.
- `imp-1`: the whole spear glows red (a see-through red copy of its model over it, and a red light along it); the sphere is gone. Re-test: `rt-imp`.
- `hook-3`: the stun is 1.2 s (was 0.6 s). Re-test: `rt-hook`.

### Re-test checklist
1. [ ] (`rt-jab`) Jab on F1, hold right click at the dummy: the first thrust goes out as normal, then the spear **pokes back and forth around full reach** (short pokes, not the whole swing), a damage number on each poke, eitr dropping a little each poke. Let go: the spear comes back as a normal thrust ends. Do the pokes look natural, and is their pace right (they're as frequent as the old thrusts; faster is possible)? A friend watching (later, Session 2) should see the same pokes.
2. [ ] (`rt-imp`) Impale: during the slow wind-up the **whole spear** glows red, brightening, and fades after the hit; no red ball at the tip.
3. [ ] (`rt-hook`) Rán's Hook a boar: after the drag it stays stunned (swirls) for about **1.2 s**, twice as long as before.
