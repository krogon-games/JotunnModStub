using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CraftingOverhaul.Biomes.Collectors;
using SoftReferenceableAssets;
using UnityEngine;

namespace CraftingOverhaul.Dump
{
    /// <summary>
    ///     The creature and combat files of the dump, added for the balance audit (Krogon, 2026-12-09, decisions 21-23 on
    ///     <c>claude/admiring-faraday-8i6ekw</c>: "do not guess any information about creatures"). Each file is written on
    ///     its own, so a game update that breaks one leaves the others. Fields are read by name where a game update could
    ///     rename them, so a missing field writes an empty cell instead of stopping the dump.
    /// </summary>
    internal static partial class GameDataDump
    {
        private const BindingFlags Instance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;

        private static void WriteCombatFiles(string dir)
        {
            Guard("creature_details.csv", () => WriteCreatureDetails(Path.Combine(dir, "creature_details.csv")));
            Guard("creature_attacks.csv", () => WriteCreatureAttacks(Path.Combine(dir, "creature_attacks.csv")));
            Guard("creature_spawners.csv", () => WriteCreatureSpawners(Path.Combine(dir, "creature_spawners.csv")));
            Guard("weapon_attacks.csv", () => WriteWeaponAttacks(Path.Combine(dir, "weapon_attacks.csv")));
            Guard("player_animations.csv", () => WritePlayerAnimations(Path.Combine(dir, "player_animations.csv")));
        }

        private static void Guard(string file, Action write)
        {
            try
            {
                write();
            }
            catch (Exception ex)
            {
                Out.Print($"co_dump: {file} was not written ({ex.GetType().Name}: {ex.Message}); the other files are fine.");
                Jotunn.Logger.LogWarning(ex);
            }
        }

        /// <summary>A field's value by name, or null when this game version has no such field.</summary>
        private static object Field(object owner, string name)
        {
            if (owner == null)
            {
                return null;
            }
            var field = owner.GetType().GetField(name, Instance);
            return field?.GetValue(owner);
        }

        private static string NameOf(object unityObject)
        {
            var obj = unityObject as UnityEngine.Object;
            return obj ? obj.name : "";
        }

        private static IEnumerable<object> Items(object array)
        {
            return array is IEnumerable list && !(array is string) ? list.Cast<object>() : Enumerable.Empty<object>();
        }

        /// <summary>
        ///     Every creature: health, faction, its resistances and weaknesses per damage type (the game's
        ///     <c>m_damageModifiers</c>), then every simple field of the creature and of its AI, for analysis.
        /// </summary>
        private static void WriteCreatureDetails(string path)
        {
            var modFields = typeof(HitData.DamageModifiers).GetFields(BindingFlags.Public | BindingFlags.Instance)
                .Where(f => f.FieldType.IsEnum).ToArray();
            var charFields = SimpleFields(typeof(Character));
            var aiFields = SimpleFields(typeof(MonsterAI));
            var header = new[] { "prefab", "name", "class", "health", "faction", "boss" }
                .Concat(modFields.Select(f => "resist_" + f.Name.Substring(2)))
                .Concat(charFields.Select(f => f.Name))
                .Concat(aiFields.Select(f => "ai_" + f.Name))
                .ToArray();
            using (var csv = new CsvWriter(path, header))
            {
                foreach (var prefab in ZNetScene.instance.m_prefabs.Where(p => p).OrderBy(p => p.name))
                {
                    var character = prefab.GetComponent<Character>();
                    if (!character || character is Player)
                    {
                        continue;
                    }
                    object mods = Field(character, "m_damageModifiers");
                    var ai = prefab.GetComponent<MonsterAI>();
                    csv.Row(new object[]
                        {
                            prefab.name, L(character.m_name), character.GetType().Name, character.m_health, character.m_faction,
                            character.m_boss
                        }
                        .Concat(modFields.Select(f => mods == null ? null : f.GetValue(mods)))
                        .Concat(charFields.Select(f => Value(f, character)))
                        .Concat(aiFields.Select(f => ai ? Value(f, ai) : null))
                        .ToArray());
                }
            }
        }

