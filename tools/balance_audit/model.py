"""Balance audit model, second version (2026-12-10): the Amazon against every creature you can meet.

The first version (2026-12-07) counted only each rip's waves and matched creature attacks by name; Krogon withdrew it
(claude/admiring-faraday-8i6ekw decision 21: "do not guess any information about creatures"). This one reads every
creature fact from the game's own data:

- data/game-dump-1.0.32 (co_dump on Valheim 1.0.32, 2026-12-10): creature_details.csv (health, faction, resistances),
  creature_attacks.csv (the items each creature carries), creature_spawners.csv (locations, dungeon rooms, spawner
  objects, summons), weapon_attacks.csv (attack types, damage multipliers, bow draw), creatures.csv.
- data/game-dump-1.0.31 for the tables 1.0.32 left unchanged (checked 2026-12-10, line endings aside): items.csv,
  item_details.csv, spawns.csv (world spawns), events.csv and event_spawns.csv (raids), locations.csv.
- Game rules from the decompiled assembly_valheim (stand-in build 1.0.14), cited where used.

The player's side (her level, points, weapon skill, gear) are assumptions, stated in ASSUMPTIONS and on the page.
Run: python3 -I model.py <repo root> <out dir>  ->  <out dir>/audit2.json
"""
import csv, json, math, os, sys
from collections import defaultdict

REPO, OUT = sys.argv[1], sys.argv[2]
D31 = os.path.join(REPO, "data/game-dump-1.0.31")
D32 = os.path.join(REPO, "data/game-dump-1.0.32")


