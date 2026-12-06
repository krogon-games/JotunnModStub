# Handoff: `claude/great-newton-ikhpot`

**Written:** 2026-12-06 (started). Started from `master` (`c3595e3` and the coordinator's update after PR #120). No PR yet.

## Stage

*Waiting for Krogon's playtest* (built 2026-12-06; F1-F7 built as recommended until he answers).

## Purpose

C7 part 2 ([#44](https://github.com/krogon-games/JotunnModStub/issues/44)): **Valkyrie** on the Amazon's Passive and Magic tab: a gold-armoured copy of a player character that fights for you. Decoy is not in this round (Krogon: it will be replaced or reworked).

## Done

Nothing confirmed in game yet.

## Half-done and known issues

- **Built, untested** (`FEATURES.md` → Valkyrie): the player prefab run as a creature (`ValkyriePrefab`, `ValkyrieCharacter`, `ValkyrieAI`), the cast, weapon copy, taunt, look and her rules (`ValkyrieRules`, 11 tests; 874 pass). Corruption: her weapon's affixes work on her hits, kills and attack speed; corrupted creatures fight her (`ValkyrieLink`).
- The prototype's question (does the player body work as a creature everywhere) is play-test part 1 (`vk-p*`); no game here to try it.
- Claude's choices: a 0.25 s pause between her melee attacks and 0.2 s between shots; she shoots from up to 30 m; her skin and hair colours; the taunt's Dvergr shout, her arrival sound (the player's spawn sound) and the leave sound (the player's leave sound); the see-through look uses the plainest see-through shader the game has (named in the log).
- Known limits: other players' see-through Valkyrie doesn't show her armour's painted-on parts (the helmet and weapon models do); in a world with a world level above 0 she also gets the game's creature armour.
- Installed for the check, outside the repository: `ilspycmd` 8.2 (global .NET tool) and the three group mods from Thunderstore in the scratch folder. No overlap with the new patches (`docs/mod-compatibility.md`).

## Decisions

Krogon's references (2026-12-06): Diablo 2's Valkyrie icon (a white horned helmet on dark brown) and her in-game look (full gold plate, horned helmet). Krogon: "treat everything as we're building the final product, not for 'good enough for now'".

1. **2026-12-06 (round):** this round is Valkyrie only, on `claude/great-newton-ikhpot` (answered the round's questions on it).
2. **2026-12-06 (V1): the look** ("★"): a woman warrior with long braided hair, always in the same gold armour put together from the game's own gear (the Drake Helmet, the Bronze Plate Tunic and Leggings), tinted pale gold with a soft glow and a small light; not see-through for her owner; hover name "*Name*'s Valkyrie". The armour is looks only.
3. **2026-12-06 (V2): one at a time** ("★"): she stays until killed; casting again replaces her at full health; she leaves when you log out or die.
4. **2026-12-06 (V3): health and dying** ("★"): **100% → 400% of your max health** (skill level 1 → 20, Diablo 2's ×4 growth, 528 → 2,200); her armour equals yours; no healing over time; she can die, fading in a gold flash, no drops, no body.
5. **2026-12-06 (V4): a taunt of her own** (over the recommended "no taunt"; Krogon: "Decoy will be replaced/reworked. Give Valkyrie a taunt ability that she can cast on a 15 second cooldown. Like a red burst of light from her body in all directions."): she casts it herself every **15 s**, a **red burst of light from her body in all directions**, drawing creatures onto her. Otherwise creatures fight her as they fight a tame; bosses, rip creatures and corrupted creatures fight her too. (Radius, how long it holds, bosses: see Open questions.)
6. **2026-12-06 (V5): who she fights** ("★"): only creatures hostile to players; never harmless animals, tames, players or buildings; enemies within about 20 m of you.
7. **2026-12-06 (V6): her weapon** ("★ with 1 change. she can wield a bow, crossbow or spear. she copies the weapon and its affixes."): **a copy of your bow, crossbow or spear, with its affixes**, using that weapon's normal attacks and animations; no shield, no blocking, no skills; your weapon doesn't wear. (Which one when you hold something else, and her arrows: see Open questions.)
8. **2026-12-06 (V7): her damage** ("★ with 1 change … The weapon carries same affixes."): each hit **60% → 150% of the weapon's normal hit** (skill level 1 → 20), in its own damage type; bosses full damage; **the copied weapon's affixes work on her hits** (over the recommended "no affixes"); she gets your Critical Strike, Dodge, Avoid and Evade chances (Diablo 2's).
9. **2026-12-06 (V8): her kills are yours** ("★"): your XP, your loot (the personal-loot lock), your boss kill.
10. **2026-12-06 (V9): following** ("★"): she follows you like a tame told to follow; more than 40 m away (portal, boat, a fast run), she reappears beside you in a gold flash with the health she had.
11. **2026-12-06 (V10): casting, cost and cooldown** ("★ except cost and cooldown. make it expensive. 50 eitr and 1 minute cooldown"): quick cast from her slot key, no weapon needed; the game's Forsaken-power raise; she appears about 2 m in front of you in a pillar of gold light with a sound. **50 eitr** (every skill level) and a **60 s cooldown**.
12. **2026-12-06 (V11): other players' Valkyries are see-through** ("★ Since all players will play amazon, they will have their own valkyries. Other player's valkyries should be made transparent."): each player sees their own Valkyrie solid and everyone else's transparent; otherwise everyone sees the same (her, the flash, the light); players can't hurt her and she never hurts them.
13. **2026-12-06 (V12): no special rules in rips or against bosses** ("★").
14. **2026-12-06 (V13): the icon from Diablo 2's** ("Icon changed - from from D2"): a white horned helmet on dark brown, drawn by Claude in `tools/make_skill_icons.py` to match our other icons.

## Playtest

Checklist: `docs/playtests/claude-great-newton-ikhpot.md` (`vk-p1`…`vk-p5`, then `vk-1`…`vk-17`), also on the phone page under "This round". Two-player steps listed there for the group evening.

## Open questions for Krogon

Asked 2026-12-06, built as recommended until answered: F1 the taunt (16.5 m, holds 3 s, bosses too, first on arrival), F2 the weapon when you hold none of the three (strongest in the bag; kept until the next cast), F3 her arrows (copies of yours, else wood arrows/bone bolts), F4 her hit = your hit with that weapon, F5 which affixes go to her, F6 50 eitr out of reach until about level 24, F7 others' Valkyries about 40% visible.

## Next steps

1. Krogon's answers to F1-F7; change what he changes.
2. His play-test (part 1 first); fix what fails.
3. `/handoff`.

## Checks

Not run yet (`/handoff`). Builds and 874 tests pass (2026-12-06).

## Merge notes

Not ready. Gameplay will change (Orlog, CraftingOverhaul for the icon, maybe Corruption for affixes on her hits): version bump needed at merge.