        /// <summary>
        ///     Which items (attacks, weapons, armour) each creature carries, from its own lists: the default items, the
        ///     random weapon, armour and shield, the random sets (one set is picked) and the random items (each by chance).
        ///     The items' damage and AI timing are in items.csv and item_details.csv.
        /// </summary>
        private static void WriteCreatureAttacks(string path)
        {
            using (var csv = new CsvWriter(path, "creature", "name", "list", "set", "item", "chance"))
            {
                foreach (var prefab in ZNetScene.instance.m_prefabs.Where(p => p).OrderBy(p => p.name))
                {
                    var humanoid = prefab.GetComponent<Humanoid>();
                    if (!humanoid || humanoid is Player)
                    {
                        continue;
                    }
                    string name = L(humanoid.m_name);
                    foreach (var list in new[] { "m_defaultItems", "m_randomWeapon", "m_randomArmor", "m_randomShield" })
                    {
                        foreach (var item in Items(Field(humanoid, list)))
                        {
                            csv.Row(prefab.name, name, list.Substring(2), "", NameOf(item), "");
                        }
                    }
                    foreach (var set in Items(Field(humanoid, "m_randomSets")))
                    {
                        foreach (var item in Items(Field(set, "m_items")))
                        {
                            csv.Row(prefab.name, name, "randomSets", Field(set, "m_name"), NameOf(item), "");
                        }
                    }
                    foreach (var random in Items(Field(humanoid, "m_randomItems")))
                    {
                        csv.Row(prefab.name, name, "randomItems", "", NameOf(Field(random, "m_prefab")), Field(random, "m_chance"));
                    }
                }
            }
        }

        // ------------------------------------------------------------------ spawners

        private sealed class SpawnRow
        {
            public string Spawner;
            public string Object;
            public string Creature;
            public object Weight;
            public object MinLevel;
            public object MaxLevel;
            public object LevelUpChance;
            public object Interval;
            public object MaxNear;
            public object MaxTotal;
            public object AtNight;
            public object AtDay;
            public object RequiredKey;
        }

