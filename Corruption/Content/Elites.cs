using System.Collections.Generic;
using System.Linq;
using Corruption.Rules;

namespace Corruption.Content
{
    /// <summary>
    ///     The elite and champion tables in the game (Krogon's elites design, <c>claude/admiring-faraday-8i6ekw</c>): loads
    ///     <c>elite_ranks.csv</c>, <c>elite_modifiers.csv</c>, <c>elite_names.csv</c> and <c>elite_spawns.csv</c>. When they
    ///     don't load, <see cref="Loaded" /> stays false and no creature becomes a champion or elite.
    /// </summary>
    internal static class Elites
    {
        /// <summary>Null until <see cref="Load" /> succeeds.</summary>
        public static EliteTable Table { get; private set; }

        public static bool Loaded => Table != null;

        /// <summary>Reads the four tables. Problems are logged and leave <see cref="Loaded" /> false.</summary>
        public static void Load()
        {
            var errors = new List<string>();
            var table = EliteTable.Parse(DataFiles.Read("elite_ranks.csv"), DataFiles.Read("elite_modifiers.csv"),
                DataFiles.Read("elite_names.csv"), DataFiles.Read("elite_spawns.csv"), errors);
            if (MapTiers.Loaded)
            {
                table.Validate(MapTiers.Tables.Affixes, errors);
            }
            if (errors.Count > 0)
            {
                Jotunn.Logger.LogError("The elite tables have problems, so there are no champions or elites:\n" + string.Join("\n", errors));
                Table = null;
                return;
            }
            Table = table;
            Jotunn.Logger.LogInfo($"Elites: {table.Ranks.Count} ranks, {table.ApprovedModifiers.Count()} modifiers, " +
                                  $"{table.Names.Count} names and {table.Bynames.Count} bynames.");
        }

        /// <summary>The rank row with this id (champion, elite, lone_champion, roaming_elite), or null.</summary>
        public static EliteTable.Rank Rank(string id)
        {
            return Table == null ? null : Table.FindRank(id);
        }
    }
}
