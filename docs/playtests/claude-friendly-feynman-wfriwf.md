# Play-tests: `claude/friendly-feynman-wfriwf`

## Round: Jab, Impale and Rán's Hook (2026-11-28)

**Merged untested into `master` (PR #108, 2026-11-29), on Krogon's word:** play this round together with the next round's skills (Odin's Dance, God's Rebuke, Lightning Fury), building from that round's branch.
**Build:** the three DLLs from the next round's branch (or `master`). The log should read `Orlog 0.12.0 loaded (build: <branch> <commit>)` (or higher), and early on `Orlog: made the ghost javelins for N more spear throws` (N is now about a quarter bigger: each spear gets a fourth ghost, the sea-green hook).
**Setup:** single player, a test world, the group's mods loaded. F5, `devcommands`. `orlog_class Amazon` if the character has no class, then `orlog_level 70` (eitr, and points for three skills at rank 20), `orlog_respec` if your points are spent. `spawn SpearBronze`, equip it. `spawn TrainingDummy` about 3 m in front of you.

**What's new:**
- **Jab:** hold right click to keep thrusting, 2.5× faster than a normal thrust. Each thrust deals 85% of a normal thrust's damage (142% at level 20), costs 1 eitr (3.4 at 20) and half a thrust's stamina. A faint gold streak follows the spear's tip.
- **Impale:** one slow, heavy thrust per click (0.6× speed) that nothing can stagger you out of. 200% of a thrust's damage (437.5% at 20); 3 eitr and twice a thrust's stamina. The creature it hits is slowed 11% (63% at 20) for 12 s, with a dark-red haze; 46% chance (25% at 20) to wear the spear twice as much. Red glow on the wind-up, red flash and a heavy thud on the hit.
- **Rán's Hook** (in Poison Javelin's place): a sea-green ghost spear on a line. 75% of the throw's damage (200% at 20). A creature it hits within 15 m (50 m at 20) is dragged to about 2 m in front of you, then stunned for 0.6 s. A boss pulls you to it instead. 9 eitr plus the throw's stamina.

If something looks wrong, tell me what you saw and send `BepInEx/LogOutput.log`: each skill writes a line with its numbers ("Jab thrust (rank 1): 85% of the thrust's damage …", "Impale (rank 1) slowed Boar by 11% for 12 s", "Rán's Hook (rank 1) caught Boar 9.3 m away …").

