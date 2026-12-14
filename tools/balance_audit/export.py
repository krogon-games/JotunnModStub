"""Turns audit2.json (model.py) into the audit page's data files: JSON {rows, meta}, meta carrying the code.
Run: python3 -I export.py <out dir>   (the same out dir as model.py)
"""
import json, os, statistics, sys

OUT = sys.argv[1]
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(OUT, "audit2.json")))
meta = [{"label": "model.py", "value": open(os.path.join(here, "model.py")).read(), "type": "code", "lang": "python"},
        {"label": "export.py", "value": open(os.path.abspath(__file__)).read(), "type": "code", "lang": "python"},
        {"label": "Inputs", "value": "data/game-dump-1.0.32 (co_dump on Valheim 1.0.32, 2026-12-10: creature_details, creature_attacks, "
                                     "creature_spawners, weapon_attacks, creatures), data/game-dump-1.0.31 (items, item_details, spawns, events, "
                                     "event_spawns: unchanged in 1.0.32), Orlog/Data and Corruption/Data tables; game rules from the decompiled "
                                     "assembly_valheim (stand-in build 1.0.14)"}]
BIOMES = ["Meadows", "Black Forest", "Swamp", "Mountains", "Plains", "Mistlands", "Ashlands", "Deep North"]
files = {}

# Every creature you can meet, one row per biome and creature prefab (names repeat for variants: the prefab tells them apart).
roster = []
for r in d["roster"]:
    where = []
    if r["world"]:
        where.append("world: " + r["world"])
    if r["rip_waves"]:
        where.append("rip waves")
    if r["places"]:
        where.append("%d place%s: %s" % (r["places"], "" if r["places"] == 1 else "s", r["place_names"]))
    if r["summoned_by"]:
        where.append("summoned by " + r["summoned_by"])
    roster.append({"biome": r["biome"], "creature": r["creature"], "prefab": r["prefab"], "stage": r["stage"],
                   "hostile": r["hostile"], "can_be_hurt": r["can_be_hurt"], "where": "; ".join(where), "stars": r["stars"],
                   "health": r["health"], "weak": r["weak"], "resists": r["resists"],
                   "attack": r["attack"], "attack_damage": r["attack_damage"], "attack_types": r["attack_types"],
                   "bow_0": r.get("hits_bow_0"), "bow_2": r.get("hits_bow_2"), "spear_0": r.get("hits_spear_0"), "spear_2": r.get("hits_spear_2"),
                   "down_0": r.get("down_0"), "down_2": r.get("down_2")})
files["roster"] = roster

# Hits to kill in rips: tiers 1 and 5, today's rips and with decision 16's tier health, alone and four players.
files["ttk"] = [{k: r[k] for k in ("biome", "creature", "prefab", "weapon", "tier", "health_rule", "players", "in_waves", "hits")}
                for r in d["ttk"] if r["stage"] == "now" and r["tier"] in (1, 5)]

files["danger"] = [{k: r[k] for k in ("biome", "creature", "prefab", "scenario", "attack", "hit_taken", "hits_to_down")}
                   for r in d["danger"] if r["stage"] == "now"]
files["elites"] = d["elites"]
files["inputs"] = d["inputs"]
files["skills"] = d["skills"]

# One row per biome: the numbers the page's sentences quote.
summary = []
for b in BIOMES:
    now = [r for r in d["roster"] if r["biome"] == b and r["stage"] == "now" and r["hostile"] and r["can_be_hurt"]]
    waves = [r for r in now if r["rip_waves"]]
    toughest = max(now, key=lambda r: r["hits_bow_2"])
    deadliest = min(now, key=lambda r: r["down_2"])
    el = [r for r in d["elites"] if r["biome"] == b]
    champ = [r for r in el if r["rank"] == "champion" and r["allowed"]]
    elite = [r for r in el if r["rank"] == "elite" and r["allowed"]]
    summary.append({"biome": b, "creatures": len(now), "in_waves": len(waves),
                    "toughest": toughest["creature"], "toughest_bow_2": toughest["hits_bow_2"],
                    "median_bow_2": round(statistics.median(r["hits_bow_2"] for r in now), 1),
                    "deadliest": deadliest["creature"], "deadliest_down_2": deadliest["down_2"],
                    "champion_max_bow": max(r["hits_bow"] for r in champ) if champ else None,
                    "elite_min_down": min(r["hits_to_down"] for r in elite) if elite else None,
                    "elite_min_down_game": min(r["hits_to_down_game"] for r in elite) if elite else None,
                    "elite_excluded": ", ".join(sorted({r["creature"] for r in el if r["rank"] == "elite" and not r["allowed"]}))})
files["summary"] = summary

os.makedirs(os.path.join(OUT, "files"), exist_ok=True)
for k, rows in files.items():
    path = os.path.join(OUT, "files", k + ".json")
    with open(path, "w") as f:
        json.dump({"rows": rows, "meta": meta}, f, separators=(",", ":"))
    print(k, len(rows), os.path.getsize(path))
