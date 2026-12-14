# Play-tests: `claude/confident-shannon-snvksz`

## Round: the elite core: champions and elites (#39, R2 + R3, 2026-12-14)

**Build:** the DLLs from this branch. The log's first Corruption line should read `Corruption <version> loaded (build: claude/confident-shannon-snvksz <commit>)`.
**Setup:** single player, Valheim 1.0.32, a test world, the group's mods loaded as usual. Press **F5**, type `devcommands`. Keep `BepInEx/LogOutput.log` open. Steps marked "god off": good armour and food, and fight weak creatures (greydwarfs in the Meadows).

**What's new, in short:**
- **Champions** (blue name and glow, 3 stars, 10% bigger, one modifier, in packs of 2–4) and **elites** (gold glow, a yellow saga name like "Hrafn the Unbowed", 4 stars, 20% bigger, 2–3 modifiers, with 2–4 two-star minions). Champions have 6 times a creature's health, elites 10 times, but both hit like a 2-star.
- **18 modifiers**: the 12 from the map affixes, plus Jailer, Vortex, Plagued, Molten, Shielding and Vampiric. `co_elite list` shows them all.
- **Rips** now also bring the biome's own creatures (trolls in the Black Forest, abominations and wraiths in the Swamp, day or night), their groups can come as champion packs (from tier 2) or elites (from tier 4), and every rip creature's health rises with the tier (×1.25 at tier 1 to ×2.5 at tier 6).
- **Corrupted bosses**: every 4th summon is a champion pack.
- **Loot**: champions ×3; an elite gives each player near it one Magic or Rare item for sure, more orbs, and 1 shard.
- `spawn <creature> 4` (or any creature reaching 3 stars) becomes a lone champion.

