using System.Collections.Generic;
using System.Linq;
using Corruption.Rules;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     A corrupted boss's summons (design phase 6), run by the game that owns the boss: every <c>SummonInterval</c>
    ///     seconds while players are within the army raid's range (96 m), 2-3 creatures of the boss's own army raid
    ///     (the same as its biome's rip waves; user, 2026-10-30) arrive like a raid, 40-80 m from a player. They are
    ///     maddened and have 1-2 stars (user: at least 1). At most <c>SummonsPerPlayer</c> are alive per player present
    ///     (user: 4). Summons fight players only (<see cref="Maddened.IsSummon" />). Every boss gets this component; it
    ///     does nothing unless the boss is corrupted. Champions join the summons (decision 13): at an altar every
    ///     <c>boss_summon</c> row's <c>every_nth</c> (4th) summon is one champion pack instead; a Guarded rip's guardian
    ///     rolls each creature it summons by its rip's tier row (<c>guardian_summon</c>), champion pack or elite with
    ///     minions, as the rip's waves do. Summons at an altar are never elites.
    /// </summary>
    internal class CorruptedSummons : MonoBehaviour
    {
        /// <summary>On a summon's ZDO: the base prefab name of the boss that called it (shared by Kall's phases).</summary>
        public const string KeySummonedBy = "corruption_summoned_by";

        /// <summary>On the boss's ZDO: how many summons it has made since its last champion pack (an int), so a new owner carries on counting.</summary>
        public const string KeySummonCount = "corruption_summon_count";

        private Character m_boss;
        private string m_baseName;
        private readonly List<RandomEvent> m_raids = new List<RandomEvent>();
        private readonly List<SpawnSystem.SpawnData> m_entries = new List<SpawnSystem.SpawnData>();
        private readonly List<Player> m_players = new List<Player>();
        private float m_range;
        private bool m_resolved;
        private float m_elapsed;

        private void Awake()
        {
            m_boss = GetComponent<Character>();
            InvokeRepeating(nameof(Tick), 1f, 1f);
        }

        private void Tick()
        {
            Safe.Run("run a corrupted boss's summons", () =>
            {
                if (!m_boss || m_boss.IsDead() || !m_boss.m_nview || !m_boss.m_nview.IsValid() || !m_boss.m_nview.IsOwner() ||
                    !CorruptedBosses.IsCorrupted(m_boss))
                {
                    return;
                }
                float interval = CorruptionConfig.SummonInterval.Value;
                if (interval <= 0f)
                {
                    return;
                }
                if (!m_resolved)
                {
                    Resolve();
                }
                if (m_entries.Count == 0)
                {
                    return;
                }
                m_players.Clear();
                Player.GetPlayersInRange(transform.position, m_range, m_players);
                if (m_players.Count == 0)
                {
                    return;   // like raids: paused while nobody is near
                }
                m_elapsed += 1f;
                if (m_elapsed < interval)
                {
                    return;
                }
                m_elapsed = 0f;
                Summon();
            });
        }

        private void Resolve()
        {
            m_resolved = true;
            string prefab = Utils.GetPrefabName(gameObject);
            m_baseName = BossArmies.BaseName(prefab);
            m_raids.AddRange(BossArmies.FindForBoss(prefab, out m_range));
            // Only creatures: a raid can also spawn objects (the Ashlands army's charred spawner stones), which
            // couldn't be counted towards the limit.
            m_entries.AddRange(m_raids.SelectMany(r => r.m_spawn)
                .Where(s => s != null && s.m_enabled && s.m_prefab && s.m_prefab.GetComponent<Character>()));
            if (m_entries.Count == 0)
            {
                Jotunn.Logger.LogWarning($"Corrupted boss {prefab}: no army raid creatures found; it has no summons.");
            }
            else
            {
                Jotunn.Logger.LogInfo($"Corrupted boss {prefab}: summons from {string.Join(", ", m_raids.Select(r => r.m_name))} " +
                                      $"({string.Join(", ", m_entries.Select(e => e.m_prefab.name).Distinct())}).");
            }
        }

        private void Summon()
        {
            int limit = CorruptionConfig.SummonsPerPlayer.Value * m_players.Count;
            int alive = BossArmies.CountAlive(KeySummonedBy, m_baseName);
            var zdo = m_boss.m_nview.GetZDO();
            bool guardian = zdo.GetString(RipGuardian.KeyGuardianOf, "").Length > 0;
            var now = m_entries.Where(BossArmies.CanSpawnNow).ToList();
            // An altar's every nth summon is one champion pack instead of the usual 2-3 creatures (decision 13).
            var packRow = !guardian && Elites.Loaded ? Elites.Table.FindSpawn("boss_summon") : null;
            if (packRow != null && packRow.Status == "approved" && packRow.EveryNth > 0 && now.Count > 0)
            {
                int made = zdo.GetInt(KeySummonCount, 0) + 1;
                if (made >= packRow.EveryNth)
                {
                    // No room (or no pack): the counter stays at the nth, so the next summon is the pack.
                    if (limit - alive > 0 && SummonChampionPack(zdo, now, limit - alive, alive, limit))
                    {
                        made = 0;
                    }
                    else
                    {
                        made = packRow.EveryNth;
                    }
                    zdo.Set(KeySummonCount, made);
                    if (made == 0)
                    {
                        return;
                    }
                }
                else
                {
                    zdo.Set(KeySummonCount, made);
                }
            }
            int min = Mathf.Min(CorruptionConfig.SummonCountMin.Value, CorruptionConfig.SummonCountMax.Value);
            int count = Mathf.Min(Random.Range(min, CorruptionConfig.SummonCountMax.Value + 1), limit - alive);
            int summoned = 0;
            for (int i = 0; i < count && now.Count > 0; i++)
            {
                var entry = now[Random.Range(0, now.Count)];
                if (!BossArmies.FindSpawnCenter(entry, m_players, out var point))
                {
                    continue;
                }
                if (guardian)
                {
                    // A Guarded rip's guardian: each creature rolls its rip's tier row, as a wave group does; what comes of it
                    // counts against the limit (Claude's choice: an elite's minions are cut first).
                    int room = limit - alive - summoned;
                    if (room <= 0)
                    {
                        break;
                    }
                    var plan = EliteSpawns.PlanGroup(MapTiers.Loaded ? "rip_tier_" + MapTiers.TierOf(zdo) : null, MapTiers.AffixIdsOf(zdo), 1, room);
                    summoned += SpawnPlan(entry, point, plan);
                }
                else if (BossArmies.Spawn(entry, point, KeySummonedBy, m_baseName,
                             CorruptionConfig.SummonMinStars.Value, CorruptionConfig.SummonMaxStars.Value))
                {
                    summoned++;
                }
            }
            if (summoned > 0)
            {
                Jotunn.Logger.LogInfo($"Corrupted boss {m_baseName}: summoned {summoned} ({alive + summoned} alive, limit {limit}).");
            }
        }

        /// <summary>
        ///     One champion pack of a random summon entry's creature (decision 13), sharing one modifier; its size is the pack's,
        ///     cut to what the alive limit leaves. Returns whether it came.
        /// </summary>
        private bool SummonChampionPack(ZDO bossZdo, List<SpawnSystem.SpawnData> entries, int room, int alive, int limit)
        {
            var plan = EliteSpawns.PlanChampionPack(MapTiers.AffixIdsOf(bossZdo));
            if (plan.Count == 0)
            {
                return false;
            }
            if (plan.Count > room)
            {
                plan.RemoveRange(room, plan.Count - room);
            }
            var entry = entries[Random.Range(0, entries.Count)];
            if (!BossArmies.FindSpawnCenter(entry, m_players, out var point))
            {
                return false;
            }
            int summoned = SpawnPlan(entry, point, plan);
            if (summoned > 0)
            {
                Jotunn.Logger.LogInfo($"Corrupted boss {m_baseName}: summoned a champion pack of {summoned} {entry.m_prefab.name} " +
                                      $"({alive + summoned} alive, limit {limit}).");
            }
            return summoned > 0;
        }

        /// <summary>Spawns a group around a point, as the rip's waves place a ranked group; returns how many creatures came.</summary>
        private int SpawnPlan(SpawnSystem.SpawnData entry, Vector3 center, List<RankSpec> plan)
        {
            bool ranked = plan.Any(p => p != null);
            float radius = plan.Count > 1 ? Mathf.Max(entry.m_groupRadius, 3f) : 0f;
            int summoned = 0;
            foreach (var spec in plan)
            {
                var offset = Random.insideUnitCircle * radius;
                var point = center + new Vector3(offset.x, 0f, offset.y);
                point.y = ZoneSystem.instance.GetGroundHeight(point);
                if (BossArmies.Spawn(entry, point, KeySummonedBy, m_baseName,
                        CorruptionConfig.SummonMinStars.Value, CorruptionConfig.SummonMaxStars.Value, null, 0, spec))
                {
                    summoned++;
                }
            }
            if (ranked && summoned > 0)
            {
                Jotunn.Logger.LogInfo($"Corrupted boss {m_baseName}: {summoned} {entry.m_prefab.name} " +
                                      (plan[0] != null && plan[0].Rank == EliteRules.Elite ? "(an elite with its minions)." : "(a champion pack)."));
            }
            return summoned;
        }
    }
}
