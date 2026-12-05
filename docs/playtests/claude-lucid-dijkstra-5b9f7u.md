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