        /// <summary>
        ///     Every way a creature is placed besides the world spawn tables (spawns.csv) and raids (event_spawns.csv):
        ///     spawner objects of their own (nests, spawner stones), the vegetation that places them in a biome, every
        ///     location (camps, villages, towers) and every dungeon room, with the locations that use the room's theme.
        ///     Creature summons (spawn abilities) are listed too.
        /// </summary>
        private static void WriteCreatureSpawners(string path)
        {
            using (var csv = new CsvWriter(path, "source_kind", "source", "biome", "used_by", "spawner", "spawner_object",
                       "creature", "creature_name", "weight", "min_level", "max_level", "levelup_chance", "interval",
                       "max_near", "max_total", "at_night", "at_day", "required_key"))
            {
                void Emit(string kind, string source, object biome, string usedBy, IEnumerable<SpawnRow> rows)
                {
                    foreach (var r in rows)
                    {
                        var creature = string.IsNullOrEmpty(r.Creature) ? null : ZNetScene.instance.GetPrefab(r.Creature);
                        var character = creature ? creature.GetComponent<Character>() : null;
                        csv.Row(kind, source, biome, usedBy, r.Spawner, r.Object, r.Creature, character ? L(character.m_name) : "",
                            r.Weight, r.MinLevel, r.MaxLevel, r.LevelUpChance, r.Interval, r.MaxNear, r.MaxTotal, r.AtNight,
                            r.AtDay, r.RequiredKey);
                    }
                }

                // 1. Spawner objects in the scene's prefab list (nests, spawner stones) and creature summons.
                var spawnerPrefabs = new HashSet<string>();
                foreach (var prefab in ZNetScene.instance.m_prefabs.Where(p => p).OrderBy(p => p.name))
                {
                    var rows = Spawners(prefab, prefab.GetComponent<Character>() == null).ToList();
                    if (rows.Count == 0)
                    {
                        continue;
                    }
                    if (rows.Any(r => r.Spawner != "SpawnAbility"))
                    {
                        spawnerPrefabs.Add(prefab.name);
                    }
                    Emit("prefab", prefab.name, "", "", rows);
                }

                // 2. The vegetation that places those spawner objects, per biome.
                var vegetation = Items(Field(ZoneSystem.instance, "m_vegetation"));
                foreach (var veg in vegetation)
                {
                    var prefab = Field(veg, "m_prefab") as GameObject;
                    if (!prefab || !spawnerPrefabs.Contains(prefab.name) || !(Field(veg, "m_enable") is bool on && on))
                    {
                        continue;
                    }
                    string usedBy = $"vegetation {Field(veg, "m_name")}: {prefab.name}, {Field(veg, "m_min")}-{Field(veg, "m_max")} per zone";
                    Emit("vegetation", prefab.name, Field(veg, "m_biome"), usedBy, Spawners(prefab, true));
                }

                // 3. Locations, loaded one at a time; note which dungeon themes each generates rooms from.
                var themeUsers = new Dictionary<int, List<string>>();
                var themeBiomes = new Dictionary<int, Heightmap.Biome>();
                foreach (var location in ZoneSystem.instance.m_locations.Where(l => l.m_enable && l.m_prefab.IsValid).OrderBy(l => l.m_prefabName))
                {
                    var prefab = LocationCollector.Load(location.m_prefab);
                    if (!prefab)
                    {
                        continue;
                    }
                    try
                    {
                        Emit("location", location.m_prefabName, location.m_biome, $"quantity {location.m_quantity}", Spawners(prefab, true));
                        foreach (var generator in prefab.GetComponentsInChildren<DungeonGenerator>(true))
                        {
                            int themes = Convert.ToInt32(Field(generator, "m_themes") ?? 0);
                            for (int bit = 1; bit != 0 && bit <= themes; bit <<= 1)
                            {
                                if ((themes & bit) == 0)
                                {
                                    continue;
                                }
                                if (!themeUsers.TryGetValue(bit, out var users))
                                {
                                    themeUsers[bit] = users = new List<string>();
                                }
                                users.Add($"{location.m_prefabName} ({location.m_biome})");
                                themeBiomes.TryGetValue(bit, out var biomes);
                                themeBiomes[bit] = biomes | location.m_biome;
                            }
                        }
                    }
                    finally
                    {
                        location.m_prefab.Release();
                    }
                }

                // 4. Dungeon rooms of the themes those locations use.
                foreach (var room in DungeonDB.GetRooms().Where(r => r != null && r.m_enabled && r.m_prefab.IsValid))
                {
                    int theme = Convert.ToInt32(room.m_theme);
                    var bits = themeUsers.Keys.Where(b => (theme & b) != 0).ToList();
                    if (bits.Count == 0)
                    {
                        continue;
                    }
                    var prefab = LocationCollector.Load(room.m_prefab);
                    if (!prefab)
                    {
                        continue;
                    }
                    try
                    {
                        var biomes = bits.Aggregate(Heightmap.Biome.None, (acc, b) => acc | themeBiomes[b]);
                        string usedBy = $"theme {room.m_theme}: " + string.Join("; ", bits.SelectMany(b => themeUsers[b]).Distinct());
                        Emit("room", prefab.name, biomes, usedBy, Spawners(prefab, true));
                    }
                    finally
                    {
                        room.m_prefab.Release();
                    }
                }
            }
        }

