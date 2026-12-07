# Classes, levels and skill trees (Diablo 2 style)

**Status:** Proposed, design only. No code. Branch `claude/class-skills`.

**User brief (2026-10-30):** add Diablo 2 class skill trees as a separate part of our mods. ~~The Barbarian first~~ **The Amazon first** (the group voted for her, 2026-10-30), then the **Barbarian**, maybe the **Paladin** (**off the plan since 2026-12-07**: no new classes for now; §6-7 kept for reference). Don't implement everything about a class, only as much as works without breaking the game. Add **character levels**, with points to spend on **stats and skills** each level. **New animations are now allowed where necessary.** Look at EpicMMOSystem first.

D2 reference data (skill trees, prerequisites, synergies, class stats, general rules, sources): [`data/d2-reference/`](../data/d2-reference/README.md). Numbers for our version will go in data tables in the plugin's `Data/` folder, as in Corruption; none are set yet.

## 1. EpicMMOSystem: depend on it, or build our own levels?

Researched 2026-10-30 from its Thunderstore page and source (https://github.com/Wacky-Mole/WackyEpicMMOSystem, MIT-style licence).

**What it has:** levels to 100 (each level needs the previous amount × 1.05 + 300 XP); XP per creature from server-synced JSON files; 5 attribute points per level; six attributes of its own (Strength, Dexterity, Intellect, Endurance, Vigour, Specializing), each with fixed effects per point (e.g. Strength +0.2% physical damage, +2 carry weight; Specializing gives crit chance and gathering bonuses); respec for coins or an item; group XP through the Groups mod; an XP death penalty; replacement HP/stamina/eitr bars and its own stats window. Actively maintained (1.9.74 on GitHub, 2026-10-21). Whether it runs on Valheim 1.0.20 is unverified. Every player must have it. XP is applied by the clients, not the server.

**Why it doesn't fit as a base for D2 classes:**
- Its attributes aren't D2's (Strength, Dexterity, Vitality, Energy) and their effects are fixed in its code. Our class bonuses would stack on top of them.
- Its API is thin: local player only, level, XP and attributes, and **no level-up event**. CaptainSkillTree, a class mod built on it, had to use reflection into its internals and un-patch its crit system. That approach breaks with its frequent releases.
- It patches many of the methods we patch or will patch (`Character.Damage`, `Character.RPC_Damage`, `InventoryGui.Awake/Show/Hide`, item tooltips, `CharacterDrop.GenerateDropList`, the enemy HUD) and replaces the HUD bars our character sheet reads from.
- Its creature-level, level-gap damage and loot-removal rules overlap Corruption's own scaling (stars, rips, corrupted bosses).

**Decided (user, 2026-10-30):** build our own levels, XP and D2 attributes, and don't run EpicMMOSystem alongside them. Take its proven pieces as reference: a geometric XP curve, XP per creature in a server-synced table, group sharing by distance, a respec item. Its per-creature XP values are a possible source for our XP numbers (an alternative is deriving XP from creature health in `data/game-dump-1.0.31/creatures.csv`).

**Other class mods looked at** (none to depend on): Valheim Legends (12 classes, 3 abilities each; deprecated, no licence), CaptainSkillTree (weapon trees with Berserker and Paladin jobs, Whirlwind), AlmanacClasses (talent tree, custom animations; deprecated, no licence), Ways of the Gods (deprecated, no source), TalentTree, MagicHeim. Ideas worth copying: cooldowns as status effects (they show in the vanilla HUD), one ability bar that greys out skills the equipped weapon can't use, warcries cast as emotes (emotes already sync to other players), cost messages in the top-left.

## 2. Where it lives

**Proposed:** a third plugin, separate from CraftingOverhaul and Corruption (the Corruption design already called the skill rework "a separate optional module").
- Network rule `EveryoneMustHaveMod`: warcries and auras touch other players and creatures, and new animations must play on every client.
- Works without Corruption. With Corruption installed, its gear can roll "+N to <class> skills" and "+N to <skill>" affixes, and rings (already planned to raise skills) can raise class skills. Corruption's boss essences could craft the respec token (D2's Token of Absolution is made from boss essences too).
- The character sheet (CraftingOverhaul) can show level, XP and attributes by reading them from the player, without a hard dependency.
- Name: not important to the user (2026-10-30); working name **Orlog**, after the class stone.

## 3. Levels and points

D2 base rules (reference): max level 99; 5 stat points and 1 skill point per level; extra points from quests (12 skill points, 15 stat points across three difficulties); at most 20 points per skill; a skill takes one more point per level past its required level; respec once per difficulty or with a Token of Absolution.

**Decided (user, 2026-10-30): follow D2's rules, with every rule in admin config** (server-synced) so it can be changed: max level (default 99), stat points per level (5), skill points per level (1), bonus points from bosses, the 20-point cap per skill, the one-point-per-level pace. The XP needed per level is a table, D2's experience table by default, in the plugin's `Data/` folder, with a config multiplier. Still open: how much XP each creature gives (§10).

