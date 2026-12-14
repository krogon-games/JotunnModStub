using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Corruption.Rules;

namespace Corruption.Content
{
    /// <summary>
    ///     What marks a creature as a champion or elite, kept on its ZDO so every player's game reads the same (the owner
    ///     writes it, everyone reads it). Read through hashed keys because some readers run every frame. Players never
    ///     carry a rank.
    /// </summary>
    internal static class EliteStamp
    {
        /// <summary>"champion", "elite" or "lone_champion" (string); absent for a plain creature.</summary>
        public const string KeyRank = "corruption_elite_rank";

        /// <summary>The modifiers as "id:value;id:value" (<see cref="EliteRules.Join" />).</summary>
        public const string KeyMods = "corruption_elite_mods";

        /// <summary>An elite's saga name ("Hrafn the Unbowed"); empty for the other ranks.</summary>
        public const string KeyName = "corruption_elite_name";

        private static readonly int HashRank = KeyRank.GetStableHashCode();
        private static readonly int HashMods = KeyMods.GetStableHashCode();
        private static readonly int HashName = KeyName.GetStableHashCode();

        private sealed class Cached
        {
            public string Raw;
            public List<EliteRoll> Rolls;
        }

        private static readonly ConditionalWeakTable<Character, Cached> Cache = new ConditionalWeakTable<Character, Cached>();
        private static readonly List<EliteRoll> None = new List<EliteRoll>();

        /// <summary>The rank on a ZDO, or "" when none.</summary>
        public static string RankOf(ZDO zdo)
        {
            return zdo == null ? "" : zdo.GetString(HashRank, "");
        }

        /// <summary>The rank of a creature, or "" when none (players never have one).</summary>
        public static string RankOf(Character character)
        {
            if (!character || character is Player)
            {
                return "";
            }
            var view = character.m_nview;
            return view ? RankOf(view.GetZDO()) : "";
        }

        public static bool IsRanked(Character character)
        {
            return RankOf(character).Length > 0;
        }

        /// <summary>
        ///     The creature's modifiers, parsed once per creature and cached by the raw string; empty when none, when the
        ///     tables didn't load, or for a player. Do not change the list.
        /// </summary>
        public static List<EliteRoll> RollsOf(Character character)
        {
            if (!Elites.Loaded || !character || character is Player)
            {
                return None;
            }
            var view = character.m_nview;
            var zdo = view ? view.GetZDO() : null;
            if (zdo == null)
            {
                return None;
            }
            string raw = zdo.GetString(HashMods, "");
            if (raw.Length == 0)
            {
                return None;
            }
            if (Cache.TryGetValue(character, out var known) && string.Equals(known.Raw, raw))
            {
                return known.Rolls;
            }
            var cached = new Cached { Raw = raw, Rolls = EliteRules.Parse(Elites.Table, raw) };
            Cache.Remove(character);
            Cache.Add(character, cached);
            return cached.Rolls;
        }

        /// <summary>The rolled value of a modifier on the creature; 0 when it hasn't got it.</summary>
        public static double ValueOf(Character character, string id)
        {
            var rolls = RollsOf(character);
            for (int i = 0; i < rolls.Count; i++)
            {
                if (rolls[i].Id == id)
                {
                    return rolls[i].Value;
                }
            }
            return 0.0;
        }

        public static bool Has(Character character, string id)
        {
            var rolls = RollsOf(character);
            for (int i = 0; i < rolls.Count; i++)
            {
                if (rolls[i].Id == id)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>An elite's saga name; "" when it has none.</summary>
        public static string NameOf(Character character)
        {
            if (!character || character is Player)
            {
                return "";
            }
            var view = character.m_nview;
            var zdo = view ? view.GetZDO() : null;
            return zdo == null ? "" : zdo.GetString(HashName, "");
        }

        /// <summary>Writes the rank, modifiers and name. The caller must own the ZDO.</summary>
        public static void Write(ZDO zdo, string rank, string mods, string name)
        {
            if (zdo == null)
            {
                return;
            }
            zdo.Set(KeyRank, rank ?? "");
            zdo.Set(KeyMods, mods ?? "");
            zdo.Set(KeyName, name ?? "");
        }

        /// <summary>Removes all three keys. The caller must own the ZDO.</summary>
        public static void Clear(ZDO zdo)
        {
            if (zdo == null)
            {
                return;
            }
            zdo.Set(KeyRank, "");
            zdo.Set(KeyMods, "");
            zdo.Set(KeyName, "");
        }
    }
}
