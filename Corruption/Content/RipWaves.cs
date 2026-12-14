using System.Collections.Generic;
using System.Linq;
using Corruption.Rules;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     A rip's waves (design phase 4, step B), run by the game that owns the rip heart, like vanilla raids run on
    ///     a player's game. The waves are the rip biome's boss army: the game's own raid(s) for that boss, with their
    ///     own creatures, counts, intervals, chances and group sizes (<see cref="RipRules.ArmyRaids" />). They start
    ///     when a player comes within the raid's range, maddening the creatures already there, and keep coming while
    ///     the heart stands. Spawned creatures are maddened and have <c>MinStars</c> to <c>MaxStars</c> stars (user; design tier 1),
    ///     the tier's share of them are guaranteed 2-stars (<c>two_star_percent</c>, capped by MaxStars), and the map's
    ///     Teeming affix makes the waves busier (more alive at once, shorter intervals). Beside the raid's entries the rip
    ///     runs its biome's own world-spawn entries at the biome's stage (<see cref="RipSpawnRules" />; decisions 29, 30
    ///     and 35), ignoring day and night. Each spawned group may come as a champion pack or an elite with minions, by
    ///     the tier's chances (<see cref="EliteSpawns.PlanGroup" />, decision 11).
    /// </summary>
    internal class RipWaves : MonoBehaviour
    {
        public const string KeyStarted = "corruption_rip_waves_started";
        public const string KeyFromRip = "corruption_rip_spawned_by";

        private ZNetView m_nview;
        private readonly List<RandomEvent> m_raids = new List<RandomEvent>();
        /// <summary>The rip biome's own world-spawn entries (chosen once by <see cref="RipSpawnRules.SelectBiomeEntries" />).</summary>
        private readonly List<SpawnSystem.SpawnData> m_biomeEntries = new List<SpawnSystem.SpawnData>();
        private readonly Dictionary<SpawnSystem.SpawnData, float> m_timers = new Dictionary<SpawnSystem.SpawnData, float>();
        private readonly List<Player> m_players = new List<Player>();
        private float m_range;
        private bool m_resolved;
        /// <summary>Diagnostics for the ownership-migration check (handoff 2026-11-07): log when this game starts running the waves.</summary>
        private bool m_ranWaves;
        /// <summary>The wave multiplier from the heart's tier and affixes (or the config when the tables didn't load); read every tick.</summary>
        private float m_multiplier = 2f;
        private double m_twoStarPercent;

        private void Awake()
        {
            m_nview = GetComponent<ZNetView>();
            if (!m_nview || m_nview.GetZDO() == null)
            {
                enabled = false;
                return;
            }
            InvokeRepeating(nameof(Tick), 1f, 1f);
        }

        private void Tick()
        {
            Safe.Run("run rip waves", () =>
            {
                if (!m_nview.IsValid() || !m_nview.IsOwner() || Rips.IsExpired(m_nview.GetZDO()))
                {
                    m_ranWaves = false;
                    return;
                }
                ReadTier();
                if (!m_ranWaves)
                {
                    m_ranWaves = true;
                    Jotunn.Logger.LogInfo($"Rip waves: this game now runs the waves of rip {m_nview.GetZDO().m_uid}" +
                                          (MapTiers.Loaded
                                              ? $": {MapTiers.Describe(MapTiers.TierOf(m_nview.GetZDO()), MapTiers.AffixIdsOf(m_nview.GetZDO()))}, " +
                                                $"waves x{m_multiplier}, {m_twoStarPercent}% guaranteed 2-stars. " +
                                                $"Affix values: {MapTiers.DescribeValues(MapTiers.AffixesOf(m_nview.GetZDO()))}."
                                              : $": no tiers loaded, waves x{m_multiplier}."));
                }
                if (!m_resolved)
                {
                    Resolve();
                }
                if (m_raids.Count == 0)
                {
                    return;
                }
                m_players.Clear();
                Player.GetPlayersInRange(transform.position, m_range, m_players);
                if (m_players.Count == 0)
                {
                    return;   // like vanilla raids: paused while nobody is there
                }
                var zdo = m_nview.GetZDO();
                if (!zdo.GetBool(KeyStarted))
                {
                    zdo.Set(KeyStarted, true);
                    Begin();
                    RipGuardian.OnWavesStart(m_nview, m_players);
                }
                foreach (var raid in m_raids)
                {
                    foreach (var entry in raid.m_spawn.Where(s => s != null && s.m_enabled && s.m_prefab))
                    {
                        UpdateEntry(entry, false);
                    }
                }
                foreach (var entry in m_biomeEntries)
                {
                    UpdateEntry(entry, true);
                }
            });
        }

        /// <summary>
        ///     The multiplier and 2-star chance come from the heart's own data (tier and affixes), so a new owner of the heart
        ///     plays the same numbers; without tables they are today's config value and no guaranteed 2-stars.
        /// </summary>
        private void ReadTier()
        {
            var zdo = m_nview.GetZDO();
            var row = MapTiers.RowOf(zdo);
            if (row == null)
            {
                m_multiplier = Mathf.Max(1f, CorruptionConfig.RipWaveMultiplier.Value);
                m_twoStarPercent = 0;
                return;
            }
            m_multiplier = Mathf.Max(1f, (float)RipTierRules.WaveMultiplier(row, MapTiers.AffixesOf(zdo)));
            m_twoStarPercent = row.TwoStarPercent;
        }

        /// <summary>Finds the rip biome's army raids: the boss whose essence makes this biome's maps.</summary>
        private void Resolve()
        {
            m_resolved = true;
            string biome = m_nview.GetZDO().GetString(Rips.KeyBiome, "");
            var map = MapItems.ByItem.Values.FirstOrDefault(m => m.Biome == biome);
            if (map == null || !EssenceItems.ByLook.TryGetValue(map.Essence, out var essence) || !RandEventSystem.instance)
            {
                Jotunn.Logger.LogWarning($"Rip waves: no boss army found for biome '{biome}'; this rip has no waves.");
                return;
            }
            m_raids.AddRange(BossArmies.Find(essence.Boss, out m_range));
            if (m_raids.Count == 0)
            {
                Jotunn.Logger.LogWarning($"Rip waves: {essence.Boss} has no army raid in this game version; this rip has no waves.");
                return;
            }
            Safe.Run("choose the rip's biome spawn entries", () => ResolveBiomeEntries(map.Biome, essence));
        }

        /// <summary>
        ///     The rip biome's own world-spawn entries (decisions 29, 30 and 35): the game's spawn lists (the zone controller
        ///     prefab's <c>SpawnSystem.m_spawnLists</c>, else a loaded <c>SpawnSystem</c>), filtered by
        ///     <see cref="RipSpawnRules.SelectBiomeEntries" /> for the rip's biome and the bosses up to its own boss
        ///     (<see cref="RipSpawnRules.StageKeys" />, the boss order is <c>essences.csv</c>'s). Logged once per rip.
        /// </summary>
        private void ResolveBiomeEntries(string biomeName, EssenceTable.Essence essence)
        {
            if (!System.Enum.TryParse(biomeName, out Heightmap.Biome biome))
            {
                Jotunn.Logger.LogWarning($"Rip waves: '{biomeName}' is no game biome; this rip runs no biome spawns.");
                return;
            }
            var spawnSystem = ZoneSystem.instance && ZoneSystem.instance.m_zoneCtrlPrefab
                ? ZoneSystem.instance.m_zoneCtrlPrefab.GetComponent<SpawnSystem>() : null;
            if (!spawnSystem || spawnSystem.m_spawnLists == null)
            {
                spawnSystem = SpawnSystem.m_instances.FirstOrDefault(i => i && i.m_spawnLists != null);
            }
            if (!spawnSystem)
            {
                Jotunn.Logger.LogWarning("Rip waves: the game's spawn lists aren't available; this rip runs no biome spawns.");
                return;
            }
            var all = new List<SpawnSystem.SpawnData>();
            foreach (var list in spawnSystem.m_spawnLists.Where(l => l))
            {
                all.AddRange(list.m_spawners.Where(e => e != null));
            }
            // The bosses in order, by their defeat keys (the essence table lists the bosses in the game's order).
            var bossKeys = new List<string>();
            string biomeBossKey = "";
            foreach (string item in EssenceItems.InOrder)
            {
                var one = EssenceItems.ByLook.Values.FirstOrDefault(e => e.Item == item);
                var prefab = one != null && ZNetScene.instance ? ZNetScene.instance.GetPrefab(one.Boss) : null;
                string key = prefab ? prefab.GetComponent<Character>()?.m_defeatSetGlobalKey : null;
                if (string.IsNullOrEmpty(key))
                {
                    continue;
                }
                bossKeys.Add(key);
                if (one == essence)
                {
                    biomeBossKey = key;
                }
            }
            var stage = RipSpawnRules.StageKeys(bossKeys, biomeBossKey);
            if (stage.Count == 0)
            {
                Jotunn.Logger.LogWarning($"Rip waves: the boss key of {essence.Boss} is unknown; biome spawns that need an unlock key are left out.");
            }
            var infos = all.Select(e => new SpawnInfo
            {
                Name = e.m_name,
                Prefab = e.m_prefab ? e.m_prefab.name : "",
                Biome = (int)e.m_biome,
                Enabled = e.m_enabled && e.m_prefab,
                DevDisabled = e.m_devDisabled,
                RequiredGlobalKey = e.m_requiredGlobalKey,
                RequiredPersistentEvent = e.m_requiredPersistentEvent,
                MaxSpawned = e.m_maxSpawned,
                // Only creatures that fight (MonsterAI), as the corrected balance audit counts them (tools/balance_audit/model.py:
                // hostile = a monster faction with attacks); fleeing animals (AnimalAI: deer, hares) stay out. Claude's choice,
                // from the audit Krogon approved (2026-12-14).
                IsCreature = e.m_prefab && e.m_prefab.GetComponent<Character>() && e.m_prefab.GetComponent<MonsterAI>()
            }).ToList();
            foreach (int index in RipSpawnRules.SelectBiomeEntries(infos, (int)biome, stage))
            {
                m_biomeEntries.Add(all[index]);
            }
            Jotunn.Logger.LogInfo($"Rip waves: {biome} runs {m_biomeEntries.Count} biome spawn entries (stage keys: {string.Join(", ", stage.ToArray())}): " +
                                  string.Join(", ", m_biomeEntries.Select(e => $"{e.m_prefab.name} (max {e.m_maxSpawned})").ToArray()));
        }

        /// <summary>The rip tears open: the raid's message, and every creature already nearby turns maddened and hunts.</summary>
        private void Begin()
        {
            string message = m_raids.Select(r => r.m_startMessage).FirstOrDefault(m => !string.IsNullOrEmpty(m));
            foreach (var player in m_players)
            {
                if (!string.IsNullOrEmpty(message))
                {
                    player.Message(MessageHud.MessageType.Center, message);
                }
            }
            foreach (var character in Character.GetAllCharacters().ToList())
            {
                if (character.IsPlayer() || character.IsTamed() || character.IsBoss() ||
                    Vector3.Distance(character.transform.position, transform.position) > m_range)
                {
                    continue;
                }
                Maddened.Madden(character);   // claims ownership, so the stamp can be written
                // A creature already carrying a rip's stamp (a neighbouring rip's, or this one's after a handover) keeps it
                // (multiplayer review, 2026-11-27: the last rip to start used to overwrite it).
                if (MapTiers.Loaded && character.m_nview && character.m_nview.IsValid() && !MapTiers.IsStamped(character.m_nview.GetZDO()))
                {
                    MapTiers.CopyStamp(m_nview.GetZDO(), character.m_nview.GetZDO());
                    character.m_nview.GetZDO().Set(Rips.KeyClose, m_nview.GetZDO().GetLong(Rips.KeyClose, 0L));
                    MapAffixEffects.OnStamped(character);
                }
                character.GetBaseAI()?.SetHuntPlayer(true);
            }
        }

        /// <summary>The smallest radius a champion pack or an elite and its minions spread over, in metres (Claude's choice: the game's default group radius).</summary>
        private const float MinPackRadius = 3f;

        /// <summary>
        ///     One entry, following SpawnSystem.UpdateSpawnList: spawns per elapsed interval, chance, count limit, groups. A raid
        ///     entry keeps its day and night rules and spawns on dry ground; a biome entry (decision 30) ignores day and night
        ///     and spawns where its own altitude band says (<see cref="BossArmies.BiomePointFits" />). Each group may come as a
        ///     champion pack or an elite with minions (<see cref="EliteSpawns.PlanGroup" />).
        /// </summary>
        private void UpdateEntry(SpawnSystem.SpawnData entry, bool biomeEntry)
        {
            // The raid made busier (user, 2026-10-29): more alive at once, shorter interval.
            float multiplier = m_multiplier;
            int maxSpawned = entry.m_maxSpawned > 0 ? Mathf.RoundToInt(entry.m_maxSpawned * multiplier) : 0;
            float interval = Mathf.Max(entry.m_spawnInterval / multiplier, 1f);
            m_timers.TryGetValue(entry, out float elapsed);
            elapsed += 1f;
            int due = Mathf.Min(maxSpawned == 0 ? 1 : maxSpawned, (int)(elapsed / interval));
            m_timers[entry] = due > 0 ? 0f : elapsed;
            for (int i = 0; i < due; i++)
            {
                if (Random.Range(0f, 100f) > entry.m_spawnChance)
                {
                    continue;
                }
                if (!biomeEntry && !BossArmies.CanSpawnNow(entry))
                {
                    break;
                }
                int alive = BossArmies.CountAlive(KeyFromRip, m_nview.GetZDO().m_uid.ToString(), entry.m_prefab.name);
                if (maxSpawned > 0 && alive >= maxSpawned)
                {
                    break;
                }
                Vector3 center;
                if (!(biomeEntry ? BossArmies.FindBiomeSpawnCenter(entry, m_players, out center) : BossArmies.FindSpawnCenter(entry, m_players, out center)))
                {
                    continue;
                }
                int group = Mathf.Min(Random.Range(entry.m_groupSizeMin, entry.m_groupSizeMax + 1),
                    maxSpawned > 0 ? maxSpawned - alive : 100);
                // The group's creatures: plain (as today), a champion pack or an elite with its minions (decision 11). Claude's
                // choice: a pack's or an elite's size is the rank's, not cut down to the entry's remaining room; the group only
                // spawns at all while fewer than the maximum are alive.
                var zdo = m_nview.GetZDO();
                var plan = EliteSpawns.PlanGroup(MapTiers.Loaded ? "rip_tier_" + MapTiers.TierOf(zdo) : null, MapTiers.AffixIdsOf(zdo), group);
                bool ranked = plan.Count > 0 && plan.Any(p => p != null && (p.IsRanked || p.MinionLevel > 0));
                // Read-only diagnostics for the ownership-migration check: what this game counts before it spawns.
                Jotunn.Logger.LogInfo($"Rip waves: {entry.m_prefab.name} alive (counted here) {alive} of {maxSpawned}; spawning {plan.Count}" +
                                      (ranked ? (plan[0].Rank == EliteRules.Elite ? " (an elite with its minions)" : " (a champion pack)") : "") +
                                      (biomeEntry ? " from the biome's spawns." : "."));
                float radius = plan.Count > 1 ? (ranked ? Mathf.Max(entry.m_groupRadius, MinPackRadius) : entry.m_groupRadius) : 0f;
                int placed = 0;
                // A biome entry's points can fall outside its altitude band or biome: like the game, try twice as many times as creatures.
                int tries = biomeEntry ? plan.Count * 2 : plan.Count;
                for (int g = 0; g < tries && placed < plan.Count; g++)
                {
                    var offset = Random.insideUnitCircle * radius;
                    var point = center + new Vector3(offset.x, 0f, offset.y);
                    point.y = ZoneSystem.instance.GetGroundHeight(point);
                    if (biomeEntry && !BossArmies.BiomePointFits(entry, ref point))
                    {
                        continue;
                    }
                    // MinStars to MaxStars: user, 2026-10-29 (every rip spawn at least 1 star); design tier 1.
                    // A biome entry's creature stands a little above the point, as SpawnSystem.SpawnSystem (SpawnSystem.cs:267) does.
                    if (biomeEntry)
                    {
                        point += Vector3.up * (entry.m_groundOffset + Random.Range(0f, entry.m_groundOffsetRandom));
                    }
                    BossArmies.Spawn(entry, point, KeyFromRip, zdo.m_uid.ToString(),
                        CorruptionConfig.RipMinStars.Value, CorruptionConfig.RipMaxStars.Value,
                        MapTiers.Loaded ? zdo : null, m_twoStarPercent, plan[placed]);
                    placed++;
                }
            }
        }
    }
}
