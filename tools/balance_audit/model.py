"""Balance audit model: Amazon damage per biome vs rip creatures per map tier.

Reads the repository's data tables and the 1.0.31 game dump; game rules come from the decompiled
assembly_valheim (1.0.14 stand-in; formulas cited in SOURCES). Writes audit.json for the page.
Run: python3 -I model.py <repo root> <out dir>
"""
import csv, json, math, os, sys

REPO = sys.argv[1]
OUT = sys.argv[2]
DUMP = os.path.join(REPO, "data/game-dump-1.0.31")


def rows(path):
    with open(path, encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


BIOMES = ["Meadows", "BlackForest", "Swamp", "Mountain", "Plains", "Mistlands", "AshLands", "DeepNorth"]
LABEL = {"Meadows": "Meadows", "BlackForest": "Black Forest", "Swamp": "Swamp", "Mountain": "Mountains",
         "Plains": "Plains", "Mistlands": "Mistlands", "AshLands": "Ashlands", "DeepNorth": "Deep North"}
DUMP_BIOME = {"AshLands": "Ashlands"}  # items.csv spells it Ashlands

# ---------------------------------------------------------------- player progression
levels = {r["biome"]: r for r in rows(os.path.join(REPO, "Orlog/Data/biome_levels.csv"))}
amazon = [r for r in rows(os.path.join(REPO, "Orlog/Data/classes.csv")) if r["class"] == "Amazon"][0]
HEALTH_PER_D2 = 0.5          # OrlogConfig.HealthPerD2Life default
STAT_PER_LEVEL = 5           # OrlogConfig.StatPointsPerLevel
DMG_PER_POINT = 0.01         # OrlogConfig.DamagePerStrength / DamagePerDexterity (1%)

player = {}
boss_points = 0
for b in BIOMES:
    lv = int(levels[b]["boss_level"])
    boss_points += int(levels[b]["boss_skill_points"])
    player[b] = {
        "level": lv,
        "stat_points": STAT_PER_LEVEL * (lv - 1),
        "skill_points": (lv - 1) + boss_points,
        "max_skill_level": min(20, lv),  # SkillPace: a skill holds at most the character's level
    }

# ---------------------------------------------------------------- items
items = rows(os.path.join(DUMP, "items.csv"))
details = {r["prefab"]: r for r in rows(os.path.join(DUMP, "item_details.csv"))}
DT = ["blunt", "slash", "pierce", "fire", "frost", "lightning", "poison", "spirit"]
PHYS = ["blunt", "slash", "pierce"]


def dmg(r):
    return {k: float(r[k] or 0) for k in DT}


def crafted(r):
    return "Recipes" in r["biome_via"]


def best_cumulative(pred, score):
    out, best = {}, None
    for b in BIOMES:
        db = DUMP_BIOME.get(b, b)
        cands = [r for r in items if pred(r) and r["biome"] == db]
        for r in cands:
            if best is None or score(r) > score(best):
                best = r
        out[b] = best
    return out


def per_level(r):
    return float(details.get(r["prefab"], {}).get("damage_per_level") or 0)


def weapon_at(r, q):
    d = dmg(r)
    d["pierce"] += per_level(r) * (q - 1)  # damage_per_level: the pierce weapons here all scale pierce
    return d


bows = best_cumulative(lambda r: r["type"] == "Bow" and r["skill"] == "Bows" and crafted(r) and int(r["max_quality"]) > 1,
                       lambda r: sum(weapon_at(r, int(r["max_quality"])).values()))
spears = best_cumulative(lambda r: r["skill"] == "Spears" and r["type"] == "OneHandedWeapon" and crafted(r) and int(r["max_quality"]) > 1,
                         lambda r: sum(weapon_at(r, int(r["max_quality"])).values()))
arrows = best_cumulative(lambda r: r["type"] == "Ammo" and r["skill"] == "Bows" and crafted(r) and float(r["pierce"] or 0) > 0
                         and float(r["fire"] or 0) + float(r["frost"] or 0) + float(r["poison"] or 0) + float(r["spirit"] or 0) == 0,
                         lambda r: float(r["pierce"]))

# player health and armour per biome (best 3 consumable foods, best helmet/chest/legs at max quality, cumulative)
foods_by_biome, armour_by_biome = {}, {}
food_pool, armour_best = [], {"Helmet": None, "Chest": None, "Legs": None}
for b in BIOMES:
    db = DUMP_BIOME.get(b, b)
    food_pool += [r for r in items if r["biome"] == db and r["type"] == "Consumable" and float(r["food_health"] or 0) > 0
                  and float(r["food_duration"] or 0) > 0]
    top = sorted(food_pool, key=lambda r: -float(r["food_health"]))
    seen, picked = set(), []
    for r in top:
        if r["name"] in seen:
            continue
        seen.add(r["name"])
        picked.append(r)
        if len(picked) == 3:
            break
    foods_by_biome[b] = [(r["name"], float(r["food_health"])) for r in picked]
    for slot in armour_best:
        for r in items:
            if r["biome"] == db and r["type"] == slot and crafted(r) and float(r["armor"] or 0) > 0:
                q = int(r["max_quality"])
                a = float(r["armor"]) + float(r["armor_per_level"] or 0) * (q - 1)
                cur = armour_best[slot]
                if cur is None or a > cur[1]:
                    armour_best[slot] = (r["name"], a)
    armour_by_biome[b] = dict(armour_best)

# ---------------------------------------------------------------- creatures
creatures = {r["prefab"]: r for r in rows(os.path.join(DUMP, "creatures.csv"))}
# Each biome's rip waves are its boss's army raid(s) (Corruption/Rules/RipRules.ArmyRaids: raids that stop at the boss's defeat key)
ARMY = {"Meadows": ["army_eikthyr"], "BlackForest": ["army_theelder"], "Swamp": ["army_bonemass"], "Mountain": ["army_moder"],
        "Plains": ["army_goblin"], "Mistlands": ["army_gjall", "army_seekers"], "AshLands": ["army_charred", "army_charredspawners"],
        "DeepNorth": ["army_elakingar", "army_jotuns"]}
spawns = rows(os.path.join(DUMP, "event_spawns.csv"))
# Strongest attack per creature, from items.csv attack items (names matched by hand; the dump has no creature -> attack list)
ATTACKS = {
    "Neck": ["Neck_BiteAttack"], "Boar": ["boar_base_attack"],
    "Greydwarf": ["Greydwarf_attack", "Greydwarf_throw"], "Greyling": ["Greyling_attack"],
    "Greydwarf_Shaman": ["Greydwarf_shaman_attack"], "Greydwarf_Elite": ["Greydwarf_elite_attack"],
    "Draugr": ["draugr_axe", "draugr_sword", "draugr_bow"], "Skeleton": ["skeleton_sword", "skeleton_bow", "skeleton_mace"],
    "Hatchling": ["hatchling_spit_cold"],
    "Goblin": ["GoblinClub", "GoblinSword", "GoblinSpear", "GoblinTorch"], "GoblinBrute": ["GoblinBrute_Attack"],
    "GoblinShaman": ["GoblinShaman_attack_fireball", "GoblinShaman_attack_poke"],
    "Gjall": ["gjall_attack_spit"], "Tick": ["tick_attack"],
    "Seeker": ["seeker_claw_left", "seeker_pincers"], "SeekerBrood": ["babyseeker_attack"], "SeekerBrute": ["SeekerBrute_groundslam", "SeekerBrute_ram", "SeekerBrute_bite"],
    "Charred_Melee": ["charred_greatsword_swing", "charred_greatsword_thrust"], "Charred_Twitcher": ["charred_twitcher_scratch_l", "charred_twitcher_throw"],
    "Charred_Archer": ["charred_bow"],
    "ElakingMole": ["ElakingMole_AttackClaw"], "Elaking": ["Elaking_AttackClaw", "Elaking_AttackJump"], "ElakingLantern": ["Elaking_AttackLantern"],
    "JotunWarrior": ["JotunWarrior_attack_sword", "JotunWarrior_attack_cleave"],
}
item_by_prefab = {}
for r in items:
    item_by_prefab.setdefault(r["prefab"], r)


def strongest_hit(prefab):
    best = None
    for a in ATTACKS.get(prefab, []):
        r = item_by_prefab.get(a)
        if not r:
            continue
        d = dmg(r)
        if best is None or sum(d.values()) > sum(best[1].values()):
            best = (a, d)
    return best


waves = {}
for b in BIOMES:
    lst = []
    seen = set()
    for s in spawns:
        if s["event"] in ARMY[b] and s["m_prefab"] not in seen:
            seen.add(s["m_prefab"])
            p = s["m_prefab"]
            c = creatures.get(p)
            if not c:
                continue
            hit = strongest_hit(p)
            lst.append({"prefab": p, "name": c["name"], "health": float(c["health"]), "max_alive": int(s["m_maxSpawned"]),
                        "hit_name": hit[0] if hit else None, "hit": hit[1] if hit else None})
    waves[b] = lst

# ---------------------------------------------------------------- tables
skill_vals = {}
for r in rows(os.path.join(REPO, "Orlog/Data/amazon_skill_values.csv")):
    skill_vals[(r["id"], r["value"])] = [float(r["l%d" % i]) for i in range(1, 21)]
passives = {r["id"]: [float(r["l%d" % i]) for i in range(1, 21)] for r in rows(os.path.join(REPO, "Orlog/Data/amazon_passives.csv"))}
skills_meta = {r["id"]: r for r in rows(os.path.join(REPO, "Orlog/Data/amazon_skills.csv"))}
tiers = rows(os.path.join(REPO, "Corruption/Data/map_tiers.csv"))
map_affixes = {r["id"]: r for r in rows(os.path.join(REPO, "Corruption/Data/map_affixes.csv"))}


def sv(sid, val, lv):
    return skill_vals[(sid, val)][lv - 1]


def eitr(sid, lv):
    m = skills_meta[sid]
    return float(m["eitr"]) + float(m["eitr_per_level"]) * (lv - 1)


# ---------------------------------------------------------------- game rules (decompiled)
def skill_factor(level):            # Skills.GetRandomSkillFactor: mean of lerp(0.4, 1, level/100) +/- 0.15
    return 0.4 + 0.6 * min(100.0, level) / 100.0


def star_health(stars):             # Character.SetupMaxHealth: base x level, level = stars + 1
    return stars + 1


def star_damage(stars):             # Attack.GetLevelDamageFactor: 1 + (level - 1) x 0.5
    return 1 + 0.5 * stars


def group_health(n):                # Game.GetDifficultyDamageScaleEnemy: damage to creatures / (1 + 0.3 (n-1)), n <= 5 within 100 m
    return 1 + 0.3 * (min(n, 5) - 1)


def group_damage(n):                # Game.GetDifficultyDamageScalePlayer: creature hits x (1 + 0.04 (n-1))
    return 1 + 0.04 * (min(n, 5) - 1)


def apply_armor(d, ac):             # HitData.ApplyArmor
    if ac <= 0:
        return d
    if ac < d / 2:
        return d - ac
    return min(1.0, d / (ac * 4)) * d


MADDENED = 1.2                      # Corruption Maddened: Dvergr power's m_damageModifier (design doc: x1.2)
LEVELUP_CHANCE = 0.10               # map_tiers.csv notes: the game's 10% chance of a second star at tier 1

# ---------------------------------------------------------------- gear (affixes.csv ranges; AFFIX_RULES twin resonance +25%)
GEAR = {
    "normal": {"label": "Normal (no affixes)", "enh": 0.0, "elem": 0.0, "skill": 0},
    "magic": {"label": "Magic, typical (mid rolls)", "enh": 0.115, "elem": 0.30, "skill": 0},
    "rare": {"label": "Rare, typical (mid rolls)", "enh": 0.115, "elem": 0.60, "skill": 12},
    "rare_best": {"label": "Rare, best (top rolls, resonant twin)", "enh": 0.19, "elem": 1.25, "skill": 20},
}


def hit(b, weapon, gear, wskill, dmg_share):
    """One plain hit's damage (average roll), split physical / elemental, before crits and creature effects."""
    g = GEAR[gear]
    lv = player[b]["level"]
    sk = min(100, wskill(lv) + g["skill"])
    sf = skill_factor(sk)
    attr = 1 + DMG_PER_POINT * player[b]["stat_points"] * dmg_share
    if weapon == "bow":
        w = bows[b]
        wd = weapon_at(w, int(w["max_quality"]))
        a = dmg(arrows[b])
        wphys = sum(wd[k] for k in PHYS) * (1 + g["enh"])
        welem = sum(wd[k] for k in DT if k not in PHYS) * (1 + g["enh"]) + wphys * g["elem"]
        phys = (wphys + sum(a[k] for k in PHYS)) * sf * attr
        elem = (welem + sum(a[k] for k in DT if k not in PHYS)) * sf
    else:
        w = spears[b]
        wd = weapon_at(w, int(w["max_quality"]))
        wphys = sum(wd[k] for k in PHYS) * (1 + g["enh"])
        welem = sum(wd[k] for k in DT if k not in PHYS) * (1 + g["enh"]) + wphys * g["elem"]
        phys = wphys * sf * attr
        elem = welem * sf
    return phys, elem


def poison_total(per_second, seconds):
    """SE_Poison.AddDamage: a new dose replaces the old one only if it is at least what's left, and restarts the clock;
    doses don't add. On a creature ttl = m_baseTTL 1 + (dose x m_TTLPerDamage 1) ^ m_TTLPower 0.5 (status_effects.csv).
    A cloud re-doses every second for `seconds`: the creature takes dose/ttl a second while inside, then the last dose."""
    if per_second <= 0:
        return 0.0
    ttl = 1 + math.sqrt(per_second)
    inside = max(0.0, seconds - 1)
    return per_second / ttl * inside + per_second


def crit_avg(phys, elem, chance):
    return phys * (1 + min(1.0, chance)) + elem


def sharpshooter_avg_chance(cs, gain, grace, interval, seconds=20000.0, dt=0.05):
    """Long-run average crit chance per hit with Sharpshooter (SharpshooterRules), hits every `interval` s, expected-value
    walk (the bonus path is deterministic given crit/no-crit, so simulate with fractional probability weights)."""
    import random
    rng = random.Random(7)
    t, bonus, reset_at, next_hit, crits, hits = 0.0, 0.0, -1.0, 0.0, 0, 0
    while t < seconds:
        if reset_at >= 0 and t >= reset_at:
            bonus, reset_at = 0.0, -1.0
        if t >= next_hit:
            c = min(100.0, cs + bonus) / 100.0
            hits += 1
            if rng.random() < c:
                crits += 1
                if reset_at < 0:
                    reset_at = t + grace
            next_hit += interval
        if reset_at < 0:
            bonus = min(100.0, bonus + gain * dt)
        t += dt
    return crits / hits


# ---------------------------------------------------------------- skills as shares of a plain hit (single target)
def skill_hit(sid, lv, phys, elem, crit):
    """(single-target damage of one use, extra area damage per other enemy, note). Lightning/frost/fire/poison parts
    from skill shares don't crit (Critical Strike doubles physical only, Orlog Passives.cs)."""
    tot = phys + elem
    c = lambda p, e: crit_avg(p, e, crit)
    if sid == "Plain":
        return c(phys, elem), 0, ""
    if sid == "MultipleShot":
        s = sv(sid, "weapon_damage_pct", lv) / 100
        n = sv(sid, "arrows", lv)
        return c(phys * s, elem * s), c(phys * s, elem * s), "%d arrows, one per enemy in the fan" % n
    if sid == "Strafe":
        s = sv(sid, "weapon_damage_pct", lv) / 100
        return c(phys * s, elem * s) * sv(sid, "arrows_per_s", lv), 0, "per second of firing (6 arrows a second)"
    if sid in ("Snipe", "WindLance", "ShackleShot", "RansHook"):
        s = sv(sid, "weapon_damage_pct", lv) / 100
        area = c(phys * s, elem * s) if sid == "WindLance" else 0
        return c(phys * s, elem * s), area, ""
    if sid == "FreezingArrow":
        blast = tot * sv(sid, "blast_damage_pct", lv) / 100
        return c(phys, elem) + blast, blast, "blast 3.3 m, freezes 2 s"
    if sid == "ImmolationArrow":
        blast = tot * sv(sid, "blast_damage_pct", lv) / 100
        burn = tot * sv(sid, "burn_damage_pct", lv) / 100 * sv(sid, "burn_duration_s", lv)
        return c(phys, elem) + blast + burn, blast + burn, "blast + 4 s of burning ground"
    if sid == "VenomStrike":
        cloud = poison_total(tot * sv(sid, "cloud_damage_pct", lv) / 100, sv(sid, "cloud_duration_s", lv))
        return c(phys, elem) + cloud, cloud, "4 s in the cloud; poison doses don't add up"
    if sid == "ForkedLightning":
        fork = tot * sv(sid, "fork_damage_pct", lv) / 100
        return c(phys, elem) + fork, fork, "%d forks" % sv(sid, "forks", lv)
    if sid == "Jab":
        s = sv(sid, "weapon_damage_pct", lv) / 100 * sv(sid, "speed_pct", lv) / 100
        return c(phys * s, elem * s), 0, "per thrust's time (2.5x speed)"
    if sid == "Impale":
        s = sv(sid, "weapon_damage_pct", lv) / 100
        return c(phys * s, elem * s), 0, "one thrust at 0.6x speed"
    if sid == "OdinsDance":
        s = sv(sid, "weapon_damage_pct", lv) / 100
        return c(phys * s, elem * s), c(phys * s, elem * s), "every enemy within 2.5 m"
    if sid == "Thunderstride":
        # Thunderstride.cs: weapon damage x skill roll x attack multiplier, all lightning: no Strength, no crit
        s = sv(sid, "weapon_damage_pct", lv) / 100
        return tot_noattr * s, tot_noattr * s, "every enemy on the dash; 10 s cooldown"
    if sid == "LightningBolt":
        s = sv(sid, "weapon_damage_pct", lv) / 100
        st = sv(sid, "strike_damage_pct", lv) / 100
        return tot * (s + st), tot * st, "all lightning; sky strike 4 m"
    if sid == "PlagueJavelin":
        cl = poison_total(tot * sv(sid, "cloud_damage_pct", lv) / 100, sv(sid, "poison_duration_s", lv))
        naive = tot * sv(sid, "cloud_damage_pct", lv) / 100 * sv(sid, "poison_duration_s", lv)
        return c(phys, elem) + cl, cl, "cloud 4 m; poison doses don't add up (the tooltip's sum would be %d)" % round(naive)
    if sid == "LightningFury":
        bolt = tot * sv(sid, "bolt_damage_pct", lv) / 100
        n = sv(sid, "bolts", lv)
        return c(phys, elem), bolt, "%d bolts, one per nearby enemy" % n
    if sid == "GungnirsThrow":
        return c(phys, elem), 0, "the spear's throw (its own multiplier isn't in our data: counted as 1)"
    raise KeyError(sid)


BOW_SKILLS = ["Plain", "MultipleShot", "Strafe", "Snipe", "WindLance", "ShackleShot", "FreezingArrow", "ImmolationArrow", "VenomStrike", "ForkedLightning"]
SPEAR_SKILLS = ["Plain", "Jab", "Impale", "OdinsDance", "Thunderstride", "LightningBolt", "PlagueJavelin", "LightningFury", "RansHook"]
NAMES = {"Plain": "Plain hit", "MultipleShot": "Multishot", "Strafe": "Strafe (per second)", "Snipe": "Snipe (full charge)",
         "WindLance": "Wind Lance", "ShackleShot": "Shackle Shot", "FreezingArrow": "Freezing Arrow", "ImmolationArrow": "Immolation Arrow",
         "VenomStrike": "Venom Strike", "ForkedLightning": "Forked Lightning", "Jab": "Jab (per thrust's time)", "Impale": "Impale",
         "OdinsDance": "Odin's Dance", "Thunderstride": "Thunderstride", "LightningBolt": "Lightning Bolt", "PlagueJavelin": "Plague Javelin",
         "LightningFury": "Lightning Fury", "RansHook": "Rán's Hook", "GungnirsThrow": "Gungnir's Throw"}


def scenario(wskill_rule, dmg_share):
    out = {}
    global tot_noattr
    for b in BIOMES:
        out[b] = {}
        for weapon, sk in (("bow", BOW_SKILLS), ("spear", SPEAR_SKILLS)):
            out[b][weapon] = {}
            for gear in GEAR:
                phys, elem = hit(b, weapon, gear, wskill_rule, dmg_share)
                p0, e0 = hit(b, weapon, gear, wskill_rule, 0.0)
                tot_noattr = p0 + e0
                row = {"phys": phys, "elem": elem}
                for lv in (1, 10, 20):
                    cs = passives["CriticalStrike"][lv - 1]
                    for sid in sk:
                        for cname, chance in (("nocrit", 0.0), ("crit", cs / 100.0)):
                            single, area, note = skill_hit(sid, lv, phys, elem, chance)
                            row["%s|%d|%s" % (sid, lv, cname)] = {"single": single, "area": area, "note": note,
                                                                   "eitr": eitr(sid, lv) if sid in skills_meta else 0}
                out[b][weapon][gear] = row
    return out


wskill_char_level = lambda lv: lv  # assumption shown on the page: vanilla weapon skill = character level
DATA = {"half": scenario(wskill_char_level, 0.5), "none": scenario(wskill_char_level, 0.0), "all": scenario(wskill_char_level, 1.0)}

# Sharpshooter long-run crit chance at shot intervals
sharp = {}
for lv in (1, 10, 20):
    cs = passives["CriticalStrike"][lv - 1]
    gain = sv("Sharpshooter", "crit_per_s", lv)
    grace = sv("Sharpshooter", "grace_s", lv)
    sharp[lv] = {"crit_strike": cs, "gain": gain, "grace": grace,
                 "by_interval": {str(i): round(100 * sharpshooter_avg_chance(cs, gain, grace, i), 1) for i in (0.5, 1.0, 1.5, 2.0, 3.0)},
                 "alone_by_interval": {str(i): round(100 * sharpshooter_avg_chance(0.0, gain, grace, i), 1) for i in (0.5, 1.0, 1.5, 2.0, 3.0)}}

# ---------------------------------------------------------------- creatures per tier
def tier_star_mix(t):
    g = float(tiers[t - 1]["two_star_percent"]) / 100
    p2 = g + (1 - g) * LEVELUP_CHANCE
    return {1: 1 - p2, 2: p2}


creature_table = {}
for b in BIOMES:
    creature_table[b] = []
    for w in waves[b]:
        hitd = w["hit"]
        creature_table[b].append({
            "name": w["name"], "prefab": w["prefab"], "health": w["health"], "max_alive": w["max_alive"],
            "hit_name": w["hit_name"], "hit_total": sum(hitd.values()) if hitd else None,
            "hit_phys": sum(hitd[k] for k in PHYS) if hitd else None,
        })

player_def = {}
for b in BIOMES:
    foods = foods_by_biome[b]
    lv = player[b]["level"]
    base = 25 + sum(h for _, h in foods)
    orlog_level = float(amazon["life_per_lvl"]) * HEALTH_PER_D2 * (lv - 1)
    per_vit = float(amazon["life_per_vit"]) * HEALTH_PER_D2
    armour = sum(a for _, a in armour_by_biome[b].values())
    player_def[b] = {"base_health": base, "foods": foods, "orlog_level_health": orlog_level, "health_per_vit": per_vit,
                     "stat_points": player[b]["stat_points"], "armour": armour,
                     "armour_set": {k: v[0] for k, v in armour_by_biome[b].items()}}

result = {
    "biomes": BIOMES, "labels": LABEL,
    "player": player, "player_def": player_def,
    "bows": {b: {"name": bows[b]["name"], "damage_max_q": weapon_at(bows[b], int(bows[b]["max_quality"]))} for b in BIOMES},
    "arrows": {b: {"name": arrows[b]["name"], "pierce": float(arrows[b]["pierce"])} for b in BIOMES},
    "spears": {b: {"name": spears[b]["name"], "damage_max_q": weapon_at(spears[b], int(spears[b]["max_quality"]))} for b in BIOMES},
    "gear": GEAR, "hits": DATA, "names": NAMES, "bow_skills": BOW_SKILLS, "spear_skills": SPEAR_SKILLS,
    "sharpshooter": sharp,
    "crit": {str(lv): passives["CriticalStrike"][lv - 1] for lv in (1, 10, 20)},
    "inner_sight": {str(lv): 5 + 1 * (lv - 1) for lv in (1, 10, 20)},
    "tiers": [{"tier": int(t["tier"]), "two_star_percent": float(t["two_star_percent"]), "waves": float(t["wave_multiplier"]),
               "mix": tier_star_mix(int(t["tier"]))} for t in tiers],
    "creatures": creature_table,
    "map_affixes": {k: {"min": v["min"], "max": v["max"], "effect": v["effect"]} for k, v in map_affixes.items() if v["status"] == "approved"},
}
os.makedirs(OUT, exist_ok=True)
with open(os.path.join(OUT, "audit.json"), "w") as f:
    json.dump(result, f, indent=1, default=float)
print("ok")
