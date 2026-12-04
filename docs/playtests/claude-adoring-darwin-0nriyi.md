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
