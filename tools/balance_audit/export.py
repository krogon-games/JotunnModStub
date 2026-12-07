"""Turns audit.json (model.py) into the page's data files: JSON {rows, meta}, meta carrying this code and model.py."""
import json, os, sys
OUT = sys.argv[1]
d = json.load(open(os.path.join(OUT, 'audit.json')))
here = os.path.dirname(os.path.abspath(__file__))
code_meta = [{"label": "model.py", "value": open(os.path.join(here, 'model.py')).read(), "type": "code", "lang": "python"},
             {"label": "export.py", "value": open(os.path.abspath(__file__)).read(), "type": "code", "lang": "python"},
             {"label": "Inputs", "value": "JotunnModStub master 916b731: Orlog/Data (amazon_skill_values, amazon_passives, amazon_skills, classes, biome_levels), Corruption/Data (map_tiers, map_affixes, affixes ranges), data/game-dump-1.0.31 (items, item_details, creatures, events, event_spawns, status_effects); game formulas from the decompiled assembly_valheim (1.0.14 stand-in)"}]
B, L = d['biomes'], d['labels']
GEARS = ['normal', 'magic', 'rare', 'rare_best']
GL = {k: v['label'] for k, v in d['gear'].items()}
PTS = {'none': 'No points in Dex/Str', 'half': 'Half the points', 'all': 'All the points'}
files = {}

# inputs per biome
rows = []
for b in B:
    p, pd = d['player'][b], d['player_def'][b]
    rows.append({"biome": L[b], "level": p['level'], "stat_points": p['stat_points'], "skill_points": p['skill_points'],
                 "max_skill_level": p['max_skill_level'], "weapon_skill": min(100, p['level']),
                 "bow": d['bows'][b]['name'], "bow_damage": round(sum(d['bows'][b]['damage_max_q'].values())),
                 "arrow": d['arrows'][b]['name'], "arrow_damage": round(d['arrows'][b]['pierce']),
                 "spear": d['spears'][b]['name'], "spear_damage": round(sum(d['spears'][b]['damage_max_q'].values())),
                 "vanilla_health": round(pd['base_health']),
                 "health": round(pd['base_health'] + pd['orlog_level_health'] + pd['health_per_vit'] * p['stat_points'] * 0.5),
                 "armour": round(pd['armour']), "foods": ", ".join(n for n, _ in pd['foods']),
                 "armour_set": ", ".join(pd['armour_set'].values())})
files['inputs'] = rows

# plain hit per biome
rows = []
for share in ('none', 'half', 'all'):
    for b in B:
        for w in ('bow', 'spear'):
            for g in GEARS:
                r = d['hits'][share][b][w][g]
                rows.append({"biome": L[b], "weapon": w, "gear": g, "points": share, "hit": round(r['phys'] + r['elem'], 1),
                             "physical": round(r['phys'], 1), "elemental": round(r['elem'], 1)})
files['hits'] = rows

# skills relative to the plain hit (no crit), half points, normal gear
rows = []
for b in B:
    for w, sk in (('bow', d['bow_skills']), ('spear', d['spear_skills'])):
        r = d['hits']['half'][b][w]['normal']
        base = r['Plain|1|nocrit']['single']
        for s in sk:
            if s == 'Plain':
                continue
            for lv in (1, 10, 20):
                x = r['%s|%d|nocrit' % (s, lv)]
                rows.append({"biome": L[b], "weapon": w, "skill": d['names'][s], "level": lv, "times_plain": round(x['single'] / base, 2),
                             "area_each": round(x['area'] / base, 2), "eitr": round(x['eitr'], 1), "note": x['note']})
files['skills'] = rows

# hits to kill
def mix_health(t):
    m = d['tiers'][t - 1]['mix']
    return sum(float(pv) * (int(st) + 1) for st, pv in m.items())
rows = []
for b in B:
    cs = d['creatures'][b]
    roles = {"typical": max(cs, key=lambda c: c['max_alive']), "toughest": max(cs, key=lambda c: c['health'])}
    for role, c in roles.items():
        for t in range(1, 7):
            for w in ('bow', 'spear'):
                for g in ('normal', 'rare'):
                    r = d['hits']['half'][b][w][g]
                    for n in (1, 4):
                        for aff in ('none', 'mighty', 'ironskin'):
                            hp = c['health'] * mix_health(t) * (1 + 0.3 * (n - 1)) * (2.0 if aff == 'mighty' else 1.0)
                            dmg = r['phys'] * (0.05 if aff == 'ironskin' else 1.0) + r['elem']
                            rows.append({"biome": L[b], "role": role, "creature": c['name'], "tier": t, "weapon": w,
                                         "gear": g, "players": n, "affix": aff, "hits": round(hp / dmg, 1)})
files['ttk'] = rows

# danger
def armor(dm, ac):
    if ac <= 0: return dm
    return dm - ac if ac < dm / 2 else min(1, dm / (ac * 4)) * dm
rows = []
SCEN = [("Tier 1 (mostly 1 star)", 1, 1.0, 1), ("Tier 5 (all 2 stars)", 2, 1.0, 1), ("3 stars (not built yet)", 3, 1.0, 1), ("Tier 5 with Brutal 100%", 2, 2.0, 1)]
for b in B:
    pd, p = d['player_def'][b], d['player'][b]
    hp = pd['base_health'] + pd['orlog_level_health'] + pd['health_per_vit'] * p['stat_points'] * 0.5
    c = max(d['creatures'][b], key=lambda c: c['hit_total'] or 0)
    for name, stars, brutal, n in SCEN:
        raw = c['hit_total'] * (1 + 0.5 * stars) * 1.2 * brutal * (1 + 0.04 * (n - 1))
        taken = armor(raw, pd['armour'])
        rows.append({"biome": L[b], "creature": c['name'], "attack": c['hit_name'], "attack_damage": c['hit_total'], "scenario": name,
                     "hit_before_armour": round(raw), "hit_taken": round(taken, 1), "health": round(hp), "armour": round(pd['armour']),
                     "hits_to_down": round(hp / taken, 1)})
files['danger'] = rows

# crit
rows = []
for lv, s in d['sharpshooter'].items():
    for iv, v in s['by_interval'].items():
        rows.append({"level": int(lv), "seconds_between_hits": float(iv), "critical_strike": s['crit_strike'], "sharpshooter_gain_per_s": s['gain'],
                     "with_both": v, "sharpshooter_alone": s['alone_by_interval'][iv]})
files['crit'] = rows

# waves
rows = []
for b in B:
    names = [c['name'] for c in d['creatures'][b]]
    for c in d['creatures'][b]:
        nm = c['name'] if names.count(c['name']) == 1 else '%s (%s)' % (c['name'], c['prefab'])
        rows.append({"biome": L[b], "creature": nm, "health": c['health'], "most_alive": c['max_alive'], "strongest_attack": c['hit_name'] or '',
                     "attack_damage": c['hit_total'] or 0})
files['waves'] = rows

# tiers
files['tiers'] = [{"tier": t['tier'], "two_star_percent": t['two_star_percent'], "waves": t['waves'],
                   "average_health_x": round(mix_health(t['tier']), 2)} for t in d['tiers']]

os.makedirs(os.path.join(OUT, 'files'), exist_ok=True)
for k, rows in files.items():
    with open(os.path.join(OUT, 'files', k + '.json'), 'w') as f:
        json.dump({"rows": rows, "meta": code_meta}, f, separators=(',', ':'))
    print(k, len(rows), os.path.getsize(os.path.join(OUT, 'files', k + '.json')))
