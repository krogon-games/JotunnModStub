# Plan: Odin's Dance and God's Rebuke (next classes round)

**Built 2026-12-04/05 on `claude/adoring-darwin-0nriyi` and merged in PR #115** (its handoff has Krogon's answers and changes, decisions 1-32; `FEATURES.md` has what was built). This plan is kept for the record. **Written 2026-11-29** on `claude/trusting-tesla-f8nozb`, at Krogon's request ("Use it to plan odins dance and gods rebuke. I won't be able to answer any questions"). **Nothing here is decided or built.** Krogon's design is in [`class-design.md`](class-design.md) §5b and stays the source. This file adds what the game's code allows (read 2026-11-29 from the decompiled game, see *Game facts* below), the questions to ask Krogon at the start of that round (each with Claude's recommended answer, so he can answer them all at once), a preview of the looks, and the build steps.

Preview: [`images/odins_dance_gods_rebuke_preview.png`](images/odins_dance_gods_rebuke_preview.png) (drawn by `tools/preview_dance_rebuke.py`). It shows God's Rebuke's look both ways for Krogon to choose.

## How the round should start

1. New branch from the latest `master` (after this branch is merged). Read §5b, this file and the handoff of `claude/trusting-tesla-f8nozb` (its play-test results may change things, e.g. if the spear skills' feel needs work).
2. Ask the questions below. They are grouped so Krogon can answer one skill at a time (CLAUDE.md), and every one has a recommended answer.
3. Show the preview; redraw it if his answers change a look.
4. **Prototype first, in this order:** the two things that might not work in the game (Odin's Dance's spin with a spear in hand, and God's Rebuke's walking through creatures). If either fails, tell Krogon and offer the fallback written below before building the rest.
5. Build Odin's Dance first (smaller, mostly the game's own attack code), then God's Rebuke. If Rebuke's prototype fails or the round gets long, Rebuke can move to its own round. That is Claude's proposal; Krogon decides.

## Questions for Krogon (with recommended answers)

### Odin's Dance

