# Valheim Corruption Mod — Design Doc

Oct 15, 2026 · @Krogon

> Converted from the PDF design doc written in a separate brainstorming session. The content is unchanged apart from formatting. Technical review notes are kept separately in [`corruption-design-review.md`](corruption-design-review.md).

## Overview

A Diablo/Path of Exile-style endgame layer for Valheim: farm bosses to craft maps, open rips into unexplored parts of your own world, and loot rolled gear to corrupt. Built on BepInEx, reusing vanilla systems wherever possible.

### Design pillars

- **The world is the dungeon.** Maps send you to real, unexplored terrain in the seed, not instanced boxes.
- **Extend vanilla, don't fight it.** Bosses already gate biomes; recipes already unlock by pickup. Build on both.
- **Reuse before you create.** Stat tweaks, existing summons, status effects, the raid system and material tints over new animations, VFX or art.
- **Risk buys reward.** More corruption means more danger and better loot, at every layer.
- **Viking lore for names.** Every new item or system gets a Norse name where one fits.

### Build constraints

- BepInEx plugin, likely with Jötunn for items, recipes and pieces; Harmony patches for behaviour changes.
- ~~No new animations or attack types in v1.~~ *Changed 2026-10-30 (user): new animations and attacks are allowed where necessary; a vanilla animation or emote still comes first.* No new 3D models; tints and reused particles only. *Exception (user, 2026-10-28): the corruption shard has its own crystal model and texture.*
- Vanilla recipe-unlock rules: a recipe appears only once the player has picked up every ingredient.
- Must work in multiplayer (dedicated server). Decisions below note where that matters.

## Core loop

![Core loop: farm the biome, summon the boss (or a corrupted offering), take the essence, craft a map, open the rip, loot and escape; shards and trophies feed back into farming](images/corruption-core-loop.png)

*Each boss kill feeds the next map; each map feeds the next boss.*

1. **Farm the biome**: trophies, offering items.
2. **Summon the boss**, or a corrupted offering.
3. **Take the essence**: guaranteed boss drop.
4. **Craft a map**: shard, essence, material.
5. **Open the rip**: unexplored land, waves.
6. **Loot and escape**: shards, rolled gear (Magic, Rare, Unique), orbs and **a new map**. Shards and trophies go back into step 1; the map goes straight back into step 5.

The loop runs once per biome. The essence from a biome's boss crafts maps into the corrupted version of that same biome, so beating a boss opens its biome's endgame, and moving on to the next biome's corrupted maps needs the next boss. *Changed 2026-10-28 (user): was "maps for the next biome up", which left no corrupted Meadows and gave the last boss's essence nowhere to go.* Shards and trophies from the rip feed the talisman bench and corrupted boss summons, so every piece connects.

**Maps as loot (user, 2026-11-23):** the rip's end loot always includes one map of its biome (a chest until the personal-loot round; the heart spills it since 2026-11-26, dealt to one of the players), so each rip pays back the map it cost (one per rip, not one per player). Once the world's first rip heart is destroyed, creatures also drop a map of the biome they die in (as common as a Regal Orb, 1 in 830 per player), but only once that biome's boss is beaten. Bosses become the way to start or restart a biome's chain instead of a toll on every rip. This also removes the Queen limit: a world has 5 Infested Citadels, and as far as we know a Queen killed there doesn't come back (to confirm in game), so her essence alone could make only a handful of Mistlands maps.

## Corruption shards

The shard is the mod's currency. It unlocks the map bench, is an ingredient in every map, corrupts boss summons, and rolls affixes onto maps.

### Sources

| Source | Rate | Why |
|---|---|---|
| 1-star and 2-star creatures | Low chance, higher for 2-star | Rewards normal play; gives players their first shard without a map |
| Every boss, first kill | Guaranteed, 1–3 shards | Makes sure the loop can start after the first boss |
| Every boss, every kill | Guaranteed, 1 per player nearby, on top (user, 2026-11-23) | Makes boss kills worth it; also starts the loop in a world whose bosses died before the mod |
| Rip waves and what the heart spills (was: rip chests, until the personal-loot round, 2026-11-26) | Main source | Keeps players running maps |
| Vanilla dungeon chests (crypts, burial chambers) | 1 in 20 chests, 1 shard (user, 2026-11-23; built) | Optional; adds a reason to revisit dungeons |

### Uses

