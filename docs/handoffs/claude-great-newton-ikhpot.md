# Handoff: `claude/great-newton-ikhpot`

**Written:** 2026-12-06 (`/handoff`); merge noted the same day by the coordinator. Started from `master` (`c3595e3` and the coordinator's update after PR #120). **Merged into `master` as PR #122** (merge commit `ed50921`), with Orlog 0.16.0, Corruption 0.15.0 and CraftingOverhaul 0.11.0.

## Stage

*Merged* (PR #122, 2026-12-06). Krogon's single-player play-test passed every step; two players left for the group evening (`PLAYTEST.md` → Session 2, 2j step 15).

## Purpose

C7 part 2 ([#44](https://github.com/krogon-games/JotunnModStub/issues/44)): **Valkyrie** on the Amazon's Passive and Magic tab, a gold-armoured copy of a player character that fights for you (the player-clone prototype and the skill); and **Sharpshooter**, Diablo 3's passive, replacing Decoy (decision 16). With them every Amazon skill is built.

## Done

Confirmed by Krogon in game (single player, 2026-12-06, phone page: all 40 steps Pass, no notes; "I love the look and feel of the valkyrie", "everything looks good"):
- **Valkyrie:** the prototype (`vk-p1`…`vk-p5`), the skill (`vk-1`…`vk-17`) and her behaviour from decision 17 (`ai-1`…`ai-10`).
- **Sharpshooter** (`ss-1`…`ss-8`).

## Half-done and known issues

As built (`FEATURES.md` → Valkyrie, Sharpshooter); two players untested:
- **Valkyrie:** the player prefab run as a creature (`ValkyriePrefab`, `ValkyrieCharacter`, `ValkyrieAI`); the cast, weapon copy, taunt, look, kill credit, her owner's passives; her behaviour from decision 17 (roam, follow, 40 m leash, attackers of the owner first, taunt when it matters, giving up on what a spear can't reach, backing off with a bow). Rules in `ValkyrieRules`. Corruption: her weapon's affixes work on her hits, kills and attack speed; corrupted creatures fight her (`ValkyrieLink`).
- **Sharpshooter:** the bonus, grace window and buff icon (`SharpshooterState`); Decoy and its icon removed.
- The prototype question (does the player body work as a creature) passed alone; other players' games untested.
- Claude's choices, all in `amazon_skill_values.csv` or named constants: her attack pacing (0.25 s melee, 0.2 s shots), 30 m shooting reach, skin and hair colours, sounds (Dvergr shout, the player's spawn and leave sounds), the see-through shader (named in the log); decision 17's numbers (8 m roam, 12 m follow, 60 m / 8 s reappear, 8 m for unaware creatures, 6 s threat memory, 4 m back-off, 10 s give-up).
- Known limits: other players' see-through Valkyrie doesn't show her armour's painted-on parts; in a world with a world level above 0 she also gets the game's creature armour; Sharpshooter's bonus builds by real time on your own game.
- Installed for checks, outside the repository: `ilspycmd` 8.2 (global .NET tool) and EquipmentAndQuickSlots 3.2.2, AdventureBackpacks 2.4.11, PlantEasily 2.3.1 from Thunderstore in the scratch folder. No overlap with the new patches (`docs/mod-compatibility.md`).

## Decisions

Krogon's references (2026-12-06): Diablo 2's Valkyrie icon (a white horned helmet on dark brown) and her in-game look (full gold plate, horned helmet). Krogon: "treat everything as we're building the final product, not for 'good enough for now'".

1. **2026-12-06 (round):** this round is Valkyrie only, on `claude/great-newton-ikhpot` (answered the round's questions on it).
2. **2026-12-06 (V1): the look** ("★"): a woman warrior with long braided hair, always in the same gold armour put together from the game's own gear (the Drake Helmet, the Bronze Plate Tunic and Leggings), tinted pale gold with a soft glow and a small light; not see-through for her owner; hover name "*Name*'s Valkyrie". The armour is looks only.
3. **2026-12-06 (V2): one at a time** ("★"): she stays until killed; casting again replaces her at full health; she leaves when you log out or die.
4. **2026-12-06 (V3): health and dying** ("★"): **100% → 400% of your max health** (skill level 1 → 20, Diablo 2's ×4 growth, 528 → 2,200); her armour equals yours; no healing over time; she can die, fading in a gold flash, no drops, no body.
5. **2026-12-06 (V4): a taunt of her own** (over the recommended "no taunt"; Krogon: "Decoy will be replaced/reworked. Give Valkyrie a taunt ability that she can cast on a 15 second cooldown. Like a red burst of light from her body in all directions."): she casts it herself every **15 s**, a **red burst of light from her body in all directions**, drawing creatures onto her. Otherwise creatures fight her as they fight a tame; bosses, rip creatures and corrupted creatures fight her too. (Radius, how long it holds, bosses: answered in decision 15; when she uses it: decision 17.)
6. **2026-12-06 (V5): who she fights** ("★"): only creatures hostile to players; never harmless animals, tames, players or buildings; enemies within about 20 m of you.
7. **2026-12-06 (V6): her weapon** ("★ with 1 change. she can wield a bow, crossbow or spear. she copies the weapon and its affixes."): **a copy of your bow, crossbow or spear, with its affixes**, using that weapon's normal attacks and animations; no shield, no blocking, no skills; your weapon doesn't wear. (Which one when you hold something else, and her arrows: answered in decision 15.)
8. **2026-12-06 (V7): her damage** ("★ with 1 change … The weapon carries same affixes."): each hit **60% → 150% of the weapon's normal hit** (skill level 1 → 20), in its own damage type; bosses full damage; **the copied weapon's affixes work on her hits** (over the recommended "no affixes"); she gets your Critical Strike, Dodge, Avoid and Evade chances (Diablo 2's).
9. **2026-12-06 (V8): her kills are yours** ("★"): your XP, your loot (the personal-loot lock), your boss kill.
10. **2026-12-06 (V9): following** ("★"): she follows you like a tame told to follow; more than 40 m away (portal, boat, a fast run), she reappears beside you in a gold flash with the health she had. (Replaced by decision 17's leash.)
11. **2026-12-06 (V10): casting, cost and cooldown** ("★ except cost and cooldown. make it expensive. 50 eitr and 1 minute cooldown"): quick cast from her slot key, no weapon needed; the game's Forsaken-power raise; she appears about 2 m in front of you in a pillar of gold light with a sound. **50 eitr** (every skill level; replaced by decision 15: 10 → 29) and a **60 s cooldown**.
12. **2026-12-06 (V11): other players' Valkyries are see-through** ("★ Since all players will play amazon, they will have their own valkyries. Other player's valkyries should be made transparent."): each player sees their own Valkyrie solid and everyone else's transparent; otherwise everyone sees the same (her, the flash, the light); players can't hurt her and she never hurts them.
13. **2026-12-06 (V12): no special rules in rips or against bosses** ("★").
14. **2026-12-06 (V13): the icon from Diablo 2's** ("Icon changed - from from D2"): a white horned helmet on dark brown, drawn by Claude in `tools/make_skill_icons.py` to match our other icons.

15. **2026-12-06 (F1-F7): "F1-F7 all ★ except F6. Make it 10 Eitr for now and scaling +1 Eitr per level."** F1 the taunt: on arrival and then every 15 s with an enemy near, 16.5 m (Inner Sight's reach), holds 3 s (Dota 2's Berserker's Call), bosses too. F2: the bow, crossbow or spear in your hands, else the strongest of those in your bag, none refuses the cast; she keeps it until the next cast. F3: copies of the arrows or bolts you'd shoot, never yours; none: wood arrows or bone bolts. F4: her hit is the hit you'd make with that weapon (your skill, its affixes) times her share. F5: Life Steal and Bloodforged heal her, Fenrir and Swift speed her; parry, stamina and durability affixes do nothing on her; enemy-side affixes work as on yours. F6 (changed): **eitr 10 + 1 per skill level (10 → 29)**, replacing decision 11's 50; the 60 s cooldown stays. F7: other players' Valkyries about 40% visible.

16. **2026-12-06: Sharpshooter replaces Decoy** (Krogon: "We are replacing Decoy with a Diablo 3 demon hunter passive called Sharpshooter. Gain 4% Critical Hit Chance every second. This bonus is reset 1 second after you successfully critically hit", with his level 1-20 table: crit gain +4% / +6% / +8.5% / +11% / +14% a second and a grace window of 1.0 / 1.2 / 1.5 / 1.8 / 2.0 s at skill levels 1 / 5 / 10 / 15 / 20). His answers to S1-S9 ("All ★"): S1 the table exactly, even steps between its levels; S2 the bonus adds to Critical Strike's chance (0% without points), the total capped at 100%, the bonus itself building to 100%; S3 it builds all the time, in and out of a fight; S4 after the first crit every hit keeps the full bonus for the grace window, then it drops to 0 and builds again; crits in the window don't extend it; S5 the same hits as Critical Strike (any weapon, creatures only; a crit doubles physical damage only); S6 the Valkyrie's crits use only Critical Strike's chance and never reset the bonus; S7 a buff icon showing the bonus ("Sharpshooter 36%"), gold during the grace window, the game's crit effect as usual, a top-left message with devcommands on; S8 the name Sharpshooter, an icon by Claude (an eye in a narrowing crosshair, gold); S9 dying and logging out reset it to 0. Built on this branch (part of #44).

17. **2026-12-06: more advanced AI for the Valkyrie** (Krogon: "I think you nailed it in a lot of aspects. I love the look and feel of the valkyrie. i would love to see some more advanced AI behavior though. Also, when nothing is happening and the valk is idle, let her roam around a little instead of standing right next to me. once I move a certain distance away from her, she responds. She should have a leash of say 40 meters or so. if an enemy is attacking it, valk should prioritise killing or taunting it away from me. please think through likely scenarios and then implement the behaviours."): a **40 m leash** (she never chases past it and runs back; replaces decision 10's "reappears past 40 m": she now reappears only when stuck outside the leash for 8 s or more than 60 m away); idle **roaming** near you; **an enemy attacking you comes first**, then one attacking her, and her taunt is used to pull it off you. The scenarios and numbers Claude chose for it are in `FEATURES.md` → Valkyrie → Behaviour.

## Playtest

Checklist: `docs/playtests/claude-great-newton-ikhpot.md`, also on the phone page under "This round": `vk-p1`…`vk-p5` (the prototype, first), `vk-1`…`vk-17`, her behaviour `ai-1`…`ai-10`, Sharpshooter `ss-1`…`ss-8`. Two-player steps are listed there for the group evening.

Passed 2026-12-06 (single player): every step, marked on the phone page, and came off it. Feedback: on the first build, "I love the look and feel of the valkyrie" (led to decision 17); then "everything looks good". Two players: `PLAYTEST.md` → Session 2, 2j step 15 (`mpe-2j-15` on the phone page).

## Open questions for Krogon

None.

## Next steps

1. Two players at the group evening (2j step 15).

## Checks

`/handoff`, 2026-12-06: **Build** PASS (882 tests; CraftingOverhaul, Corruption and Orlog build). **Version:** gameplay changed, bump needed at merge (Orlog, Corruption, CraftingOverhaul); none changed here. **Multiplayer sync:** read in code, not tested: her network object carries her owner, name, armour, max health and taunts (`orlog_valkyrie_*` keys); taunts and flashes go through the registered `Orlog_ValkyrieTaunt` and `Orlog_ValkyrieFlash` messages; her prefab is registered in `OnVanillaPrefabsAvailable`; Sharpshooter is local. **Assets and names** PASS (`Sharpshooter.rgba` embedded in Orlog too; vanilla prefab names checked in the game dump). **FEATURES.md** PASS. **In-game:** solo passed (all 40 steps, 2026-12-06); two players to do.

## Merge notes

**Merged** (PR #122, 2026-12-06, merge commit `ed50921`), on Krogon's word ("Merge this branch into master using a pull request. Raise the version of gameplay changed"). Versions raised on the branch before the PR: **Orlog 0.15.0 → 0.16.0, Corruption 0.14.0 → 0.15.0, CraftingOverhaul 0.10.0 → 0.11.0**. Decisions 1–17 copied into `docs/DECISIONS.md` by the coordinator; [#44](https://github.com/krogon-games/JotunnModStub/issues/44) closed. The branch is **safe to delete** once the coordinator's update is merged.