        /// <summary>The creatures every spawner component in <paramref name="root" /> (and its children) can make.</summary>
        private static IEnumerable<SpawnRow> Spawners(GameObject root, bool children)
        {
            Component[] Find<T>() where T : Component
            {
                return children ? root.GetComponentsInChildren<T>(true).Cast<Component>().ToArray() : root.GetComponents<T>().Cast<Component>().ToArray();
            }

            foreach (var c in Find<CreatureSpawner>())
            {
                yield return new SpawnRow
                {
                    Spawner = "CreatureSpawner", Object = c.gameObject.name, Creature = NameOf(Field(c, "m_creaturePrefab")),
                    MinLevel = Field(c, "m_minLevel"), MaxLevel = Field(c, "m_maxLevel"), LevelUpChance = Field(c, "m_levelupChance"),
                    Interval = Field(c, "m_respawnTimeMinuts") is float m ? m * 60f : (object)null, MaxNear = 1, MaxTotal = 1,
                    AtNight = Field(c, "m_spawnAtNight"), AtDay = Field(c, "m_spawnAtDay"), RequiredKey = Field(c, "m_requiredGlobalKey")
                };
            }
            foreach (var a in Find<SpawnArea>())
            {
                foreach (var data in Items(Field(a, "m_prefabs")))
                {
                    yield return new SpawnRow
                    {
                        Spawner = "SpawnArea", Object = a.gameObject.name, Creature = NameOf(Field(data, "m_prefab")),
                        Weight = Field(data, "m_weight"), MinLevel = Field(data, "m_minLevel"), MaxLevel = Field(data, "m_maxLevel"),
                        LevelUpChance = Field(a, "m_levelupChance"), Interval = Field(a, "m_spawnIntervalSec"),
                        MaxNear = Field(a, "m_maxNear"), MaxTotal = Field(a, "m_maxTotal")
                    };
                }
            }
            foreach (var t in Find<TriggerSpawner>())
            {
                foreach (var creature in Items(Field(t, "m_creaturePrefabs")))
                {
                    yield return new SpawnRow
                    {
                        Spawner = "TriggerSpawner", Object = t.gameObject.name, Creature = NameOf(creature),
                        Weight = Field(t, "m_spawnChance"), MinLevel = Field(t, "m_minLevel"), MaxLevel = Field(t, "m_maxLevel"),
                        LevelUpChance = Field(t, "m_levelupChance"), Interval = Field(t, "m_minSpawnInterval"),
                        MaxTotal = Field(t, "m_maxSpawned")
                    };
                }
            }
            foreach (var s in Find<SpawnAbility>())
            {
                foreach (var creature in Items(Field(s, "m_spawnPrefab")))
                {
                    var go = creature as GameObject;
                    if (!go || !go.GetComponent<Character>())
                    {
                        continue;
                    }
                    yield return new SpawnRow { Spawner = "SpawnAbility", Object = s.gameObject.name, Creature = go.name };
                }
            }
        }

        // ------------------------------------------------------------------ the player's side

        /// <summary>
        ///     Every weapon's (and creature attack item's) primary and secondary attack, field by field: the animation,
        ///     damage multiplier, stamina, bow draw time and stamina drain, reload time, projectile speed and count.
        /// </summary>
        private static void WriteWeaponAttacks(string path)
        {
            var fields = SimpleFields(typeof(Attack));
            using (var csv = new CsvWriter(path, new[] { "prefab", "name", "item_type", "skill", "attack" }.Concat(fields.Select(f => f.Name)).ToArray()))
            {
                foreach (var prefab in ObjectDB.instance.m_items.Where(p => p).OrderBy(p => p.name))
                {
                    var drop = prefab.GetComponent<ItemDrop>();
                    if (!drop)
                    {
                        continue;
                    }
                    var s = drop.m_itemData.m_shared;
                    string type = s.m_itemType.ToString();
                    if (!(type.Contains("Weapon") || type == "Bow" || type == "Shield" || type == "Tool" || type == "Torch" || type.StartsWith("Ammo")))
                    {
                        continue;
                    }
                    foreach (var pair in new[] { new KeyValuePair<string, Attack>("primary", s.m_attack), new KeyValuePair<string, Attack>("secondary", s.m_secondaryAttack) })
                    {
                        if (pair.Value == null || string.IsNullOrEmpty(pair.Value.m_attackAnimation))
                        {
                            continue;
                        }
                        csv.Row(new object[] { prefab.name, L(s.m_name), type, s.m_skillType, pair.Key }
                            .Concat(fields.Select(f => Value(f, pair.Value))).ToArray());
                    }
                }
            }
        }

        /// <summary>
        ///     The player's animation clips and their lengths, the base for attack and draw times. The game can play a
        ///     clip faster or slower than its length (animator speeds aren't in the clip), so these are the clips' own times.
        /// </summary>
        private static void WritePlayerAnimations(string path)
        {
            var player = ZNetScene.instance.GetPrefab("Player");
            var animator = player ? player.GetComponentInChildren<Animator>(true) : null;
            var controller = animator ? animator.runtimeAnimatorController : null;
            using (var csv = new CsvWriter(path, "clip", "length_s", "frame_rate", "looping", "events"))
            {
                if (!controller)
                {
                    return;
                }
                foreach (var clip in controller.animationClips.Where(c => c).Distinct().OrderBy(c => c.name))
                {
                    csv.Row(clip.name, clip.length, clip.frameRate, clip.isLooping,
                        CsvWriter.Join(clip.events.Select(e => $"{e.functionName}@{e.time:0.###}")));
                }
            }
        }
    }
}