- ~~Picking up the first shard unlocks the map bench recipe.~~ Since 2026-11-23 the bench's recipe has no shard: it unlocks, vanilla-style, once its four materials have been picked up.
- One shard per map recipe.
- Combined with a boss offering (e.g. a deer trophy) into a corrupted offering that summons the corrupted version.
- Extra shards at the bench roll affixes onto a map (see [Map affixes](#map-affixes-and-tiers)).

**Open point:** shards in the rip should scale with map tier so higher maps are the best shard farm, not Eikthyr runs.

## Boss essences and the biome chain

Each boss drops a new item, its essence, which is the key ingredient for maps into the corrupted version of its own biome. Using a new drop instead of the vanilla trophy or antler keeps vanilla recipes untouched and gives full control over drop rates.

| Boss | Essence (working name) | Crafts maps into | Biome material for the recipe |
|---|---|---|---|
| Eikthyr | Essence of Eikthyr | Meadows | Deer hide (proposed) |
| The Elder | Essence of the Elder | Black Forest | Greydwarf eye |
| Bonemass | Essence of Bonemass | Swamp | Guck |
| Moder | Essence of Moder | Mountains | Freeze gland |
| Yagluth | Essence of Yagluth | Plains | Needle |
| The Queen | Essence of the Queen | Mistlands | Carapace or Soft tissue |
| Fader | Essence of Fader | Ashlands | Flametal or Charred bone |
| Kall Fimbulbringer | Essence of Kall Fimbulbringer | Deep North | Timberwood (proposed) |

The Hive (an unused Mistlands boss, console-spawn only, in the 1.0 game files) is left out on purpose; maybe revisited later (user, 2026-10-28). Names, colours and drop counts: [`Corruption/Data/essences.csv`](../Corruption/Data/essences.csv).

### Rules

- Normal kill: 1 essence. Corrupted kill: 2–3 essences plus corrupted loot.
- Essences are not tradeable at vanilla vendors and have no other recipe use, so they can't be farmed for anything but maps.
- The chain means an Ashlands map needs Fader dead first. No skipping biomes: each biome's maps need that biome's boss, also the maps creatures drop (user, 2026-11-23).

**Open point:** the Meadows, Mistlands, Ashlands and Deep North materials are placeholders; pick whichever drops earliest in that biome so the recipe is easy to unlock.

## Map bench and map recipes

The map bench is a new crafting station, unlocked by picking up the first corruption shard. It crafts maps, rolls affixes onto them, and crafts corrupted boss offerings. Working name: **Riftforge** (named for the rips its maps open).

**Bench recipe (final, user 2026-11-23):** 20 Fine wood, 10 Bronze nails, 5 Surtling cores, 10 Amber. Needs a workbench nearby, same as other vanilla stations. *Replaces* the first-guess recipe (Fine wood, Corruption shard, Eikthyr trophy, Bronze nails, Surtling cores).

*Changed 2026-10-15: was "a boss trophy of any kind", which a single vanilla recipe can't express. Now Eikthyr's trophy, plus nails, leather scraps and cores. Bronze nails and Surtling cores keep the bench at the Black Forest stage, the same point where fine wood (bronze axe) already puts it.* *Changed 2026-10-26: Leather scraps dropped, because Valheim building pieces support at most 5 ingredients.*

**Map recipe pattern** (every map follows it):

1. 1 Corruption shard
2. 1 Boss essence (the target biome's own boss)
3. A small stack of the target biome's material (see the essence table)

All three must have been picked up before the recipe appears, which is vanilla behaviour. In practice the map unlocks the moment you kill the biome's boss (you already hold its material by then).

### Map item

- Stackable? No. Each map is a single item so affixes can live on it.
- Named after its biome: "Meadows map" … "Deep North map" (user, 2026-11-23: "corrupted" maps come with the map tiers).
- Comes from the Riftforge recipe, the rip heart's loot (one, always; was the rip chest until 2026-11-26) and creatures (once a rip is cleared and the biome's boss beaten).
- Consumed on use. Kept in the Maps tab (built 2026-10-29, see [Inventory and equipment slots](#inventory-and-equipment-slots)); before that, the normal inventory (1 per slot).
- Tooltip shows target biome, tier, and any rolled affixes. *Built 2026-11-27 (Krogon, decisions 11 and 15, rips round `claude/festive-gates-79y1yr`; tested alone the same day):* the name stays "{biome} map", coloured by rarity as gear is (white, Magic blue, Rare yellow); only a tier 6 map is "Corrupted {biome} map", in red. The tooltip and the Forge tab follow Krogon's approved mockup (`docs/images/map_ui_approved_mockup.png`, decision 15): the "Tier 3 · Magic map" line, "Opens a rip into the {biome}. The map crumbles once used.", **What you'll face** (the tier's two-star chance, then each affix on the map with its danger) and **What you'll earn** (the heart's shards, the gear floor, the drop rate), every number from the data tables; the Corrupted and Mirrored marks; the weight at the bottom. Wording and details: `FEATURES.md` → Map tiers and affixes. The tier also shows as a small number in the corner of the map's icon (where the game shows an item's quality), and the rip's portals and heart show "Tier N · affixes" on hover.
- **Dropped maps** *(Krogon, 2026-11-26, decision 5: "Option a")*: every map that drops (a creature's, the heart's one) is tier 1 with no affixes.
- Teleportable through portals (it's the key to the content, not a resource).

## Rips

Using a map opens a rip: a portal to an unexplored spot in the player's own world. Arriving tears the local area open, drawing nearby creatures to the player and maddening them.

### Activation

1. Player uses the map item.
2. The mod picks a landing spot (below) and spawns a rip portal next to the player.
3. Walking through teleports the player (and anyone else who follows within the open window).
4. On arrival a second rip opens at the landing spot. This is the encounter anchor and the way home.

### Picking the landing spot

- Only terrain the activating player has not explored, read from their minimap explored data.
- Only the map's target biome. A Black Forest map never lands you in Ashlands or open ocean.
- Meadows maps follow the same unexplored-land rule as every other map. The user expects plenty of unexplored Meadows to remain by the time the first corrupted map is crafted (decided 2026-10-28; revisit only if rips fail to find a spot in play-tests).
- ~~Prefer land at least a set distance from the player's bases (no ward or bed nearby) so rips don't trash a build.~~ *Changed 2026-11-26 (Krogon, rips round decision 12): "96m, every rip, everything a player placed".* Neither the heart nor the landing spot may be within **96 m** (the waves' range; the army raids' own `m_eventRange`) of anything a player placed (buildings, fires, portals, beds, wards, crops and saplings, carts and boats: every piece the game marks with its builder), for **every** rip, unexplored land too. This replaces the old rule of a ward's radius from beds, wards and portals. Built 2026-11-27, not play-tested.
- **Explored-land fallback** *(Krogon, rips round brief, #84; built 2026-11-27, tested alone 2026-11-27, PR #91)*: unexplored land stays the first choice. When no unexplored land of the biome is left, the rip falls back to explored land under the same 96 m rule, with a message.
- The area isn't loaded until arrival, so validate the spot after the zone loads and re-roll if it's water or a cliff face.
- Multiplayer: the activator's explored data decides. Others may already know the area; that's fine.

### The encounter

- Waves come from the mod's own wave spawner, driven by the rip's heart, with the map's biome creatures and a raid-style on-screen message. *Changed 2026-10-28: was the vanilla raid system, which runs one raid at a time for the whole world.*
- Spawns are **maddened**: a status effect that boosts damage and speed and disables fleeing. ~~It ignores faction rules so creatures fight each other too.~~ **Changed 2026-11-28 (Krogon, decisions 20–22 on `claude/wizardly-wozniak-4aix76`):** corrupted creatures (maddened ones, corrupted bosses and their summons) fight players and players' tamed creatures only; never each other or normal creatures, and normal creatures leave them alone. Creatures near the heart still turn maddened when the waves start.
- Star level, the number of waves, the loot and the drop rates are pushed by map tier (see [Map affixes](#map-affixes-and-tiers); built 2026-11-27, tested alone the same day, PR #91): the tier sets the waves, the share of guaranteed 2-stars, the heart's shards, each player's gear floor and the drop rates, and the map's affixes change the creatures. Rip creatures of rips opened since then leave once the rip has closed (they carry its closing time), as a vanilla raid's do. *Designed 2026-12-07 (not built): from tier 2 a wave group may come as a champion pack, from tier 4 as an elite, and every rip creature's health rises with the tier ([Elites and champions](#elites-and-champions)).*
- *Since the personal-loot round (2026-11-26, passed alone, merged in PR #88) there is no chest: see End loot below.* The end loot holds the guaranteed loot: its vanilla loot, the shards of its map's tier (`map_tiers.csv`: tier 1 gives 1–4 … tier 6 gives 6–14), one map of its biome, and per player near the rip one Magic/Rare gear roll and one orb roll (user, 2026-11-23).

*Built 2026-10-28 (step B), from the game data and the user's answers:*
- **Waves are the biome boss's army:** the game's own raid(s) that stop once that boss is defeated (Eikthyr → army_eikthyr … Kall Fimbulbringer → army_elakingar and army_jotuns), with their own creatures, counts, intervals, chances and group sizes. They start when a player comes within the raid's range (96 m), with the raid's own start message, and keep coming **while the heart stands**.
- When the waves start, every creature already within that range is **maddened** and hunts the players.
- **Maddened:** damage from Dvergr power (the game's creature buff, ×1.2), speed from the Tonic of Ratatosk (+15%), no fleeing, enemies of everything; **charms don't repel them** (user).
- **Stars:** at least 1 (user, 2026-10-29: waves weren't challenging enough), up to 2 (tier 1); the second rolls with the game's own level-up chance.
- **End loot:** destroying the heart leaves one of the biome's own vanilla chests (weighted by how often each appears there; `Corruption/Data/rip_loot.csv`) with 1–3 corruption shards added (user). **Changed 2026-11-26 (Krogon, decisions 6 and 9 of the personal-loot round; passed alone, merged in PR #88): there is no chest.** Krogon: "We should make a change to the heart and chest mechanic. There should be no chest at all. And all loot should spill on killing the heart. Make all loot divided amongst the amount of players present. If an odd number rolls, someone may miss out and that’s fine." The heart spills the same loot on the ground around it. Each player near it (100 m) keeps their own orb roll and Magic/Rare roll, locked to them for 60 s; only the shared part (the biome chest's vanilla loot, the 1–3 shards, the map) is divided. The way it is divided is Claude's reading of decision 6, to confirm in the play-test: one item at a time in turn, players in a random order, the turn carrying on between kinds, so 10 coins for 3 players go 4/3/3 and the leftovers rotate; each player's share is theirs for the first 60 s. [`FEATURES.md`](../FEATURES.md) → Personal loot and loot beams has the detail. Rip creatures drop shards at **twice** the normal starred chances (user). *Changed 2026-11-26 (Krogon, rips round decisions 4, 4b and 6e; built 2026-11-27, not play-tested):* the heart's shards depend on the map's tier (1–4 at tier 1 up to 6–14 at tier 6; [`map_tiers.csv`](../Corruption/Data/map_tiers.csv)), dealt one at a time among the players within 100 m as above, and each player's gear roll at the heart has a floor by tier (by chance at tier 1, at least Magic at tiers 2 and 3, at least Rare from tier 4). The drop rates of the rip's creatures and rolls rise by tier too (below).

### Getting home

The rip's heart is a destructible object **96–128 m from the landing spot** (just outside the waves' 96 m range), so players have to go and find it; the waves start as they close in. *Changed 2026-10-29 (user): it was at the landing spot.* Destroying it opens the return rip home.

**Corrupted wishbone** (user, 2026-10-29): crafted at the Riftforge from a Wishbone and 1 shard. Worn, it pings towards the heart of the rip you came through, like the vanilla Wishbone finds buried treasure, in red and purple, faster the closer you get (the vanilla pacing: 5 s far, 0.5 s close). Everyone nearby sees the pings. Since the Wishbone drops from Bonemass, early rips are searched without it (the user's choice).

**Decided: heart-gated return.** Both rip portals close after 1 in-game day. There is no safety fallback: survival games reward preparation, so a player who arrives without a plan for getting home (a portal kit, food, repairs) and dies or is stranded pays the price.

### Lingering scars

After a rip closes, the area stays corrupted for **3 in-game days** *(user, 2026-11-01)*: tougher spawns, corrupted versions of resources, a small shard trickle. The player's world slowly gains dangerous zones they created themselves. Scars show on the minimap as a marker.

**Lore:** rips are cracks toward Ginnungagap, the primordial void. On-screen text can lean on that.

## Map affixes and tiers

Affixes are the Path of Exile part: modifiers rolled onto a map that make its rip more dangerous. Every affix below reuses a vanilla status effect or stat, so none needs new art.

*Changed 2026-11-26 (Krogon, rips round `claude/festive-gates-79y1yr`, decisions 6 to 8b; built 2026-11-27, tested alone the same day, PR #91): the design below is replaced in four ways.* A map's tier is now its **rarity and affix count**, with **six** tiers (not four); the **orbs** put affixes on maps as they do on gear (not extra shards); **corrupting a map never breaks it**; and ~~**every affix is danger only** (the Reward column is replaced, the tier pays)~~ *(changed 2026-11-27: affixes can give rewards too, see Affix pool)*. The decisions are kept in the branch's handoff (`docs/handoffs/claude-festive-gates-79y1yr.md`) and, once the coordinator copies them, in [`DECISIONS.md`](DECISIONS.md).

### Tiers

~~Tier 1 the base map (vanilla spawns, up to 2-star); tier 2 set by 1 extra shard (more waves, 2-star guaranteed on some); tier 3 by 2 extra shards (3-star creatures); tier 4 by 3 extra shards and a boss trophy (3-star packs, a maddened mini-boss, best loot).~~ *Changed 2026-11-26 (Krogon, decision 6, answering "how does a player get a tier 2 map?"; replaces the table of tiers set by extra shards and trophies, and "four tiers", 2026-11-01).* Krogon: "This is where we make a design change: Tier 1 is a white item / Tier 2 becomes a magic map with 1 affix / Tier 3 magic map with 2 affixes / Tier 4 rare map with 3 affixes / Tier 5 rare map with 4 affixes / New tier 6 corrupted map via a shard on top of a tier 5 map that already has 4 affixes"

| Tier | Map | What the tier gives |
|---|---|---|
| 1 | white, no affixes | waves ×2 (today's), no guaranteed 2-stars, the lowest shards, gear by chance |
| 2 | Magic, 1 affix | more waves, 1 in 4 creatures a guaranteed 2-star, at least a Magic gear roll at the heart |
| 3 | Magic, 2 affixes | more again, 1 in 2 guaranteed 2-stars |
| 4 | Rare, 3 affixes | 3 in 4 guaranteed 2-stars, at least a Rare gear roll |
| 5 | Rare, 4 affixes | every creature a 2-star |
| 6 | corrupted (a tier 5 map with a shard on it, locked) | the most of everything |

- **The numbers live in [`Corruption/Data/map_tiers.csv`](../Corruption/Data/map_tiers.csv)** (waves, guaranteed 2-stars, heart shards, the drop-rate row and the heart's gear floor per tier, each with its source), and the drop rates in the `rip_tier_1` … `rip_tier_6` rows of [`drop_modifiers.csv`](../Corruption/Data/drop_modifiers.csv); they aren't repeated here. Krogon (decision 6e): "Table as proposed. Waves a". Waves go up by 0.5 per tier; drop rates by 0.25 per tier from ×1.25 (decision 4b: "Tier 1 - everything x1.25 / Tier 2 - everything x1.5 / Tier 3 - everything 1.75 / Tier 4 - everything x2 / And so on"); the heart's shards are dealt among the players near it (decision 4A).
- **All six tiers are built this round** (decision 6f: "A"). Only 3-star creatures still wait for the elite design below (#39).
- **Orbs craft maps** (decision 6b: "A"), exactly as gear, at the Riftforge's Forge tab: Transmutation white to tier 2, Augmentation 2 to 3, Alchemy or Chance white to tier 4, Regal 3 to 4, Exalted 4 to 5, Annulment removes an affix so the map drops a tier, the Mirror of Kalandra copies a map; ~~Divine~~, the Jeweller's Orb, Affix Splinters and Shatter don't work on maps. *(Changed 2026-11-27: the Divine Orb now rerolls a map's ranged affix values.)* ~~Spend extra shards at the bench to roll modifiers onto a map, with a reroll costing one more shard~~ (and the 2026-11-01 idea of one shard for 1 to 3 affixes) is replaced by this.
- **Corrupting never breaks a map** (decision 6c: "B. We should make corrupted only affixes that add fun and danger"): ~~a shard on a full tier 5 map makes it a tier 6 map~~ **since 2026-11-28 (Krogon, decisions 27–29 on `claude/wizardly-wozniak-4aix76`): a shard corrupts a map of any tier; it always adds a corrupted-only affix and goes up one tier (tier 5 becomes 6), and every corrupted map is "Corrupted {biome} map" in red**; corrupted and locked (no orb changes it afterwards; the Mirror can still copy it, and the copy stays corrupted). This follows the old rule "Rolling map affixes never bricks the map".
- **Corrupted-only affixes come in a later round** (decision 6d: "Later round"): once they exist, every corrupted map gets one. Until then a tier 6 map's tier alone sets its waves, stars, shards and drop rates. Ideas offered, none chosen: Haunted (the game's ghost weather), Undying (rip creatures rise once more), Fenrir's Hunt (wolves join every wave), Endless Night (always night, night-only creatures come).

**Elite and champion packs** *(user, 2026-10-30; to design when stars go above 2)*: every creature above 2 stars is an elite or a champion, as in Diablo and Path of Exile (packs with their own modifiers). Until then rip waves and boss summons stop at 2 stars. ~~Details (pack sizes, modifiers, names, loot) are still to be agreed.~~ **Designed 2026-12-07 (Krogon, `claude/admiring-faraday-8i6ekw`, #39): see [Elites and champions](#elites-and-champions).** Waves bring them by tier (a chance per wave group), and **every rip creature's health now rises with its tier** (decision 16): ×1.25 at tier 1 … ×2.5 at tier 6, the same number as the tier's drop rates (`drop_modifiers.csv`, `rip_tier_1` … `rip_tier_6`). Not built yet.

### Affix pool

*Changed 2026-11-26 (Krogon, decisions 2, 7 to 10):* the pool was "roll 1–3"; now a map's tier sets how many affixes it carries (0 to 4), any different affixes, all equally likely when an orb rolls one (Claude's choice), with no prefix or suffix sides. ~~**Every affix is danger only and the tier pays** (decision 8b: "A, every affix danger only. I must have misunderstood decision 7.")~~ **Changed 2026-11-27 (branch `claude/kind-einstein-8sn8e7`, #90, ROADMAP R1b; Krogon's decisions 1–9 in `docs/handoffs/claude-kind-einstein-8sn8e7.md`; built, not play-tested):** Krogon: "overwrite decision 8b, affixes can now provide rewards too". The pool is now Krogon's own list, the four old affixes are gone ("Remove each one. Use new affix pool I provided."), and the numbers are rolled.

**The new pool.** The table [`Corruption/Data/map_affixes.csv`](../Corruption/Data/map_affixes.csv) holds the 17 affixes built this round (ranges and copy are there, not repeated here); names are Claude's proposals, which Krogon let stand (tested alone 2026-11-28, merged in PR #95, Corruption 0.12.0). All weights are 100. The rounds are split (decision 6: "Split rounds, agreed"): this round the creature, player and wave affixes; **next round the loot affixes** (decision 7, for then: the drop affixes raise chances by 100%, never guarantee: "All the map affixes that say drop extra items just means the chances for those drops are increased by 100%, not that they are guaranteed drops from every kill."); **after that the corrupted-only affixes**; the weather ones still wait for `co_dump` (#86).

| Group | Affixes (range) | What they do |
|---|---|---|
| Reward and waves | Glorious (50–100%), Teeming (fixed 50%) | More Orlog experience per kill; the tier's waves ×1.5 |
| Creature damage | Brutal (20–100%), Ruthless (10–50% double-damage chance), Venomous, Searing, Stormcalled (25–75% of a hit's blunt, slash and pierce as poison, fire, lightning) | Harder hits and extra elemental damage |
| Creature toughness | Ironskin and Warded (95% less physical or elemental damage; group `immunity`), Sturdy (25–50%) and Mighty (50–100%) extra health (group `health`), Unyielding (no stagger) | Longer fights |
| Creature speed | Fleet (fixed 25% faster), Frenzied (25–100% faster attacks) | Faster enemies |
| Players near the heart | Withering (5 health a second), Exhausting (5 stamina a second), Exposed (25–50% less resistance to fire, frost, lightning, poison) | Pressure on the players; within 96 m of a live heart |
| Corrupted-only *(2026-11-28, #97, tested alone, merged in PR #100)* | Thorns (5–25%); **Rimeburst (50–100%) and Guarded** (2026-11-28, branch `claude/wizardly-wozniak-4aix76`, built, not play-tested) | The shard adds one as a corrupted map's 5th affix (orbs never roll them; each of the three is 1 in 3). Thorns: every hit a player deals (not damage over time) returns that share of the damage it dealt as a blunt hit that armour and blocking reduce. Rimeburst: a rip creature bursts into ice 1.5 s after it dies, 3 m around, for that share of its own strongest hit as frost, players only. Guarded: the biome's own boss, corrupted, appears at the heart when the waves start; the heart takes no damage while it lives. Meteors, embers, burial stones and the Treasure Fallen are later rounds; the rest of Krogon's corrupted list waits (#97) |
| Loot *(2026-11-28, #96, tested alone, merged in PR #100)* | Bountiful, Glittering, Bulwarked, Mailed, Honed, Fletched (each fixed +100%); Runic `later` until runes exist | Rewards: Bountiful ×2 on Corruption's gear, orb and map chances; Glittering ×2 on orbs; the other four make shields, helmets and armour, melee or ranged weapons weigh ×2 when gear drops (same number of drops) |

- **Rolled values** (decision 3: "Yes that's why I provided the ranges, so that it can roll."): each map rolls a whole number in the affix's range; the rip, its creatures and the tooltip carry it. This replaces 6b's "no values" and its "Divine does nothing": the **Divine Orb rerolls a map's ranged values** (refused when no affix on the map has a range; corrupted maps stay locked).
- **At most 4 affixes** (decision 4: "A map can only hold more then 4 affixes via means of corrupting a 5th affix on"). Claude's reading: the 5th is the corrupted-only affix of decision 6d, built in the corrupted round; until then tier 6 keeps 4.
- **Groups** (decision 5: "Sure, create those rules. And yes, immune means takes 95% reduced damage."): never Ironskin with Warded, never Sturdy with Mighty, so no map is unwinnable. "Immune" means 95% less damage. The orbs, `co_map`'s random pick and the server (which drops a second affix of a group from a rip request) keep the rule.
- **"In the rip"** means within 96 m of a live rip heart (decision 8: "Sure use the 96m"); the three player affixes act there.
- **Display** *(2026-11-27, built, tested alone 2026-11-28)*: the tooltip and the Forge show each affix's line alone, with its rolled number and no name (decision 10: "The names of affixes do not need to be shown on the tooltip, it uses up already limited ui space."; names stay for logs and `co_rip`). The rip's portal and heart hover show the tier and each affix's line with its number (decision 15: "Tier and the lines"). Reward affixes (Glorious now) are listed under "What you'll earn", danger affixes under "What you'll face" (decision 16: "Move to earn (Recommended)"; the `section` column of `map_affixes.csv`).
- **The loot affixes** (#96, Krogon's decisions of 2026-11-28 in `docs/handoffs/claude-nifty-hypatia-afm8ez.md`): "more items" covers Corruption's own drops only, not the game's creature drops (decision 3: "Our drops only"). Every ×2 multiplies with the tier, the stars and the other loot affixes (decision 4: "Multiply"). The four kind affixes tilt which item a gear drop becomes rather than adding drops (decision 5: "Tilt the pick"). Armour means helmet, chest, legs and cape, jewellery excluded (decision 6), and ranged means bows, crossbows and magic staffs (decision 7). They act on kills and on the heart's spill (decision 8: "Kills and the spill"). The rune affix waits as a `later` row (decision 2).
- The weather affixes below stay as designed, built later.

~~Old pool, built 2026-11-27 in the rips round, removed:~~ Swarming (waves ×2 again; replaced by Teeming's ×1.5), Hardened (30% less damage taken; replaced by Ironskin, Warded and the health affixes), Rabid (maddened bonuses doubled; replaced by Brutal, Fleet and the others) and Smouldering (25% of a hit as fire; replaced by Searing). Their old table rows are kept below, struck through.

| Affix | Vanilla effect reused | Danger | ~~Reward~~ | Status |
|---|---|---|---|---|
| Frostbitten | Freezing status the whole run | Stamina drain, slow | ~~More shards~~ replaced 2026-11-26: the tier pays | Next round |
| Drowned | Wet status, rain | Lower fire, slower stamina regen | ~~More trophies~~ replaced 2026-11-26 | Next round |
| ~~Smouldering~~ | Burning on hit from all creatures | Damage over time | ~~Better gear rolls~~ replaced 2026-11-26 | **Removed 2026-11-27** (decision 1); Searing replaces it |
| Choking | Smoke effect in the area | Visibility, damage | ~~More essence chance~~ replaced 2026-11-26 | Next round |
| ~~Swarming~~ | Doubles spawn count | Overwhelm | ~~More drops overall~~ replaced 2026-11-26 (decision 7's reward dropped by 8b) | **Removed 2026-11-27** (decision 1); Teeming replaces it |
| ~~Hardened~~ | Creatures take 30% less damage | Longer fights | ~~Higher rarity floor~~ replaced 2026-11-26 (decision 8: "That's old design idea, scrap it.") | **Removed 2026-11-27** (decision 1) |
| ~~Rabid~~ | Maddened effect doubled | Faster, harder hitting | ~~Guaranteed 3-star~~ replaced 2026-11-26; 3-stars wait for the elite design (#39) | **Removed 2026-11-27** (decision 1) |

The numbers are in [`Corruption/Data/map_affixes.csv`](../Corruption/Data/map_affixes.csv).

### Rules

- **One map, one rip for the group** *(user, 2026-11-01)*: one player uses the map and everyone goes through the same rip.
- **Shards per tier** *(user, 2026-11-01; extended 2026-11-26, decision 6e)*: the rip's heart spills tier 1: 1–4, tier 2: 2–6, tier 3: 3–8, tier 4: 4–10 shards (replacing the flat 1–3), and the same step for the new tiers 5 (5–12) and 6 (6–14). ~~Four tiers (a fifth was a slip).~~ There are six tiers since 2026-11-26.
- ~~Rolling is random from the pool, with a reroll costing one more shard. This is the shard sink.~~ Orbs roll map affixes (above); the shard's sink is corrupting a tier 5 map into tier 6. Rolling map affixes never bricks the map; the 25% brick chance applies to gear only, and corrupting a map never breaks it either (decision 6c).
- Affixes stack with tier. A tier-4 map with, say, Brutal, Mighty and Frenzied is meant to be a near-death experience (was: ~~a tier-4 Rabid-Swarming map~~, both removed 2026-11-27).
- **Names and display** (decision 11: "b, yes yes yes"): see Map item.
- Numbers above are starting points for tuning, not final.

## Elites and champions

*Designed 2026-12-07 by Krogon's decisions 2–17 on `claude/admiring-faraday-8i6ekw` (#39, ROADMAP R2 + R3, with #45's roaming rare elites and #97's heart champion). **The core is built 2026-12-14 on `claude/confident-shannon-snvksz`, not play-tested** (roaming elites #45 and the charged heart's elite #97 are later rounds; build notes in [`FEATURES.md`](../FEATURES.md#elites-and-champions)). The decisions, with the options he turned down, are in [`docs/handoffs/claude-admiring-faraday-8i6ekw.md`](handoffs/claude-admiring-faraday-8i6ekw.md). The numbers live in the data tables named below, not here.* One system makes every creature above 2 stars, wherever it appears: rip waves, the charged heart, corrupted bosses' summons, roaming rare elites in the open world and anything else that reaches 3 stars.

> **Re-check (2026-12-09/10, Krogon's decisions 21–24):** the first audit counted only the rip waves, not each biome's own creatures; it was redone on 2026-12-10 from a `co_dump` of 1.0.32 ([`balance-audit.md`](balance-audit.md)). Every number-based decision in this section was made on the first audit; Krogon re-checked them against the corrected one on 2026-12-10 (decisions 26–29): health and the tier health stand, damage is held at the 2-star level; the boss health cap, kept then, was dropped on 2026-12-14 (decisions 33–34). Krogon also decided that rips will get a wider variety of creatures (decisions 22 and 29).

**A balance audit came first** ([the audit page](https://claude.ai/artifact/4QwRKaca4V9fUmEHzvJW7F), [`balance-audit.md`](balance-audit.md)). ~~2026-12-07: rip creatures are glass cannons …~~ (withdrawn: it counted only the rip waves). **Corrected 2026-12-10:** each biome has far more creatures than its rip waves (the Swamp 12 at its stage, 2 in its waves), and resistances decide the fights: her bow and spear deal pierce, which the Abomination takes at a quarter and bears, seekers, the Charred, Vile, Morgen and the Barka at half. At 2 stars the toughest creature takes 17 to 135 bow hits depending on the biome, and the deadliest downs her in 1.2 to 2.8 hits. Applied to the decisions below, a champion Abomination would take 269 bow hits and some elites would down her in under one hit; on the re-check Krogon kept the health and held the damage at 2 stars (decisions 26–28).

### Two ranks

| Rank | Stars | Looks like | Comes as | Modifiers |
|---|---|---|---|---|
| **Champion** | 3 | blue name and glow (Magic loot's colour), 10% larger | a pack of 2–4 of one creature | 1, shared by the pack |
| **Elite** | 4 | yellow name and gold glow (Rare loot's colour), 20% larger | one named leader with 2–4 of its own kind at 2 stars as minions | 2–3 |

- **Ranks** (decision 2: "Two ranks (Recommended)"): Diablo 3's blue champion packs and yellow rares; the colours match our Magic and Rare loot, so blue means "a bit special" and yellow "a prize" everywhere.
- **Toughness** (decision 3, health kept on the re-check): a champion has 6 times its base health (the game's 3-star ×4, then ×1.5), an elite 10 times (the game's 4-star ×5, then ×2). ~~Both hit with the game's own star damage: ×2.5 for 3 stars, ×3 for 4.~~ **Damage (decision 26, 2026-12-10): both hit like a 2-star (the game's ×2), not the game's ×2.5 and ×3** (`Attack.GetLevelDamageFactor` gives those to 3 and 4 stars, so ranked creatures need their damage held at the 2-star level); their modifiers bring the extra danger. The corrected audit behind it: with the game's star damage some elites would down the Amazon in under one hit (a Swamp Oozer 0.7, a Barka 0.9); at 2-star damage the deadliest downs her in 1.2, as a 2-star Oozer in a rip does today.
- **Pack sizes** (decision 4): the same solo or in a group; the game already gives creatures 30% more health per extra player within 100 m.
- **Which creatures** (decision 5: "Weighted, capped"; **cap removed 2026-12-14, decisions 33–34**): picked as the waves pick, so the common creatures most often. ~~Never one whose rank's health would pass the biome's own boss~~ (kept on the re-check, decision 27). Krogon, 2026-12-14: "I think we should definitely be open to having creatures with more health than the biomes boss": **no cap at all**, any creature at the biome's stage can be either rank. The toughest this allows (her bow hits alone, before the tier's health step): an elite Abomination about 449 (about 1,120 at tier 6), an elite bear 235, an elite Vile 116, an elite Stone Golem 115, an elite troll 94, an elite Seeker Soldier 90.
- **Anything else at 3 stars** (decision 17): a creature that reaches 3 stars by any other route (the terror zones' +1 star, a later affix) becomes a **lone champion**: 1 random modifier, blue, alone. Nothing above 2 stars is ever plain.
- Numbers: [`Corruption/Data/elite_ranks.csv`](../Corruption/Data/elite_ranks.csv).

### Modifiers

Decision 6 ("Reuse, then borrow (Recommended)"): 18 modifiers, each named after its Diablo or Path of Exile model in the table's notes. Champions share 1, elites roll 2–3, roaming rare elites have 3.

- **Reused from the map affixes** (their code exists): Fleet, Frenzied, Unyielding, Venomous, Searing, Stormcalled, Thorns, Rimeburst, Brutal, Ruthless, and two elite cousins of Ironskin and Warded at 50% instead of 95%: **Stoneskin** (physical) and **Spellwarded** (fire, frost, lightning, poison).
- **Borrowed from Orlog and the game**: **Jailer** (Shackle Shot's stun on its hits), **Vortex** (Rán's Hook's pull), **Plagued** (poison clouds where it fights), **Molten** (burning ground behind it), **Shielding** (a creature ward), **Vampiric** (heals off its hits).
- **With the map's affixes** (decision 7: "Yes, no damage mods twice"): a rip's map affixes act on its champions and elites too, as on the guardian boss; an elite never rolls a modifier the map already has (Stoneskin counts as Ironskin, Spellwarded as Warded), and never Brutal or Ruthless on a map with either.
- **Answered 2026-12-14** (decisions 32, 36–38): one elite may have both Stoneskin and Spellwarded (M1: "Yes, any mix"); Jailer and Vortex act at most once every 20 s, Plagued drops a cloud every 10 s (M2; the game's creature special attacks use 10 s and 20 s); Shielding is the Fuling Shaman's ward, absorbing 20% of each warded creature's own max health for 40 s, recast every 40 s (M3: "20% of its health"); Vampiric heals 25–75% of the damage its hits deal (M4). **Shielding wards bosses too** (decision 3 on `claude/confident-shannon-snvksz`: "Yes, bosses too").
- Numbers, lines and sources: [`Corruption/Data/elite_modifiers.csv`](../Corruption/Data/elite_modifiers.csv). The reused ones take their map affix's range; the borrowed ones take their Orlog skill's level 1 values.

### Names and look

- **Names** (decision 8: "Saga names"): a champion keeps its creature's name, in blue; an elite gets a Norse name and byname in yellow, like the sagas ("Hrafn the Unbowed", "Ulf Bone-Gnawer"), from [`elite_names.csv`](../Corruption/Data/elite_names.csv). Under the name, a line lists its modifiers ("Fleet · Searing"), as in Diablo 3. Roaming rare elites have fixed names (below).
- **Look** (decision 9: "Glow, size, coloured bar"): the body stays as it is (red in rips); a soft blue or gold glow and light, 10% or 20% larger, and the health bar's name in blue or yellow with 3 or 4 stars. The game's enemy bar has star icons for 1 and 2 stars only (review point 5), so the bar needs a third and fourth. **A preview picture comes before the build.**

### Loot

Decision 10 ("×3, and elites guarantee"), each player's rolls their own as with all personal loot:
- **Champion:** each player's Magic, Rare, unique and orb chances ×3 (replacing the approved 3-star row's ×2 in `drop_modifiers.csv` when built).
- **Elite:** each player near it gets one guaranteed item, at least Magic (Rare 1 in 3), and orb chances ×5; 1 shard is dealt to the group. Unique chance ×2, as a roaming rare elite's (decision 31, U1: "×2, like a roaming elite").
- **Roaming rare elite:** the design's guaranteed Rare and ×2 unique chance (below).
- These multiply with the rip's tier and the map's loot affixes, as stars do today.

### Where they appear

| Where | What | Decision |
|---|---|---|
| **Rip waves** | every wave group may come as a champion pack (tier × 4%: 8% at tier 2 … 24% at tier 6) and, from tier 4, as an elite (tier × 1%); none at tier 1. More waves mean more of them. **Since decision 29 (2026-12-10) the waves also draw from the biome's own world-spawn list, so champions and elites can be any of its creatures** | 11: "A chance per wave group"; 29 |
| **The charged heart** (#97's corrupted-only affix, a later round) | at full charge, one elite with its minions; the charge starts again | 12: "An elite and its minions" |
| **Corrupted bosses at an altar** | every 4th summon is one champion pack instead (about one every 2 minutes); never elites | 13: "Every 4th summon a pack" |
| **A Guarded rip's guardian boss** | its summons follow the rip's tier chances | 13 |
| **The open world** | roaming rare elites (see [Roaming rare elites](#roaming-rare-elites-from-wow)) | 14 |
| **Terror zones and other routes to 3 stars** | a lone champion | 17 |

Chances and counts: [`Corruption/Data/elite_spawns.csv`](../Corruption/Data/elite_spawns.csv).

### Map tiers

*Built 2026-12-14 on `claude/confident-shannon-snvksz`, not play-tested.* No new tier (decision 16: "Health follows the loot", kept on the re-check with the corrected numbers, decision 28). **Every rip creature's health rises with its tier's drop multiplier**, one number for both, so risk buys reward: ×1.25 at tier 1, ×1.5, ×1.75, ×2, ×2.25 and ×2.5 at tier 6 (`drop_modifiers.csv`, rows `rip_tier_1` … `rip_tier_6`; not repeated in a new table). It multiplies with the stars, the ranks, Sturdy and Mighty and the group's health. A tier 5 two-star now has 6.75 times its base health instead of 3 (audit model): a tier 5 Abomination takes about 303 bow hits instead of 135, a Plains Fuling 5.6 instead of 2.5 (corrected audit, 2026-12-10).

### More creatures in rips

*Decided 2026-12-10 (Krogon, decisions 22 and 29 on `claude/admiring-faraday-8i6ekw`); built 2026-12-14 on `claude/confident-shannon-snvksz`, not play-tested.* Krogon: "We will need to include a wider variety of creatures in the rips." Today a rip's waves are only its boss's army raid (the Swamp's: draugr and skeletons). **The waves also draw from the biome's own world-spawn list at its stage**, alongside the army raid: the game's own spawn entries for that biome (creatures, how many at once, intervals, chances, group sizes, levels), as the army raid's entries are run today, with the tier's wave multiplier. So a Swamp rip brings abominations, wraiths, leeches and oozers; a Black Forest rip trolls and bears. "At its stage" leaves out entries that need a later boss and event-only entries (Fimbulvinter). **Day, night and weather are ignored inside a rip** (decision 30, W1: "Ignore both"): every entry can run at any time and in any weather; where the game gives a creature separate day and night (or rain) entries, only the one with more at once runs (decision 35: "Keep the stronger one"), e.g. Black Forest greydwarfs up to 6 at once.

### Open questions for the build round

Answered early on 2026-12-14 (Krogon's decisions 30–39 in the handoff): W1 day, night and weather ignored in rips, the stronger of paired entries kept (30, 35); U1 an elite's unique chance ×2 (31); M1 both skins allowed (32); M2 how often Jailer, Vortex and Plagued act (36); M3 Shielding's ward (37); M4 Vampiric's share (38); K1 fell away with the cap (33–34); the core is built in one round (39). **The preview picture** of the glow and the health bar was drawn first and **approved** (decision 2 on `claude/confident-shannon-snvksz`, `docs/images/elites_preview.png`); the core is built.

## Corrupted bosses

A corrupted boss is the vanilla boss with its numbers turned up and its summons turned on. No new attacks or animations. The visual is a tint and reused particles.

**Summoning:** offer a corrupted version of the boss's normal offering, e.g. a Corrupted deer trophy for Eikthyr. One item, same altar, same ritual, harder fight. Corrupted offerings are crafted at the Riftforge from the normal offering plus 1 Corruption shard. *Clarified 2026-10-28: the recipe takes the full normal offering (the altar's item and count, e.g. both deer trophies) plus 1 shard; the one corrupted item then summons the boss. The Queen, who has no altar, is corrupted with a corrupted Sealbreaker (Sealbreaker + 1 shard) used on her door.* *Decided 2026-10-30 (user): at altars filled through item stands (Moder 3 egg cups, Yagluth 5 totem stands, Fader 3 bell holders), **every** stand needs a corrupted item, each made from 1 item + 1 shard; a mix of corrupted and normal is refused. Built: `FEATURES.md` → Corrupted offerings; recipes in `Corruption/Data/offerings.csv`.*

### Changes over the vanilla boss

| Change | How | Starting value |
|---|---|---|
| Hits harder | Damage multiplier on all attacks | 1.5x |
| Takes less damage | Armour or damage-taken multiplier | 0.7x damage taken |
| Summons | Periodic spawn of the boss's own biome creatures, maddened | Every 30 s, 2–3 creatures. *Decided 2026-10-30 (user): the creatures are the boss's army raid (the same as its biome's rip waves); they arrive like a raid, 40–80 m from a player; at least 1 star (at most 2, see elite packs); at most 4 alive per player within the raid's range of the boss. Built: `FEATURES.md` → Corrupted bosses.* *Designed 2026-12-07 (Krogon, decision 13 on `claude/admiring-faraday-8i6ekw`); built 2026-12-14 on `claude/confident-shannon-snvksz`, not play-tested: every 4th summon at an altar is one champion pack instead; a Guarded rip's guardian summons by its rip's tier chances; summons are never elites ([Elites and champions](#elites-and-champions)).* |
| Look | Red tint via material colour (the shard's red; was purple, changed 2026-10-28), plus Bonemass poison cloud or Ashlands ember particles | — |
| Health | Unchanged in v1; damage reduction already lengthens the fight | 1.0x |

### Summons by boss (all already in the game)

*Superseded 2026-10-30 (user): each boss summons its army raid instead (Eikthyr: boars, necks; the Elder: greydwarfs, greylings, shamans, brutes; Bonemass: draugr, skeletons; Moder: drakes; Yagluth: fulings, brutes, shamans; the Queen: gjall, ticks, seekers, broods, soldiers; Fader: the Charred and twitchers; Kall: elakingar and Jötnar). The original list:*

- Eikthyr: boars, necks
- The Elder: greydwarfs, greydwarf brutes
- Bonemass: blobs, draugr
- Moder: drakes, wolves
- Yagluth: fulings, fuling berserkers
- The Queen: seekers, seeker soldiers
- Fader: Ashlands creatures, TBD

### Loot on kill

- 2–3 essences instead of 1
- Guaranteed shards (3–5), plus the 1 per player every boss kill gives
- One guaranteed orb per player, picked with the orb table's odds (user, 2026-11-23)
- Low chance at the boss's unique item (see [Loot and uniques](#loot-and-uniques))
- Normal vanilla drops as well

**Escalation (optional, later):** each corrupted kill in a row within a world-day tiers up the next summon's multipliers slightly. Push your luck for better drops.

## Exploration and world events

Three systems that keep the open world worth roaming after the maps are running.

### Roaming rare elites (from WoW)

*Decided 2026-12-07 (Krogon, decisions 14–15 on `claude/admiring-faraday-8i6ekw`, #45; not built): they are yellow elites of the [elite system](#elites-and-champions), built in their own round right after the elite core, before scars.*

- ~~Each biome has a few named elites~~ **Three hand-named elites per biome**, e.g. Grimbark the Elder Greydwarf or Svartbristle the Boar, each on one of the biome's own creatures ~~under the elite health cap~~ (any of them since decision 34 removed the cap). Draft names, creatures and modifiers (Claude's proposals, to confirm in their round): [`Corruption/Data/roaming_elites.csv`](../Corruption/Data/roaming_elites.csv).
- One ~~can be~~ is active per biome at a time, world-wide, wandering a ~~set~~ **150 m** area. It respawns ~~several game days~~ **3 in-game days** (the scars' 3 days) after it's killed. Only once the biome's boss is beaten, so early play stays vanilla.
- ~~Built from the vanilla creature with 2-star scaling plus a damage and health bump, a name above its head, and the corrupted tint.~~ **A 4-star elite** (×10 health, ~~the game's ×3 damage~~ 2-star damage (decision 26), gold glow and yellow name), **alone, with 3 fixed modifiers**. No new attacks.
- A minimap ping appears when a player gets within about 50 m, so exploring is what finds them.
- Guaranteed Rare item on kill, and 2x base unique chance; orb chances ×5 and 1 shard to the group, as any elite.

### Terror zones (from Diablo 2)

- Old rip sites come back. When a rip's scar fades, the site joins a pool. Each game day, one site from the pool reactivates as a terror zone.
- Terror zones spawn tougher creatures (+1 star), drop more shards, and count as a tier 2 rip for unique chances. *(2026-12-07, decision 17 on `claude/admiring-faraday-8i6ekw`: a creature the +1 star takes to 3 stars becomes a lone champion, with 1 modifier; see [Elites and champions](#elites-and-champions).)*
- Marked on the minimap with the day's terror zone announced on screen, so the group knows where to go.
- Pulls players back into biomes they've outgrown, with loot worth the trip.

### Secret map: Svartalfheim (Diablo 2's Cow Level, through Norse myth)

- Svartalfheim is the realm of the dwarves who forged Draupnir and Brisingamen. Valheim's Dvergr are already dwarves, so the realm reuses their creatures, buildings and props.
- The recipe is never hinted. It appears only when a player has picked up every ingredient, which vanilla's unlock rule handles for free. Proposed ingredients: a Black core, an Essence of Yagluth, a Corruption shard, and something oddly out of place, like a Dandelion.
- The rip lands in an unexplored Mistlands area where every spawn is a maddened Dvergr, ending at a dwarven treasure vault.
- Vault loot is weighted toward rings and uniques tied to dwarven myth.
- Other realms (Alfheim, Jotunheim, Helheim) can become further secret maps later.

## Talismans

A trophy talisman fully repels one creature type: it won't target, chase or attack the wearer. The point is quality of life. Once you've outgrown a biome, its trash mobs stop being a chore. Talismans are also the first thing to build: self-contained, and they exercise items, recipes and AI hooks.

**Recipe pattern:** 3 of the creature's trophy, 1 Chain (from the Swamp), 10 Leather scraps. Crafted at the workbench (the vanilla gear bench), not the map bench. Each creature type has its own recipe, which unlocks once the player has picked up all of its ingredients. Because Chain comes from the Swamp, trophy talismans arrive mid-game, after the early biomes are mastered.

### Effect: full repel

The matching creature type ignores the wearer completely. Other creatures, and other players without the talisman, are unaffected.

- A talisman covers the creature's family where that makes sense, e.g. the Greydwarf talisman covers greydwarfs, brutes and shamans.
- If the wearer attacks a repelled creature, it fights back as normal for that encounter.
- Talismans don't work inside rips. Maddened creatures ignore them.

Bosses have no talisman.

**Slots:** ~~one trophy talisman equipped at a time.~~ *Changed 2026-10-28:* **two talismans and one vanilla trinket** can be worn together; talismans have their own slots (added to EquipmentAndQuickSlots' equipment panel). Other talisman types with different effects will come later and are separate from this one (details TBD).

**Lore name:** Ægishjálmur charms (the Helm of Awe, a stave said to strike fear into enemies). Each charm could carry the stave as its icon with a creature-specific tint.

### Examples

| Talisman | Trophies | Repels |
|---|---|---|
| Greydwarf talisman | 3 Greydwarf trophies | Greydwarfs, brutes, shamans |
| Draugr talisman | 3 Draugr trophies | Draugr, draugr elites |
| Wolf talisman | 3 Wolf trophies | Wolves |
| Fuling talisman | 3 Fuling trophies | Fulings, berserkers, shamans |

All talismans also take 1 Chain and 10 Leather scraps.

**Rings:** rings get their own equipment slot, separate from talismans. Their effects centre on raising skill levels, for example +10 Axes or +15 Run. Lore rings like Draupnir fit here; see [Loot and uniques](#loot-and-uniques).

## Other systems

These came from the original brainstorm. They're worth doing but are not part of the core loop, so they sit after it in the build order.

### Wheel of powers

- Extend the vanilla Forsaken power radial to include powers granted by equipped items.
- Item powers: a strength belt (large carry-weight boost), a lightning ring from Eikthyr, and so on.
- Vanilla's Megingjord already uses Thor's belt name, so the power belt needs another: Brisingamen (Freyja's necklace) or a plain "Jotun Girdle".

### Inventory and equipment slots

- Dedicated equipment slots for talismans and rings, so they don't eat bag space. Two extra tabs off the main player inventory: a Currency tab (orbs, shards, Affix Splinters, runes) and a Maps tab. Affix Splinters don't stack, so they need the Currency tab (user, 2026-10-28). **Changed 2026-11-09 (user, #30): six tabs**, Bag · Currencies · Splinters · Maps · Runes · Essences. Currencies holds orbs and Corruption shards in fixed places; Essences the boss essences, in fixed places; Splinters is a plain bag-sized grid of single splinters (limited on purpose: collections go in chests); Runes is an empty placeholder that takes nothing until runes are built.
- *Decided 2026-10-29 (user), built:* the tabs are 8 × 4 each; picked-up currency and maps go straight to their tab (the bag only when it's full); tab contents weigh nothing; on death they go into the gravestone like the rest of the inventory. Boss essences count as currency. Detail: `FEATURES.md` → Currency and Maps tabs.
- WoW-style backpack with tabs is UI work on top of existing extended-inventory approaches. Check compatibility with popular inventory mods before building; it may be better to depend on one than to compete.
- *Decided 2026-10-28:* the group uses **AdventureBackpacks** for backpacks (it has its own models and textures) instead of us building one, and **EquipmentAndQuickSlots** for equipment slots. See [`mod-compatibility.md`](mod-compatibility.md).

### Skill rework

- Replace use-to-level with player levels and spendable stat points.
- Most invasive change in the list: vanilla reads skill values across combat, crafting and movement. Do it last, and consider shipping it as a separate optional module.
- Compare against EpicMMOSystem before building; it covers much of this ground.
- *Changed 2026-10-30:* now part of the Diablo 2-style classes, levels and skill trees, a separate plugin: [`class-design.md`](class-design.md) (EpicMMOSystem compared there).

## Loot and uniques

Corrupted loot is what keeps people running maps and farming bosses. Two layers: corrupted versions of normal gear, and rare uniques with a lore name and a build-defining effect.

### Corrupted gear

- **Corrupted gear only comes from using a shard** *(user, 2026-10-28)*: nothing drops already corrupted. The first draft's "vanilla gear dropping with a corrupted tint and 1–2 bonus affixes" is dropped; it predates the rarity model.
- Rip hearts (formerly rip chests) and corrupted bosses drop ordinary rolled loot (Normal, Magic, Rare, Unique); map tier sets the affix count and the rarity floor.
- **Corrupting at the Riftforge** *(decided by the user 2026-10-28)*: put a Normal, Magic or Rare item and 1 Corruption shard in the bench. One of three things happens:

  | Outcome | Chance | Result |
  |---|---|---|
  | Bricked | 25% | The item is destroyed |
  | Unchanged | 25% | Nothing added, but the item is now corrupted and locked |
  | Corrupted affix | 50% | The item gains **one corrupted affix on top of the normal limit**, and is locked. A Rare with 2 prefixes + 2 suffixes ends with 5 affixes; a Magic 1 + 1 ends with 3; a Normal item ends with 1 and keeps its rarity |

  Live chances: [`Corruption/Data/corruption_outcomes.csv`](../Corruption/Data/corruption_outcomes.csv) (tune there; code `CorruptionOutcomes.Roll`).
  - The corrupted affix rolls from the same pool as the item's normal affixes (`affixes.csv`, same item-class columns and weights), prefix or suffix. A separate corrupted-only pool may come later.
  - It may repeat a family the item already has, even on the same side (e.g. a second Enhanced damage prefix): the normal one-per-family rule doesn't bind it *(user, 2026-10-28)*.
  - If it completes a twin (the item has the prefix half and the corrupted affix is the suffix half, or the reverse), the two resonate *(user, 2026-10-28)*: ~~like a normal twin~~ **the corrupted half's rolled value and the item's value are added, plus 25% (user, 2026-11-10, as for splinters)**.
  - It is shown as its own line, marked corrupted, so it is clear which affix is the extra one. A resonant line it completes is marked corrupted too.
  - The affix caps (`affix_caps.csv`) do **not** apply to the corrupted affix *(user, 2026-10-28)*: the normal affixes are capped as usual, and the corrupted affix adds on top, so a corrupted item can go past a cap.
  - **Confirmation (user, 2026-11-10):** every shard use asks first, with the item's name, the cost and the chances from the table, saying that every surviving outcome locks the item; cancelling uses nothing; an attempt uses exactly one shard, also when the item is destroyed. Its own "Don't warn me again" tickbox, remembered per player. Each outcome is reported in words ("Corrupted and locked; no affix added.").
  - **Caps (user, 2026-11-10):** counted over everything worn: ordinary affixes are capped together, corrupted ones add on top. Players see each cap and how close they are, on a detailed character stats sheet (not in tooltips, which are too crowded; issue #60).
  - A Mirror's copy can't be corrupted (locked like a corrupted item; user, 2026-11-10).
  - A corrupted item is locked either way: no currency orb can change it afterwards, and it can't be corrupted again. Corruption is the final step, as in Path of Exile (Vaal Orb).
- ~~Decide early whether to build this or depend on Epic Loot.~~ **Decided 2026-10-27: build our own**, for full control.

### Boss uniques

One per boss, drop only from that boss, higher chance from corrupted kills.

| Boss | Unique | Lore | Effect idea |
|---|---|---|---|
| Eikthyr | Eikthyr's Band (ring) | Stag of the storm | Melee hits add lightning damage |
| The Elder | Rootbinder | The Elder's roots | Blocking roots nearby enemies briefly |
| Bonemass | Andvaranaut (ring) | Andvari's ring of endless gold | More coin and loot drops |
| Moder | Frostmaw Pendant | Moder's breath | Frost resistance; arrows slow targets |
| Yagluth | Draupnir (ring) | Odin's self-copying ring | Chance to duplicate resource drops |
| The Queen | Brisingamen | Freyja's necklace | Large carry weight boost |

### World uniques

Any creature or chest can drop a unique, Diablo 2-style. Where it drops sets the chance. The pool will grow a lot as the mod expands, so it's data-driven: new uniques are added in a config file, not in code.

| Source | Unique chance |
|---|---|
| Normal creature | 1 in 2,500 (base) |
| 1-star creature | 1.25x base |
| 2-star creature | 1.5x base |
| Vanilla dungeon chest | 1.5x base |
| Rip creature or rip heart loot (formerly rip chest) | 1.25x at tier 1, +0.25 per tier, up to 2.5x at tier 6 (`rip_tier_1` … `rip_tier_6` in `drop_modifiers.csv`) |
| 3-star creature (rips only) | 2x base |
| Corrupted boss | 3x base, on top of its boss unique roll |

*Live values (2026-10-27):* [`Corruption/Data/drop_chances.csv`](../Corruption/Data/drop_chances.csv) and [`drop_modifiers.csv`](../Corruption/Data/drop_modifiers.csv). Tune there; if they differ from this table, the data files win.

**Target pace:** about 1 unique per 20 hours of play. The base rate assumes roughly 100 kills or chests an hour, so 1 in 2,500 with these small multipliers lands near 1 per 20 hours. Log every unique roll during playtesting and adjust the base rate until the real pace matches; the multipliers should stay small so source only nudges the odds.

#### How the pool works

- Each unique has an item level tied to a biome. It can only drop in that biome or later ones, like Diablo 2's quality level. A Meadows boar can't drop an Ashlands unique.
- Each unique has its own weight within the pool, so some are far rarer than others.
- Orb of Chance stays a separate route to a unique and uses the same biome-gated pool.

#### Rules

- Uniques are not craftable. Drop only.
- No limit on how many copies of a unique can drop. The mod is for a group of 4 friends, so choice beats scarcity; surplus uniques can simply be destroyed.
- No downsides on loot. Uniques and corrupted gear only ever add power once you hold them. The one exception is the shard's 25% brick chance, which is a crafting gamble the player chooses to take, not a drawback on the item.

### Drops

- **Personal loot.** Every player near a kill gets their own roll for rare and unique items, so nobody fights over drops. Magic and Rare roll separately, but a kill that succeeds on both drops only the Rare; uniques roll on top (decided 2026-10-27). Drops are tagged to their owner: only that player can pick them up for the first 60 seconds, then anyone can. Players can still drop or trade items to each other freely. **Decided and built 2026-11-26 (Krogon, personal-loot round; passed alone on 1.0.30, merged in PR #88; two players untested):** 
  - **Invisible to others** (decision 2, over "everyone sees it"): during the 60 seconds other players see nothing, no item, no beam, no hover; then it appears for everyone. **No hover text** (decision 4): "Nothing. Since drops are not visible to the player they dropped for. Once 60 seconds is up, it doesn’t matter, everyone sees it. No owner name needed to display since loot is unlocked."
  - **Logging out or dying changes nothing** (decision 3): the 60 s run on the network's clock; a relog within the minute keeps the lock (it is on the character's id).
  - **What is personal** (decision 5, all three offered): kill loot (each nearby player's Magic/Rare gear, orbs, maps, the corrupted boss's guaranteed orb), each player's boss shard, and orbs from Hoardfinder's and of Hidden Riches (locked to whoever swung the tool). Rolled once for everyone, so shared: vanilla loot, boss essences, the first-kill and corrupted-boss bonus shards, creature shards, dungeon chests.
  - **Items players drop themselves are never locked** and get no beam.
  - **The rip heart's loot** is divided between the players, each keeping their own orb and gear rolls (decisions 6 and 9; see Rips → End loot).
- **Magic and rare drops** *(decided 2026-10-27)*: monsters drop randomly rolled items at low rates, starting at **Magic 1 in 50** and **Rare 1 in 100** per kill. Uniques and later rarities have their own separate chances. All chances live in easily tuned data tables ([`Corruption/Data/`](../Corruption/Data/README.md)), and other systems multiply them (corruption zones, scars, terror zones, map tiers). Workbench and forge crafting only makes Normal (vanilla) items; orbs are the path to better ones.
- **Which item drops** *(user, 2026-10-29)*: a random player-craftable weapon, shield, armour piece, cape (backpacks included), trinket or pickaxe from the creature's biome, with a 20% chance of one from the biome just before it; at upgrade level 1. Magic items get 1 affix twice as often as 2, Rares 3 twice as often as 4. Numbers: [`loot_rules.csv`](../Corruption/Data/loot_rules.csv); item list: [`loot_bases.csv`](../Corruption/Data/loot_bases.csv), built from the game data.
- **Loot beams.** Rare items get a yellow light pillar and uniques an orange-gold one, visible from about 50 m with a distinct sound. At 1 unique per 20 hours, nobody should ever lose one in the grass. **Decided and built 2026-11-26 (Krogon, personal-loot round; passed alone on 1.0.30, merged in PR #88):**
  - **On every Corruption drop** (decision 7; Krogon: "All orbs, shards, and magic, rare and unique loot"); vanilla items and essences get none. A beam is hidden along with a drop that is locked to someone else.
  - **Colours** (decision 10): Magic gear blue, Rare yellow, unique orange-gold, every orb white, shards red, maps green.
  - **Size by rarity** (decision 11): short and faint (2.5 m, no light) for Magic gear, shards and the common and uncommon orbs (Transmutation, Augmentation, Alchemy, Regal, Annulment); tall and bright (a small light, seen from about 50 m) for Rare gear, uniques, maps and the rare orbs (Exalted, Divine, Chance, Mirror). **After the play-test (decisions 13–14, 2026-11-26):** the tall beams are half the size (Krogon: "beam is massive though, way too big. shrink to half the size."), and every beam tapers from its base and pulses slowly (Krogon: "thick at base and thinner towards the top", "Would look better if the beam pulsated very slowly"). **After the final play-test (decision 16, 2026-11-26):** Krogon: "they look better but still not quite right. attached screenshot. Maybe they need more opacity or smokelike effect. they are too solid looking." The beams become soft-edged and see-through, with a faint glow and slow smoke-like wisps rising up them; this passed his look test the same day, with no changes to the numbers. Numbers: `personal_loot.csv`.
  - **Sound** (decisions 8 and 12): played for tall-beam drops only, to the owner only; common drops stay silent. Krogon picked by ear in the play-test: the game's skill-level-up sound stays for now (decision 15: "fine with the level up sound for now. maybe we can make our own custom sounds similar to diablo 4 drops sounds"); Rare and unique can get different ones later.
  - Live data: [`Corruption/Data/loot_beams.csv`](../Corruption/Data/loot_beams.csv) and [`personal_loot.csv`](../Corruption/Data/personal_loot.csv).

## Currency orbs

Path of Exile-style orbs let players craft their own gear instead of relying only on drops. They need a rarity system underneath, so gear gets PoE's four tiers, simplified for Valheim.

### Rarity tiers

| Rarity | Affixes | Notes |
|---|---|---|
| Normal | 0 | Vanilla items as crafted |
| Magic | 1–2 | One prefix and/or one suffix (see [`AFFIX_RULES.md`](AFFIX_RULES.md)) |
| Rare | 3–4 | PoE allows 6; 4 keeps Valheim gear readable. Up to 2 prefixes and 2 suffixes |
| Unique | Fixed | Boss uniques from their boss; world uniques can drop anywhere (see [Loot and uniques](#loot-and-uniques)) |

### The orbs

| Orb | What it does | How often (user, 2026-11-19) |
|---|---|---|
| Orb of Transmutation | Normal → Magic with 1 affix | Common |
| Orb of Augmentation | Adds an affix to a Magic item with 0 or 1; it stays Magic | Common |
| Orb of Alchemy | Normal → Rare | Uncommon |
| Regal Orb | Magic item with exactly 2 affixes → Rare, adding a third | Uncommon |
| Exalted Orb | Adds an affix to a Rare with room | Rare |
| Divine Orb | Rerolls the numbers on existing affixes | Rare |
| Orb of Annulment | Removes one random affix; the rarity never changes, even at 0 affixes | Uncommon |
| Orb of Chance | Normal item becomes Magic 50%, Rare 30%, Unique 20%; always Rare when no unique can come from that item | Rare: always rarer than Alchemy (user, 2026-11-20) |
| Jeweller's Orb | Adds a socket, up to a set maximum. Greyed out (can't be used) until sockets and runewords are designed | Doesn't drop until sockets exist |
| Mirror of Kalandra | Makes an exact copy, corrupted items included; the copy can never be modified or mirrored; the original is unchanged | Extremely rare |

**Where orbs drop (user, 2026-11-19, #33):** every orb can drop from all content: any creature kill (each nearby player rolls for themselves, as for gear; a boss is one kill), vanilla dungeon and location chests, the loot a rip heart spills (once per player near the rip; a chest until 2026-11-26), and gathering with the Hoardfinder's and of Hidden Riches affixes (a 1–5% chance per harvest of one orb, mostly common ones). Stars, rips, corrupted bosses and dungeon chests raise the chance. The rates follow Path of Exile's order, squeezed between our Magic rate (1 in 50 kills) and Unique rate (1 in 2,500); the Divine Orb is then made rarer, 1 in 10,000 ("super strong orbs and should be quite rare"), and the Orb of Chance rarer than Alchemy for good, 1 in 2,000 (2026-11-20: until uniques exist it gives a Rare like Alchemy, and later its unique chance must not outpace unique drops). **Replaces** the earlier sources (Transmutation from rip waves and chests; Exalted only from tier 3–4 rips and corrupted bosses; the Mirror only from tier 4 rips and a corrupted Queen or Fader): "All orbs should have a chance to drop from all content." Live numbers: [`Corruption/Data/orbs.csv`](../Corruption/Data/orbs.csv) and the `orb` column of [`drop_modifiers.csv`](../Corruption/Data/drop_modifiers.csv).

### Rules

- Orbs are applied at the Riftforge: put in the item and the orb, press craft. A bench UI is far simpler to build than PoE's right-click-onto-item.
- Orbs never brick an item. Only the Corruption shard can.
- Corrupted items (any shard use that doesn't brick the item) are locked; no orb works on them, except the Mirror of Kalandra (user, 2026-11-08). Corruption is the final step, as in PoE.
- Uniques can only be touched by Divine Orbs and Jeweller's Orbs.
- Orbs stack, live in their own Currencies tab (each orb in a fixed place, 2026-11-09), and can go through portals. They're meant to be traded between players.

### Affix Splinters and shattering

*Added 2026-10-28 (user), inspired by Last Epoch's affix shards and Rune of Shattering.* Every unwanted Magic or Rare drop becomes crafting material, and players can start an item on purpose instead of only gambling with orbs. Named **Affix Splinters** so they aren't confused with the Corruption shard.

**Shattering** (at the Riftforge, free):
- Put in a Magic or Rare item and shatter it. The item is destroyed. Costs nothing: no rune, no Corruption shard.
- Each affix line has a **50%** chance to become an Affix Splinter. Live value: [`Corruption/Data/shattering.csv`](../Corruption/Data/shattering.csv).
- **Uniques and corrupted items can't be shattered.** Nor can a Mirror's copy: it is locked like a corrupted item (user, 2026-11-10).
- **Room first (user, 2026-11-10):** before anything is rolled there must be a place for every splinter that could come out (one per displayed line), in the Splinters tab or the Bag, counting the Bag cell the item frees: otherwise "Make room for up to X splinters." Shattering is all or nothing; splinters are never lost or dropped on the ground. The confirmation is its own dialog listing each affix with its chance, with a "Don't warn me again" tickbox, remembered per player (user, 2026-11-10: players shatter many times).
- **A resonant twin line gives one splinter holding the combined resonant value** (user: "one of the most powerful crafting mechanics"). The line is one affix line, so it gets one 50% roll (confirmed by the user 2026-10-28).

**Affix Splinters:**
- One splinter holds **one affix line and the exact value it had** on the shattered item (e.g. "Swift +12% attack speed"). Affix ranges are the same on every item (the one-range rule in [`AFFIX_RULES.md`](AFFIX_RULES.md)), so the value means the same on any item it moves to.
- Each splinter carries its own value, so splinters **don't stack**. That is why the Currency and Maps tabs (see [Inventory and equipment slots](#inventory-and-equipment-slots)) are needed: splinters depend on that UI work.
- Applied at the Riftforge: put in the item and the splinter, press craft. The affix lands with the splinter's value; the splinter is used up.
- **Only on Normal and Magic items with fewer than 2 affixes.** Once an item has 2 affixes in total (from orbs, drops or splinters), splinters can't be used on it. A splinter on a Normal item makes it Magic. Rares, uniques and corrupted items never take splinters; to go further, use the Regal Orb (Magic → Rare) and the Exalted Orb, so orbs stay the way to finish an item.
- A **resonant splinter** is a prefix and a suffix together, so it counts as 2 affixes: it only fits an item with no affixes yet (a Normal item), which it turns into a Magic item with the resonant line. *Derived from the 2-affix limit and the twin rule; confirmed by the user 2026-10-28.*
- The normal affix rules apply: the affix must be one the item's class can roll (the item-class columns in `affixes.csv`), one affix per family per side, and a prefix splinter needs a free prefix slot (suffix likewise). ~~A splinter that completes a twin resonates as usual.~~ **Changed 2026-11-10 (user, #29):** a splinter that completes a twin is deterministic: the resonant line is the item's existing value plus the splinter's value, plus the resonance bonus (+25%), with no roll (Hale +14 and a splinter of the Bear +18 give +40). The line takes the prefix and the suffix place. An already-resonant splinter moves its exact combined value. A shard's corrupted affix that completes a twin works the same way: its half rolls, then the two values are added and the 25% goes on top (user, 2026-11-10). Randomly rolled affixes and orbs keep the rolled resonant range. "This rewards the player for saving shatters."
- Splinters can go through portals and be traded, like orbs.

**Technical notes:** one splinter item (a cloned, tinted vanilla prefab) whose affix and value live in `m_customData`, like affixes on gear; the tooltip shows which affix it holds. No new prefab per affix, so new rows in `affixes.csv` need no splinter work. Max stack size 1, so the game never merges two splinters with different values. Rules (shatter roll, which items can take a splinter): `Corruption/Rules/ShatterRules.cs`, unit-tested.

### Sockets

Sockets are a placeholder for now. They will feed a Diablo 2-style runeword system: specific runes in a specific order in a socketed item create a named runeword with fixed bonuses. Runewords are crafted at a bench rather than socketed by hand, to keep the mod simpler to write. Details to come.

**Naming:** the PoE names are fine for a private mod. If it's ever published, consider Norse names (e.g. "Rune of Odin" for the Exalted Orb) to avoid using Grinding Gear Games' item names.

## Gear affixes

Moved to [`AFFIX_RULES.md`](AFFIX_RULES.md) on 2026-10-27: prefixes and suffixes, biome tiers, twin mods and resonance, range display, caps and rare names (draft, not built).

## Balance rules and open questions

### Rules to hold to

- Map rewards scale to the map's biome, not the player's gear. An endgame character running Meadows maps (from Eikthyr's essence) gets Meadows loot, so there's no reason to farm low maps for top rewards.
- Shards drop fastest from high-tier rips, so progression pulls players upward.
- Nothing in the mod removes a vanilla logistics constraint outright (portals, carry weight, boat travel). Boosts, not bypasses.
- Loot never carries downsides. Danger lives in maps and fights, not in items.
- Multiplayer first: all spawning, teleporting and status changes must be server-authoritative so clients don't desync.

### Open questions

- Return mechanic: **decided.** Heart-gated, portals close after 1 game day, no fallback.
- Build corrupted gear ourselves or depend on Epic Loot: **decided 2026-10-27, build our own.**
- Inventory: build slots ourselves or depend on an existing inventory mod?
- Should scars be permanent until cleared, or expire after a few days?
- Unique limits: **decided**, unlimited copies.
- Does using a map in a group consume one map or one per player who enters?
- ~~Where do rips spawn relative to player bases? Minimum distance value.~~ **Decided 2026-11-26 (Krogon, rips round decision 12): 96 m from anything a player placed, for every rip** ("96m, every rip, everything a player placed"); built 2026-11-27, not play-tested.

## Build order and technical notes

Build in the order below. Each phase is playable on its own and teaches a system the next phase needs.

1. **Shard and bench.** Corruption shard item with drop tables on starred creatures and bosses. Map bench piece with pickup-unlock recipe. Proves items, recipes, pieces and drop hooks.
2. **Talismans.** Trophy talismans in one new slot, per-creature workbench recipes, a targeting patch so the matching creature ignores the wearer. Proves equipment slots and AI patching.
3. **Boss essences.** New drop per boss, 1 on normal kill. Small, but the map recipe depends on it.
4. **Maps and rips, basic.** Map item and the Maps inventory tab, landing-spot picker, two-way rip portal, one wave event via the raid system, maddened status effect. This is the big one.
5. **Affixes and tiers.** Bench rolling, affix data on the map item, 3-star scaling, tooltip. *(2026-12-07: 3 stars come with the elite system, designed in [Elites and champions](#elites-and-champions).)*
6. **Corrupted bosses.** Corrupted offering items the altars accept, multipliers, summon timer, tint.
7. **Loot and uniques.** Rip chest, rarity tiers and affixes, currency orbs and the Currency inventory tab, Affix Splinters and shattering (needs the Currency tab), shard corruption with brick chance, unique drops, personal loot, loot beams.
8. **Scars.** Area corruption after a rip closes, minimap marker, expiry. Then terror zones~~, roaming rare elites~~ and the Svartalfheim secret map. *(2026-12-07, Krogon's decision 15: roaming rare elites are built right after the elite core, before scars; they need nothing from scars.)*
9. **Wheel of powers and inventory.** Radial menu extension, item powers, bag UI.
10. **Skill rework.** Separate optional module.

### Technical notes for the Claude Code session

- Framework: BepInEx. Strongly consider Jötunn for items, recipes, pieces, status effects and prefab cloning; it removes most boilerplate. Harmony for behaviour patches.
- Register custom items and pieces inside the vanilla-prefabs-available hook, or they won't exist when recipes resolve.
- Clone vanilla prefabs (an existing trophy, a portal, a boss) and change stats and materials rather than importing new assets. A red material tint (the shard's colour; decided 2026-10-28) plus a reused particle system is the "corrupted" look.
- Explored-area data lives in the player's minimap state. Reading it is per client, so for a group, send the activator's chosen landing position to the server and let the server spawn the rip.
- Landing-spot validation has to wait for the zone to load. Teleport, then check ground height and biome, then re-roll if invalid.
- Rip waves: define a custom raid event with the biome's creature list; reuse its on-screen message. The maddened effect is a status effect applied on spawn that patches damage, speed, flee and faction checks.
- Corrupted boss summon: register each corrupted offering as an accepted item on its boss altar, then apply multipliers and start a summon coroutine on the spawned boss.
- All spawns and teleports must be server-side (ZNet owner checks) to stay in sync.
- Config file for every multiplier and drop rate listed in this doc so tuning never needs a rebuild.
- Log everything to the BepInEx log during development; it's the fastest way to see why an item didn't register.