Valheim version:
- **Levelling guide (user, 2026-10-30):** the level a player should be at each boss: Eikthyr 5, The Elder 11, Bonemass 20, Moder 35, Yagluth 50, The Queen 62, Fader 76, Kall Fimbulbringer 90. This also gives each biome's creature level range for the XP formula below: Meadows 1–5, Black Forest 5–11, Swamp 11–20, Mountains 20–35, Plains 35–50, Mistlands 50–62, Ashlands 62–76, Deep North 76–90; levels 91–99 are endgame (rips, corrupted bosses). How creatures spread inside their biome's range (for example by health, from the game dump) is to propose.
- **Pace (user, 2026-10-30): slow, like classic World of Warcraft.** ~~Proposed: WoW's per-kill formula (level × 5 + 45) and grey mobs.~~ **Built 2026-10-30** (Orlog; details in `FEATURES.md` → Levels and XP and `Orlog/Data/README.md`): D2's monster XP is made for hundreds of kills an hour and can't reach the guide in Valheim, and WoW's per-kill XP doesn't fit D2's level table. So the XP per creature level is **D2's XP to the next level ÷ classic WoW's kills per level** (WoW 1–59 spread over our 1–89): the same number of same-level kills per level as classic WoW without quests. Creature level = boss level from the guide, or the range of the biome it dies in, placed by its base health. Stars ×2/×3 (the game's health multiplier). D2's level-difference and party rules (not WoW's grey mobs and group rates), except that a creature above the player gives the player's own level's XP + WoW's up to +20% (changed after the 2026-10-30 play-test: early levels were 2–3× too fast). Totals at the default pace: about 60 same-level kills to Eikthyr's level, 1,050 to Bonemass's, 6,600 to Yagluth's, 24,600 to Kall's; `XpMultiplier` tunes it after play-testing. **Boss XP (user, 2026-11-15, built):** D2's act bosses, ×9.4 (Eikthyr) … ×66.6 (Kall) an ordinary creature of the boss's level (`FEATURES.md` → Levels and XP).
- **XP from kills**, more for starred creatures, bosses and corrupted creatures. Players near the kill share it, as in a D2 party (Valheim has no parties). D2's quest points → **each boss's first kill** gives bonus skill points (and maybe stat points).
- **Per level:** stat points for the D2 attributes, 1 skill point.
- **Vanilla skills stay** (decided, user 2026-10-30) and keep levelling by use (they set how well you use a weapon). The class adds to them; it doesn't replace them. This is less invasive than the original "skill rework" idea of replacing use-to-level.
- **Death:** no XP or level loss (user, 2026-10-30). Valheim's own skill loss applies as now. From the game code: each skill drops by `Skills.m_DeathLowerFactor` × the world's skill reduction rate (`Game.m_skillReductionRate`, the "Death penalty" world modifier, 1 by default). The factor's code default is 0.25, but the player prefab may set its own value, so the real percentage (the user remembers 10%) is unverified until `co_dump` reads it.
- **Respec:** an item, as in D2. With Corruption, crafted from boss essences.
- **Saved** in the player's custom data (`Player.m_customData`, already used by the corrupted wishbone), so it stays with the character. Level shown to others through the player's ZDO. XP is decided by the creature owner's game and sent to the players who share it. That trusts clients, which is fine for four friends.

**Attributes.** D2's four, mapped onto Valheim stats. **Built 2026-10-30** (`FEATURES.md` → Attributes and class eitr): Strength +1% physical damage per point (melee, thrown), Dexterity +1% (bows), Vitality and levels give D2's life and stamina scaled by Valheim's starting values (×0.5, ×0.89), Energy +1.5 eitr; the starting attributes count as vanilla. Carry weight from Strength dropped (not D2). Original proposal:

| D2 | D2 effect | Valheim effect |
|---|---|---|
| Strength | Melee damage, item requirements | Physical damage %, carry weight |
| Dexterity | Bow damage, attack rating, block | Bow and throwing damage %; Valheim has no attack rating |
| Vitality | Life and stamina (per class: Barbarian 4 life/point, Amazon and Paladin 3) | Max health and stamina |
| Energy | Mana | Max eitr (if skills use eitr, §10) |

D2's item stat requirements are left out: Valheim gates gear by biome materials already.

## 4. How skills work in Valheim

- **Skill tabs, not trees (user, 2026-11-15; replaces the tree, tiers and prerequisites below; built, `FEATURES.md` → Skill tree and skill points):** "Skill will not need to branch anymore. Players will be able to learn whichever skill they want even at level 1." For the Amazon and every later class:
  - **Three tabs of exactly nine skills each**, shown as cards three by three (the user's mock-up, `docs/images/skills_panel_cards_mockup.webp`).
  - **No level tiers and no prerequisites.** Any built skill takes a point from level 1. Still D2's: 1 point per level, 20 per skill, and the pace, now counted from level 1 (a skill holds at most as many points as the character has levels).
  - **A skill point should change how you use the weapon:** "We will also be getting rid of some of the cold and fire skills, spending a skill point should change how you use the bow, especially when ordinary ammunition already supplies fire and frost damage. Strafe and Multishot have clear identities; 'adds fire damage' doesn't have that same pull." Skills are no longer limited to Diablo 2's: new ones come from the user's ideas and other games (Shackle Shot is Dota 2's Windranger's).
  - Synergies and the Diablo 4 ideas below (level tiers, upgrade choices) are not part of this; upgrade choices can come back later if wanted.
- **Tree (decided, user 2026-10-30; replaced 2026-11-15, above):** D2's three tabs of 10 per class, with D2's 20-point cap and synergies, read from a data table. Rules (can I put a point here, the effective level with +skills, synergy bonus) in pure, tested code. Two ideas taken from Diablo 4:
  1. **Level tiers instead of prerequisite chains.** A skill opens at its D2 level (1/6/12/18/24/30). Its D2 prerequisites only count when they are built (status `v1` or `reworked`); a prerequisite that is `later` or `dropped` is skipped, so the dependent opens by level alone and no chain breaks. A dropped skill leaves an empty slot that a Valheim-flavoured skill can fill later.
  2. **Upgrade choices on the big skills, later:** at set point counts (for example 10 and 20) a signature skill offers one of two variants. That is where reworked skills get their Valheim twists without changing D2's layout.
- **Why not one Diablo 4 tree:** our point economy is D2's (about 110 skill points by level 99, 20 per skill), which fits 30 skills in three themed tabs; D4's tree is built for about 60 points and skills capped at 5, so most of it would get filled and every character would end up alike.
- **Skills we can't do well are left out or reworked**, not forced in (user: "as much as we can without breaking the game"). Each skill has a status in the table: `v1`, `later`, `reworked`, `dropped`.
- **Casting (decided, user 2026-10-30): D2's layout.** The normal attack stays the weapon's own; the **chosen skill** goes on the skill button.
  - **Skill bar: 4 skill slots**, a new UI element styled like the rest of the UI (built by the UI session, §9). The number keys 1–0 stay the vanilla hotbar for weapons, tools and items. Players drag skills from the skills panel into the slots; to change a skill, drag another one onto the slot. Passives don't take a slot. Slots are saved per character.
  - **Each slot has its own hotkey** (rebindable). Pressing it: an attack skill (an arrow mode, a spear or javelin skill) becomes the skill on the skill button, and its slot lights up; a cast skill (Inner Sight, later Decoy and Valkyrie) casts at once.
  - **Skill button (decided, user 2026-10-30): right click for every weapon**, as in D2, and rebindable (mouse side buttons included). **Block and parry move to another key**, also rebindable. Valheim's own controls menu already lets players rebind Block; the mod only changes its default away from right click (to a free key, chosen from the game's and the group's mods' bindings). Valheim's dodge is Block + Jump (its settings text, `$settings_dodge`), so the new block key must be comfortable together with Space; a side button suits. The weapon's vanilla secondary attack (middle mouse) is unchanged. With no skill chosen, right click does nothing (proposed).
  - Proposed details: the chosen skill is remembered per weapon kind (the last bow skill comes back when you take the bow out again); a slot greys out when the weapon in hand can't use it, or when you can't pay its cost; cost and cooldown show on the slot.
  - Default slot hotkeys are picked from keys that neither Valheim nor the group's mods (EquipmentAndQuickSlots, AdventureBackpacks, PlantEasily) bind by default, read from their code and config before building.
  - Technical: drawing a bow on a button other than the attack button needs a patch to the player's input; prove it in the first prototype.
- **Cost (decided, user 2026-10-30): skills that cost mana in D2 cost eitr.** Skills without a mana cost (passives, Paladin auras) stay free.

### Eitr: making it usable for classes

Today eitr is punishing for anyone who isn't a late-game mage (game dump): a character has **no eitr at all** until eitr food, and almost all eitr food and both eitr meads come from the Mistlands or later (Magecap 25, Yggdrasil porridge 80, Seeker aspic 85; Minor eitr mead +125 eitr over 10 s, Lingering eitr mead eitr regen ×1.25 for 5 minutes). An Amazon in the Meadows couldn't cast once. Proposed redesign (user asked for it; numbers still to set):
- **A base eitr pool from the class** (decided, user 2026-10-30; **built 2026-10-30**, vanilla regen at 5/s refills it): every class starts with **15 eitr** and gains **1.5 per level** and **1.5 per Energy point** (D2's Amazon and Paladin values, `data/d2-reference/classes.csv`), scaled to Valheim. Eitr food adds on top. Without a class nothing changes. Note for the scale: at 1:1 a level-90 character has about 149 eitr before Energy, and late eitr foods give 80–110 each, so 1:1 may already fit (to confirm when building).
- **Eitr regeneration that works without eitr food** (decided, user 2026-10-30; rate to set). Vanilla regen only refills the pool that food gives.
- **Eitr affixes on loot** (user, 2026-10-30): the Magic and Rare affixes being designed in the loot work add max eitr (already a twin family in `AFFIX_RULES.md`) and eitr regeneration on top of the class pool.
- **Eitr potions from the early biomes**, like D2's mana potions: craftable with early materials, modelled on the vanilla minor eitr mead (instant or over a few seconds) and lingering mead (regen). Players can carry them in the EquipmentAndQuickSlots quick slots.
- Vanilla staffs use the same eitr, so the class pool also makes a mage build easier. That's intended for classes; a character without a class keeps vanilla eitr.
- **Damage types:** D2 magic and holy damage → Valheim **spirit** (strong against undead, as holy is in D2); fire, cold → frost, lightning and poison map directly. Valheim has no attack rating or critical hits; crits would be a new mechanic (Amazon Critical Strike, Barbarian masteries).
- **Weapon skills:** Valheim's `m_skillType` decides which mastery applies (Swords and Knives → Blade, Axes, Clubs → Mace, Polearms, Spears).
- **Multiplayer:** your own game runs your attacks and movement. Buffs on other players go to their games. Effects on creatures go to the creature owner's game (the talisman pattern). Players in range stand in for a D2 party.

### Animations (now allowed where necessary)

In order of preference:
1. **Vanilla animation triggers**, as Valheim Legends does: `ZSyncAnimation.SetTrigger` syncs to other players. Known triggers include `axe_secondary`, `sword_secondary`, `mace_secondary`, `atgeir_secondary` (the 360° spin), `battleaxe_secondary`, `greatsword_secondary`, `spear_throw`, `spear_poke`, `knife_secondary`, `dual_knives`, `dualaxes`, `throw_bomb`, `kick`, `gpower`. This list comes from a third-party mod's source; check it by adding `m_attackAnimation` to `co_dump` first. Warcries use the vanilla emotes (`Roar`, `Challenge`, `Flex`, `Cheer` exist in the game code); emotes sync to other players.
2. **Looping or re-timing a vanilla animation**, e.g. Whirlwind as the atgeir spin replayed while the key is held, with movement allowed (the approach of sighsorry's SecondaryAttacks mod; it's GPL-3, so we write our own). `Animator.Play` doesn't sync, so other players need our own message; **the animator's speed does** (the owner's is copied to every game through the network object, `ZSyncAnimation.SyncParameters`; corrected 2026-11-28).
3. **New clips** from an asset bundle, swapped in with an `AnimatorOverrideController` (the standard method, KG's `AnimationReplaceManager`, BSD-3). Jötunn has no animation helper. Risks: the clip swap fights other mods that replace the player's animator (none in the group's current mod list); every player needs the mod; our `JotunnModUnity` project is Unity 2020.3, while Valheim 1.0.21 runs **Unity 6000.0.75** (Unity 6; from the user's `LogOutput.log`, 2026-11-01), so the project needs an upgrade to Unity 6 before it can build bundles.

## 5. Amazon (first class)

Chosen by the group (2026-10-30). She fits Valheim well: bows and spears are vanilla weapon lines in almost every biome (bows from the Meadows to the Deep North; spears from the Meadows, except the Plains; crossbows from the Mistlands), and the game already has what several of her skills need (from `data/game-dump-1.0.31/`):
- Fire, frost, poison and silver (spirit) arrows: their damage and effects for Fire, Cold and Magic Arrow.
- Status effects `Burning`, `Frost` (slow), `Poison`, `Lightning`, `Immobilized` (speed −1000, 5 s: a freeze) and `Tared` (speed −50%).
- Staffs that fire several projectiles (`StaffIceShards`), explode (`StaffClusterbomb`) or throw lightning (`StaffLightning`): effects to reuse for Multiple Shot, Exploding Arrow and the lightning javelins.
- A summon system with a friendly creature (`Skeleton_Friendly`, faction Players) for Valkyrie (Decoy, which also needed it, was replaced by Sharpshooter on 2026-12-06).

**How her skills are used (proposed):** D2 puts the chosen skill on the right mouse button; Valheim's bow has no secondary attack and the spear throws on its secondary. So:
- **Bow skills fire on the skill button** (§4): the attack button shoots a normal arrow; the skill button draws and shoots the chosen skill and pays its cost. Example: Multiple Shot chosen, the skill button fans out several arrows for one arrow from the quiver; Magic Arrow works with an empty quiver.
- **Spear skills ride the spear's own attacks:** thrust skills (Jab, Power Strike, Impale, Charged and Lightning Strike, Fend) on the primary attack, javelin skills (Poison, Plague, Lightning Bolt, Lightning Fury) on the throw.
- **Javelin skills throw a spectral copy** of the spear, so the real spear stays in hand (a vanilla throw leaves it on the ground to pick up, which doesn't suit casting). Decided (user, 2026-10-30).
- **Passives** (Critical Strike, Dodge, Avoid, Evade, Pierce) need no casting.
- **Skill use, simplified (user, 2026-11-12/13; replaces the spear lines above):** left click is always the weapon's attack; the game's own throw (middle mouse) stays exactly as it is; right click is the one skill button for every skill that needs a weapon, javelin and spear skills included. Quick cast per skill: a skill without a weapon casts from its slot key (toggle by right-clicking the slot; a gold shimmer shows it). **Gungnir's Throw** (user, 2026-11-13): a basic skill outside the tree like D2's Throw, for every class, no points; a ghost copy of the spear flies where the camera points and the spear never leaves the hand; stamina like the game's throw, the same damage. The javelin skills throw the same ghost copy. Block: its own rebindable key, blank by default for now.
- **Skill button and bow skills (built 2026-11-11, `FEATURES.md` → Amazon skill bar and bow skills):** right click = skill button, block on the mouse's back button while the game's Block is right click, slot keys F1–F4 (D2's; free in Valheim and the group's mods). D2's per-level numbers; added damage × a per-level scale (Valheim bow + arrow of the level's biome ÷ D2's best bow by that level: proposed, waiting for the user; **replaced 2026-11-16, next line**). Interim choices: Multiple Shot's fan 5°/60°, Exploding Arrow's radius = Freezing Arrow's 3.3 yards, Inner Sight +25% damage taken.
- **Skill damage scales off the weapon (user, 2026-11-16, #72; built, `FEATURES.md` → Amazon skill bar and bow skills):** "All scale off the weapon". Every damage skill deals a percentage of the shot's own damage (bow + arrow, as the game works it out for that shot), growing evenly with skill level; no skill uses Diablo 2's fixed damage points any more, and the per-level scale is gone. Agreed so far: Multishot 75% per arrow, Wind Lance 100% → 233%, Freezing Arrow's blast 50% → 150%, each of Forked Lightning's forks 25% → 100%, Strafe 75% per arrow (25% → 50% since its rapid-fire remake, 2026-11-17), Immolation Arrow's blast 25% → 100% and its burning 10% → 30% a second, Venom Strike's poison 25% → 100% (the last three built 2026-11-16), Snipe 150% → 300% at full charge and Shackle Shot 100% → 150% (2026-11-18). **Damage over time (the burning ground's and the cloud's ticks) triggers no on-hit affixes** (user, 2026-11-18: "Blast counts, ticks don't"). Why: Diablo 2 hands out its strong skills at levels 18–30, and with every skill open from level 1 its points made a level-1 fork six times a whole shot. Skills still to build (the other bow skills, the spear and javelin skills, later classes) get their shares agreed in their own rounds; Diablo 2 still supplies eitr costs, counts, durations and the growth's shape where it has one.
- **Passive rules (user, 2026-11-11; built, `FEATURES.md` → Amazon passives):** D2's chances unchanged; a crit doubles physical damage only, any weapon, creatures only, and stacks with the game's sneak attack and stagger bonuses; it shows the game's critical-hit effect. Dodge (close-range hits) and Avoid (projectiles) while standing still or attacking, Evade (any hit) while walking or running. Area blasts, breath, burning and poison ticks, falls and traps can't be avoided; no roll while blocking a hit the block takes. An avoided hit floats "Dodge", "Avoid" or "Evade" with a whoosh, no animation.

**The Amazon's skills since the overhaul (user, 2026-11-15).** Nine per tab, in card order. Status: `v1` works (or, on the spear tab, has its numbers and waits for roadmap C6), `later` is shown as "Coming later".

| Tab | Skill | Valheim version | Status |
|---|---|---|---|
| Bow and Crossbow | Forked Lightning | New (user): "The arrow hits an enemy, then lightning forks outward from their body toward nearby enemies." **Agreed and built 2026-11-16:** Diablo 2's Charged Strike's numbers (3 → 7 forks, its lightning damage, eitr 4 + 0.25 per level); a fork reaches 4 m from the struck enemy's body; the struck enemy always takes one fork itself. **Since 2026-11-16 (#72): each fork deals 25% → 100% of the shot's own damage as lightning, not Charged Strike's points** | v1 |
| | Wind Lance | New (user): "a charged elemental attack that turns your arrow into a javelin, and shoots it straight with no arrow drop like other arrow. It travels fast and in a straight line, forcing and knocking enemies back… may need some more tweaking". **Agreed and built 2026-11-16, reworked the same day after the first play-test:** hold 1.5 s past full draw (first 3 s; released early: a normal arrow, no eitr), shown on the bow's draw circle, which keeps narrowing and changes colour; a gust 0.75 m wide each side that strikes every enemy it touches at full damage, staggers them (not bosses) and pushes them back, 100 → 200 with skill level; it runs along the ground and water instead of stopping there (trees, rocks, buildings and steep hillsides stop it); Diablo 2's Guided Arrow's numbers (the arrow's own damage 100% → 233%, eitr 8 − 0.25 per level); twice an arrow's speed; gone after 50 m; wind spiralling tightly round a larger arrow (`docs/images/wind_lance_preview.png`) | v1 |
| | Snipe | New (user): "Charge a powerful shot, increasing damage the longer the charge. Drains stamina while charging and slowly zooms in on the target." **Agreed and built 2026-11-18 (`claude/amazon-snipe-shackle-shot-m67buh`, decisions 2–10 and 18; untested):** hold past full draw; the charge fills over 3.5 s at skill level 1, 1.5 s at 20; the damage climbs on a square curve ("Slow start, big finish") from a normal arrow (100%) to 150% → 300% of the shot's damage at full charge; the arrow flies up to twice as fast; the view zooms in to 3× at full charge; stamina drains at the bow's drawing rate (14 a second for most bows) while charging; eitr 9 + 0.25 per level (Diablo 2's Freezing Arrow's), paid on any charge; crossbows too | v1 |
| | Multishot | Diablo 2's Multiple Shot, renamed (user, 2026-11-15): one shot splits into several arrows in a fan; uses one arrow | v1 |
| | Strafe | **Remade 2026-11-17 after Diablo 3's Rapid Fire** (Krogon: "More of a machine gun skill at the target location, instead of shooting at multiple targets at once. We already have multishot."): hold the skill button; the bow draws once, then fires 6 arrows a second where you aim while held, as normal arrows; each 25% → 50% of the shot's damage with the arrow's own damage type; eitr 10 → 15 to start and 3 → 5 a second while firing; one arrow a second from the quiver; slowed walk and stamina drain as for a drawn bow. **Crossbows too** (2026-11-17): a loaded crossbow streams 3 bolts a second at the same share, no running and the held bow's stamina drain, empty and reloading when it stops. (The volley built 2026-11-16, Diablo 2's, is removed.) Being built on `claude/elegant-maxwell-e7ys9o` | v1 |
| | Freezing Arrow | Frost damage and a short freeze in an area on impact; bosses only slowed. **Since 2026-11-16 (#72): the frost is 50% → 150% of the shot's own damage** | v1 |
| | Immolation Arrow | Explodes in fire on impact and leaves a burning patch on the ground (Exploding Arrow's removed blast code is its start). **Agreed and built 2026-11-16 (tested in-game 2026-11-17, single player):** on its first hit on anything it explodes, fire damage within 3 m; the ground then burns for 4 s (Diablo 2's time). User: "Blast 25%→100%, fire 10%→30% a second" (of the shot's own damage). Eitr 6 + 0.25 per level (Diablo 2's). Diablo 2's 0.6 s casting delay not built | v1 |
| | Venom Strike | New (user: a poison cloud): the arrow bursts into a poison cloud where it lands, poisoning everything that stands in it. **Agreed and built 2026-11-16 (tested in-game 2026-11-17, single player):** the cloud reaches 3 m and hangs for 4 s; everything in it is poisoned (the game's own poison, over time) at once and again each second. User: "25% at level 1, 100% at 20" (of the shot's own damage); eitr "7, +0.5 per level" (Diablo 2's Plague Javelin's mana) | v1 |
| | Shackle Shot | New (user: "dota 2 windranger ability"): shackles the target to an enemy or a tree behind it, holding both; with nothing behind it, only briefly. **Agreed and built 2026-11-18 (decisions 11–18; untested), Dota 2's numbers where it has them (Valve's hero data):** the arrow deals 100% → 150% of the shot's damage; the nearest other enemy or standing tree up to 8 m behind the struck enemy (the game's harpoon line), within Dota's 23° of the line from the shooter, is the anchor; both are stunned (no moving, no attacking, swirls above the head) for 1.75 s → 4 s (Dota's 1.75 → 3.25 s plus its 0.75 s talent); nothing behind: 0.6 s (Dota's); bosses only slowed; eitr 9 + 0.25 per level (Freezing Arrow's), no cooldown; crossbows too | v1 |
| Passive and Magic | Inner Sight | Cast: nearby enemies glow and take more damage for a while | v1 |
| | Critical Strike | Chance to deal double physical damage | v1 |
| | Penetrate | Chance for a hit to ignore the creature's resistance to its damage type (not immunity) | reworked |
| | Dodge | Chance to avoid a melee hit while standing or attacking | v1 |
| | Avoid | Chance to avoid a projectile while standing or attacking | v1 |
| | Evade | Chance to avoid any hit while moving | v1 |
| | Sharpshooter | **Replaces Decoy** (Krogon, 2026-12-06, `claude/great-newton-ikhpot`, decision 16; Diablo 3's demon hunter passive). **Built and tested in-game 2026-12-06 (single player), merged in PR #122:** critical hit chance builds every second, 4% → 14% by skill level, up to +100%, on top of Critical Strike's (total at most 100%), all the time; the first crit keeps it for 1 s → 2 s, then it starts again from 0; your own hits only, not your Valkyrie's; a buff icon shows it (`FEATURES.md` → Sharpshooter) | v1 |
| | Valkyrie | A tinted copy of a player character that fights for you. **Agreed and built 2026-12-06 (`claude/great-newton-ikhpot`, decisions 1-17; tested in-game, single player; merged in PR #122):** a woman in gold armour (Drake Helmet, Bronze plate) with a long braid, glowing pale gold, see-through to other players; a copy of your bow, crossbow or spear with its affixes, each hit 60% → 150% of yours; 100% → 400% of your health, your armour; a red taunt (16.5 m, 3 s, ready every 15 s, saved to pull creatures off you); roams near you when idle, a 40 m leash, creatures attacking you first (decision 17); 10 → 29 eitr, 60 s cooldown (`FEATURES.md` → Valkyrie) | v1 |
| | Pierce | Chance for an arrow or javelin to pass through and hit the next enemy. **Agreed and built 2026-11-29 (`claude/trusting-tesla-f8nozb`, decisions 2 and 12-14; untested):** Diablo 2's 23% → 85%, rolled at each enemy, full damage; plain hits only (normal shots, Multishot, Strafe, Snipe, Forked Lightning, Gungnir's Throw, Lightning Fury) | v1 |
| Javelin and Spear | Jab | A fast series of thrusts. **Agreed and built 2026-11-28 (`claude/friendly-feynman-wfriwf`, decisions 2-8; merged untested in PR #108):** hold right click to keep thrusting (**since the play-test of 2026-11-30: short pokes looping around full reach while held**); the spear's own thrust at 2.5× speed (attack-speed bonuses multiply), each 85% → 142% of the thrust (Diablo 2's −15% → +42%), 1 → 3.375 eitr (half of Diablo 2's) and half the thrust's stamina; a faint gold streak | v1 |
| | Impale | One heavy thrust; wears the spear down faster. **Agreed and built 2026-11-28 (decisions 9-16; merged untested in PR #108):** one thrust per click at 0.6× speed that nothing staggers out of; 200% → 437.5% of the thrust (half of Diablo 2's); Diablo 2's 3 eitr plus twice the thrust's stamina; Diablo 2's 46% → 25% chance of double wear; slows the creature hit 11% → 63% for 12 s (D2R), bosses too; red glow (**the whole spear since the play-test of 2026-11-30**), red flash, dark-red haze | v1 |
| | Odin's Dance | **Replaces Fend** (Krogon, 2026-11-29, §5b). **Built and tested in-game 2026-12-04/05 (`claude/adoring-darwin-0nriyi`, decisions 1-7, 19-25; merged in PR #115):** the atgeir's 360° spin with a spear, every enemy within 2.5 m once for 110% → 225% of a thrust, creatures only; held, it channels like Whirlwind (the hit pose turned by code, four turns a second at 10% of a spin each), walking at 65%, 5 eitr and a thrust's stamina a turn | v1 |
| | God's Rebuke | **Replaces Charged Strike** (Krogon, 2026-11-29, §5b). **Built and tested in-game 2026-12-05 (`claude/adoring-darwin-0nriyi`, decisions 8-18, 23, 26-32; merged in PR #115):** hold to brace 10 s behind the shield (block pose, locked facing, 65% walk through creatures); hits within 240° lose half their physical damage and charge the bash; a guarded hit that fills the stagger bar bashes instead (the mace's swing; 120°, 3 m, pure blunt, 100% → 180% / 200% → 360% of a thrust, a sure crit, knock-back except bosses) with a golden shockwave; 4 s cooldown; a gold glow with sparks on the shield | v1 |
| | Thunderstride | **Replaces Lightning Strike** (Krogon, 2026-12-05: "something more unique … like Odins dance that changes gameplay"; picked "storm-ride", named Thunderstride). **Agreed and built 2026-12-05 (`claude/lucid-dijkstra-5b9f7u`, decisions 1-12; tested in-game 2026-12-06, single player; merged in PR #118):** a tap of the skill button with a spear: you become a bolt and dash 12 → 24 m (by skill level; doubled after the play-test, decision 12) along the ground where the camera faces at 32 m/s, untouchable on the way (the game's dodge rule); creatures and players never stop it (bosses included), walls, trees, rocks, steep ground, cliff edges and deep water do; every enemy within 0.75 m of the path is struck once for 110% → 225% of a thrust (Odin's Dance's numbers), all lightning, creatures only; 9 → 28 eitr (Diablo 2's Lightning Strike's 9, +1 a level), a thrust's stamina, 10 s cooldown; the spear wears once; you vanish, a blue-white bolt and a crackling trail streak along the line and you reappear in a lightning burst, seen the same by everyone; no special rules in rips or against bosses | v1 |
| | Lightning Bolt | The javelin turns into lightning: all its damage becomes lightning. **Agreed and built 2026-11-28 (`claude/optimistic-ramanujan-acdyf8`, decisions 9–12; tested in-game 2026-11-28/29, single player; merged in PR #106):** the gold ghost spear wrapped in lightning, twice a thrown spear's speed, stops at the first hit; 75% → 200% of the throw's damage, all lightning; eitr D2's 6 + 0.25 plus the throw's stamina. **Sky strike added 2026-11-29 (`claude/trusting-tesla-f8nozb`, decisions 3-8; untested):** the ghost sticks, glows 0.5 s, then a bolt from the sky hits every enemy within 4 m for 25% → 100% of the throw as lightning; camera shake within 15 m (kept: the one skill effect of ours that shakes, 2026-12-04) | v1 |
| | Rán's Hook | **New (Krogon, 2026-11-28, decisions 17-26; replaces Poison Javelin, "too similar to plague javelin"; merged untested in PR #108):** a sea-green ghost spear on the throw's arc, on a line back to the hand, hits for 75% → 200% of the throw; a creature it hits within 15 → 50 m is dragged to about 2 m in front of you (about 20 m a second) and stunned 0.6 s (**1.2 s since Krogon's play-test of 2026-11-30**); a boss pulls you to it instead; eitr 9 → 13.75 (Shackle Shot's) plus the throw's stamina | v1 |
| | Plague Javelin | A spreading poison cloud where the javelin lands. **Agreed and built 2026-11-28 (decisions 9, 13–15, 17; tested in-game 2026-11-28/29, single player; merged in PR #106):** the ghost hits for 100% of the throw; a cloud spreads to 4 m over 3 s → 6.8 s (D2R's poison time), poisoning for 25% → 100% of the throw each second; eitr D2's 7 + 0.5 plus the throw's stamina | v1 |
| | Lightning Fury | The javelin bursts into lightning bolts on impact. **Built 2026-11-29 (`claude/trusting-tesla-f8nozb`, §5b and decisions 15-18; untested):** a straight blue-white javelin at 2× a throw's speed up to 50 m, 100% of the throw; each impact sends up to rank + 1 Dundr bolts at enemies within 9 m, through creatures for 9 m, 25% → 60% each; eitr 10 → 19.5 | v1 |

**Gungnir's Throw (basic, built 2026-11-28, decisions 2–8; tested in-game 2026-11-28/29, single player; merged in PR #106):** a "Basic" card above the three tabs, always learned, no points, put in a slot like any other skill; right click with a spear throws a see-through gold ghost copy of it (soft glow, faint trail) where the camera points, with the throw's stamina and damage, raising Spears; it sticks, then fades in about a second; the spear stays in hand; the Abyssal Harpoon's ghost doesn't pull. The javelin skills throw the same ghost (`docs/images/javelins_preview.png`).

27 skills: 22 `v1` or `reworked`, 5 `later` (Pierce and Lightning Fury moved to `v1` on 2026-11-29) (Forked Lightning and Wind Lance moved to `v1` on 2026-11-16, Strafe, Immolation Arrow and Venom Strike the same day, Snipe and Shackle Shot on 2026-11-18; the bow tab's nine all work, #70). **Removed 2026-11-15:** Magic Arrow, Fire Arrow, Cold Arrow, Exploding Arrow, Ice Arrow, Guided Arrow (bow); Slow Missiles (passive and magic); Power Strike (spear: "adds lightning damage", the plain kind of skill). The spear tab's list can still change in its own round (roadmap C6, #41).

**Before the overhaul (2026-10-30 to 2026-11-15), for the record:** Diablo 2's thirty skills.

| Tab | Skill | Valheim version | Status |
|---|---|---|---|
| Bow and Crossbow | Magic Arrow | Shoots without using an arrow, for the skill's cost; the damage turns into spirit damage as it levels | v1 |
| | Fire Arrow | Adds fire damage to the shot (fire arrow effects) | v1 |
| | Cold Arrow | Adds frost damage; the target is slowed (`Frost`) | v1 |
| | Multiple Shot | One shot splits into several arrows in a fan; uses one arrow | v1 |
| | Exploding Arrow | Fire damage in an area on impact | v1 |
| | Ice Arrow | Frost damage and a short freeze (`Immobilized`); bosses only slowed | v1 |
| | Freezing Arrow | Ice Arrow's freeze in an area | v1 |
| | Guided Arrow | The arrow homes in on the target (our own steering of the projectile) | later |
| | Strafe | A volley of arrows at several nearby targets | later |
| | Immolation Arrow | Exploding Arrow plus a burning patch on the ground | later |
| Passive and Magic | Critical Strike | Chance to deal double physical damage (crits are a new mechanic; the Barbarian's masteries reuse it) | v1 |
| | Dodge | Chance to avoid a melee hit while standing or attacking | v1 |
| | Avoid | Chance to avoid a projectile while standing or attacking | v1 |
| | Evade | Chance to avoid any hit while moving | v1 |
| | Inner Sight | Cast: nearby enemies glow and take more damage for a while | v1 |
| | Penetrate | Reworked (user, 2026-10-30): chance for a hit to ignore the creature's resistance to its damage type (a resistant or very resistant creature takes normal damage). **Not immunity; Critical Strike's chance curve** (user, 2026-11-11) | reworked |
| | Pierce | Chance for an arrow or javelin to pass through and hit the next enemy | later |
| | Slow Missiles | Enemy projectiles near you slow down (they belong to their shooter's game, so it needs messages) | later |
| | Sharpshooter | Replaces Decoy (2026-12-06): critical hit chance that builds every second until you crit | v1 |
| | Valkyrie | A tinted copy of a player character that fights for you | later |
| Javelin and Spear | Jab | A fast series of thrusts | v1 |
| | Power Strike | Adds lightning damage to the thrust | v1 |
| | Impale | One heavy thrust; wears the spear down faster | v1 |
| | Poison Javelin | The javelin leaves poison clouds along its path | v1 |
| | Lightning Bolt | The javelin turns into lightning: all its damage becomes lightning | v1 |
| | Plague Javelin | A spreading poison cloud where the javelin lands | v1 |
| | Charged Strike | The thrust releases small lightning bolts around the target. **To be replaced by God's Rebuke** (Krogon, 2026-11-29; designed, not built: §5b) | later |
| | Fend | Thrusts at several nearby enemies in turn. **To be replaced by Odin's Dance** (Krogon, 2026-11-29; designed, not built: §5b) | later |
| | Lightning Strike | The thrust releases chain lightning to nearby enemies | later |
| | Lightning Fury | The javelin bursts into lightning bolts on impact. **Designed 2026-11-29, not built: §5b** | later |

**Since 2026-12-06 (PR #122) all 27 skills are built** (Decoy replaced by Sharpshooter). Before: 19 skills built in the first version (18 `v1` and Penetrate `reworked`), 11 later, none dropped (corrected 2026-11-01: the earlier "10 later" was a miscount). With the tree rule in §4, a skill built before its prerequisite (for example Strafe before Guided Arrow) opens by level alone.

**Decoy and Valkyrie look (user, 2026-10-30): a tinted clone of the player character.** Proposed approach, to prove in a prototype: clone the player prefab without the `Player` part, as a creature on the players' side (like `Skeleton_Friendly`) with monster AI; its equipment visuals (`VisEquipment`, synced through the object's ZDO) copy the caster's body, hair and gear, and a tint marks it (`Corrupted.Tint`'s method). The player model already plays every humanoid attack, so the Valkyrie can fight with the vanilla attacks of the weapon she holds. Risk: parts of the player prefab may expect the `Player` component; other mods have built human NPCs on the player model (unverified which and how).

**The player-clone, as built for Valkyrie (2026-12-06, `claude/great-newton-ikhpot`; works, tested in-game alone, PR #122):** the `Player` prefab cloned with its `Player`, `PlayerController`, `Skills` and `Talker` parts swapped for our own `Humanoid` subclass (every `Character`/`Humanoid` field copied), our own `MonsterAI` subclass with the friendly skeleton's settings, and a look component. The game itself has player-model NPC support in `VisEquipment` (random NPC hair and beards when `m_isPlayer` is set on a non-player), which the clone turns off to set her braid. The network object stays non-persistent (as a player's), so it never changes owner and goes when its caster logs out. What a player has and a creature doesn't (bow draw, crossbow reload, armour, weapon skill) comes from the owner's game; details in `FEATURES.md` → Valkyrie. Decoy was replaced by Sharpshooter (Krogon, 2026-12-06); a later class's summons can reuse this.

Animations: thrusts, throws, bow shots and the cast all exist in vanilla (`spear_poke`, `spear_throw`, the bow's own draw and shot, `gpower` or an emote for Inner Sight). Jab needs the thrust replayed faster. **Corrected 2026-11-28 (game code, `ZSyncAnimation.SyncParameters`): the owner's animator speed is written to the character's network object and copied to every other game, so a speed change does sync with no message of ours** (Corruption's Swift already relies on it). Jab (2.5×) and Impale (0.6×) use it.

## 5b. Next spear round: Odin's Dance, God's Rebuke, Lightning Fury and Lightning Bolt's sky strike (designed, not built)

**Designed by Krogon with ChatGPT, handed over 2026-11-29** (on `claude/friendly-feynman-wfriwf`, decision 27 of its handoff). **Lightning Bolt's sky strike, Lightning Fury (and the Pierce passive it uses) built 2026-11-29 on `claude/trusting-tesla-f8nozb` (its handoff, decisions 1-19: Fury flies straight, not on the throw's arc, decision 15); Odin's Dance and God's Rebuke built and tested 2026-12-04/05 on `claude/adoring-darwin-0nriyi` and merged in PR #115 (its handoff, decisions 1-32: Odin's Dance channelled like Whirlwind, God's Rebuke's stance 10 s, its bash on the mace's swing with a golden shockwave).** **Their plan (game facts from the code, the questions to ask Krogon with recommended answers, prototypes, build steps): [`plan-odins-dance-gods-rebuke.md`](plan-odins-dance-gods-rebuke.md), written 2026-11-29; preview `docs/images/odins_dance_gods_rebuke_preview.png`.** The rest of this section were the instructions for the next classes round, on a new branch from `master`, after the Jab, Impale and Rán's Hook round is play-tested and merged. More skill designs are still coming (Krogon), so the tab's list isn't final. The design below is Krogon's text as given; the notes after it are Claude's, for the session that builds it.

**Changes to the spear tab:** Fend is replaced by **Odin's Dance**; Charged Strike is replaced by **God's Rebuke**; **Lightning Fury** is built; **Lightning Bolt** gets an extra mechanic.

### Krogon's design (as given, 2026-11-29)

**Lightning Bolt, extra mechanic:** a bolt called down from the sky onto the target, dealing lightning damage in an area around it. Use similar vfx for lightning damage to nearby enemies caught in the lightning bolt strike's area. Make the lightning bolt summoned from the sky epic and grand.

**For all three new skills:**
- Learnable from level 1, no prerequisites, cap at rank 20. Interpolate rank-scaled damage multipliers linearly, using the equipped spear's normal attack damage as the base.
- Right click activates the selected skill through the existing F1–F4 bindings. Left click and middle mouse keep their normal weapon behaviour outside God's Rebuke's active stance.
- Direct damage uses Orlog's existing on-hit path. Each creature's owner resolves damage and gameplay effects. Other players should see the major animations and hit effects.
- Vanilla Valheim assets and animations. Odin's Dance and God's Rebuke require a weapon with a spear thrust. Lightning Fury uses the same weapon eligibility as Gungnir's Throw. God's Rebuke requires an equipped shield; if no shield is equipped but one is on the hotbar, activating God's Rebuke equips it.

**Odin's Dance** (replaces Fend): sweep the spear around yourself to hit enemies on every side.
- One right click plays `atgeir_secondary` at 1.1× with the spear in hand. Resolve a 360° sweep within 2.5 m of the Amazon at the animation's attack frame. Hit each enemy once, including enemies behind you, with no target cap.
- Deal 110% → 225% of normal thrust damage per enemy, keeping the spear's damage types. No extra stagger or knockback. Bosses use their normal defenses.
- Costs 5 eitr and one normal thrust's stamina per sweep. No cooldown. Normal durability wear per enemy hit.
- Look: a short amber-and-red streak from the spear tip and a brief glowing ground ring at the sweep's edge.

**God's Rebuke** (replaces Charged Strike): brace behind a shield, take pressure from the front and sides, and turn a full stagger bar into a shield bash.
- Hold right click to raise the shield, with a temporary spectral shield copy in front **or** a holy golden glow on the equipped shield. The spear stays in hand.
- Lock the Amazon's facing at activation while the camera can still move. Movement at 65% speed, passing through creatures but still colliding with terrain and structures. Normal attacks, throws and other skills are suppressed during the stance.
- Guard a 240° arc centred on the locked facing. Prevent 50% of the physical damage of eligible direct attacks that would hit inside that arc, physical projectiles included. Rear hits, elemental damage and damage over time follow the normal rules. On mixed hits, guard only the physical part.
- Eligible hits build the stagger bar. Track the physical damage actually prevented during the stance separately, for the bash. When an eligible hit fills the bar, consume the stagger and bash once automatically instead of staggering. A normal stagger from an unguarded hit interrupts the stance.
- The bash: once, in a 120° frontal arc out to 3 m. Each enemy hit once, for pure blunt damage, and ordinary enemies are knocked back. It is a guaranteed critical; its final multiplier is 100% → 180% of normal thrust damage at minimum charge and 200% → 360% at full charge, interpolated as the absorbed damage rises from zero to 35% of the Amazon's max health. The listed damage already includes the critical, so the passive Critical Strike roll is skipped.
- Boss attacks can charge the guard. Bosses take bash damage with their normal defenses and are immune to its knockback.
- Costs 4 → 8.75 eitr and one normal thrust's stamina on entry. The stance ends on the bash, on release, or after 5 s; a 4 s cooldown starts when it ends. Releasing early gives no bash. Cleared on death or weapon swap; facing, movement, collision and input are restored on every way out.
- Look: a vanilla shield block pose and the closest vanilla shield bash or parry follow-through. Each absorbed hit flashes warm gold on the shield; a brighter impact when the bash fires.

**Lightning Fury**: throw one electrified ghost javelin into a pack and send out a burst of piercing lightning bolts from every impact. Match the feel of Diablo II's Lightning Fury with Valheim's own effects ([Arreat Summit](https://classic.battle.net/diablo2exp/skills/amazon-javelin.shtml), [Amazon Basin](https://www.theamazonbasin.com/wiki/index.php/Lightning_Fury)). Priorities: the throw into a dense pack, the simultaneous spray of bolts, and repeated bursts after a successful Pierce.
- One right click uses Gungnir's Throw at normal speed and its trajectory. The ghost becomes a thick, bright blue-white lightning javelin in flight. A direct creature hit deals 100% of normal throw damage with the spear's normal damage types.
- Every creature or solid-terrain impact emits a burst; at natural range expiry, a final burst if the javelin is still in flight. Find hostile creatures within 9 m of the burst and fire one bolt toward each, up to rank + 1 bolts per burst (2, 6, 11 and 21 at ranks 1, 5, 10 and 20 with enough targets). Closest targets first when over the cap. The creature struck by the javelin can receive one of the bolts.
- Each bolt is aimed at its target's position when fired, then travels straight through creatures, stopping at solid terrain or after 9 m. 25% → 60% of normal throw damage as lightning per bolt hit. One bolt can hit several creatures, once each; a creature can be hit by different bolts and different bursts. Handle the impact target explicitly so an overlapping spawn collider can't make every outgoing bolt hit it for free.
- The javelin uses the shared Pierce passive when available: each new impact after a successful pierce makes its own full burst, including a wall behind the pack. While Pierce is unbuilt, the javelin stops on its first collision. Bolts pierce creatures by themselves and never spawn further bursts.
- Costs 10 + 0.5 × (rank − 1) eitr and one normal throw's stamina per cast. Normal throw recovery, no extra cooldown. Bosses take the normal direct and lightning hits with their usual defenses. No crowd control.
- A crowded pack should visibly produce more bolts than a lone target.

**Verify before handing back (Krogon's list):**
- Build the mod and report which checks could be run.
- Odin's Dance hits enemies behind the caster exactly once.
- God's Rebuke leaves rear hits unguarded and bashes once when an eligible hit fills the stagger bar; releasing early restores normal controls.
- Lightning Fury against a lone target, a dense pack, and a wall beside a pack. If Pierce is available: a javelin passing through two creatures and striking a wall makes three separate bursts.

### Claude's notes for the session that builds it (open points to ask Krogon first)

1. **Lightning Bolt's sky strike has no numbers yet:** the area's radius, its lightning damage (% of the throw), whether it replaces or adds to the javelin's own hit, its eitr, and whether it strikes on every hit or only on a creature. A preview picture of the "epic and grand" strike before building.
2. **God's Rebuke's look:** the spectral shield copy or the golden glow on the equipped shield (the design allows either).
3. **God's Rebuke, game facts to check in the code first:** how the player's stagger bar fills (Valheim's own stagger damage and limit), how a hit's side is known (its direction) and how to split a mixed hit; "passing through creatures" means changing the player's collision with creatures only, which needs a prototype; the 5 s / 4 s timers and the hotbar shield swap.
4. **Odin's Dance's wear:** the game wears a melee weapon once per swing that hits anything (Attack.DoMeleeAttack, 1.0.14 code), so "per enemy hit" is extra wear on top of the game's; confirm it's wanted.
5. **Lightning Fury depends on Pierce** (a passive, not built; #44). Until it is, the javelin stops at its first collision, so the "two creatures and a wall, three bursts" check waits for Pierce. Ask whether Pierce should be built in the same round.
6. **Numbers' sources** (CLAUDE.md: never guess): God's Rebuke's 4 → 8.75 eitr is Diablo 2's Charged Strike mana and Lightning Fury's eitr and bolt counts are Diablo 2's (`data/d2-reference/amazon_levels.csv`); the rest (shares, 9 m, 2.5 m, 3 m, 240°, 120°, 65%, 35%, 5 s, 4 s) are Krogon's decisions of 2026-11-29.
7. **Overlaps to keep an eye on:** Lightning Fury's bolts against the bow tab's Forked Lightning (forks from the struck enemy) and Thunderstride (Lightning Strike remade as a lightning dash, Krogon 2026-12-05); Odin's Dance's 360° sweep against Jab (none: Jab is a single-target flurry).
8. **Each needs** an icon in `tools/make_skill_icons.py` (Lightning Fury has one), its rows in `tools/make_orlog_tables.py`, pure unit-tested rules, one Harmony patch class each with `Safe.Run`/`Safe.Report`, a `docs/mod-compatibility.md` check, a preview of each new look, and training-dummy play-test steps on the phone page.
9. **One decision round per session** (CLAUDE.md): this may be more than one round. Ask Krogon which skills go first.

## 5a. Choosing a class: the class stone

Decided (user, 2026-10-30): **a class is chosen at the spawn area** (the `StartTemple` location in the Meadows, where the boss trophies go), at **a new stone structure that blends in** with the area's standing stones.
- Name (user, 2026-10-30): the **Orlog stone** (*örlög*, fate).
- **Built 2026-11-01, reworked 2026-11-02 after the play-test** (user; `FEATURES.md` → Orlog stone and class choice): a copy of the game's Vegvisir, about twice a trophy stone's height, blue runes, 3 m behind the Eikthyr trophy stone, raven on the ground beside it; server-confirmed once per world; without the classes UI, using it twice chooses the only class. Works (third play-test 2026-11-02); the look will be redesigned later (user).
- Proposed build: cloned from the start area's own stone prefabs (same mesh and material, no new model), placed once per world beside the trophy stones by the server (the start temple's position comes from the world's location list; the stone is a persistent object like the rip heart).
- Interact (E) to open the class choice (UI from the UI session); a character without a class gets a raven hint the first time it spawns, as the Riftforge's raven does.
- ~~**Changing class** (user, 2026-10-30): possible at the Orlog stone, for a cost.~~ **Off the plan** (Krogon, 2026-12-07).

## 6. Barbarian (off the plan since 2026-12-07)

**Krogon, 2026-12-07:** no new classes for now, and no changing class at the stone ("There is already lots to develop and im not sure if i will want to continue development into new classes"). §6 and §7 stay as reference only.

| Tab | Skill | Valheim version | Animation | Status |
|---|---|---|---|---|
| Combat Masteries | Blade / Axe / Mace / Polearm / Spear Mastery | Damage % for weapons of that Valheim skill (D2's attack rating has no counterpart; crit only if crits are added) | — | v1 |
| | Throwing Mastery | Damage % for thrown spears (and bombs?) | — | v1 |
| | Increased Stamina | Max stamina | — | v1 |
| | Iron Skin | Armour % | — | v1 |
| | Increased Speed | Movement speed % (within the 35% cap in `affix_caps.csv`) | — | v1 |
| | Natural Resistance | Fire, frost, lightning and poison resistance % (the % resistance system planned for affixes, 75% cap) | — | v1 |
| Warcries | Howl | Nearby creatures flee for a while; bosses immune | Emote | v1 |
| | Taunt | A creature targets you and deals less damage (talisman provoke code) | Emote | v1 |
| | Shout | Armour buff for players in range | Emote | v1 |
| | Battle Cry | Nearby enemies take more and deal less damage | Emote | v1 |
| | Battle Orders | Max health, stamina and eitr for players in range | Emote | v1 |
| | Battle Command | +1 to all class skills for players in range | Emote | v1 |
| | War Cry | Damages and staggers nearby enemies | Emote | v1 |
| | Grim Ward | A placed totem (tinted vanilla prop) that scares creatures away; D2 needs a corpse, Valheim bodies vanish | Emote | reworked |
| | Find Potion, Find Item | D2 uses them on corpses; Valheim has none. Possible rework: an extra roll on the drop table of the next kill | — | reworked or dropped |
| Combat Skills | Bash | Strong hit with extra damage and knockback | Weapon's own secondary | v1 |
| | Stun | Hit always staggers | Weapon's attack | v1 |
| | Concentrate | Attacks can't be interrupted; extra damage and armour while attacking | Weapon's attack | v1 |
| | Berserk | Damage turns into spirit damage; armour drops to 0 for a few seconds | Weapon's attack | v1 |
| | Leap | Jump to the aimed spot; knock back enemies on landing | Vanilla first (`knife_secondary` slowed, plus a push), new clip later | v1 |
| | Leap Attack | Leap plus an area hit on landing | As Leap, then a heavy secondary | v1 |
| | Whirlwind | Hold to spin through enemies while moving, hitting everything; drains the skill resource | Looped `atgeir_secondary` first; new clip if it looks wrong with other weapons | v1 (signature skill) |
| | Double Swing, Frenzy | Need two weapons. Valheim has no dual wielding, but Berserkir axes and Skoll and Hati are dual items: limit both skills to them. Frenzy: each hit raises attack and movement speed for a while | Their own attacks | later |
| | Double Throw | Throw two spears | `spear_throw` | later |

## 7. Paladin (off the plan since 2026-12-07)

- **Auras** (one active at a time, as in D2): a status effect in a radius. Buffs for players (Might, Defiance, Prayer, Vigor, Meditation, the resist auras, Salvation) are straightforward; pulses on enemies (Holy Fire, Holy Freeze, Holy Shock, Sanctuary, Conviction) reuse elemental damage and effects.
- **Holy damage = spirit**, which Valheim's undead are weak to already.
- **Combat:** Zeal (rapid strikes), Charge (dash and hit), Sacrifice, Vengeance (elemental damage on hits), Holy Bolt (spirit projectile that heals allies), Blessed Hammer (spiralling projectile, new effect), Fist of the Heavens (lightning from the sky), Holy Shield. **Smite** is a shield bash: Valheim has none, so it needs a new animation. **Conversion** can use Valheim's taming. **Redemption** needs corpses: rework or drop.

## 8. Build order (proposed)

Each step is play-tested before the next.
1. **Levels:** XP from kills, sharing, level-up, D2 attributes with their effects, respec item. The XP bar and spending window come from the UI session (§9).
2. **Class choice, the tree rules and the Amazon's passives:** Critical Strike, Dodge, Avoid, Evade (no casting, animations or networking).
3. **Arrow modes:** the ability bar, cost and cooldowns, and the v1 bow skills; Inner Sight.
4. **Spear skills:** Jab, Power Strike, Impale, then the javelins (Poison, Lightning Bolt, Plague).
5. **The Amazon's `later` skills**, one by one. 6. ~~**Barbarian.** 7. **Paladin** (if wanted).~~ Off the plan since 2026-12-07; the Amazon's 27 skills are all built (PR #122).

Before step 1: check `docs/mod-compatibility.md` for every game method we'll patch (`Character.Damage` and `Character.RPC_Damage` are already patched by Corruption).

## 9. UI split (user, 2026-10-30)

The **XP bar and the skills panel** are built in the UI overhaul session (`claude/ui-overhaul`, CraftingOverhaul). This plugin owns the rules and the data and gives the UI what it needs through a small public API read by reflection (the same pattern as the character sheet reading EquipmentAndQuickSlots' JSON API), so CraftingOverhaul has no hard dependency:
- **Read:** class, level, XP and XP for the next level, unspent stat and skill points, attribute values, the skill table (tab, row, column, name, icon, required level, prerequisites, max points, status), each skill's hard points and effective level (with +skills and synergies).
- **Skill bar:** the 4 slots' skills and hotkeys, which slot is on the skill button, each slot's usable/cost/cooldown state.
- **Do:** spend a stat point, spend a skill point (refused with a reason when the rules say no), respec, put a skill in a slot or clear it.
- **Events:** level-up and points-changed, so the panel can refresh without polling.

**The full brief for the UI session, with the exact API contract (version 1) (its demo-data mode was removed 2026-11-13): [`classes-ui-brief.md`](classes-ui-brief.md).** Changes to the contract go there, in `master`.

### HUD layout (user, 2026-10-30)

Reference images (Elden Ring): `docs/images/hud_reference_bars.jpg` (bars), `docs/images/hud_reference_skills.jpg` (four slots in a cross).
- **Health, eitr and stamina bars together, horizontal, at the bottom centre** of the screen, Dark Souls / Elden Ring style: health on top, eitr in the middle, stamina at the bottom, in Valheim's colours (health red, eitr blue, stamina yellow). A general HUD change for every player; the class only makes eitr matter.
- **The 4 skill slots at the bottom left**, where vanilla's health display was, laid out as a cross like the reference.
- Proposed details for the UI session to settle: bar length grows with the maximum (as in the reference), up to a cap; the eitr bar shows only when there is eitr (always, for a character with a class); a new place for the food icons, which sit beside vanilla's health display; the slot on right click is highlighted; cost, cooldown and greyed-out state on each slot; the slot's hotkey on it. To check against what vanilla already shows near the bottom centre (e.g. the sailing controls, the mount's stamina) and against EquipmentAndQuickSlots' own quick-slot bar on the HUD.

## 10. Open questions (for the user)

1. ~~Own levels vs EpicMMOSystem~~ **Answered 2026-10-30:** our own.
2. ~~Skill resource~~ **Answered 2026-10-30:** eitr for every skill that costs mana in D2, with the eitr redesign in §4. Open: its numbers.
3. **Numbers:** ~~D2 rules or not~~ **answered 2026-10-30:** D2's rules, all changeable in config. XP: slow, like classic WoW, with the user's levelling guide per boss (§3). Still open: how attribute and skill values scale from D2 to Valheim stats.
4. ~~Choosing a class~~ **Answered 2026-10-30:** at the Orlog stone at the spawn area (§5a). Changing class: off the plan (2026-12-07).
5. ~~Casting~~ **Answered 2026-10-30:** D2 layout, a 4-slot skill bar with its own hotkeys; right click fires the skill for every weapon; block and parry move to a rebindable key; the skill button is rebindable too (§4).
6. ~~Names~~ **Answered 2026-10-30:** D2's class and skill names; the class stone is the Orlog stone; the plugin name doesn't matter (working name Orlog).
7. ~~Vanilla skills~~ **Answered 2026-10-30:** keep levelling by use.
8. ~~Death penalty~~ **Answered 2026-10-30:** Valheim's own skill loss only; no XP loss.
9. ~~Tree layout~~ **Answered 2026-10-30:** D2's three tabs, with level tiers instead of broken prerequisite chains and upgrade choices later (§4). **Changed 2026-11-15:** no tree; three tabs of nine cards, any skill from level 1 (§4, §5).
10. ~~Javelins~~ **Answered 2026-10-30:** spectral copy.
11. ~~Penetrate~~ **Answered 2026-10-30:** ignore the creature's resistance to the hit. Open: immunity too?
12. ~~Decoy and Valkyrie looks~~ **Answered 2026-10-30:** a tinted clone of the player character (feasibility to prove).
13. ~~Arrow modes~~ **Answered 2026-10-30:** no modes; the chosen skill fires on the skill button, normal shots stay on the attack button (§4).
