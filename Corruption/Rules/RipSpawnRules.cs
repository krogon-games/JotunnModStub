using System.Collections.Generic;
using System.Linq;

namespace Corruption.Rules
{
    /// <summary>One entry of a biome's world-spawn list (<c>SpawnSystem.SpawnData</c>), as far as a rip needs it.</summary>
    internal sealed class SpawnInfo
    {
        public string Name = "";
        public string Prefab = "";
        /// <summary><c>Heightmap.Biome</c> flags (Meadows 1, Swamp 2, Mountain 4, BlackForest 8, Plains 16, AshLands 32, DeepNorth 64, Ocean 256, Mistlands 512).</summary>
        public int Biome;
        public bool Enabled = true;
        public bool DevDisabled;
        public string RequiredGlobalKey = "";
        public string RequiredPersistentEvent = "";
        public int MaxSpawned;
        /// <summary>True for a creature that fights (Character + MonsterAI); false for fish, fleeing animals, Odin, weather and other objects.</summary>
        public bool IsCreature = true;
    }

    /// <summary>
    ///     Which of a biome's own world-spawn entries a rip runs (Krogon's elites round decisions 29, 30 and 35). No game
    ///     dependencies, so it is unit-tested.
    /// </summary>
    internal static class RipSpawnRules
    {
        /// <summary>
        ///     The indices of the entries a rip of this biome can spawn: enabled, not dev-disabled, in the biome, a creature,
        ///     with no required persistent event (Fimbulvinter's invasion), and whose required global key is empty or allowed.
        ///     Day or night and the required environments (rain, mist) are ignored (decision 30). Of several kept entries with
        ///     the same prefab only the one with the larger <c>MaxSpawned</c> stays (the first on a tie; decision 35: "keep the
        ///     stronger one"). Indices come back in input order.
        /// </summary>
        public static List<int> SelectBiomeEntries(IList<SpawnInfo> entries, int biomeFlag, ICollection<string> allowedKeys)
        {
            var kept = new List<int>();
            var allowed = allowedKeys ?? new string[0];
            for (int i = 0; i < entries.Count; i++)
            {
                var e = entries[i];
                if (e == null || !e.Enabled || e.DevDisabled || (e.Biome & biomeFlag) == 0 || !e.IsCreature ||
                    !string.IsNullOrEmpty(e.RequiredPersistentEvent) ||
                    (!string.IsNullOrEmpty(e.RequiredGlobalKey) && !allowed.Contains(e.RequiredGlobalKey)))
                {
                    continue;
                }
                kept.Add(i);
            }
            var result = new List<int>();
            foreach (int i in kept)
            {
                bool beaten = kept.Any(j => j != i && entries[j].Prefab == entries[i].Prefab &&
                                            (entries[j].MaxSpawned > entries[i].MaxSpawned || (entries[j].MaxSpawned == entries[i].MaxSpawned && j < i)));
                if (!beaten)
                {
                    result.Add(i);
                }
            }
            return result;
        }

        /// <summary>
        ///     The global keys a rip may use at a biome's stage (decision 29: "unlock key, bosses up to the biome's"): the
        ///     boss defeat keys from the first up to and including the biome's boss key. A key that is no boss's (e.g.
        ///     <c>jotun_killed</c>) is never in the list. An unknown biome boss key gives none. Claude's choice: both readings
        ///     of the plan's "bosses up to the biome's" keep non-boss keys out.
        /// </summary>
        public static List<string> StageKeys(IList<string> bossDefeatKeysInOrder, string biomeBossKey)
        {
            var keys = new List<string>();
            if (bossDefeatKeysInOrder == null || string.IsNullOrEmpty(biomeBossKey) || !bossDefeatKeysInOrder.Contains(biomeBossKey))
            {
                return keys;
            }
            foreach (string key in bossDefeatKeysInOrder)
            {
                keys.Add(key);
                if (key == biomeBossKey)
                {
                    break;
                }
            }
            return keys;
        }
    }
}
