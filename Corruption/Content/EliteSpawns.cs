using System.Collections.Generic;
using System.Linq;
using Corruption.Rules;
using HarmonyLib;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     What one creature of a spawned group is: a champion, an elite, an elite's minion, or (a <c>null</c> spec) a plain
    ///     creature. Made by <see cref="EliteSpawns.PlanGroup" />, read by <see cref="BossArmies.Spawn" />.
    /// </summary>
    internal sealed class RankSpec
    {
        /// <summary>"champion" or "elite"; "" for an elite's minion.</summary>
        public string Rank = "";

        /// <summary>The modifiers (a champion pack shares one list).</summary>
        public List<EliteRoll> Mods = new List<EliteRoll>();

        /// <summary>An elite's saga name; "" for the others.</summary>
        public string Name = "";

        /// <summary>For an elite's minion: its game level (the elite rank's <c>minion_stars</c> + 1); 0 otherwise.</summary>
        public int MinionLevel;

        public bool IsRanked => Rank.Length > 0;
    }

    /// <summary>
    ///     Makes creatures champions and elites (Krogon's elites design, <c>claude/admiring-faraday-8i6ekw</c>) and rolls
    ///     the groups of a rip's waves and a corrupted boss's summons. Only the creature's owner changes its data; the
    ///     rank, modifiers and name then travel on its ZDO (<see cref="EliteStamp" />) to every game.
    /// </summary>
    internal static class EliteSpawns
    {
        /// <summary>On a ranked creature: the level it had before it was ranked, so <c>co_elite clear</c> can put it back.</summary>
        public const string KeyLevelBefore = "corruption_elite_level_before";

        /// <summary>A random number in [0, 1), as the other rolls in the mod draw it.</summary>
        public static double Rand() => Random.value * 0.99999f;

        /// <summary>
        ///     Makes a creature a champion, elite or lone champion: owner only (the game takes the creature over first).
        ///     Writes the stamp before the level, so the health the level works out already knows the rank, then raises the
        ///     health (<see cref="MapAffixEffects.OnStamped" />). The level becomes the rank's (stars + 1).
        /// </summary>
        public static void MakeRanked(Character c, string rankId, List<EliteRoll> mods, string sagaName)
        {
            var rank = Elites.Rank(rankId);
            if (rank == null || !c || c is Player || !c.m_nview || !c.m_nview.IsValid())
            {
                return;
            }
            c.m_nview.ClaimOwnership();
            var zdo = c.m_nview.GetZDO();
            int level = EliteRules.Level(rank);
            if (EliteStamp.RankOf(zdo).Length == 0)
            {
                // Claude's choice: a creature that already has the rank's level or more (a lone champion made by the game's own
                // level roll) goes back to level 1 on "co_elite clear"; its earlier level isn't known.
                int before = c.GetLevel();
                zdo.Set(KeyLevelBefore, before < level ? before : 1);
            }
            EliteStamp.Write(zdo, rankId, EliteRules.Join(mods), sagaName ?? "");
            c.SetLevel(level);
            MapAffixEffects.OnStamped(c);
            // Size and glow on this game at once; other games read the stamp (EliteLook's Character.Awake postfix, or its HUD fallback).
            Safe.Run("show a new champion or elite's size and glow", () => EliteLook.Refresh(c));
            Jotunn.Logger.LogInfo($"Elites: {Utils.GetPrefabName(c.gameObject)} is now {(rankId == EliteRules.Elite ? "an" : "a")} {rankId} (level {c.GetLevel()}), " +
                                  $"modifiers [{EliteRules.Join(mods)}]" + (string.IsNullOrEmpty(sagaName) ? "" : $", named {sagaName}") +
                                  $", max health {c.GetMaxHealth():0}.");
        }

        /// <summary>
        ///     The map affix ids a creature's rip stamp carries (none for a creature without one): rolls never give the
        ///     creature a modifier the rip's map already has (decision 7).
        /// </summary>
        public static List<string> MapAffixIdsOf(Character c)
        {
            var zdo = c && c.m_nview && c.m_nview.IsValid() ? c.m_nview.GetZDO() : null;
            return zdo != null && MapTiers.Loaded && MapTiers.IsStamped(zdo) ? MapTiers.AffixIdsOf(zdo) : new List<string>();
        }

        /// <summary>One random modifier set for a rank (a champion pack rolls it once and shares it).</summary>
        public static List<EliteRoll> RollModifiers(EliteTable.Rank rank, ICollection<string> mapAffixIds)
        {
            return EliteRules.RollModifiers(Elites.Table, rank, mapAffixIds, Rand);
        }

        /// <summary>
        ///     A pack of champions for one wave entry: <see cref="EliteRules.PackSize" /> creatures sharing one rolled modifier
        ///     (decision 2: "a pack of 2-4 of one creature sharing 1 modifier").
        /// </summary>
        public static List<RankSpec> PlanChampionPack(ICollection<string> mapAffixIds)
        {
            var specs = new List<RankSpec>();
            var rank = Elites.Rank(EliteRules.Champion);
            if (rank == null || !rank.Approved)
            {
                return specs;
            }
            var mods = RollModifiers(rank, mapAffixIds);
            int size = EliteRules.PackSize(rank, Rand);
            for (int i = 0; i < size; i++)
            {
                specs.Add(new RankSpec { Rank = EliteRules.Champion, Mods = mods });
            }
            return specs;
        }

        /// <summary>One elite (saga name, its own modifiers) first, then its minions at the rank's <c>minion_stars</c> stars.</summary>
        public static List<RankSpec> PlanElite(ICollection<string> mapAffixIds)
        {
            var specs = new List<RankSpec>();
            var rank = Elites.Rank(EliteRules.Elite);
            if (rank == null || !rank.Approved)
            {
                return specs;
            }
            specs.Add(new RankSpec
            {
                Rank = EliteRules.Elite,
                Mods = RollModifiers(rank, mapAffixIds),
                Name = EliteRules.SagaName(Elites.Table, Rand)
            });
            int minions = EliteRules.MinionCount(rank, Rand);
            for (int i = 0; i < minions; i++)
            {
                specs.Add(new RankSpec { MinionLevel = rank.MinionStars + 1 });
            }
            return specs;
        }

        /// <summary>
        ///     The creatures of one spawned group. Rolls the rank from the <c>elite_spawns.csv</c> row <paramref name="source" />
        ///     (<c>rip_tier_N</c>, <c>guardian_summon</c> uses its rip's tier row): a champion pack, an elite with its minions,
        ///     or <paramref name="plainCount" /> plain creatures (<c>null</c> entries). Without tables the group is plain.
        ///     <paramref name="room" /> (0 = no limit) cuts a ranked group down to what fits (the leader stays); a plain group
        ///     is the caller's own size.
        /// </summary>
        public static List<RankSpec> PlanGroup(string source, ICollection<string> mapAffixIds, int plainCount, int room = 0)
        {
            List<RankSpec> specs = null;
            var row = Elites.Loaded && source != null ? Elites.Table.FindSpawn(source) : null;
            if (row != null && row.Status == "approved")
            {
                string rank = EliteRules.RollRank(row.ChampionPercent, row.ElitePercent, Rand());
                if (rank == EliteRules.Champion)
                {
                    specs = PlanChampionPack(mapAffixIds);
                }
                else if (rank == EliteRules.Elite)
                {
                    specs = PlanElite(mapAffixIds);
                }
            }
            if (specs != null && specs.Count > 0)
            {
                if (room > 0 && specs.Count > room)
                {
                    specs.RemoveRange(room, specs.Count - room);
                }
                return specs;
            }
            specs = new List<RankSpec>();
            for (int i = 0; i < plainCount; i++)
            {
                specs.Add(null);
            }
            return specs;
        }

        /// <summary>
        ///     Lone champion (decision 17): any creature that reaches 3 stars (level 4) any other way than through
        ///     <see cref="MakeRanked" /> (our own writes the rank first, so it is skipped) becomes a champion with 1 random
        ///     modifier, alone. Only on the creature's owner, never a player, boss or tamed creature. A creature that is
        ///     already rip-stamped keeps its map's affixes out of the roll.
        ///     A creature set to a higher level (e.g. <c>spawn Troll 1 5</c>) becomes a 3-star champion too: decision 17 makes
        ///     anything above 2 stars a champion, and a champion has 3 stars.
        ///     Game: Character.SetLevel, Character.cs:776 (the game's spawn roll, the <c>spawn</c> console command, other
        ///     mods). Postfix at Normal priority; can't skip the original.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.SetLevel))]
        private static class LoneChampion
        {
            private static void Postfix(Character __instance, int level)
            {
                if (__instance is Player || level < 4)
                {
                    return;
                }
                try
                {
                    if (!Elites.Loaded || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner() ||
                        __instance.IsBoss() || __instance.IsTamed() || EliteStamp.IsRanked(__instance))
                    {
                        return;
                    }
                    var rank = Elites.Rank(EliteRules.LoneChampion);
                    if (rank == null || !rank.Approved || level < EliteRules.Level(rank))
                    {
                        return;
                    }
                    MakeRanked(__instance, EliteRules.LoneChampion, RollModifiers(rank, MapAffixIdsOf(__instance)), "");
                }
                catch (System.Exception ex)
                {
                    Safe.Report("make a 3-star creature a lone champion", ex);
                }
            }
        }
    }
}