**Not known yet:** where exactly the modifier line sits under the stars (it couldn't be checked without the game); whether the glow is too strong or too weak.

### Checklist

**A. On the training dummy** (`god` on; stand in the Meadows; `spawn TrainingDummy`, look at it)

| Step | What to do | What you should see | Pass / Fail | Note |
|---|---|---|---|---|
| el-1 | Read the top of the log. | No red errors from Corruption. | | |
| el-2 | `co_elite champion` | The dummy grows a little (10%), with a soft **blue** glow and light. Its bar: the name in **blue**, **3 stars**, one modifier name under the stars. Log: `Elites: TrainingDummy is now a champion (level 4), modifiers […], max health 240000.` | | |
| el-3 | `co_elite elite` | Bigger again (20% over normal), a **gold** glow. The bar: a **yellow** saga name (e.g. "Ulf Bone-Gnawer"), **4 stars**, 2–3 modifier names under them ("Fleet · Searing"). Log: `… is now an elite (level 5) …, max health 400000.` Does the modifier line sit neatly under the stars? A screenshot helps. | | |
| el-4 | `co_elite clear` | Normal size, no glow, a plain bar again. | | |
| el-5 | `co_elite list` | 18 modifiers with their ranges. | | |
| el-6 | `co_elite elite stoneskin spellwarded`, hit it with a sword; `co_elite clear`, hit it again. | With the two skins, your sword numbers are about half of the plain dummy's. (Fire from a fire arrow or the Searing affix: also about half.) | | |

**B. Modifiers that fight back** (`god` **off**; `spawn Greydwarf` about 10 m away, look at it and type the command before it reaches you)

| Step | What to do | What you should see | Pass / Fail | Note |
|---|---|---|---|---|
| el-7 | `spawn Greydwarf 3` (a 2-star), let it hit you a few times and note the damage. Then a new greydwarf: `co_elite champion fleet`, let it hit you. | The champion runs faster but **hits about as hard as the 2-star**, not harder. | | |
| el-8 | `spawn Greydwarf 4` | It appears as a **lone champion**: blue name, 3 stars, glow, one modifier. Log: `… is now a lone_champion (level 4) …`. | | |
| el-9 | `co_elite elite jailer` on a greydwarf; let it hit you. | A **Shackled** icon; you can't walk or jump for about 2 s. Its next hits within 20 s don't shackle you. | | |
| el-10 | `co_elite elite vortex`; back away to 8–15 m while it chases you. | You're **yanked** to it (stopping about 2 m away). Not again for 20 s. Log: `Vortex: Greydwarf pulls a player …`. | | |
| el-11 | `co_elite elite plagued`; fight it. | Every 10 s a **poison cloud** at your feet; standing in it poisons you. | | |
| el-12 | `co_elite elite molten`; let it chase you around. | **Burning patches** on the ground behind it (about 4 at most); stepping in burns you. | | |
| el-13 | `spawn Greydwarf 3` beside it first, then `co_elite elite shielding` on one; fight them. | Every 40 s it and the greydwarfs near it get the **Fuling shaman's ward** bubble; your hits are soaked up until the ward breaks. Log: `Shielding: Greydwarf wards N creatures within … m`. | | |
| el-14 | `co_elite elite vampiric:75`; hurt it, then let it hit you. | A green **heal** number on it and its bar rises each time it hits you. | | |
| el-15 | `co_elite champion fleet frenzied` | It runs and attacks clearly faster (the map affixes' Fleet and Frenzied). | | |

**C. Rips** (`god` on to look, off to fight; wear the Corrupted wishbone as usual)

| Step | What to do | What you should see | Pass / Fail | Note |
|---|---|---|---|---|
| el-16 | `co_map Meadows 1`, open the rip, go to the heart. | Log: `Rip waves: Meadows runs N biome spawn entries …` listing Meadows creatures (greylings, boars, necks; **no deer**). They come with the waves. **No** blue or yellow creatures at tier 1. | | |
| el-17 | `co_map BlackForest 6`, open it, let the waves come for a few minutes. | Trolls, bears and the forest's own creatures join, by day too. **Blue champion packs** (2–4 of one kind) turn up often; now and then a **yellow elite** with 2–4 two-star minions. Log: `… (a champion pack)` and `… (an elite with its minions)`. | | |
| el-18 | `co_map Swamp 4`, open it. | Draugr and skeletons plus the Swamp's own: blobs, wraiths (even by day), leeches in the water, sometimes an abomination. Nothing stuck in the ground or in the air. | | |
| el-19 | Tier health: `spawn Greydwarf`, `co_stamp 6` on it, count your hits to kill it; then a plain `spawn Greydwarf`. | The stamped one takes about **2.5 times** as many hits. | | |

**D. Loot** (god on)

| Step | What to do | What you should see | Pass / Fail | Note |
|---|---|---|---|---|
| el-20 | `co_elite elite` on a greydwarf, kill it. Do it three times. | Each time **one Magic or Rare item** with your loot beam (Rare about 1 in 3), and **1 shard**; orbs turn up more often than from plain greydwarfs. | | |
| el-21 | `co_elite champion` on a few greydwarfs, kill them. | More Magic, Rare and orbs than plain greydwarfs (×3 chances); not guaranteed. | | |

**E. Bosses**

| Step | What to do | What you should see | Pass / Fail | Note |
|---|---|---|---|---|
| el-22 | A corrupted Eikthyr (corrupted deer trophy at his altar); fight for 2–3 minutes. | Every 4th summon (about every 2 minutes) is a **blue champion pack** of 2–4 boars or necks. Never yellow. Log: `Corrupted boss Eikthyr: summoned a champion pack of …`. | | |
| el-23 | `co_map Meadows 6 glorious bountiful glittering bulwarked guarded`, open it, go to the heart. | The red guardian Eikthyr's summons sometimes come as blue packs or a yellow elite. | | |
| el-24 | Send `BepInEx/LogOutput.log`. | No red errors. | | |

**With friends (Session 2, in `docs/PLAYTEST.md`):** everyone sees the same stars, name, glow and size; each player gets their own guaranteed item from an elite; Vortex pulls the right player; Shielding's ward shows for everyone.

### Your feedback

(none yet)