| # | Question | Recommended | Why / other options |
|---|---|---|---|
| D1 | Wear: your design says "normal durability wear per enemy hit". The game wears a melee weapon **once per swing** that hits anything. So "per enemy" means a spin through 5 enemies wears the spear 5 times. | **Per enemy, as written** | It is the natural limit on an area attack with no cooldown and no target cap. Other option: the game's own (once per spin). |
| D2 | Holding right click: one spin per click, or keep spinning while held? | **One per click** (Impale's rule) | Your text says "One right click plays …". Other option: repeat while held, like Jab. |
| D3 | Attack-speed bonuses (Swift, Skald's, Fenrir) multiply with the 1.1×? | **Yes** | The rule all spear skills follow (decision 16 of `claude-friendly-feynman-wfriwf`). |
| D4 | What the spin hits: the game's spin also hits trees, rocks and buildings around you. | **Creatures only** | A spin at home would otherwise chop the walls and trees round you. Other option: everything, like the atgeir. |
| D5 | The look: your amber-and-red streak and "a brief glowing ground ring at the sweep's edge". You turned down a ring for the sky strike, and the ground ring's look is being redesigned ([#105](https://github.com/krogon-games/JotunnModStub/issues/105)). | **Keep the ring, short (0.3 s) and thin**, as drawn | Other option: the streak only. |
| D6 | If the atgeir spin doesn't play with a spear in the hand (to be tried first, see *Prototypes*): which other animation? | **Claude adds a test command, `orlog_anim <name> [speed]`, so you can watch the game's animations on your character and pick one** | Candidates: `sword_secondary`, `battleaxe_secondary`, `greatsword_secondary` (from the list in §4 *Animations*). |

### God's Rebuke

| # | Question | Recommended | Why / other options |
|---|---|---|---|
| R1 | Look: **A** a see-through spectral copy of the shield in front of you, or **B** a golden glow on the shield you hold (preview panels 3 and 4)? | **B, the golden glow** | Every shield works the same (no model to place), every player sees it (the way Impale's red glow is shown), and it can brighten as the bash charges. A is possible but each shield model needs placing in front of the arm. |
| R2 | **How the stagger bar fills during the stance.** In the game, your bar fills with the damage that gets through (after armour), and empties by itself over 5 seconds (game code, below). With half the physical damage stopped and good armour, the bar may rarely fill in the 5 s stance, so the bash would rarely fire. | **Guarded hits fill the bar as much as an unguarded hit would (before your 50% and your armour), and the bar doesn't empty during the stance** | Other options: the game's own rule (after the guard and armour, emptying), or only "doesn't empty". The play-test tells whether it's too easy or too hard. |
| R3 | The bash's charge counts "the physical damage actually prevented". Which number: the half cut off before armour, or what your armour would have let through? | **The half cut off, before armour** | Simple, and it matches the 50% you see. Full charge at 35% of your max health, as designed. |
| R4 | Dodge (Block + Space) during the stance? | **Dodging ends the stance early (no bash), and the cooldown starts** | You can always escape. Other option: no dodging during the stance. |
| R5 | Running during the stance? | **No running**: you walk at 65% of your normal speed, as designed | Other option: running allowed, also at 65%. |
| R6 | The bash animation: the game has no shield bash. | **Claude's test command `orlog_anim` (D6) shows you the candidates; you pick** | Candidates to try first: the spear's own thrust (`spear_poke`) with the shield's gold burst, `sword_secondary`, `mace_secondary`. |
| R7 | No shield equipped but one on the hotbar: equip it with the game's own short equip, then the stance starts if you're still holding right click? | **Yes, the game's own equip** | Other option: instantly, with no equip animation. |
| R8 | Passing through creatures: other players too? | **Creatures and other players** (simpler: the game puts both in the same physics layers) | Other option: creatures only, if the layers allow it (to try in the prototype). |
| R9 | Does the hit that fills the bar get the 50% guard too? | **Yes**: it's a guarded hit; then the bash fires instead of the stagger | — |
| R10 | Your block key (Mouse 4) during the stance | **Does nothing** (the stance already guards) | — |

### Both

| # | Question | Recommended |
|---|---|---|
| B1 | Both skills in one round, Odin's Dance first? | **Yes**; God's Rebuke moves to its own round if its prototype fails |
| B2 | Icons: Odin's Dance and God's Rebuke need new icons (Fend's and Charged Strike's go). | **Claude draws them in `tools/make_skill_icons.py`**: a spear sweeping a gold circle; a shield with a gold burst |

## Game facts (decompiled game code, 2026-11-29)

Read from the cloud's Valheim stand-in assembly with `ilspycmd` (the way `ARCHITECTURE.md` describes). To be added to `ARCHITECTURE.md` → *Game facts* when the round builds on them.

**The player's stagger bar**
- `Character.ApplyDamage` adds `hit.m_damage.GetTotalStaggerDamage() × hit.m_staggerMultiplier` to the bar **after** resistances and armour. Stagger damage = blunt + slash + pierce + **lightning**.
- `Character.AddStaggerDamage`: the bar's top is `max health × m_staggerDamageFactor` (the player prefab's own factor, not in our game dump; **the round logs it at start**). When it reaches the top: `Stagger()`, the HUD's stagger bar flashes, the bar stays full. Status effects can change it (`SEMan.ModifyStagger`).
- `Character.UpdateStagger`: the bar empties at top ÷ 5 per second, so a full bar empties in 5 s.
- `Character.Stagger` → `RPC_Stagger` on the character's own game: turns the character to face away from the force and plays the `stagger` trigger. Orlog already patches `RPC_Stagger` (Impale's unstoppable thrust).
- The HUD already shows the player's stagger bar (`Hud`, `GetStaggerPercentage`), so the stance's fill is visible with no new UI.

**Blocking**
- `Humanoid.IsBlocking` = `m_blocking` and not attacking, dodging or staggered. `Humanoid.UpdateBlock` sets the animator's `blocking` bool and the ZDO's `isBlocking` on the change: **the block pose shows for every player**.
- `Humanoid.BlockAttack` (called from `RPC_Damage` for `hit.m_blockable` hits while blocking): only from the **front half** (`Dot(hit.m_dir, forward) > 0` means from behind, not blocked). It uses the shield's block power as armour on the hit, costs stamina, adds the *reduced* hit's stagger, and a perfect parry staggers the attacker.
- **So God's Rebuke should not use the game's own block**: its arc (240°), its cut (50% physical) and its bar differ. Plan: show the block pose by setting the animator's `blocking` bool ourselves (it syncs to everyone) without setting `m_blocking`, so the game's `BlockAttack` never runs during the stance, and apply our own rule in `RPC_Damage`.
- A game precedent for "blocks turn into an attack": a blocker with `m_buildBlockCharges` fires its own attack after `m_maxBlockCharges` blocks (`Humanoid.BlockAttack`; staffs have 5). Not used, but the same idea as the bash.
- `Humanoid.GetCurrentBlocker` = the left-hand item (the shield), else the weapon. `Humanoid.EquipItem` equips an item; the player's normal equip goes through the game's queued equip (`Player.QueueEquipAction`, with its short animation).

**Facing and movement**
- `Player.AlwaysRotateCamera` is true while `m_blocking`, so the body turns with the camera. `Character.UpdateRotation(turnSpeed, dt, smooth)` turns the body towards `m_lookYaw` (or the move direction). **Locking the facing = a prefix on `UpdateRotation` that turns towards the locked direction instead**, for the local player during the stance only.
- Speed: a status effect with `m_speedModifier = -0.35` (`SE_Stats`) gives 65%; the game applies it to walking and jogging.
- **Passing through creatures:** the game itself makes colliders ignore each other (`Physics.IgnoreCollision`, used when you sit or lie down: `Player.AttachStart`). Unity 6 also has `Collider.excludeLayers`, present in the game's physics module: setting the player's collider to exclude the `character`, `character_net`, `character_noenv` and `character_ghost` layers lets you walk through creatures (and other players) while terrain and buildings still block. Restored on every way out. **Prototype first.** Hits still land: attacks find you by casts, not by collision.

**Hits on the player**
- Every hit on you ends in `Character.RPC_Damage` on your own game. Its order: backstab, `BlockAttack` if blocking, pushback, status effects, resistances, armour, `ApplyDamage` (health, then the stagger bar).
- Which side: the game uses the hit's direction `hit.m_dir` (from the attacker towards you). Guarded when the direction **to** the attacker (`-m_dir`, flattened) is within 120° of the locked facing (a 240° arc), i.e. `Dot(-dir, facing) ≥ cos 120° = -0.5`.
- Which hits: `hit.m_blockable` is the game's own "a direct attack you could block" (melee swings and projectiles yes; damage over time, falls, fire ground, smoke no). Hit types `Burning`, `Poisoned`, `Freezing` and the rest are not `EnemyHit`. **Eligible = blockable, `EnemyHit`, from inside the arc, with physical damage.** Mixed hits: only blunt, slash and pierce are halved; fire, frost, lightning, poison and spirit go through as normal.
- Orlog already prefixes `RPC_Damage` (the passives' Dodge, Avoid and Evade; Inner Sight). Corruption prefixes it too (corrupted boss damage, resistance affixes, Thorns). The guard runs after the avoid roll (an avoided hit never reaches it).

**Odin's Dance through the game's own melee attack** (`Attack.DoMeleeAttack`)
- A melee attack sweeps `m_attackAngle` degrees out to `m_attackRange` from `m_attackHeight`; an angle of 180° or more skips the "in front" test, so **360° hits all round**. With `m_multiHit` it hits every target it found, each once (one hit point per object). With `m_lowerDamagePerHit` the damage is **divided** among the targets (÷ count × 0.75): Odin's Dance must turn that off (your "110% → 225% per enemy").
- Damage per hit: `m_weapon.GetDamage()`, the random skill factor, `ModifyDamage` (the attack's `m_damageMultiplier`), the SE modifiers. Push = weapon `m_attackForce` × skill × `m_forceMultiplier`; stagger = `m_staggerMultiplier`. "No extra stagger or knockback" = take the thrust's own multipliers, not the atgeir's.
- Wear: **once per swing** that hit anything. D1 decides the extra.
- The attack plays `m_attackAnimation` as an animator trigger (`Attack.Start`). The game's spin is the atgeir's secondary attack; its animation name, angle and range are prefab data, **not in our dump**, so the round logs them from the atgeir at start (`AtgeirBronze`'s secondary).
- Plan: like Jab and Impale, the skill button starts the spear's **primary** attack, and our `Humanoid.StartAttack` postfix changes this one attack's copy: the atgeir spin's animation and speed (1.1×), angle 360, range 2.5 m, multi-hit on, damage split off, the share as the damage multiplier, the thrust's own force and stagger. Hits on things that aren't creatures are skipped (D4) by the existing `Attack.DoMeleeAttack` pre/postfix pair (it lists the hits first).

## Prototypes (first, before building)

1. **`orlog_anim <name> [speed]`** (a dev command): plays an animator trigger on your character at a speed, so Krogon can watch candidates (D6, R6). Logs whether the animator has that trigger.
2. **The spin with a spear:** start the spear's primary attack with `atgeir_secondary` as its animation. If the spear's animator state has no such transition, nothing plays and the attack ends at once: then D6's fallback.
3. **Walking through creatures:** `excludeLayers` on the player's collider while a key is held; walk into a boar, a troll and a wall. If it fails, `Physics.IgnoreCollision` with each creature collider within 10 m, renewed every half second.
4. **Log the numbers we lack:** the player's `m_staggerDamageFactor`, the atgeir secondary's animation, angle, range and multipliers.

## Build plan

### Tables (`tools/make_orlog_tables.py` → `Orlog/Data/`)
- The spear tab: Fend → **Odin's Dance** (`OdinsDance`), Charged Strike → **God's Rebuke** (`GodsRebuke`), both `v1`, attack, spear. Neither old skill could be learned (status `later`), so no points to refund. Forked Lightning keeps using Charged Strike's Diablo 2 rows (its eitr and forks come from `amazon_levels.csv`, not the tree).
- **Odin's Dance** (Diablo 2's Fend mana: 5 at every level, `amazon_levels.csv`): `weapon_damage_pct` 110 → 225 (Krogon, even steps), `speed_pct` 110, `radius_m` 2.5, `stamina_pct` 100 (one thrust's).
- **God's Rebuke** (Diablo 2's Charged Strike mana: 4 → 8.75, D2R): `guard_pct` 50, `arc_deg` 240, `move_pct` 65, `full_charge_health_pct` 35, `duration_s` 5, `cooldown_s` 4, `bash_min_pct` 100 → 180, `bash_max_pct` 200 → 360, `bash_arc_deg` 120, `bash_range_m` 3, `stamina_pct` 100 (all Krogon's, 2026-11-29).

### Pure rules (`Orlog/Rules/ActiveSkillRules.cs`, tested in `CraftingOverhaul.Tests/OrlogDanceRebukeTests.cs`)
- `RebukeGuards(dirX, dirZ, facingX, facingZ, arcDeg)`: is a hit from inside the arc (flat directions).
- `RebukeSplit(blunt, slash, pierce, guardPct)`: the halved parts and the amount prevented.
- `RebukeCharge(absorbed, maxHealth, fullPct)`: 0 → 1.
- `RebukeBashPercent(minPct, maxPct, charge)`: the even line between the two (both from the table at the skill's level).
- `InBashArc(...)`: the 120° front, 3 m.
- `RebukeStance`: a small state machine with no Unity in it (idle → stance → bash/released/timed out/interrupted/dead/swapped → cooldown 4 s → idle), so every way out is tested to restore facing, movement, collision and input.
- `IsOdinsDance` / `Thrusts` extended (the skill button holds the main attack for it).

### Code (`Orlog/Content/`)
- **`OdinsDance.cs`**: changes the started attack (above); the per-enemy wear (D1) in the existing `Attack.DoMeleeAttack` postfix; skips non-creature hits (D4). The look: an amber-and-red streak along the spear tip during the spin and a brief thin ring at 2.5 m, on every game through the player's ZDO look key (`orlog_spear_skill`, as Jab's streak and Impale's glow).
- **`GodsRebuke.cs`**: the stance (hold right click; start: eitr + a thrust's stamina; shield check and hotbar equip, R7); the block pose through the animator bool; the speed status effect `Orlog_Rebuke` (−35%); the facing lock (`Character.UpdateRotation` prefix); collision off (`excludeLayers`); input suppression (the existing `Player.SetControls` prefix: no attack, secondary, other skills or block; dodge per R4); the guard in `RPC_Damage` (a new prefix class after the passives'); the bar (R2) and the bash in `RPC_Stagger` (the existing prefix: during the stance a guarded fill bashes instead); the bash itself (each enemy in the 120° arc once: pure blunt, the share × the thrust's damage, marked as a sure crit so Critical Strike doesn't roll again, knock-back except bosses); the cooldown on the skill bar (the slot's cooldown sweep already exists in the UI, `CooldownDisplay`; Orlog sends 0 today, `SkillBar.cs`). Cleared on death (`Character.OnDeath`, already patched), on weapon or shield swap, on release and after 5 s.
- **`RebukeLook.cs`** (look B): a gold light and glow on the left-hand item, brightening with the charge; a gold flash per guarded hit; a bright burst on the bash; on every game through the player's ZDO (`orlog_rebuke` = charge 0–100).

### Harmony patch targets (to add to `docs/mod-compatibility.md` and `FEATURES.md`)
- **New:** `Character.UpdateRotation` prefix (local player in the stance only).
- **New:** `Character.RPC_Damage` prefix (`GodsRebuke.Guard`), after Orlog's passives. Corruption's prefixes on the same method scale numbers only (`mod-compatibility.md`); none of EquipmentAndQuickSlots, AdventureBackpacks or PlantEasily patch it.
- **Existing, extended:** `Player.SetControls` prefix, `Humanoid.StartAttack` postfix, `Attack.DoMeleeAttack` prefix/postfix/finalizer, `Character.RPC_Stagger` prefix, `Character.Damage` prefix (`Passives`: skip the crit roll on a bash hit).
- **Corruption:** its `Humanoid.BlockAttack` patches (parry buffs, Reprisal) don't run during the stance, because the game's block doesn't. Its `Character.AddStaggerDamage` and `Stagger` prefixes (Unyielding) are for creatures only.

### Play-test steps (training dummy where it helps; to write in `docs/playtests/<branch>.md` and on the phone page)
- **Odin's Dance:** the card and its text; one right click spins once (the spin, the streak, the ring); 4 dummies round you, one behind, one at 4 m: four hits, the far one none; each hit about 110% of a poke (225% at rank 20), not split among them; 5 eitr and a poke's stamina; wear per enemy (D1); attack-speed bonus; trees and walls round you untouched (D4); no knock-back or stagger beyond a poke's.
- **God's Rebuke:** no shield: one from the hotbar is equipped (R7); none at all: "Needs a shield"; hold right click: block pose and gold glow, facing locked while the camera turns, walking at 65%, through boars and a troll, not through a wall; attacks, throws and other skills do nothing; a greydwarf hitting from the front and sides: half the physical damage (the number), the bar filling, the glow brightening; from behind: full damage, a stagger ends the stance; a fire hit: the fire part unchanged; the bar fills → one bash (blunt, a sure crit, the dummies in front knocked back, a boss not); release early → no bash, controls back; 5 s → ends; 4 s cooldown sweep on the slot; death and weapon swap mid-stance restore everything; dodge (R4).
- **Two players (Session 2):** others see the spin, the streak, the block pose and the glow; a creature run by B's game takes the dance's and the bash's damage.

## Risks

- The spin may not play with a spear's animator (prototype 2; fallback D6).
- Walking through creatures may push the creature on its owner's game (it doesn't ignore you there). Acceptable or not: play-test.
- The stagger bar's balance (R2) can only be judged in play.
- God's Rebuke is the biggest skill so far (stance, input, facing, collision, guard, bash, cooldown). Building it in its own round is the safe choice if Odin's Dance takes time.
