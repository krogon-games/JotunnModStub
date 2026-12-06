# Play-tests: `claude/great-newton-ikhpot` (Valkyrie)

## Round: Valkyrie (2026-12-06)

Built from your answers (decisions 1-15): F1-F5 and F7 as recommended, eitr 10 + 1 per level (F6).

Part 3 (`ss-*`) is Sharpshooter, which replaces Decoy (decision 16). Part 1 (`vk-p*`) is the prototype: whether a copy of the player body works as a creature at all. If any `vk-p` step fails badly, stop there and tell me, because the rest depends on it.

**Build:** the build stamp from the log (`Orlog 0.15.0 loaded (build: claude/great-newton-ikhpot …)`). Use Corruption and CraftingOverhaul from the same build: Corruption for her affixes, CraftingOverhaul for the new icon.

**Setup:**
- Single player, `devcommands`, `orlog_class Amazon`, `orlog_level 30`, `orlog_skill Valkyrie 1`.
- Put Valkyrie on a slot. She casts from the slot key.
- Spawn the weapons: `spawn SpearBronze`, `spawn BowFineWood`, `spawn ArrowFire 20`, `spawn CrossbowArbalest`, `spawn BoltIron 20`.
- `god` off unless a step says otherwise.
- Eitr: 10 at skill level 1, 29 at level 20 (your answer to F6).
- `orlog_valkyrie` brings her out for free (no eitr, no cooldown), and `orlog_valkyrie 20` at skill level 20.
- `orlog_valkyrie info` prints her health, weapon, ammo and target in the console (F5).
- `orlog_valkyrie dismiss` sends her away, and `orlog_valkyrie ready` clears the cooldown.

### Part 1: the prototype (a player body as a creature)
1. [x] `vk-p1` Spear in hand, `orlog_valkyrie` → she appears 2 m in front of you in a pillar of gold light, with a sound. She is a woman with a long braid, wearing the horned Drake Helmet and bronze plate, pale gold with a soft glow and a small light. She holds a copy of your spear. Nothing in the log turns red (F5 console or `LogOutput.log`; send me any red lines).
2. [x] `vk-p2` Walk, run, jump down a ledge and swim a little → she follows like a tame and keeps up. Her legs walk and run properly, with no sliding or T-pose, and she never wanders off.
3. [x] `vk-p3` Hover over her → "*YourName*'s Valkyrie" and her health bar. Hit her with your spear → she takes no damage.
4. [x] `vk-p4` `spawn Greydwarf 3` nearby → she runs at them and thrusts with the spear's own attack. They fight her back and drop their loot when they die.
5. [x] `vk-p5` Log out to the menu and back in → she is gone, with no copy left behind in the world.

### Part 2: the skill
6. [x] `vk-1` The skills panel: Valkyrie (Passive and Magic tab) has the new icon, a white horned helmet on dark brown. Its text matches what she does. Decoy still says "Coming later".
7. [x] `vk-2` Cast her from the slot key → you raise your hand with the Forsaken-power motion. Your Forsaken power does **not** start. Eitr drops by 10 at skill level 1 (29 at level 20).
8. [x] `vk-3` The slot shows a 60 s cooldown, and pressing the key during it says how long is left. Log out and back in during the cooldown → it is still running.
9. [x] `vk-4` Weapon choice:
   - Hold a sword, axe or nothing → she takes your strongest spear, bow or crossbow from your bag.
   - Hold the bow → she gets the bow.
   - Empty your bag of all three → the cast is refused with "Valkyrie needs a bow, crossbow or spear", and no eitr is used.
10. [x] `vk-5` Bow:
    - `spawn TrainingDummy` 15 m away → she draws to full and shoots fire arrows (copies of yours) on an arc that hits the dummy.
    - Your own arrow count doesn't go down.
    - With no arrows in your bag she shoots wood arrows.
11. [x] `vk-6` Crossbow → she fires a bolt, then plays the reload animation before the next one.
12. [x] `vk-7` Damage, on the dummy:
    - Hit it once with the spear yourself, then let her hit it → her hits are about 60% of yours.
    - `orlog_valkyrie 20` → her hits are about 150% of yours.
13. [x] `vk-8` Health: `orlog_valkyrie info` shows the same max health as yours at level 1, and 4× yours at level 20 (`orlog_valkyrie 20`). Let something hurt her, then wait → she doesn't heal.
14. [x] `vk-9` Taunt:
    - With `spawn Greydwarf 5` around you, she lets out a red burst of light: a red ring racing outwards, red sparks and a shout.
    - Creatures within about 16 m turn on her for 3 s.
    - It's ready again 15 s later, and she uses it when something is on you, three or more are near her, or a boss is (decision 17).
15. [x] `vk-10` Who she fights:
    - `spawn Deer` and `spawn Neck` near you → she ignores the deer and fights the neck.
    - She never hits you, your tames or buildings. Test buildings by letting a greydwarf stand next to a wall while she fights it.
    - Alert creatures farther than 20 m from you are left alone.
16. [x] `vk-11` A boss (`spawn Eikthyr`, `god` on) → her taunt turns him onto her, and she fights him.
17. [x] `vk-12` Coming back (changed by `ai-*` below): row away on a boat, or go through a portal → within about 8 s she vanishes in a gold flash and reappears beside you with the health she had.
18. [x] `vk-13` Dying:
    - Let her die (`spawn Troll` with `god` on) → a gold flash, no body, no drops.
    - The next cast brings her back at full health.
    - When you die, she leaves.
