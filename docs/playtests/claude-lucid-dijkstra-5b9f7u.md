# Play-tests: `claude/lucid-dijkstra-5b9f7u` (Thunderstride)

## Round: Thunderstride's movement prototype (2026-12-05)

Only the movement: no damage, no look, no skill button yet. The question is whether the dash moves you safely: through creatures, never into walls or off cliffs, never stuck.

**Build:** the build stamp from the log (`Orlog 0.14.0 loaded (build: claude/lucid-dijkstra-5b9f7u …)`)
**Setup:** single player, `devcommands`. Bind a key so you don't need the console each time: `bind g orlog_stride` (any free key). Each dash prints what happened in the console (F5).

### Checklist
1. [ ] `st-1` Open flat ground, press your key → you shoot 8 m forward where the camera faces in a quarter of a second, land on your feet, no fall damage. A green line shows the path for a few seconds.
2. [ ] `st-2` Spawn a few creatures in a row (`spawn Greyling 4`, or two training dummies: `spawn TrainingDummy`), dash through them → you pass straight through and come out the far side; you never end up stuck inside one.
3. [ ] `st-3` Stand so the dash would end right on a creature (a troll is easiest: `spawn Troll`, then `god` on) → you come out just past it, or just in front of it if past it is blocked. The console says "moved off a creature".
4. [ ] `st-4` Dash at a wall, a tree, a big rock and your own building → you stop just before it, never inside it. The console names what stopped you.
5. [ ] `st-5` Dash up a gentle hill and down one → you follow the ground. At a steep hillside → you stop at its foot ("Steep").
6. [ ] `st-6` Dash towards a cliff edge or off a tall rock → you stop at the edge ("Edge"), you don't fly off.
7. [ ] `st-7` Dash into shallow water (knee-deep) → you go through it. Towards deep water → you stop at the edge ("Water").
8. [ ] `st-8` Try it jumping, swimming and mid-attack → it refuses with a message.
9. [ ] `st-9` Inside a building: dash across a room and through a doorway → you stop at walls, never pass through one; the roof doesn't confuse it.
10. [ ] `st-10` How it feels: try `orlog_stride 8 0.15` (faster), `orlog_stride 8 0.4` (slower), `orlog_stride 12` (longer), then `orlog_stride 8 0.25` to go back. Tell me what length and speed feel right. `orlog_stride show` only draws the line without moving.
11. [ ] `st-11` After a few dashes, walk into a creature normally → you bump into it again as usual (collisions come back).

### Your feedback

## Round: Thunderstride, the skill (2026-12-05)

Built from your answers (decisions 2-11). The movement steps above (`st-*`) still apply: `orlog_stride` now also shows the bolt, but costs nothing and hits nothing.

**Build:** the build stamp from the log (`Orlog 0.14.0 loaded (build: claude/lucid-dijkstra-5b9f7u …)`), and CraftingOverhaul from the same build (the new icon)
**Setup:** single player, `devcommands`, `orlog_class Amazon`, `orlog_level 20`, `orlog_skill Thunderstride 1`, put Thunderstride on a slot, a spear in hand. `god` off unless a step says otherwise.

### Checklist
1. [ ] `ts-1` The skills panel: Thunderstride sits where Lightning Strike was, with its new icon (a spear riding a zig-zag bolt) and a text that matches what it does.
2. [ ] `ts-2` Tap right click on open ground → you vanish, a blue-white bolt streaks 6 m along the ground where the camera faces with a crackling trail that fades, and you reappear in a lightning burst with thunder. No camera shake.
3. [ ] `ts-3` Eitr drops by 9 and stamina by about one thrust's worth; the slot shows a 10 s cooldown; tapping again during it says "Not ready yet".
4. [ ] `ts-4` `orlog_skill Thunderstride 20` → the dash is 12 m and costs 28 eitr.
5. [ ] `ts-5` `spawn TrainingDummy` twice, in a line a few metres apart; dash through both → each takes one hit of lightning (blue numbers). The console line `Thunderstride (rank …)` shows the damage per enemy.
6. [ ] `ts-6` `spawn Greyling 5`, dash through the group → every greyling on your path is hit once, ones further than about an arm's length to the side aren't. Turn and dash back through them: hit again.
7. [ ] `ts-7` Let a few greydwarfs attack you (`spawn Greydwarf 4`) and dash through them while they swing → no damage while dashing (hits can land again once you've arrived).
8. [ ] `ts-8` A boss (`spawn Eikthyr`, `god` on): dash through him → you pass through and come out the far side, and he takes full damage.
9. [ ] `ts-9` Stand facing a wall up close and tap → "No room to dash", and no eitr is paid. Dash at a wall, a cliff and deep water from further away → you stop before them, as in `st-4`…`st-7`.
10. [ ] `ts-10` Tap while jumping or swimming → "Needs solid ground". Mid-attack → nothing happens.
11. [ ] `ts-11` A dash that hits wears the spear a little (one thrust's worth); a dash through empty air doesn't.
12. [ ] `ts-12` Without a spear (bow or axe in hand) → it doesn't work, as other spear skills.
13. [ ] `ts-13` How it plays: dash through a pack and turn back. Does it change the fight the way you wanted? Length, speed, damage, cooldown, look: anything to change?
14. [ ] `ts-14` No red errors in the console (F5) during any of this.

### Your feedback

Krogon, 2026-12-06: "well done on this one. executed perfectly. the skill works great, no issues. Just asking for 1 change. double the distance for each level, all the way from level 1 to 20"
- `ts-1`…`ts-14` and `st-1`…`st-11`: passed.
- `ts-13` (how it plays): one change, the length doubled at every level.

### What changed after the feedback
- The length doubled at every level (decision 12): 12 m at skill level 1 → 24 m at 20 (was 6 → 12), the same speed (32 m/s), so the longest dash takes 0.75 s.

### Final play-test
1. [x] `fin-1` `orlog_skill Thunderstride 1`: the dash is 12 m. `orlog_skill Thunderstride 20`: 24 m, still smooth (about three-quarters of a second), still stopping before walls and cliffs, no errors in F5.

Krogon, 2026-12-06: "fin-1 passed". **The round passed.**
