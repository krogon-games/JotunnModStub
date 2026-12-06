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
1. [ ] `vk-p1` Spear in hand, `orlog_valkyrie` → she appears 2 m in front of you in a pillar of gold light, with a sound. She is a woman with a long braid, wearing the horned Drake Helmet and bronze plate, pale gold with a soft glow and a small light. She holds a copy of your spear. Nothing in the log turns red (F5 console or `LogOutput.log`; send me any red lines).
2. [ ] `vk-p2` Walk, run, jump down a ledge and swim a little → she follows like a tame and keeps up. Her legs walk and run properly, with no sliding or T-pose, and she never wanders off.
3. [ ] `vk-p3` Hover over her → "*YourName*'s Valkyrie" and her health bar. Hit her with your spear → she takes no damage.
4. [ ] `vk-p4` `spawn Greydwarf 3` nearby → she runs at them and thrusts with the spear's own attack. They fight her back and drop their loot when they die.
5. [ ] `vk-p5` Log out to the menu and back in → she is gone, with no copy left behind in the world.

### Part 2: the skill
6. [ ] `vk-1` The skills panel: Valkyrie (Passive and Magic tab) has the new icon, a white horned helmet on dark brown. Its text matches what she does. Decoy still says "Coming later".
7. [ ] `vk-2` Cast her from the slot key → you raise your hand with the Forsaken-power motion. Your Forsaken power does **not** start. Eitr drops by 10 at skill level 1 (29 at level 20).
8. [ ] `vk-3` The slot shows a 60 s cooldown, and pressing the key during it says how long is left. Log out and back in during the cooldown → it is still running.
9. [ ] `vk-4` Weapon choice:
   - Hold a sword, axe or nothing → she takes your strongest spear, bow or crossbow from your bag.
   - Hold the bow → she gets the bow.
   - Empty your bag of all three → the cast is refused with "Valkyrie needs a bow, crossbow or spear", and no eitr is used.
10. [ ] `vk-5` Bow:
    - `spawn TrainingDummy` 15 m away → she draws to full and shoots fire arrows (copies of yours) on an arc that hits the dummy.
    - Your own arrow count doesn't go down.
    - With no arrows in your bag she shoots wood arrows.
11. [ ] `vk-6` Crossbow → she fires a bolt, then plays the reload animation before the next one.
12. [ ] `vk-7` Damage, on the dummy:
    - Hit it once with the spear yourself, then let her hit it → her hits are about 60% of yours.
    - `orlog_valkyrie 20` → her hits are about 150% of yours.
13. [ ] `vk-8` Health: `orlog_valkyrie info` shows the same max health as yours at level 1, and 4× yours at level 20 (`orlog_valkyrie 20`). Let something hurt her, then wait → she doesn't heal.
14. [ ] `vk-9` Taunt:
    - When she appears with enemies near, she lets out a red burst of light: a red ring racing outwards, red sparks and a shout.
    - Creatures within about 16 m turn on her for 3 s.
    - With enemies near, it comes again every 15 s.
    - Check with `spawn Greydwarf 5` while you stand close to them.
15. [ ] `vk-10` Who she fights:
    - `spawn Deer` and `spawn Neck` near you → she ignores the deer and fights the neck.
    - She never hits you, your tames or buildings. Test buildings by letting a greydwarf stand next to a wall while she fights it.
    - Creatures farther than 20 m from you are left alone.
16. [ ] `vk-11` A boss (`spawn Eikthyr`, `god` on) → her taunt turns him onto her, and she fights him.
17. [ ] `vk-12` Coming back:
    - Run or row more than 40 m away from her → she vanishes in a gold flash and reappears beside you with the health she had.
    - Go through a portal → she comes out with you.
18. [ ] `vk-13` Dying:
    - Let her die (`spawn Troll` with `god` on) → a gold flash, no body, no drops.
    - The next cast brings her back at full health.
    - When you die, she leaves.
19. [ ] `vk-14` Replacing her: cast again while she is out → the old one vanishes and a fresh one appears.
20. [ ] `vk-15` Your passives, with `orlog_passive crit 100` then `orlog_passive dodge 100` → her hits show the critical-hit effect, and hits on her float "Dodge" or "Evade". `orlog_passive off` afterwards.
21. [ ] `vk-16` Affixes:
    - With the spear in hand: `co_affix fire_damage_prefix`, then `co_affix life_steal`.
    - Cast her → her hits carry the fire (orange numbers), and life steal heals **her**, not you. Check it with `orlog_valkyrie info` after she takes a few hits.
22. [ ] `vk-17` Rips: in a rip, corrupted creatures attack her too, and her kills give you XP and loot.

### Part 3: Sharpshooter (replaces Decoy)
Setup: `orlog_skill Sharpshooter 1`, a bow and arrows, `spawn TrainingDummy`. Leave Critical Strike at 0 points for the first steps (`orlog_respec` then only Sharpshooter), and turn `orlog_passive` off.
23. [ ] `ss-1` The skills panel: Sharpshooter sits where Decoy was, with its icon (a gold eye in a crosshair) and a text that matches; Decoy is gone.
24. [ ] `ss-2` Right after learning it, a buff icon "Sharpshooter" appears by your status effects, its number rising by about 4% a second; after about 25 s it stops at 100%.
25. [ ] `ss-3` Wait for 100%, then shoot the dummy → the first arrow crits (the game's critical-hit effect). The number turns gold, and every arrow in the next second still crits. Then it drops to 0% and climbs again.
26. [ ] `ss-4` With devcommands on, the top-left says "Sharpshooter: 100% used, resets in 1 s" at the crit, and "Sharpshooter reset" a second later.
27. [ ] `ss-5` `orlog_skill Sharpshooter 19` more (level 20) → it climbs about 14% a second (100% in about 7 s) and stays gold for 2 s after a crit.
28. [ ] `ss-6` Put points in Critical Strike too → crits come sooner after a reset (the two add up).
29. [ ] `ss-7` Lightning-only hits (Forked Lightning's forks) don't use it up. Your Valkyrie's crits don't reset it either: summon her and let her fight the dummy while you watch the number climb.
30. [ ] `ss-8` Die, or log out and back in → it starts again from 0%.

### Needs two players (for the group evening)
- Each player sees their own Valkyrie solid and the other player's see-through gold. The log line "Valkyrie's look: … drawn see-through with …" names the look used.
- Her taunt pulls creatures that the other player's game runs.
- Players can't hurt each other's Valkyries.

### Your feedback
- Krogon (2026-12-06, before the checklist): "I think you nailed it in a lot of aspects. I love the look and feel of the valkyrie. i would love to see some more advanced AI behavior though. Also, when nothing is happening and the valk is idle, let her roam around a little instead of standing right next to me. once I move a certain distance away from her, she responds. She should have a leash of say 40 meters or so. if an enemy is attacking it, valk should prioritise killing or taunting it away from me."

### What changed after the feedback
- Her behaviour (decision 17): roaming when idle, following once you're 12 m away, a 40 m leash, enemies attacking you first and her taunt saved to pull them off you. New steps `ai-1`…`ai-10` below.
