# Play-tests: `claude/adoring-darwin-0nriyi`

## Round: prototypes for Odin's Dance and God's Rebuke (2026-12-04)

**Build:** the three DLLs from this branch. The log should read `Orlog 0.13.0 loaded (build: claude/adoring-darwin-0nriyi <commit>)`.
**Setup:** single player, a test world, the group's mods loaded. F5, `devcommands`, `god`. `orlog_class Amazon` if needed, `orlog_level 30`, `orlog_respec` if your points are spent. `spawn SpearBronze`, equip it.

**Why:** the plan's two risky parts (the atgeir's spin with a spear in hand, walking through creatures) and the code-drawn shield bash are tried before the rest is built. God's Rebuke itself isn't built yet: on the skill button it says "God's Rebuke: not built yet".

**Phone page:** the same steps are the first section of the [Corruption Play-test Log](https://claude.ai/artifact/PyN39Y8QGCDPVJA8mrxjht), "This round: Odin's Dance and God's Rebuke, prototypes first (#41)" (step ids `proto-1` … `proto-7`).

### Checklist

1. [ ] (`proto-1`) Type `orlog_proto` → four or five lines (your stagger bar, the atgeir's spin, the spear's thrust and throw). Just send `BepInEx/LogOutput.log` at the end.
2. [ ] (`proto-2`) `orlog_skill OdinsDance 1`, drag Odin's Dance (javelin tab) to F1, press F1, right click → the atgeir's 360° spin with the spear in hand, an amber-to-red streak from the spear tip. If nothing plays or the spear just thrusts: Fail, say what you saw.
3. [ ] (`proto-3`) `spawn TrainingDummy` four times round you (one behind), one about 4 m away. One spin → the four each show one number, about 110% of a plain poke's; the far one none. Trees or a wall next to you take no hits.
4. [ ] (`proto-4`) Hold right click → spin after spin, 5 eitr each, until you let go or run out of eitr or stamina.
5. [ ] (`proto-5`) `spawn Boar`, `spawn Troll`, `orlog_ghostwalk` ("on"): you pass through the boar and the troll; a wall or building still blocks you. `orlog_ghostwalk` again ("off"): creatures block you again.
6. [ ] (`proto-6`) Shield equipped, third person, side view: `orlog_bashpose` → shield up, pulled back a little, shoved forward hard with the shoulder, back. Does it read as a shield bash? Try `orlog_bashpose 0.4 0.3 35 15 40` (seconds, wind-up share, shoulder twist, lean, arm swing: the defaults) with other numbers; note the ones you like, or what looks wrong.
7. [ ] (`proto-7`, optional, only if step 2 failed) `orlog_anim atgeir_secondary`: does the spin play on its own? Then `orlog_danceanim battleaxe_secondary` and spin again.

### Your feedback (2026-12-04, phone page and `LogOutput.log`)
- Steps 1, 3, 4, 5: passed. The log has the numbers: your stagger bar tops out at 0.4 × max health (80 of 200); the atgeir's spin is `atgeir_secondary`, 360°, 3 m, height 1, force ×5, stagger ×6; the spear's thrust 40°, 1.9 m, stamina 8 (bronze).
- Step 2 (`proto-2`): passed, with a change: "its a similar issue as with jab. it loops the whole animation. What i had in mind is the character does the initial windup of the spin, and then continues spinning as long as the right click is pressed down, channeling. The idea behind this skill is the Whirlwind ability of the barbarian. So i would like it to have movement enabled using the normal player movement controls of W A S D. Movement reduced by 65% when channeling". Asked: 65% of normal speed; per turn 5 eitr and a thrust's stamina.
- Step 6 (`proto-6`): "the swing of the shield goes towards the player, instead of out towards enemies."
- Step 7: not needed (the spin plays).

### What changed after the feedback
- Odin's Dance is channelled: the wind-up once, then one full turn of the spin loops while held (each game measures how far the hips turn and loops exactly one turn round the hit), walking with W A S D at 65%; each turn costs 5 eitr and a thrust's stamina and hits everything in reach once.
- The bash: the shield arm now swings forward, out from the chest (it swung across the body before).

## Re-test: the channelled dance and the bash (2026-12-04)

**Build:** this branch's newest DLLs (a later commit than the first test's `41b209a`).
**Phone page:** step ids `dance-1` … `dance-4`, `bash-2`.

