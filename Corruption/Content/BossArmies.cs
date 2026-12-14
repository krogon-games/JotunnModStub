using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Corruption.Rules;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     A boss's army: the game's own raid(s) that stop once that boss is defeated (<see cref="RipRules.ArmyRaids" />),
    ///     and spawning their creatures the way vanilla raids do. Used by rip waves and corrupted boss summons.
    /// </summary>
    internal static class BossArmies
    {
        // Vanilla raid spawn rules (SpawnSystem.FindBaseSpawnPoint): groups appear 40-80 m from a player unless the
        // raid entry sets its own radius.
        private const float DefaultSpawnRadiusMin = 40f;
        private const float DefaultSpawnRadiusMax = 80f;

        private static readonly Regex Phase = new Regex(@"^(.+)_p\d+$");

        /// <summary>
        ///     What this game spawned, per tag, by ZDO id. A player's game only loads creatures near it, so in multiplayer
        ///     the ones near a friend far away aren't loaded here; their ZDOs stay known until the game reports them
        ///     destroyed (to every player), so they still count towards the limits.
        /// </summary>
        private static readonly Dictionary<string, HashSet<ZDOID>> Spawned = new Dictionary<string, HashSet<ZDOID>>();

        /// <summary>A boss prefab's name without a phase suffix (FrozenKing_p2 -> FrozenKing).</summary>
        public static string BaseName(string prefab)
        {
            var match = Phase.Match(prefab ?? "");
            return match.Success ? match.Groups[1].Value : prefab ?? "";
        }

        /// <summary>
        ///     The army raids of the boss that drops an essence (by its prefab name, e.g. Eikthyr, FrozenKing_p3), and the
        ///     largest raid range among them. Empty when the game has none.
        /// </summary>
        public static List<RandomEvent> Find(string essenceBoss, out float range)
        {
            range = 0f;
            var raids = new List<RandomEvent>();
            var boss = ZNetScene.instance ? ZNetScene.instance.GetPrefab(essenceBoss) : null;
            string defeatKey = boss ? boss.GetComponent<Character>()?.m_defeatSetGlobalKey : null;
            if (!RandEventSystem.instance || string.IsNullOrEmpty(defeatKey))
            {
                return raids;
            }
            var events = RandEventSystem.instance.m_events.Where(e => e != null).ToList();
            var names = RipRules.ArmyRaids(events.Select(e => new RipRules.RaidInfo
            {
                Name = e.m_name,
                Enabled = e.m_enabled,
                NotRequiredKeys = e.m_notRequiredGlobalKeys,
                SpawnEntries = e.m_spawn?.Count ?? 0
            }), defeatKey);
            raids.AddRange(events.Where(e => names.Contains(e.m_name)));
            range = raids.Count > 0 ? raids.Max(r => r.m_eventRange) : 0f;
            return raids;
        }

        /// <summary>The army raids of a boss as it appears in the world (any phase): through its essence's boss.</summary>
        public static List<RandomEvent> FindForBoss(string bossPrefab, out float range)
        {
            string baseName = BaseName(bossPrefab);
            var essence = EssenceItems.ByBoss.Values.FirstOrDefault(e => BaseName(e.Boss) == baseName);
            range = 0f;
            return essence != null ? Find(essence.Boss, out range) : new List<RandomEvent>();
        }

        /// <summary>Whether a raid entry may spawn now (its own day and night rules).</summary>
        public static bool CanSpawnNow(SpawnSystem.SpawnData entry)
        {
            return (entry.m_spawnAtDay || !EnvMan.IsDay()) && (entry.m_spawnAtNight || !EnvMan.IsNight());
        }

        /// <summary>A spawn point the raid entry's distance from a random one of the players, on dry, unblocked ground.</summary>
        public static bool FindSpawnCenter(SpawnSystem.SpawnData entry, IList<Player> players, out Vector3 center)
        {
            float min = entry.m_spawnRadiusMin > 0f ? entry.m_spawnRadiusMin : DefaultSpawnRadiusMin;
            float max = entry.m_spawnRadiusMax > 0f ? entry.m_spawnRadiusMax : DefaultSpawnRadiusMax;
            float water = ZoneSystem.instance.m_waterLevel;
            for (int attempt = 0; attempt < 20 && players.Count > 0; attempt++)
            {
                var player = players[Random.Range(0, players.Count)];
                var direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                var point = player.transform.position + direction * Random.Range(min, max);
                point.y = ZoneSystem.instance.GetGroundHeight(point);
                // Not inside a player base, as the game's own raid spawns (SpawnSystem's m_insidePlayerBase check).
                if (point.y > water && !ZoneSystem.instance.IsBlocked(point) && !EffectArea.IsPointInsideArea(point, EffectArea.Type.PlayerBase))
                {
                    center = point;
                    return true;
                }
            }
            center = Vector3.zero;
            return false;
        }

        /// <summary>
        ///     Whether a world-spawn entry of the rip's biome may spawn at a point: the point's biome and area are the entry's, it
        ///     is not blocked or inside a player base, and its height above the water is inside the entry's own altitude band
        ///     (so leeches spawn in water and swamp creatures in shallow water; decision 29). The game checks the same in
        ///     <c>SpawnSystem.IsSpawnPointGood</c> (SpawnSystem.cs, biome, area, blocked, altitude, player base); lava rules
        ///     (<c>m_inLava</c> / <c>m_outsideLava</c>, SpawnSystem.cs:389-397) are honoured exactly; tilt and forest rules
        ///     are left out (Claude's choice: a rip's waves aren't tied to the terrain). The point's height is
        ///     set to the ground.
        /// </summary>
        public static bool BiomePointFits(SpawnSystem.SpawnData entry, ref Vector3 point)
        {
            ZoneSystem.instance.GetGroundData(ref point, out _, out var biome, out var biomeArea, out _);
            if ((entry.m_biome & biome) == 0 || (entry.m_biomeArea & biomeArea) == 0 || ZoneSystem.instance.IsBlocked(point))
            {
                return false;
            }
            // Lava rules exactly as SpawnSystem.IsSpawnPointGood (SpawnSystem.cs:389-397).
            if (!entry.m_inLava && ZoneSystem.instance.IsLava(point, defaultTrue: true))
            {
                return false;
            }
            if (!entry.m_outsideLava && !ZoneSystem.instance.IsLava(point))
            {
                return false;
            }
            float altitude = point.y - ZoneSystem.instance.m_waterLevel;
            return altitude >= entry.m_minAltitude && altitude <= entry.m_maxAltitude &&
                   !EffectArea.IsPointInsideArea(point, EffectArea.Type.PlayerBase);
        }

        /// <summary>
        ///     A spawn point for a biome entry, the entry's distance from a random one of the players, where
        ///     <see cref="BiomePointFits" /> (the entry's own altitude band instead of dry ground). False when 20 tries found none.
        /// </summary>
        public static bool FindBiomeSpawnCenter(SpawnSystem.SpawnData entry, IList<Player> players, out Vector3 center)
        {
            float min = entry.m_spawnRadiusMin > 0f ? entry.m_spawnRadiusMin : DefaultSpawnRadiusMin;
            float max = entry.m_spawnRadiusMax > 0f ? entry.m_spawnRadiusMax : DefaultSpawnRadiusMax;
            for (int attempt = 0; attempt < 20 && players.Count > 0; attempt++)
            {
                var player = players[Random.Range(0, players.Count)];
                var direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
                var point = player.transform.position + direction * Random.Range(min, max);
                if (BiomePointFits(entry, ref point))
                {
                    center = point;
                    return true;
                }
            }
            center = Vector3.zero;
            return false;
        }

        /// <summary>
        ///     Spawns one creature of a raid entry, tagged (<paramref name="tagKey" /> = <paramref name="tagValue" /> on
        ///     its ZDO) so its spawner can count it, maddened, with <paramref name="minStars" /> to <paramref name="maxStars" />
        ///     stars rolled as vanilla rolls them (SpawnSystem.Spawn). Returns the creature, or null for non-creatures
        ///     (e.g. the Ashlands army's charred spawner stones). Rip waves also pass the heart's ZDO
        ///     (<paramref name="stampFrom" />: the creature gets the rip's tier and affixes) and the tier's chance of a
        ///     guaranteed 2-star (never above <paramref name="maxStars" />); corrupted-boss summons pass neither.
        ///     A <paramref name="spec" /> makes it a champion or elite (<see cref="EliteSpawns.MakeRanked" />) or an elite's
        ///     minion (a fixed level); <c>null</c> is a plain creature.
        /// </summary>
        public static Character Spawn(SpawnSystem.SpawnData entry, Vector3 point, string tagKey, string tagValue, int minStars, int maxStars,
            ZDO stampFrom = null, double twoStarPercent = 0, RankSpec spec = null)
        {
            var go = Object.Instantiate(entry.m_prefab, point, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            var zdo = go.GetComponent<ZNetView>()?.GetZDO();
            if (zdo != null)
            {
                zdo.Set(tagKey, tagValue);
                string key = tagKey + "|" + tagValue;
                if (!Spawned.TryGetValue(key, out var ids))
                {
                    Spawned[key] = ids = new HashSet<ZDOID>();
                }
                ids.Add(zdo.m_uid);
            }
            var character = go.GetComponent<Character>();
            if (!character)
            {
                return null;
            }
            if (entry.m_huntPlayer)
            {
                character.GetBaseAI()?.SetHuntPlayer(true);
            }
            // A champion or elite gets its level from its rank (EliteSpawns.MakeRanked); an elite's minion has its own fixed
            // level; every other creature rolls its stars as vanilla does.
            bool ranked = spec != null && spec.IsRanked;
            int level = 1;
            if (spec != null && spec.MinionLevel > 0)
            {
                level = spec.MinionLevel;
            }
            else if (!ranked)
            {
                int maxLevel = Mathf.Max(entry.m_maxLevel, maxStars + 1);
                level = Mathf.Min(Mathf.Max(entry.m_minLevel, minStars + 1), maxLevel);
                float chance = SpawnSystem.GetLevelUpChance(point, entry);
                while (level < maxLevel && Random.Range(0f, 100f) <= chance)
                {
                    level++;
                }
                if (RipTierRules.IsGuaranteedTwoStar(twoStarPercent, Random.value))
                {
                    level = Mathf.Max(level, Mathf.Min(3, maxStars + 1));   // 2 stars = level 3
                }
            }
            Maddened.Madden(character);   // claims ownership (we spawned it, so it is ours)
            if (stampFrom != null && zdo != null)
            {
                MapTiers.CopyStamp(stampFrom, zdo);
                // When the rip closes, its creatures leave like a vanilla raid's (Maddened.KeepEffect; MP review, 2026-11-27).
                zdo.Set(Rips.KeyClose, stampFrom.GetLong(Rips.KeyClose, 0L));
            }
            // The stamp comes first, so a creature the level roll makes a lone champion (3 stars and up) already knows its rip's map
            // and the tier's health step reaches its maximum health.
            if (ranked)
            {
                EliteSpawns.MakeRanked(character, spec.Rank, spec.Mods, spec.Name);   // sets the level and raises the health
            }
            else
            {
                if (level > 1)
                {
                    character.SetLevel(level);
                }
                if (stampFrom != null && zdo != null)
                {
                    // After the stamp: the Health affixes and the tier step raise the maximum health Awake and SetLevel worked out before it existed.
                    MapAffixEffects.OnStamped(character);
                }
            }
            return character;
        }

        /// <summary>
        ///     Counts a tagged creature this game loaded but didn't spawn (another game spawned it, before the spawner
        ///     passed to this one), so a new owner of a rip heart counts every wave creature it has ever seen (MP review,
        ///     2026-11-27). Dead ones drop out as their objects are destroyed everywhere.
        /// </summary>
        public static void Remember(string tagKey, string tagValue, ZDOID id)
        {
            string key = tagKey + "|" + tagValue;
            if (!Spawned.TryGetValue(key, out var ids))
            {
                Spawned[key] = ids = new HashSet<ZDOID>();
            }
            ids.Add(id);
        }

        /// <summary>
        ///     Living creatures carrying a tag, optionally only of one prefab: the ones loaded here, plus the ones this
        ///     game spawned that still exist anywhere (see <see cref="Spawned" />).
        /// </summary>
        public static int CountAlive(string tagKey, string tagValue, string prefabName = null)
        {
            var alive = new HashSet<ZDOID>();
            foreach (var character in Character.GetAllCharacters())
            {
                var zdo = character.m_nview ? character.m_nview.GetZDO() : null;
                if (zdo != null && !character.IsDead() && zdo.GetString(tagKey, "") == tagValue &&
                    (prefabName == null || Utils.GetPrefabName(character.gameObject) == prefabName))
                {
                    alive.Add(zdo.m_uid);
                }
            }
            if (Spawned.TryGetValue(tagKey + "|" + tagValue, out var ids))
            {
                int prefabHash = prefabName != null ? prefabName.GetStableHashCode() : 0;
                ids.RemoveWhere(id => ZDOMan.instance.GetZDO(id) == null);
                foreach (var id in ids)
                {
                    if (prefabName == null || ZDOMan.instance.GetZDO(id).GetPrefab() == prefabHash)
                    {
                        alive.Add(id);
                    }
                }
            }
            return alive.Count;
        }
    }
}
