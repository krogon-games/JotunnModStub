# Handoff: `claude/great-newton-ikhpot`

**Written:** 2026-12-06 (started). Started from `master` (`c3595e3` and the coordinator's update after PR #120). No PR yet.

## Stage

*Asking Krogon questions* (the last few), then *building*: the player-copy prototype first.

## Purpose

C7 part 2 ([#44](https://github.com/krogon-games/JotunnModStub/issues/44)): **Valkyrie** on the Amazon's Passive and Magic tab: a gold-armoured copy of a player character that fights for you. Decoy is not in this round (Krogon: it will be replaced or reworked).

## Done

Nothing confirmed in game yet.

## Half-done and known issues

- Not started: the prototype (a copy of a player character the game treats as a friendly creature, seen on every player's game).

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

Nothing to test yet. Checklist (when written): `docs/playtests/claude-great-newton-ikhpot.md`.

## Open questions for Krogon

Asked 2026-12-06: the taunt's details (radius, how long it holds, bosses), which weapon she takes when you hold none of the three, her arrows and bolts, and 50 eitr being out of reach for a new character.

## Next steps

1. Prototype: the player copy as a friendly creature, seen by every player, with gear and a weapon.
2. Build Valkyrie to the decisions above.
3. Write the checklist (and the phone page).

## Checks

Not run yet.

## Merge notes

Not ready. Gameplay will change (Orlog, CraftingOverhaul for the icon, maybe Corruption for affixes on her hits): version bump needed at merge.