**My own choices, open to change:** Impale fires once per click (holding doesn't repeat it); Jab stops when eitr runs out (no plain thrusts); the pulled creature is held still while it's dragged, and stunned wherever the pull ends (also against a wall); Impale's flash and haze and the hook's line, spray and swirls show on your game only (others see the gold streak, the red glow, the sea-green ghost and the creature moving).

**Phone page:** the same steps are the first section of the [Corruption Play-test Log](https://claude.ai/artifact/PyN39Y8QGCDPVJA8mrxjht), "This round: Jab, Impale and Rán's Hook (#41)" (step ids `jab-1` … `jab-5`, `imp-1` … `imp-7`, `hook-1` … `hook-7`, `sp-1` … `sp-2`).

### Checklist

**Jab**

1. [ ] (`jab-1`) Press `K`, open the javelin tab → the card where Poison Javelin was is now **Rán's Hook** with a sea-green spear icon; nine cards still. Click **Jab** → "Hold to keep thrusting at 2.5× the spear's speed: each thrust deals 85% … costs 1 eitr and 50% of the thrust's stamina". Learn a rank (`orlog_skill Jab 1` works too), drag it to F1, close, press F1.
2. [ ] (`jab-2`) Hold right click at the dummy → **thrust after thrust, clearly faster** than a left-click poke (about two and a half times), with a **faint, short gold streak** off the spear's tip each time. Let go → it stops.
3. [ ] (`jab-3`) Damage: poke the dummy with left click and note the number. A Jab thrust → about **85%** of it. Then `orlog_skill Jab 19` (rank 20) → about **142%** (a bit more than the poke).
4. [ ] (`jab-4`) Costs: each thrust takes a little eitr (about 1 at rank 1, 3.4 at rank 20) and about **half** a poke's stamina. Keep holding until eitr is empty → the thrusting **stops** and "Not enough eitr" shows.
5. [ ] (`jab-5`) Abyssal Harpoon: `spawn SpearChitin`, equip it, right click with Jab on the skill button → "Needs a spear that thrusts", nothing happens. Back to the bronze spear.

**Impale**

6. [ ] (`imp-1`) Click **Impale** → "One heavy thrust at 0.6× speed that nothing interrupts: 200% of the thrust's damage, and the creature hit is slowed by 11% for 12 s …". Learn a rank, drag it to F2, press F2.
7. [ ] (`imp-2`) Right click once at the dummy → **one slow, heavy thrust**; the spear's tip **glows red** while you wind up. The hit **flashes red** with a **heavy thud**. Holding right click doesn't make a second one.
8. [ ] (`imp-3`) Damage: about **twice** the left-click poke's number. Stamina drops about **twice** a poke's; eitr by 3. `orlog_skill Impale 19` → about **4.4×** the poke.
9. [ ] (`imp-4`) Slow: `spawn Boar` some metres away, let it come, Impale it → it **walks noticeably slower** for about 12 s, with a **faint dark-red haze** around it. At rank 20 it crawls (63%).
10. [ ] (`imp-5`) Unstoppable: `spawn Troll`, `heal` if needed, and Impale while it swings at you → you **take the damage but don't stumble**; the thrust lands. (A normal poke in the same spot gets you staggered by a troll's hit.)
11. [ ] (`imp-6`) Wear: hover the spear in the inventory and note its durability. Impale the dummy 10 times → durability drops by **about 14–15** instead of 10 (the log says "Impale wore the spear twice" for each extra).
12. [ ] (`imp-7`) A slowed boar's **attacks** also come slower than an unslowed boar's (watch its charge).

**Rán's Hook**

13. [ ] (`hook-1`) Click **Rán's Hook** → "Throws a sea-green ghost spear on a line for 75% of the throw's damage: a creature it hits within 15 m is dragged to about 2 m in front of you and stunned for 0.6 s; a boss pulls you to it instead". Learn a rank, drag it to F3, press F3.
14. [ ] (`hook-2`) Right click at the dummy → a **see-through sea-green** spear flies on the throw's arc with a **thin sea-green line** back to your hand, and a little **water spray** where it hits. Damage about **three quarters** of Gungnir's Throw's. Your spear stays in your hand.
15. [ ] (`hook-3`) `spawn Boar` about 10 m away. Hook it → it is **dragged straight to you** (fast, under a second), **water spraying** along the way, and stops **about 2 m in front of you**, with **stun swirls** above its head for a moment. It can't run off while being dragged.
16. [ ] (`hook-4`) Reach: at rank 1, hook a boar more than 15 m away → it is hit but **not pulled** (the log says "past its 15 m reach"). `orlog_skill RansHook 19` (rank 20) → a boar 25–30 m away comes in.
17. [ ] (`hook-5`) Something in the way: stand so a tree or rock is between you and a boar, but the hook can still reach it over the top → the boar is dragged until it **hits the tree** and stops there (stunned there).
18. [ ] (`hook-6`) Bigger creatures: `spawn Troll` some way off and hook it → the troll is dragged to you too (only bosses aren't). Then `spawn Eikthyr` (or go to a boss) and hook it → **you fly to Eikthyr** instead, stopping about 2 m from him; no swirls.
19. [ ] (`hook-7`) Abyssal Harpoon: Rán's Hook on its slot, right click → a sea-green ghost harpoon that drags the boar in (its own left-click throw is unchanged).

**Checks**

20. [ ] (`sp-1`) The skill icons: Rán's Hook's card and its slot show the sea-green spear icon; Jab and Impale have theirs.
21. [ ] (`sp-2`) Your verdict: how Jab, Impale and Rán's Hook feel, and their looks. Anything to change?