1. [ ] (`dance-1`) Odin's Dance on F1, hold right click for a few seconds → the wind-up plays **once**, then you **keep spinning** without restarting the whole animation; let go → the spin finishes and you stop. From the side, watch for a jump or snap once per turn and say if you see one.
2. [ ] (`dance-2`) While spinning, walk with W A S D → you move in any direction at about two thirds of your normal speed.
3. [ ] (`dance-3`) Four dummies round you, hold for about 4 turns → each dummy shows a number **every turn**; eitr drops by 5 each turn; with little eitr or stamina the spin stops by itself.
4. [ ] (`dance-4`) Sprint first, then start the dance → no running while spinning.
5. [ ] (`bash-2`) Shield equipped, side view, `orlog_bashpose` → the shield now **shoves out forward**, away from you. If it still looks wrong, try `orlog_bashpose 0.4 0.3 -35 15 40` (shoulders the other way) or `orlog_bashpose 0.4 0.3 35 15 -40` (arm the other way) and note the numbers you like.

Send `BepInEx/LogOutput.log` afterwards (the dance writes how it loops: "Odin's Dance channelled: … it loops …").

### Your feedback so far (2026-12-04)
- A video of `dance-1` (held about 5 s among dummies): "needs smoothing out". Frame by frame: after the first spin the character stood still for about a third of a second before the loop started, then each turn snapped to a new pose, with short stalls inside some turns.

### What changed after the video
- The loop is now picked from the spin itself: the quickest stretch where the hips turn exactly once (and the hit lands), chosen when the first spin slows, so the wind-up and the clip's slow finish are left out. Each jump back blends over 0.1 s instead of cutting.
- New dev command `orlog_danceblend <seconds>` (session only) to try a longer or shorter blend: `orlog_danceblend 0.2` softer, `orlog_danceblend 0` a hard cut. Say which looks best.
- Re-test: `dance-1` again (and the others not yet done). A short video like the last one is the best evidence.

### Your re-test (2026-12-05, phone page and two videos)
- `dance-2`, `dance-3`, `dance-4`: passed.
- `dance-1`: "trying settings from orlog_danceblend 0.01 all the way through to orlog_danceblend 0.5 and nothing looks smooth. the best animation out of that range is prob around orlog_danceblend 0.1 - 0.2". The video: each turn still has a stretch of about a third of a second where the body barely turns. The game's spin slows down round its own hit, so any loop of it stalls.
- `bash-2`: failed, "looks terrible either way". The video: the whole upper body twists sideways and down instead of shoving the shield forward.
- Decision 23: the bash will use one of the game's own animations.
- No new `LogOutput.log` came with this re-test.

### What changed
- The held spin no longer loops the clip. The spin plays up to its hit, holds that pose (spear out), and the code turns the whole body at the clip's own spin speed, easing up over a fifth of a second. Each full turn hits everything in reach once and costs 5 eitr and a thrust's stamina. On release the turn finishes and the spin plays out.
- New dev commands: `orlog_dancespin <degrees a second>` (0 = the clip's own speed), `orlog_dancehold <share>` (which pose is held), `orlog_anims [word]` (lists your character's animations), and `orlog_bashpose <animation>` (block pose, then that animation). `orlog_danceblend` is gone.

## Third try: the held spin, and the bash's animation (2026-12-05)

**Build:** this branch's newest DLLs.
**Phone page:** `dance-5`, `bash-3`.

1. [ ] (`dance-5`) Odin's Dance on F1, among the dummies, hold right click about 5 s, then let go → the spin carries on **without stalls or snaps**, at about the speed of the first spin; numbers every turn; on release the turn finishes and the spin plays out. If the speed feels wrong, try `orlog_dancespin 540`, `orlog_dancespin 900` (degrees a second; `orlog_dancespin 0` back to the clip's own) and note the one you like. If the held pose looks odd, try `orlog_dancehold 0.05` or `orlog_dancehold 0.1`. A short video helps.
2. [ ] (`bash-3`) Shield equipped. Type `orlog_anims` → the console lists the animations your character can play (the log also says which weapon uses which). Try candidates as the bash with `orlog_bashpose <name>` (the block pose, then that animation): start with ones whose names contain `secondary`, `unarmed`, `punch` or `kick` (`orlog_anims secondary` filters). Note the one that reads best as a shield bash, or "none".

