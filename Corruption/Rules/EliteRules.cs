using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Corruption.Rules
{
    /// <summary>One modifier a champion or elite rolled, with its value.</summary>
    internal sealed class EliteRoll
    {
        public string Id;
        public double Value;
    }

    /// <summary>
    ///     What makes a champion or elite: rank and modifier rolls, saga names, loot and health factors (Krogon's elites
    ///     design, <c>claude/admiring-faraday-8i6ekw</c>). All randomness comes in as a <c>Func&lt;double&gt;</c> returning
    ///     [0, 1). No game dependencies, so it is unit-tested.
    /// </summary>
    internal static class EliteRules
    {
        /// <summary>Rank ids that also name loot/log sources.</summary>
        public const string Champion = "champion", Elite = "elite", LoneChampion = "lone_champion", RoamingElite = "roaming_elite";

        /// <summary>"elite" if r x 100 is under the elite percent, "champion" if under elite + champion percent, else "" (a plain creature).</summary>
        public static string RollRank(double championPercent, double elitePercent, double random01)
        {
            double r = random01 * 100.0;
            if (r < elitePercent)
            {
                return Elite;
            }
            return r < elitePercent + championPercent ? Champion : "";
        }

        /// <summary>
        ///     Rolls a rank's modifiers (decisions 6, 7 and 32): a count from the rank's range; never one whose <c>map_affix</c>
        ///     the rip's map already has; never a <c>damage</c>-group one on a map with Brutal or Ruthless; at most one per
        ///     non-empty group in one roll (Claude's reading of the map affixes' groups rule); a uniform pick. Fewer
        ///     candidates than the count gives as many as there are.
        /// </summary>
        public static List<EliteRoll> RollModifiers(EliteTable table, EliteTable.Rank rank, ICollection<string> mapAffixIds, Func<double> random)
        {
            var rolls = new List<EliteRoll>();
            if (table == null || rank == null)
            {
                return rolls;
            }
            var onMap = mapAffixIds ?? new string[0];
            bool damageMap = onMap.Contains("brutal") || onMap.Contains("ruthless");
            var candidates = table.ApprovedModifiers.Where(m =>
                (m.MapAffix.Length == 0 || !onMap.Contains(m.MapAffix)) &&
                !(damageMap && m.Group == "damage")).ToList();
            int count = UniformInt(rank.ModifiersMin, rank.ModifiersMax, random);
            while (rolls.Count < count && candidates.Count > 0)
            {
                var pick = candidates[UniformInt(0, candidates.Count - 1, random)];
                rolls.Add(new EliteRoll { Id = pick.Id, Value = RollValue(pick, random) });
                candidates.RemoveAll(m => m.Id == pick.Id || (pick.Group.Length > 0 && m.Group == pick.Group));
            }
            return rolls;
        }

        /// <summary>Whole numbers when min and max are whole, else steps of 0.01 (<see cref="AffixRoller.RollValue(float, float, int, Func{double})" />).</summary>
        private static double RollValue(EliteTable.Modifier m, Func<double> random)
        {
            bool whole = m.Min == Math.Floor(m.Min) && m.Max == Math.Floor(m.Max);
            return AffixRoller.RollValue((float)m.Min, (float)m.Max, whole ? 0 : 2, random);
        }

        /// <summary>
        ///     The dev command's modifiers: "id" (the lowest value) or "id:value" (clamped to the range). Unknown ids go to
        ///     <paramref name="unknown" />; repeated ids count once. Any status counts, so a draft can be tried.
        /// </summary>
        public static List<EliteRoll> FixedModifiers(EliteTable table, IEnumerable<string> specs, List<string> unknown = null)
        {
            var rolls = new List<EliteRoll>();
            foreach (string spec in specs ?? Enumerable.Empty<string>())
            {
                var entries = MapData.ParseEntries(spec);
                foreach (var entry in entries)
                {
                    var m = table.FindModifier(entry.Id);
                    if (m == null)
                    {
                        unknown?.Add(entry.Id);
                    }
                    else if (!rolls.Any(r => r.Id == m.Id))
                    {
                        rolls.Add(new EliteRoll { Id = m.Id, Value = m.Clamp(entry.HasValue ? entry.Value : m.Min) });
                    }
                }
            }
            return rolls;
        }

        /// <summary>"id:value;id:value" (invariant culture), in roll order.</summary>
        public static string Join(IEnumerable<EliteRoll> rolls)
        {
            return rolls == null ? "" : string.Join(MapData.Separator.ToString(),
                rolls.Select(r => r.Id + MapData.ValueSeparator + r.Value.ToString("0.##", CultureInfo.InvariantCulture)));
        }

        /// <summary>The rolls in a stamp's text; unknown ids are skipped, repeats count once, values are clamped (a bare id reads as the minimum).</summary>
        public static List<EliteRoll> Parse(EliteTable table, string joined)
        {
            var rolls = new List<EliteRoll>();
            if (table == null)
            {
                return rolls;
            }
            foreach (var entry in MapData.ParseEntries(joined))
            {
                var m = table.FindModifier(entry.Id);
                if (m != null && !rolls.Any(r => r.Id == m.Id))
                {
                    rolls.Add(new EliteRoll { Id = m.Id, Value = m.Clamp(entry.HasValue ? entry.Value : m.Min) });
                }
            }
            return rolls;
        }

        /// <summary>
        ///     The rolls whose effect is a map affix effect, as map affix rolls with a synthetic affix (id, effect, range of
        ///     the modifier), so <see cref="RipTierRules" /> adds map affixes and modifiers together. The borrowed effects
        ///     (root, pull, poison_cloud, burn_trail, shield, life_steal) are left out.
        /// </summary>
        public static List<MapAffixRoll> AsMapRolls(EliteTable table, IEnumerable<EliteRoll> rolls)
        {
            var list = new List<MapAffixRoll>();
            foreach (var roll in rolls ?? Enumerable.Empty<EliteRoll>())
            {
                var m = table.FindModifier(roll.Id);
                if (m == null || !MapAffixTable.Effects.All.Contains(m.Effect))
                {
                    continue;
                }
                var affix = new MapAffixTable.Affix
                {
                    Id = m.Id, Status = "approved", Name = m.Name, Danger = m.Line, Weight = 1, Effect = m.Effect, Min = m.Min, Max = m.Max, Group = m.Group
                };
                list.Add(new MapAffixRoll { Affix = affix, Value = roll.Value });
            }
            return list;
        }

        /// <summary>An elite's saga name: a random name and a random byname ("Hrafn the Unbowed").</summary>
        public static string SagaName(EliteTable table, Func<double> random)
        {
            if (table == null || table.Names.Count == 0 || table.Bynames.Count == 0)
            {
                return "";
            }
            return table.Names[UniformInt(0, table.Names.Count - 1, random)] + " " + table.Bynames[UniformInt(0, table.Bynames.Count - 1, random)];
        }

        /// <summary>The modifiers' names joined with " · " (U+00B7 with spaces), in roll order.</summary>
        public static string ModifierLine(EliteTable table, IEnumerable<EliteRoll> rolls)
        {
            var names = new List<string>();
            foreach (var roll in rolls ?? Enumerable.Empty<EliteRoll>())
            {
                var m = table.FindModifier(roll.Id);
                names.Add(m != null ? m.Name : roll.Id);
            }
            return string.Join(" · ", names.ToArray());
        }

        /// <summary>
        ///     The damage factor the game gives a level, held at the rank's <paramref name="damageX" /> (decision 26: ranked
        ///     creatures hit like a 2-star). Game: <c>Attack.GetLevelDamageFactor</c> = 1 + (level - 1) x 0.5 (decomp Attack.cs:1044).
        /// </summary>
        public static double CappedLevelDamageFactor(int level, double damageX)
        {
            return Math.Min(1.0 + Math.Max(0, level - 1) * 0.5, damageX);
        }

        /// <summary>
        ///     The health factor of a rip's tier (<c>drop_modifiers.csv</c> row <c>rip_tier_N</c>, decision 16); 1 below tier 1
        ///     or without a row. The four columns are equal today (a test checks), so <c>magic</c> is read.
        /// </summary>
        public static double TierHealth(DropTable drops, int tier)
        {
            if (drops == null || tier < 1)
            {
                return 1.0;
            }
            return drops.Modifiers.TryGetValue("rip_tier_" + tier.ToString(CultureInfo.InvariantCulture), out var row) &&
                   row.TryGetValue("magic", out var factor) && factor > 0f ? factor : 1.0;
        }

        /// <summary>The <c>drop_modifiers.csv</c> row a rank's loot uses: champion and lone champion → "champion"; elite and roaming elite → "elite"; else null.</summary>
        public static string LootSource(string rank)
        {
            switch (rank)
            {
                case Champion:
                case LoneChampion:
                    return "champion";
                case Elite:
                case RoamingElite:
                    return "elite";
                default:
                    return null;
            }
        }

        /// <summary>
        ///     The rarity of the item each nearby player is guaranteed (decision 10): null for none, "rare" with a chance of
        ///     1 in <c>guaranteed_rare_one_in</c>, else the rank's <c>guaranteed_item</c>.
        /// </summary>
        public static string GuaranteedRarity(EliteTable.Rank rank, double random01)
        {
            if (rank == null || rank.GuaranteedItem.Length == 0 || rank.GuaranteedItem == "none")
            {
                return null;
            }
            if (rank.GuaranteedRareOneIn > 0 && random01 < 1.0 / rank.GuaranteedRareOneIn)
            {
                return "rare";
            }
            return rank.GuaranteedItem;
        }

        /// <summary>How many creatures a champion pack has (uniform, both ends included).</summary>
        public static int PackSize(EliteTable.Rank rank, Func<double> random) => UniformInt(rank.PackMin, rank.PackMax, random);

        /// <summary>How many minions an elite brings (uniform, both ends included).</summary>
        public static int MinionCount(EliteTable.Rank rank, Func<double> random) => UniformInt(rank.MinionsMin, rank.MinionsMax, random);

        /// <summary>The game level of a rank's leader: stars + 1.</summary>
        public static int Level(EliteTable.Rank rank) => rank.Stars + 1;

        private static int UniformInt(int min, int max, Func<double> random)
        {
            if (max <= min)
            {
                return min;
            }
            return Math.Min(max, min + (int)(random() * (max - min + 1)));
        }
    }
}