def rows(path):
    with open(path, encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


def num(x, default=0.0):
    try:
        return float(x)
    except (TypeError, ValueError):
        return default


BIOMES = ["Meadows", "BlackForest", "Swamp", "Mountain", "Plains", "Mistlands", "AshLands", "DeepNorth"]
LABEL = {"Meadows": "Meadows", "BlackForest": "Black Forest", "Swamp": "Swamp", "Mountain": "Mountains",
         "Plains": "Plains", "Mistlands": "Mistlands", "AshLands": "Ashlands", "DeepNorth": "Deep North"}
ITEM_BIOME = {"AshLands": "Ashlands"}  # items.csv spells it Ashlands
DT = ["blunt", "slash", "pierce", "fire", "frost", "lightning", "poison", "spirit"]
PHYS = ["blunt", "slash", "pierce"]

# HitData.ApplyModifier (decompiled): the factor each resistance level puts on a damage type.
MOD = {"Normal": 1.0, "Resistant": 0.5, "VeryResistant": 0.25, "SlightlyResistant": 0.75, "Weak": 1.5, "VeryWeak": 2.0,
       "SlightlyWeak": 1.25, "Immune": 0.0, "Ignore": 0.0}

# ------------------------------------------------------------------------------------------------ the game's data
items = {r["prefab"]: r for r in rows(os.path.join(D31, "items.csv"))}
item_det = {r["prefab"]: r for r in rows(os.path.join(D31, "item_details.csv"))}
wattack = {(r["prefab"], r["attack"]): r for r in rows(os.path.join(D32, "weapon_attacks.csv"))}
cdet = {r["prefab"]: r for r in rows(os.path.join(D32, "creature_details.csv"))}
cattacks = rows(os.path.join(D32, "creature_attacks.csv"))
spawners = rows(os.path.join(D32, "creature_spawners.csv"))
world = [r for r in rows(os.path.join(D31, "spawns.csv")) if r["m_enabled"] == "True"]
events = rows(os.path.join(D31, "events.csv"))
event_spawns = rows(os.path.join(D31, "event_spawns.csv"))
creatures32 = {r["prefab"]: r for r in rows(os.path.join(D32, "creatures.csv"))}
levels = {r["biome"]: r for r in rows(os.path.join(REPO, "Orlog/Data/biome_levels.csv"))}
amazon = [r for r in rows(os.path.join(REPO, "Orlog/Data/classes.csv")) if r["class"] == "Amazon"][0]
tiers = rows(os.path.join(REPO, "Corruption/Data/map_tiers.csv"))
drop_mods = {r["source"]: r for r in rows(os.path.join(REPO, "Corruption/Data/drop_modifiers.csv"))}
skill_vals = {(r["id"], r["value"]): [float(r["l%d" % i]) for i in range(1, 21)]
              for r in rows(os.path.join(REPO, "Orlog/Data/amazon_skill_values.csv"))}
passives = {r["id"]: [float(r["l%d" % i]) for i in range(1, 21)] for r in rows(os.path.join(REPO, "Orlog/Data/amazon_passives.csv"))}
skills_meta = {r["id"]: r for r in rows(os.path.join(REPO, "Orlog/Data/amazon_skills.csv"))}


def biomes_of(text):
    """A biome flag list as the dump writes it ("Meadows, BlackForest"); "-1" (every biome) gives every one."""
    text = (text or "").strip()
    if text == "-1":
        return set(BIOMES)
    return {b.strip() for b in text.split(",") if b.strip()}


# ------------------------------------------------------------------------------------------------ creatures
def resist(prefab):
    r = cdet.get(prefab, {})
    return {t: r.get("resist_" + t, "Normal") or "Normal" for t in DT}


def hurtable(prefab):
    return any(MOD.get(v, 1.0) > 0 for v in resist(prefab).values())


def attacks_of(prefab):
    """The creature's damaging attacks: items it carries whose primary attack makes a hit. An attack of type None
    only plays its animation (Attack.DoNonAttack deals no damage), so it is left out. Random weapons and sets are
    alternatives: the creature gets one of them."""
    out, seen = [], set()
    for a in cattacks:
        if a["creature"] != prefab or a["list"] in ("randomArmor", "randomShield"):
            continue
        it = items.get(a["item"])
        if not it or a["item"] in seen:
            continue
        seen.add(a["item"])
        dmg = {t: num(it[t]) for t in DT if num(it[t]) > 0}
        att = wattack.get((a["item"], "primary"), {})
        kind = att.get("m_attackType", "")
        if not dmg or kind in ("None", ""):
            continue
        mult = num(att.get("m_damageMultiplier"), 1.0)
        out.append({"item": a["item"], "list": a["list"] + ((":" + a["set"]) if a["set"] else ""), "type": kind,
                    "damage": {t: v * mult for t, v in dmg.items()}, "total": sum(dmg.values()) * mult,
                    "interval": num(item_det.get(a["item"], {}).get("m_aiAttackInterval")),
                    "range": num(item_det.get(a["item"], {}).get("m_aiAttackRange"))})
    return out


# Summons: an attack whose projectile is a spawn ability brings creatures (weapon_attacks m_attackProjectile ->
# creature_spawners prefab rows of spawner SpawnAbility).
ability = defaultdict(set)
for s in spawners:
    if s["source_kind"] == "prefab" and s["spawner"] == "SpawnAbility" and s["creature"]:
        ability[s["source"]].add(s["creature"])


def summons_of(prefab):
    found = set()
    for a in cattacks:
        if a["creature"] != prefab:
            continue
        proj = wattack.get((a["item"], "primary"), {}).get("m_attackProjectile", "")
        found |= ability.get(proj, set())
    return sorted(found)


# ------------------------------------------------------------------------------------------------ who you meet where
# Rip waves: the raids that stop at the biome boss's defeat key (Corruption RipRules.ArmyRaids). The boss is the one
# whose essence makes the biome's map (Corruption/Data/maps.csv -> essences.csv -> boss prefab).
# The boss is the one whose essence makes the biome's maps (Corruption/Data/essences.csv: boss, maps_into).
boss_of = {}
for r in rows(os.path.join(REPO, "Corruption/Data/essences.csv")):
    for b in BIOMES:
        if r["maps_into"] == LABEL[b]:
            boss_of[b] = r["boss"]


def army(b):
    key = creatures32.get(boss_of[b], {}).get("defeat_key", "")
    names = [e["m_name"] for e in events if e["m_enabled"] == "True" and key and key in (e["m_notRequiredGlobalKeys"] or "").split(",")]
    return names


# Which world-spawn unlock keys a player has at each biome's stage: she opens a biome's rips with its boss's essence,
# so every boss up to and including that biome's is beaten (keys from creatures.csv defeat_key, in biome order).
KEY_STAGE = {"defeated_eikthyr": 0, "defeated_gdking": 1, "defeated_bonemass": 2, "defeated_dragon": 3, "defeated_goblinking": 4,
             "defeated_queen": 5, "defeated_fader": 6, "defeated_frozenking": 7, "defeated_frozenking_p3": 7}

HOSTILE_FACTIONS = {"ForestMonsters", "Undead", "Demon", "MountainMonsters", "SeaMonsters", "PlainsMonsters",
                    "MistlandsMonsters", "DeepNorth"}

roster = {b: {} for b in BIOMES}


def entry(b, prefab):
    if prefab not in cdet:
        return None
    d = cdet[prefab]
    if d["class"] == "Player" or d["boss"] == "True" or prefab.startswith("Aspect_") or d["faction"] in ("Players", "PlayerSpawned", "TrainingDummy"):
        return None
    e = roster[b].get(prefab)
    if e is None:
        e = roster[b][prefab] = {"prefab": prefab, "name": d["name"], "health": num(d["health"]), "faction": d["faction"],
                                 "world": [], "rip": [], "places": [], "summoned_by": [], "min_level": 99, "max_level": 1}
    return e


for r in world:
    for b in biomes_of(r["m_biome"]) & set(BIOMES):
        e = entry(b, r["m_prefab"])
        if not e:
            continue
        cond = []
        cond.append({"TrueTrue": "day and night", "TrueFalse": "night", "FalseTrue": "day", "FalseFalse": "never"}[r["m_spawnAtNight"] + r["m_spawnAtDay"]])
        if r["m_requiredGlobalKey"]:
            cond.append("after " + r["m_requiredGlobalKey"])
        if r["m_requiredEnvironments"]:
            cond.append("weather " + r["m_requiredEnvironments"])
        if r["m_requiredPersistentEvent"]:
            cond.append("event " + r["m_requiredPersistentEvent"])
        key = r["m_requiredGlobalKey"]
        if r["m_requiredPersistentEvent"]:
            stage = "event"
        elif r["m_spawnAtNight"] == "False" and r["m_spawnAtDay"] == "False":
            stage = "never"
        elif key and KEY_STAGE.get(key, -1) > BIOMES.index(b):
            stage = "later"
        else:
            stage = "now"
        e["world"].append({"max": int(num(r["m_maxSpawned"])), "when": ", ".join(cond), "group": "%s-%s" % (r["m_groupSizeMin"], r["m_groupSizeMax"]),
                           "levels": "%s-%s" % (r["m_minLevel"], r["m_maxLevel"]), "stage": stage})
        e["min_level"] = min(e["min_level"], int(num(r["m_minLevel"], 1)))
        e["max_level"] = max(e["max_level"], int(num(r["m_maxLevel"], 1)))

for b in BIOMES:
    for ev in army(b):
        for s in event_spawns:
            if s["event"] == ev and s["m_enabled"] == "True":
                e = entry(b, s["m_prefab"])
                if e:
                    e["rip"].append({"raid": ev, "max": int(num(s["m_maxSpawned"]))})

for s in spawners:
    if s["source_kind"] not in ("location", "room") or not s["creature"]:
        continue
    for b in biomes_of(s["biome"]) & set(BIOMES):
        e = entry(b, s["creature"])
        if not e:
            continue
        e["places"].append(s["source"])
        e["min_level"] = min(e["min_level"], int(num(s["min_level"], 1)))
        e["max_level"] = max(e["max_level"], int(num(s["max_level"], 1)))

# Summoned creatures join the biome of their summoner.
for b in BIOMES:
    for prefab in list(roster[b]):
        for child in summons_of(prefab):
            e = entry(b, child)
            if e:
                e["summoned_by"].append(roster[b][prefab]["name"])

# ------------------------------------------------------------------------------------------------ the player
HEALTH_PER_D2, STAT_PER_LEVEL, DMG_PER_POINT = 0.5, 5, 0.01   # OrlogConfig defaults
player = {}
boss_points = 0
for b in BIOMES:
    lv = int(levels[b]["boss_level"])
    boss_points += int(levels[b]["boss_skill_points"])
    player[b] = {"level": lv, "stat_points": STAT_PER_LEVEL * (lv - 1), "skill_points": (lv - 1) + boss_points}


def dmg(r):
    return {t: num(r[t]) for t in DT}


def crafted(r):
    return "Recipes" in r["biome_via"]


def per_level(prefab):
    return num(item_det.get(prefab, {}).get("damage_per_level"))


def weapon_at(r, q):
    d = dmg(r)
    d["pierce"] += per_level(r["prefab"]) * (q - 1)   # item_details holds the per-level total only; the bows and spears here are pierce weapons
    return d


def best_cumulative(pred, score):
    out, best = {}, None
    for b in BIOMES:
        for r in items.values():
            if pred(r) and r["biome"] == ITEM_BIOME.get(b, b) and (best is None or score(r) > score(best)):
                best = r
        out[b] = best
    return out


bows = best_cumulative(lambda r: r["type"] == "Bow" and r["skill"] == "Bows" and crafted(r) and int(num(r["max_quality"])) > 1,
                       lambda r: sum(weapon_at(r, int(num(r["max_quality"]))).values()))
spears = best_cumulative(lambda r: r["skill"] == "Spears" and r["type"] == "OneHandedWeapon" and crafted(r) and int(num(r["max_quality"])) > 1,
                         lambda r: sum(weapon_at(r, int(num(r["max_quality"]))).values()))
arrows = best_cumulative(lambda r: r["type"] == "Ammo" and r["skill"] == "Bows" and crafted(r) and num(r["pierce"]) > 0
                         and sum(num(r[t]) for t in ["fire", "frost", "poison", "spirit", "lightning"]) == 0, lambda r: num(r["pierce"]))

# Health and armour: base 25, the three best consumable foods, Orlog's level and Vitality health; the best helmet,
# chest and legs at full upgrade (cumulative over the biomes reached).
food_pool, armour_best, defence = [], {"Helmet": None, "Chest": None, "Legs": None}, {}
for b in BIOMES:
    ib = ITEM_BIOME.get(b, b)
    food_pool += [r for r in items.values() if r["biome"] == ib and r["type"] == "Consumable" and num(r["food_health"]) > 0 and num(r["food_duration"]) > 0]
    picked, seen = [], set()
    for r in sorted(food_pool, key=lambda r: -num(r["food_health"])):
        if r["name"] not in seen:
            seen.add(r["name"]); picked.append(r)
        if len(picked) == 3:
            break
    for slot in armour_best:
        for r in items.values():
            if r["biome"] == ib and r["type"] == slot and crafted(r) and num(r["armor"]) > 0:
                a = num(r["armor"]) + num(r["armor_per_level"]) * (int(num(r["max_quality"])) - 1)
                if armour_best[slot] is None or a > armour_best[slot][1]:
                    armour_best[slot] = (r["name"], a)
    lv = player[b]["level"]
    base = 25 + sum(num(r["food_health"]) for r in picked)
    defence[b] = {"foods": [r["name"] for r in picked], "base_health": base,
                  "health": base + num(amazon["life_per_lvl"]) * HEALTH_PER_D2 * (lv - 1) + num(amazon["life_per_vit"]) * HEALTH_PER_D2 * player[b]["stat_points"] * 0.5,
                  "armour": sum(v[1] for v in armour_best.values()), "armour_set": [v[0] for v in armour_best.values()]}


def skill_factor(level):   # Skills.GetRandomSkillFactor, the average roll
    return 0.4 + 0.6 * min(100.0, level) / 100.0


THROW_X = num(wattack[(spears["Meadows"]["prefab"], "secondary")]["m_damageMultiplier"], 1.0)   # weapon_attacks.csv: 1.5 on every spear


def plain_hit(b, weapon, dmg_share=0.5, enhanced=0.0):
    """One plain hit as damage by type (average roll, no crit). Dexterity or Strength raises physical only."""
    lv = player[b]["level"]
    sf = skill_factor(lv)   # assumption: the game weapon skill equals her level
    attr = 1 + DMG_PER_POINT * player[b]["stat_points"] * dmg_share
    out = {t: 0.0 for t in DT}
    if weapon in ("bow",):
        w = weapon_at(bows[b], int(num(bows[b]["max_quality"])))
        a = dmg(arrows[b])
        for t in DT:
            v = w[t] * (1 + enhanced) + a[t]
            out[t] = v * sf * (attr if t in PHYS else 1.0)
    else:
        w = weapon_at(spears[b], int(num(spears[b]["max_quality"])))
        x = THROW_X if weapon == "throw" else 1.0
        for t in DT:
            out[t] = w[t] * (1 + enhanced) * sf * x * (attr if t in PHYS else 1.0)
    return out


def bow_draw_seconds(b):   # Humanoid.GetAttackDrawPercentage: lerp(draw, draw x 0.2, skill factor)
    draw = num(wattack[(bows[b]["prefab"], "primary")]["m_drawDurationMin"])
    return draw + (draw * 0.2 - draw) * min(100, player[b]["level"]) / 100.0


def dealt(hit, prefab):
    r = resist(prefab)
    return sum(v * MOD.get(r[t], 1.0) for t, v in hit.items())


def apply_armor(d, ac):   # HitData.ApplyArmor
    if ac <= 0:
        return d
    return d - ac if ac < d / 2 else min(1.0, d / (ac * 4)) * d


def star_health(stars):   # Character.SetupMaxHealth: base x level
    return stars + 1


def star_damage(stars):   # Attack.GetLevelDamageFactor
    return 1 + 0.5 * stars


def tier_health(t, with_decision16):
    """A rip creature's average health factor at tier t: 1 star at least, the tier's share of guaranteed 2-stars, the
    game's 10% second star otherwise (map_tiers.csv); with decision 16, times the tier's drop multiplier."""
    row = tiers[t - 1]
    g = num(row["two_star_percent"]) / 100
    p2 = g + (1 - g) * 0.10
    h = (1 - p2) * 2 + p2 * 3
    if with_decision16:
        h *= num(drop_mods[row["drop_source"]]["magic"])
    return h


# ------------------------------------------------------------------------------------------------ the tables
result_rows, ttk_rows, danger_rows = [], [], []
for b in BIOMES:
    pd = defence[b]
    hits_by = {w: plain_hit(b, w) for w in ("bow", "spear", "throw")}
    for prefab, e in sorted(roster[b].items(), key=lambda kv: (-kv[1]["health"], kv[0])):
        atts = attacks_of(prefab)
        strongest = max(atts, key=lambda a: a["total"]) if atts else None
        r = resist(prefab)
        weak = [t for t in DT if MOD.get(r[t], 1) > 1]
        strong = ["%s %s" % (t, r[t].replace("Resistant", "resistant").replace("Immune", "immune").replace("Ignore", "ignores").replace("Very", "very ")) for t in DT if MOD.get(r[t], 1) < 1]
        world_when = "; ".join(sorted({w["when"] for w in e["world"]}))
        hostile = e["faction"] in HOSTILE_FACTIONS and bool(atts)
        name = e["name"]
        quest = "<color" in name
        if quest:
            import re
            name = re.sub(r"<[^>]+>", "", name)
        stages = {w["stage"] for w in e["world"]}
        if quest:
            stage = "quest boss"
        elif e["rip"] or e["places"] or e["summoned_by"] or "now" in stages:
            stage = "now"
        elif "later" in stages:
            stage = "after a later boss"
        elif "event" in stages:
            stage = "Fimbulvinter event"
        else:
            stage = "never spawns"
        can_hurt = hurtable(prefab)
        row = {"biome": LABEL[b], "creature": name, "prefab": prefab, "faction": e["faction"], "hostile": hostile, "stage": stage,
               "health": e["health"], "world": world_when, "world_max": sum(w["max"] for w in e["world"]),
               "rip_waves": "yes" if e["rip"] else "", "places": len(set(e["places"])),
               "place_names": ", ".join(sorted(set(e["places"]))[:6]) + (" …" if len(set(e["places"])) > 6 else ""),
               "summoned_by": ", ".join(sorted(set(e["summoned_by"]))),
               "stars": "%d-%d" % (max(0, e["min_level"] - 1) if e["min_level"] < 99 else 0, e["max_level"] - 1),
               "weak": ", ".join(weak), "resists": ", ".join(strong), "can_be_hurt": can_hurt,
               "attack": strongest["item"] if strongest else "", "attack_damage": round(strongest["total"], 1) if strongest else 0,
               "attack_types": ", ".join("%s %g" % (t, v) for t, v in strongest["damage"].items()) if strongest else "",
               "attacks": len(atts)}
        for w in ("bow", "spear"):
            d = dealt(hits_by[w], prefab)
            row["hits_%s_0" % w] = round(e["health"] / d, 1) if d > 0 else None
            row["hits_%s_2" % w] = round(e["health"] * 3 / d, 1) if d > 0 else None
        if strongest and hostile:
            for stars, label in ((0, "0"), (2, "2")):
                taken = apply_armor(strongest["total"] * star_damage(stars) * (1.2 if stars == 2 else 1.0), pd["armour"])
                row["down_" + label] = round(pd["health"] / taken, 1) if taken > 0 else None
        result_rows.append(row)
        if not hostile or not can_hurt:
            continue
        for w in ("bow", "spear"):
            d = dealt(hits_by[w], prefab)
            for t in range(1, 7):
                for dec in (False, True):
                    for n in (1, 4):
                        hp = e["health"] * tier_health(t, dec) * (1 + 0.3 * (n - 1))
                        ttk_rows.append({"biome": LABEL[b], "creature": name, "prefab": prefab, "stage": stage, "weapon": w, "tier": t,
                                         "health_rule": "decision16" if dec else "today", "players": n,
                                         "in_waves": bool(e["rip"]), "hits": round(hp / d, 1)})
        if strongest:
            # Champions and elites hit like 2-stars (decision 26), so "Rip, 2 stars" covers them too.
            for scen, stars, mad, brutal in (("World, 0 stars", 0, 1.0, 1.0), ("Rip, 2 stars", 2, 1.2, 1.0),
                                             ("Rip, 2 stars, Brutal 100%", 2, 1.2, 2.0)):
                raw = strongest["total"] * star_damage(stars) * mad * brutal
                taken = apply_armor(raw, pd["armour"])
                danger_rows.append({"biome": LABEL[b], "creature": name, "prefab": prefab, "stage": stage, "scenario": scen,
                                    "attack": strongest["item"], "hit_taken": round(taken, 1), "hits_to_down": round(pd["health"] / taken, 1)})

inputs = []
for b in BIOMES:
    inputs.append({"biome": LABEL[b], "level": player[b]["level"], "stat_points": player[b]["stat_points"],
                   "weapon_skill": min(100, player[b]["level"]),
                   "bow": bows[b]["name"], "bow_damage": round(sum(weapon_at(bows[b], int(num(bows[b]["max_quality"]))).values())),
                   "arrow": arrows[b]["name"], "arrow_damage": round(num(arrows[b]["pierce"])),
                   "spear": spears[b]["name"], "spear_damage": round(sum(weapon_at(spears[b], int(num(spears[b]["max_quality"]))).values())),
                   "bow_draw_s": round(bow_draw_seconds(b), 2),
                   "bow_hit": round(sum(plain_hit(b, "bow").values()), 1), "thrust": round(sum(plain_hit(b, "spear").values()), 1),
                   "throw": round(sum(plain_hit(b, "throw").values()), 1),
                   "health": round(defence[b]["health"]), "vanilla_health": round(defence[b]["base_health"]), "armour": round(defence[b]["armour"]),
                   "foods": ", ".join(defence[b]["foods"]), "armour_set": ", ".join(defence[b]["armour_set"])})

os.makedirs(OUT, exist_ok=True)
with open(os.path.join(OUT, "audit2.json"), "w") as f:
    json.dump({"roster": result_rows, "ttk": ttk_rows, "danger": danger_rows, "inputs": inputs,
               "armies": {LABEL[b]: army(b) for b in BIOMES}, "throw_x": THROW_X}, f, indent=1)
print("roster", len(result_rows), "ttk", len(ttk_rows), "danger", len(danger_rows))


# ------------------------------------------------------------------------------------------------ her skills
def sv(sid, val, lv):
    return skill_vals[(sid, val)][lv - 1]


def eitr(sid, lv):
    m = skills_meta[sid]
    return num(m["eitr"]) + num(m["eitr_per_level"]) * (lv - 1)


def poison_total(dose, seconds):
    """SE_Poison.AddDamage: a new dose replaces the old one only if it is at least what's left; doses never add.
    A creature's poison lasts 1 + sqrt(dose) seconds (status_effects.csv: m_baseTTL 1, m_TTLPerDamage 1, m_TTLPower 0.5)."""
    if dose <= 0:
        return 0.0
    return dose / (1 + math.sqrt(dose)) * max(0.0, seconds - 1) + dose


def skill_rows(b):
    """Each skill's damage on its target, in plain hits of its weapon (a bow shot, a spear thrust), no crit.
    Javelin skills deal a share of the throw (x THROW_X a thrust, weapon_attacks.csv); Thunderstride and God's Rebuke
    skip Strength (Thunderstride.cs, GodsRebuke.cs)."""
    out = []
    for weapon, base_kind, skills in (("bow", "bow", ["MultipleShot", "Strafe", "Snipe", "WindLance", "ShackleShot", "FreezingArrow",
                                                         "ImmolationArrow", "VenomStrike", "ForkedLightning"]),
                                      ("spear", "spear", ["Jab", "Impale", "OdinsDance", "Thunderstride", "GungnirsThrow", "LightningBolt",
                                                          "PlagueJavelin", "LightningFury", "RansHook"])):
        base = sum(plain_hit(b, base_kind).values())
        throw = sum(plain_hit(b, "throw").values())
        nostr = sum(plain_hit(b, "spear", dmg_share=0.0).values())
        for sid in skills:
            for lv in (1, 10, 20):
                g = lambda v: sv(sid, v, lv) / 100
                if sid == "MultipleShot":
                    one, area, note = g("weapon_damage_pct") * base, g("weapon_damage_pct") * base, "%d arrows, one per enemy in the fan" % sv(sid, "arrows", lv)
                elif sid == "Strafe":
                    one, area, note = g("weapon_damage_pct") * base * sv(sid, "arrows_per_s", lv), 0, "per second of firing"
                elif sid in ("Snipe", "ShackleShot"):
                    one, area, note = g("weapon_damage_pct") * base, 0, ""
                elif sid == "WindLance":
                    one = area = g("weapon_damage_pct") * base; note = "through every enemy in a line"
                elif sid == "FreezingArrow":
                    area = g("blast_damage_pct") * base; one = base + area; note = "frost blast 3.3 m"
                elif sid == "ImmolationArrow":
                    area = (g("blast_damage_pct") + g("burn_damage_pct") * sv(sid, "burn_duration_s", lv)) * base; one = base + area; note = "fire blast and burning ground (fire adds up)"
                elif sid == "VenomStrike":
                    area = poison_total(g("cloud_damage_pct") * base, sv(sid, "cloud_duration_s", lv)); one = base + area; note = "poison cloud; doses don't add up"
                elif sid == "ForkedLightning":
                    area = g("fork_damage_pct") * base; one = base + area; note = "%d forks" % sv(sid, "forks", lv)
                elif sid == "Jab":
                    one, area, note = g("weapon_damage_pct") * g("speed_pct") * base, 0, "per thrust's worth of time (2.5x speed)"
                elif sid == "Impale":
                    one, area, note = g("weapon_damage_pct") * base, 0, "one thrust at 0.6x speed"
                elif sid == "OdinsDance":
                    one = area = g("weapon_damage_pct") * base; note = "every enemy within 2.5 m"
                elif sid == "Thunderstride":
                    one = area = g("weapon_damage_pct") * nostr; note = "all lightning, no Strength; 10 s cooldown"
                elif sid == "GungnirsThrow":
                    one, area, note = throw, 0, "the spear's own throw (x%g a thrust)" % THROW_X
                elif sid == "LightningBolt":
                    area = g("strike_damage_pct") * throw; one = g("weapon_damage_pct") * throw + area; note = "all lightning; sky strike 4 m"
                elif sid == "PlagueJavelin":
                    area = poison_total(g("cloud_damage_pct") * throw, sv(sid, "poison_duration_s", lv)); one = g("weapon_damage_pct") * throw + area; note = "poison cloud; doses don't add up"
                elif sid == "LightningFury":
                    one, area, note = g("weapon_damage_pct") * throw, g("bolt_damage_pct") * throw, "%d bolts, one per nearby enemy" % sv(sid, "bolts", lv)
                elif sid == "RansHook":
                    one, area, note = g("weapon_damage_pct") * throw, 0, "pulls the creature to you"
                out.append({"biome": LABEL[b], "weapon": weapon, "skill": skills_meta[sid]["name"], "level": lv,
                            "times_plain": round(one / base, 2), "area_each": round(area / base, 2),
                            "eitr": round(eitr(sid, lv), 1), "note": note})
    return out


skills_out = []
for b in BIOMES:
    skills_out += skill_rows(b)

# ------------------------------------------------------------------------------------------------ elite re-check
# Krogon's decisions 3 and 5: champion x6 health, elite x10; a creature can't be a rank whose health would pass the
# biome's own boss. Damage: decision 26 (2026-12-10, on this audit's numbers) holds both at the 2-star level (x2);
# hits_to_down_game keeps the game's own 3- and 4-star damage (x2.5, x3) that decision 3 first had, for comparison.
RANKS = (("champion", 6, 3), ("elite", 10, 4))
elite_rows = []
for b in BIOMES:
    boss = creatures32.get(boss_of[b], {})
    boss_hp = num(boss.get("health"))
    pd = defence[b]
    hits_by = {w: plain_hit(b, w) for w in ("bow", "spear")}
    for prefab, e in roster[b].items():
        row = next((r for r in result_rows if r["biome"] == LABEL[b] and r["prefab"] == prefab), None)
        if not row or row["stage"] != "now" or not row["hostile"] or not row["can_be_hurt"]:
            continue
        atts = attacks_of(prefab)
        strongest = max(atts, key=lambda a: a["total"])
        for rank, hx, stars in RANKS:
            hp = e["health"] * hx
            taken = apply_armor(strongest["total"] * star_damage(2) * 1.2, pd["armour"])
            taken_game = apply_armor(strongest["total"] * star_damage(stars) * 1.2, pd["armour"])
            elite_rows.append({"biome": LABEL[b], "creature": row["creature"], "prefab": prefab, "rank": rank, "health": hp,
                               "boss": boss.get("name", boss_of[b]), "boss_health": boss_hp, "allowed": hp <= boss_hp,
                               "in_waves": bool(e["rip"]),
                               "hits_bow": round(hp / dealt(hits_by["bow"], prefab), 1),
                               "hits_spear": round(hp / dealt(hits_by["spear"], prefab), 1),
                               "hits_to_down": round(pd["health"] / taken, 1), "hits_to_down_game": round(pd["health"] / taken_game, 1)})

with open(os.path.join(OUT, "audit2.json")) as f:
    data = json.load(f)
data["skills"] = skills_out
data["elites"] = elite_rows
with open(os.path.join(OUT, "audit2.json"), "w") as f:
    json.dump(data, f, indent=1)
print("skills", len(skills_out), "elites", len(elite_rows))