Send `BepInEx/LogOutput.log` afterwards (the dance writes its measured speed: "Odin's Dance channelled: … turning … ° a second").

### Your third try (2026-12-05, video and log)
- `dance-5`: "i actually really like the animation this way, whatever you did. BUT, it does way too much damage now and wears the durability super fast. Dont change how often it does damage, change the damage multiplier". The log: the spin turned at 1440° a second (four turns a second, the most the code allows; the spin's own speed measured higher), and every turn dealt the full 110% and wore the spear once.
- `bash-3`: not done yet.

### What changed
- Each held turn now deals, and wears, its share of one spin attack by time: a turn takes 0.25 s and the spin attack 0.445 s, so 56% of the spin's damage. Holding the dance now does as much damage per second as spinning again and again. The spear wears once for every whole spin's worth of turns, instead of every turn. How often it hits is unchanged.
- New dev command `orlog_dancedamage <percent>`: each held turn's share of a spin's damage and wear (0 = the default above), from your next dance.

## Fourth try: the held spin's damage (2026-12-05)

**Phone page:** `dance-6`, plus `bash-3` from the third try.

1. [ ] (`dance-6`) Note a dummy's number from a single spin (tap right click). Then hold the dance on the dummies for a few seconds → each held turn's number is about half of that, still four a second; the spear's durability drops about half as fast as before. Still too strong or too weak? Try `orlog_dancedamage 30` or `orlog_dancedamage 75` (percent of a spin per turn) and note the one you like.

### Your fourth try (2026-12-05, phone page)
- `dance-5`: passed. `dance-6`: passed, "Set to orlog_dancedamage 10" → each held turn now deals and wears 10% of a spin (decision 25).
- `bash-3`: "theres 110 animations listed. you cant be serious to expect me to go through all those". Fair: replaced by `orlog_bashtry`, which plays one likely candidate per use (names with unarmed, punch, kick, shield, bash, secondary, stab).
- Odin's Dance is done for this round. The phone page's finished steps were taken off.

## Fifth try: pick the bash (2026-12-05)

**Phone page:** `bash-4`.

1. [ ] (`bash-4`) Shield equipped, third person, side view. Type `orlog_bashtry` → the block pose, then a candidate animation, and the console names it ("Bash 1 of N: …"). Type `orlog_bashtry` again for the next; `orlog_bashtry 3` replays the 3rd. Note the number and name of the one that reads best as a shield bash, or "none".

### Your fifth try (2026-12-05, phone page)
- `bash-4`: "orlog_bashtry 13 dual axes secondary looks decent / orlog_bashtry 15 knives secondary maybe / orlog_bashtry 16 looks good too. / orlog_bashtry 19 might work if you put the animation on the shield arm and reverse the motion instead." Picked: 16 (decision 26). Its name is needed (the console line "Bash 16 of N: …").

## God's Rebuke (2026-12-05)

**Build:** this branch's newest DLLs. **Phone page:** `gr-1` … `gr-9`.
**Setup:** single player, test world, F5, `devcommands`, `god` off for steps 4-6 (you need to take hits; `god` on elsewhere is fine). `orlog_skill GodsRebuke 1`, put God's Rebuke (javelin tab) on F2, press F2. Spear in hand (`spawn SpearBronze`), a shield on the hotbar (`spawn ShieldWood`). Watch the log: every guarded hit, the bash and the end write a line ("Orlog: God's Rebuke …").

1. [ ] (`gr-1`) **Shield.** No shield in hand, one on the hotbar: hold right click → the game's equip plays, then you brace. No shield anywhere: "Needs a shield".
2. [ ] (`gr-2`) **The stance.** Hold right click → the block pose and a **soft gold glow** on the shield. Move the mouse: the camera turns, your body **keeps facing** the same way. W A S D: you walk at about two thirds speed, no running. Left click, middle click, the block key and F1/F3/F4 do nothing. Let go → everything back to normal; the slot shows a **4 s cooldown** sweep.
3. [ ] (`gr-3`) **Through creatures.** Braced: walk into a boar (`spawn Boar`) and a troll → you pass through; a wall or a building still blocks you.
4. [ ] (`gr-4`) **The guard.** Let a greydwarf (`spawn Greydwarf`) hit you from the front and from the side while braced → its numbers are about **half** of an unbraced hit's, the shield **flashes gold**, the glow **brightens**, the stagger bar fills (more than the half you took would) and **doesn't empty**. From behind: full damage.
5. [ ] (`gr-5`) **The bash.** Keep taking front hits until the stagger bar fills → instead of staggering you **bash** (the mace's swing), a bright gold burst and a **golden shockwave** sweeping out from the shield across the front (about 3 m); dummies or creatures within 3 m in front take one **blunt** hit (a crit's sparks), ordinary ones are knocked back. The log line says the % and the charge. The stance ends, the cooldown starts.
6. [ ] (`gr-6`) **Unguarded stagger.** Braced, let a strong hit from behind fill the bar → you **stagger** as normal and the stance ends.
7. [ ] (`gr-7`) **Bash damage.** Note a plain thrust's number on a dummy. Bash into it (step 5) → the bash's number is about the share the log line says ("God's Rebuke bashed (rank 1, charge N%): P% of a thrust …"): 100% with no charge up to 200% at full, at rank 1.
8. [ ] (`gr-8`) **Ends.** Held for 5 s with no bash → it ends by itself. Braced, swap the spear or the shield → it ends. The cooldown sweep shows each time, and the skill says "Not ready yet" until it's done.
9. [ ] (`gr-9`) **Odin's Dance card.** Hover Odin's Dance in the skill tree → it says each held turn hits for 10%.

10. [ ] (`gr-10`) **The shockwave on its own.** Shield equipped, side and front views: type `orlog_shockwave` → the bash animation and the golden shockwave, no damage. Too faint, too strong, too slow? Say so.


### Your God's Rebuke feedback (2026-12-05, video)
- "the animation and damage are not synched. the damage from the shockwave/shield blast comes out way too early. also, please increase skill duration to 10 seconds" → the hits and the shockwave now wait for the swing's hit moment (decision 29); the stance lasts 10 s (decision 28). Re-test `gr-5`, `gr-8` (now 10 s) and `gr-10`; the log line "God's Rebuke bashed at its swing's hit moment, N s after the bar filled" shows the timing.

Send `BepInEx/LogOutput.log` afterwards.

### God's Rebuke re-test (2026-12-05, phone page and video)
- `gr-1`, `gr-2`, `gr-3`: passed (shield equip, the stance, walking through creatures).
- The bash after the timing fix: "looks good" (video: the swing, the hits and the shockwave together).
- `gr-4` (the guard's half damage and the bar), `gr-6` (unguarded stagger), `gr-7` (bash damage), `gr-8` (10 s and the ends), `gr-9` (Odin's Dance card), `gr-10` (`orlog_shockwave`): not marked yet.
- Later the same day: `gr-4` to `gr-10` passed. `gr-10`: "Too small. scale both shockwaves and double them in size." In chat: "the shield glow flickers ... maybe make it more thick and consistent? maybe add some glow effect to the shield gold effect with light particales coming off it".

### What changed
- The shockwave is drawn twice as big: both arcs reach 6 m and are twice as thick (the bash still hits within 3 m).
- The shield's glow: two gold layers sitting clear of the shield's surface (the old one lay on the surface and flickered), the outer one wider and fainter; soft gold sparks drift up off the shield while braced, more as the charge grows, and puff out on each guarded hit and on the bash.

## Last look (2026-12-05)

**Phone page:** `gr-11`.

1. [ ] (`gr-11`) Braced, look at the shield from a few angles → the gold glow is **steady** (no flicker) and thicker, with **sparks** drifting up; more sparks as you take hits. `orlog_shockwave` → the shockwave now reaches about 6 m, twice as thick.

### Your last look (2026-12-05, phone page, video and log)
- `gr-11`: passed, "still flickers, but overall looks much better. shockwave looks much better too." The log: braced, released and timed out at 10 s as it should, no errors.
- The likely cause of the flicker: the shield carries its model at several levels of detail (the game draws one); the glow copied all of them, and the copies overlapped. Now it copies only the close-up model the game draws.

1. [ ] (`gr-12`) Braced, look at the shield from a few angles and distances → no flicker.
- `gr-12`: passed (2026-12-05): no flicker.