19. [x] `vk-14` Replacing her: cast again while she is out → the old one vanishes and a fresh one appears.
20. [x] `vk-15` Your passives, with `orlog_passive crit 100` then `orlog_passive dodge 100` → her hits show the critical-hit effect, and hits on her float "Dodge" or "Evade". `orlog_passive off` afterwards.
21. [x] `vk-16` Affixes:
    - With the spear in hand: `co_affix fire_damage_prefix`, then `co_affix life_steal`.
    - Cast her → her hits carry the fire (orange numbers), and life steal heals **her**, not you. Check it with `orlog_valkyrie info` after she takes a few hits.
22. [x] `vk-17` Rips: in a rip, corrupted creatures attack her too, and her kills give you XP and loot.

### Part 2b: her behaviour (after your feedback, decision 17)
Setup: a spear, `orlog_valkyrie`, open ground in the Meadows. `orlog_valkyrie info` shows her target.
20b. [x] `ai-1` Stand still with nothing around → she wanders within about 8 m of you: walks to a spot, waits a few seconds, walks to another. She never wanders off.
20c. [x] `ai-2` Walk away slowly → she keeps roaming until you're about 12 m from her, then follows (running when far), and settles near you once you stop.
20d. [x] `ai-3` Keep walking or running → she stays with you; when you stop, after a couple of seconds she starts roaming again.
20e. [x] `ai-4` `spawn Greydwarf 4` about 15 m away and let one hit you (`god` off, or on and watch) → she goes for the one hitting **you** first, even if another is nearer to her. If her taunt is ready, the red burst comes at once and the greydwarfs turn on her.
20f. [x] `ai-5` Lone creature already on her → no taunt (it's saved); three or more near her, or a boss → taunt.
20g. [x] `ai-6` Deer or boars grazing 15 m away that haven't noticed you → she leaves them alone. One wandering within 8 m of you → she attacks it.
20h. [x] `ai-7` Leash: lead her into a fight, then run straight away from her → once you're 40 m from her she drops the fight and runs after you. She doesn't chase a fleeing creature past 40 m from you.
20i. [x] `ai-8` Stuck: go up somewhere she can't follow, or row away on a boat → she tries for about 8 s, then reappears beside you in a gold flash.
20j. [x] `ai-9` Spear vs. something she can't reach (`spawn Deathsquito`, or a creature on a rock ledge) → she tries, then gives up on it for about 10 s and goes back to you or another target. She doesn't stand under it forever.
20k. [x] `ai-10` Bow: let a greydwarf run at her → she backs off a few steps, then shoots again.

### Part 3: Sharpshooter (replaces Decoy)
Setup: `orlog_skill Sharpshooter 1`, a bow and arrows, `spawn TrainingDummy`. Leave Critical Strike at 0 points for the first steps (`orlog_respec` then only Sharpshooter), and turn `orlog_passive` off.
23. [x] `ss-1` The skills panel: Sharpshooter sits where Decoy was, with its icon (a gold eye in a crosshair) and a text that matches; Decoy is gone.
24. [x] `ss-2` Right after learning it, a buff icon "Sharpshooter" appears by your status effects, its number rising by about 4% a second; after about 25 s it stops at 100%.
25. [x] `ss-3` Wait for 100%, then shoot the dummy → the first arrow crits (the game's critical-hit effect). The number turns gold, and every arrow in the next second still crits. Then it drops to 0% and climbs again.
26. [x] `ss-4` With devcommands on, the top-left says "Sharpshooter: 100% used, resets in 1 s" at the crit, and "Sharpshooter reset" a second later.
27. [x] `ss-5` `orlog_skill Sharpshooter 19` more (level 20) → it climbs about 14% a second (100% in about 7 s) and stays gold for 2 s after a crit.
28. [x] `ss-6` Put points in Critical Strike too → crits come sooner after a reset (the two add up).
29. [x] `ss-7` Lightning-only hits (Forked Lightning's forks) don't use it up. Your Valkyrie's crits don't reset it either: summon her and let her fight the dummy while you watch the number climb.
30. [x] `ss-8` Die, or log out and back in → it starts again from 0%.

### Needs two players (for the group evening)
- Each player sees their own Valkyrie solid and the other player's see-through gold. The log line "Valkyrie's look: … drawn see-through with …" names the look used.
- Her taunt pulls creatures that the other player's game runs.
- Players can't hurt each other's Valkyries.

### Your feedback
- Krogon (2026-12-06, before the checklist): "I think you nailed it in a lot of aspects. I love the look and feel of the valkyrie. i would love to see some more advanced AI behavior though. Also, when nothing is happening and the valk is idle, let her roam around a little instead of standing right next to me. once I move a certain distance away from her, she responds. She should have a leash of say 40 meters or so. if an enemy is attacking it, valk should prioritise killing or taunting it away from me."

### What changed after the feedback
- Her behaviour (decision 17): roaming when idle, following once you're 12 m away, a 40 m leash, enemies attacking you first and her taunt saved to pull them off you. New steps `ai-1`…`ai-10` below.

### Final play-test (2026-12-06, single player, from the phone page)
- Every step passed: `vk-p1`…`vk-p5`, `vk-1`…`vk-17`, `ai-1`…`ai-10` (after the behaviour change), `ss-1`…`ss-8`; no notes. Krogon: "everything looks good".
- Two-player steps are left for the group evening (`PLAYTEST.md` → Session 2, 2j step 15).
