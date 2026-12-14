using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Corruption.Rules
{
    /// <summary>
    ///     Reads and checks the elite tables (<c>elite_ranks.csv</c>, <c>elite_modifiers.csv</c>, <c>elite_names.csv</c>,
    ///     <c>elite_spawns.csv</c>; Krogon's elites and champions design, <c>claude/admiring-faraday-8i6ekw</c>). No game
    ///     dependencies, so it is unit-tested.
    /// </summary>
    internal sealed class EliteTable
    {
        private static readonly string[] Statuses = { "approved", "proposed", "draft" };

        /// <summary>The effects the modifiers that are not map affixes use (decision 6: borrowed from Orlog's skills and the game's creatures).</summary>
        public static readonly string[] BorrowedEffects = { "root", "pull", "poison_cloud", "burn_trail", "shield", "life_steal" };

        /// <summary>One row of <c>elite_ranks.csv</c>.</summary>
        public sealed class Rank
        {
            public string Id = "";
            public string Status = "";
            public int Stars;
            public double StarHealthX = 1;
            public double ExtraHealthX = 1;
            public double HealthX = 1;
            /// <summary>The damage factor the rank is held at (a 2-star's), decision 26.</summary>
            public double DamageX = 1;
            public double SizeX = 1;
            public string Colour = "#FFFFFF";
            public int ModifiersMin;
            public int ModifiersMax;
            public int PackMin = 1;
            public int PackMax = 1;
            public int MinionsMin;
            public int MinionsMax;
            /// <summary>0 when the rank has no minions.</summary>
            public int MinionStars;
            /// <summary>1 when blank.</summary>
            public double LootX = 1;
            /// <summary>"none", "magic" or "rare"; blank reads as none.</summary>
            public string GuaranteedItem = "none";
            /// <summary>0 when blank: no chance of the guaranteed item being Rare instead.</summary>
            public int GuaranteedRareOneIn;
            public double OrbX = 1;
            public double UniqueX = 1;
            public int GroupShards;
            public string Notes = "";

            public bool Approved => Status == "approved";

            /// <summary>The game level that gives this many stars (stars + 1).</summary>
            public int Level => Stars + 1;
        }

        /// <summary>One row of <c>elite_modifiers.csv</c>.</summary>
        public sealed class Modifier
        {
            public string Id = "";
            public string Status = "";
            public string Name = "";
            /// <summary>The tooltip line; <c>{value}</c> stands for the rolled number.</summary>
            public string Line = "";
            public string Effect = "";
            public double Min;
            public double Max;
            public string Unit = "";
            public string Group = "";
            /// <summary>How often it can act, seconds; 0 when blank.</summary>
            public double CooldownS;
            /// <summary>The map affix with the same effect (a rip's map that has it never rolls this modifier); blank for none.</summary>
            public string MapAffix = "";

            public bool Approved => Status == "approved";

            public bool Ranged => Max > Min;

            /// <summary>Keeps a value inside [Min, Max]; NaN or infinity reads as Min.</summary>
            public double Clamp(double value)
            {
                if (double.IsNaN(value) || double.IsInfinity(value))
                {
                    return Min;
                }
                return value < Min ? Min : value > Max ? Max : value;
            }
        }

        /// <summary>One row of <c>elite_spawns.csv</c>.</summary>
        public sealed class SpawnRow
        {
            public string Source = "";
            public string Status = "";
            public double ChampionPercent;
            public double ElitePercent;
            /// <summary>0 when blank.</summary>
            public int EveryNth;
            /// <summary>0 when blank.</summary>
            public int Count;
            public string Rule = "";
        }

        public readonly List<Rank> Ranks = new List<Rank>();
        public readonly List<Modifier> Modifiers = new List<Modifier>();
        public readonly List<string> Names = new List<string>();
        public readonly List<string> Bynames = new List<string>();
        public readonly List<SpawnRow> Spawns = new List<SpawnRow>();

        // Dictionaries built at parse time (the lists keep the table's order); the first row of an id wins, as the lists' lookups did.
        private readonly Dictionary<string, Rank> m_ranksById = new Dictionary<string, Rank>();
        private readonly Dictionary<string, Modifier> m_modifiersById = new Dictionary<string, Modifier>();
        private readonly Dictionary<string, SpawnRow> m_spawnsBySource = new Dictionary<string, SpawnRow>();

        public Rank FindRank(string id) => id != null && m_ranksById.TryGetValue(id, out var r) ? r : null;

        /// <summary>The modifier with this id (any status), or null.</summary>
        public Modifier FindModifier(string id) => id != null && m_modifiersById.TryGetValue(id, out var m) ? m : null;

        public SpawnRow FindSpawn(string source) => source != null && m_spawnsBySource.TryGetValue(source, out var s) ? s : null;

        public IEnumerable<Modifier> ApprovedModifiers => Modifiers.Where(m => m.Approved);

        public static EliteTable Parse(string ranksCsv, string modifiersCsv, string namesCsv, string spawnsCsv, List<string> errors)
        {
            var table = new EliteTable();
            ParseRanks(table, ranksCsv, errors);
            ParseModifiers(table, modifiersCsv, errors);
            ParseNames(table, namesCsv, errors);
            ParseSpawns(table, spawnsCsv, errors);
            return table;
        }

        /// <summary>
        ///     Checks the modifiers against the map affix table: every <c>map_affix</c> must exist there and have the same
        ///     <c>effect</c> (otherwise the "never what the map already has" rule would compare unlike things).
        /// </summary>
        public void Validate(MapAffixTable affixes, List<string> errors)
        {
            foreach (var m in Modifiers.Where(m => m.MapAffix.Length > 0))
            {
                var affix = affixes.Find(m.MapAffix);
                if (affix == null)
                {
                    errors.Add($"elite_modifiers.csv ({m.Id}): map_affix '{m.MapAffix}' is not in map_affixes.csv.");
                }
                else if (affix.Effect != m.Effect)
                {
                    errors.Add($"elite_modifiers.csv ({m.Id}): effect '{m.Effect}' differs from map affix {affix.Id}'s '{affix.Effect}'.");
                }
            }
        }

        private static void ParseRanks(EliteTable table, string csv, List<string> errors)
        {
            const string file = "elite_ranks.csv";
            var rows = Csv.ReadRows(csv);
            var header = Header(rows, file, new[] { "rank", "status", "stars", "star_health_x", "extra_health_x", "damage_x", "size_x", "colour",
                "modifiers_min", "modifiers_max", "pack_min", "pack_max", "minions_min", "minions_max", "minion_stars", "loot_x",
                "guaranteed_item", "guaranteed_rare_one_in", "orb_x", "unique_x", "group_shards" }, errors);
            if (header == null)
            {
                return;
            }
            for (int i = 1; i < rows.Count; i++)
            {
                if (Blank(rows[i]))
                {
                    continue;
                }
                string C(string column) => Cell(rows[i], header, column);
                var r = new Rank { Id = C("rank"), Status = C("status").ToLowerInvariant(), Colour = C("colour"), Notes = C("notes") };
                string where = $"{file} line {i + 1} ({(r.Id.Length > 0 ? r.Id : "no id")})";
                if (r.Id.Length == 0 || r.Id.Any(c => !(c >= 'a' && c <= 'z' || c == '_')))
                {
                    errors.Add($"{where}: rank must be lowercase letters and _.");
                }
                else if (table.Ranks.Any(x => x.Id == r.Id))
                {
                    errors.Add($"{where}: rank is listed twice.");
                    continue;
                }
                CheckStatus(r.Status, where, errors);
                r.Stars = Int(C("stars"), where, "stars", 0, errors);
                if (r.Stars < 3)
                {
                    errors.Add($"{where}: stars must be 3 or more (an elite rank is above a 2-star).");
                }
                r.StarHealthX = Num(C("star_health_x"), where, "star_health_x", 1, errors);
                r.ExtraHealthX = Num(C("extra_health_x"), where, "extra_health_x", 1, errors);
                r.HealthX = Num(C("health_x"), where, "health_x", r.StarHealthX * r.ExtraHealthX, errors);
                r.DamageX = Num(C("damage_x"), where, "damage_x", 1, errors);
                r.SizeX = Num(C("size_x"), where, "size_x", 1, errors);
                if (r.StarHealthX <= 0 || r.ExtraHealthX <= 0 || r.DamageX <= 0 || r.SizeX <= 0)
                {
                    errors.Add($"{where}: the health, damage and size factors must be above 0.");
                }
                if (!IsColour(r.Colour))
                {
                    errors.Add($"{where}: colour '{r.Colour}' must be #RRGGBB.");
                }
                r.ModifiersMin = Int(C("modifiers_min"), where, "modifiers_min", 0, errors);
                r.ModifiersMax = Int(C("modifiers_max"), where, "modifiers_max", 0, errors);
                r.PackMin = Int(C("pack_min"), where, "pack_min", 1, errors);
                r.PackMax = Int(C("pack_max"), where, "pack_max", 1, errors);
                r.MinionsMin = Int(C("minions_min"), where, "minions_min", 0, errors);
                r.MinionsMax = Int(C("minions_max"), where, "minions_max", 0, errors);
                r.MinionStars = Int(C("minion_stars"), where, "minion_stars", 0, errors);
                r.LootX = Num(C("loot_x"), where, "loot_x", 1, errors);
                r.GuaranteedItem = C("guaranteed_item").ToLowerInvariant();
                if (r.GuaranteedItem.Length == 0)
                {
                    r.GuaranteedItem = "none";
                }
                if (r.GuaranteedItem != "none" && r.GuaranteedItem != "magic" && r.GuaranteedItem != "rare")
                {
                    errors.Add($"{where}: guaranteed_item must be none, magic or rare.");
                }
                r.GuaranteedRareOneIn = Int(C("guaranteed_rare_one_in"), where, "guaranteed_rare_one_in", 0, errors);
                r.OrbX = Num(C("orb_x"), where, "orb_x", 1, errors);
                r.UniqueX = Num(C("unique_x"), where, "unique_x", 1, errors);
                r.GroupShards = Int(C("group_shards"), where, "group_shards", 0, errors);
                if (r.ModifiersMin > r.ModifiersMax || r.PackMin > r.PackMax || r.MinionsMin > r.MinionsMax)
                {
                    errors.Add($"{where}: a min is above its max.");
                }
                if (r.PackMin < 1)
                {
                    errors.Add($"{where}: pack_min must be 1 or more.");
                }
                if (r.MinionsMax > 0 && r.MinionStars < 1)
                {
                    errors.Add($"{where}: a rank with minions needs minion_stars.");
                }
                table.Ranks.Add(r);
                if (!table.m_ranksById.ContainsKey(r.Id)) { table.m_ranksById[r.Id] = r; }
            }
        }

        private static void ParseModifiers(EliteTable table, string csv, List<string> errors)
        {
            const string file = "elite_modifiers.csv";
            var rows = Csv.ReadRows(csv);
            var header = Header(rows, file, new[] { "id", "status", "name", "line", "effect", "min", "max", "unit", "group", "cooldown_s", "map_affix" }, errors);
            if (header == null)
            {
                return;
            }
            for (int i = 1; i < rows.Count; i++)
            {
                if (Blank(rows[i]))
                {
                    continue;
                }
                string C(string column) => Cell(rows[i], header, column);
                var m = new Modifier
                {
                    Id = C("id"), Status = C("status").ToLowerInvariant(), Name = C("name"), Line = C("line"), Effect = C("effect").ToLowerInvariant(),
                    Unit = C("unit"), Group = C("group"), MapAffix = C("map_affix")
                };
                string where = $"{file} line {i + 1} ({(m.Id.Length > 0 ? m.Id : "no id")})";
                if (m.Id.Length == 0 || m.Id.Any(c => !(c >= 'a' && c <= 'z')))
                {
                    errors.Add($"{where}: id must be lowercase letters only.");
                }
                else if (table.Modifiers.Any(x => x.Id == m.Id))
                {
                    errors.Add($"{where}: id is listed twice.");
                    continue;
                }
                CheckStatus(m.Status, where, errors);
                if (m.Name.Length == 0 || m.Line.Length == 0)
                {
                    errors.Add($"{where}: name and line can't be empty.");
                }
                bool known = MapAffixTable.Effects.All.Contains(m.Effect) || BorrowedEffects.Contains(m.Effect);
                if (!known)
                {
                    errors.Add($"{where}: effect '{m.Effect}' is not a map affix effect or one of {string.Join(", ", BorrowedEffects)}.");
                }
                bool noValue = MapAffixTable.Effects.HasNoValue(m.Effect);
                m.Min = Num(C("min"), where, "min", 0, errors);
                m.Max = C("max").Length == 0 ? m.Min : Num(C("max"), where, "max", 0, errors);
                if (C("min").Length == 0 && C("max").Length > 0)
                {
                    m.Min = m.Max;
                }
                if (!noValue && (C("min").Length == 0 && C("max").Length == 0))
                {
                    errors.Add($"{where}: needs a min and a max.");
                }
                if (m.Min > m.Max)
                {
                    errors.Add($"{where}: min must be at most max.");
                }
                if (!noValue && m.Min <= 0)
                {
                    errors.Add($"{where}: min must be above 0.");
                }
                m.CooldownS = Num(C("cooldown_s"), where, "cooldown_s", 0, errors);
                if (m.CooldownS < 0)
                {
                    errors.Add($"{where}: cooldown_s can't be negative.");
                }
                if (m.Group.Length > 0 && m.Group.Any(c => !(c >= 'a' && c <= 'z')))
                {
                    errors.Add($"{where}: group must be lowercase letters only (blank = no group).");
                }
                table.Modifiers.Add(m);
                if (!table.m_modifiersById.ContainsKey(m.Id)) { table.m_modifiersById[m.Id] = m; }
            }
        }

        private static void ParseNames(EliteTable table, string csv, List<string> errors)
        {
            const string file = "elite_names.csv";
            var rows = Csv.ReadRows(csv);
            var header = Header(rows, file, new[] { "list", "word", "status" }, errors);
            if (header == null)
            {
                return;
            }
            for (int i = 1; i < rows.Count; i++)
            {
                if (Blank(rows[i]))
                {
                    continue;
                }
                string list = Cell(rows[i], header, "list").ToLowerInvariant();
                string word = Cell(rows[i], header, "word");
                string status = Cell(rows[i], header, "status").ToLowerInvariant();
                string where = $"{file} line {i + 1} ({word})";
                CheckStatus(status, where, errors);
                if (word.Length == 0)
                {
                    errors.Add($"{where}: the word can't be empty.");
                    continue;
                }
                if (list != "name" && list != "byname")
                {
                    errors.Add($"{where}: list must be name or byname.");
                    continue;
                }
                if (status != "approved")
                {
                    continue;
                }
                (list == "name" ? table.Names : table.Bynames).Add(word);
            }
            if (table.Names.Count == 0 || table.Bynames.Count == 0)
            {
                errors.Add($"{file}: needs at least one approved name and one approved byname.");
            }
        }

        private static void ParseSpawns(EliteTable table, string csv, List<string> errors)
        {
            const string file = "elite_spawns.csv";
            var rows = Csv.ReadRows(csv);
            var header = Header(rows, file, new[] { "source", "status", "champion_percent", "elite_percent", "every_nth", "count", "rule" }, errors);
            if (header == null)
            {
                return;
            }
            for (int i = 1; i < rows.Count; i++)
            {
                if (Blank(rows[i]))
                {
                    continue;
                }
                string C(string column) => Cell(rows[i], header, column);
                var s = new SpawnRow { Source = C("source"), Status = C("status").ToLowerInvariant(), Rule = C("rule") };
                string where = $"{file} line {i + 1} ({s.Source})";
                if (s.Source.Length == 0 || table.Spawns.Any(x => x.Source == s.Source))
                {
                    errors.Add($"{where}: source is empty or listed twice.");
                    continue;
                }
                CheckStatus(s.Status, where, errors);
                s.ChampionPercent = Num(C("champion_percent"), where, "champion_percent", 0, errors);
                s.ElitePercent = Num(C("elite_percent"), where, "elite_percent", 0, errors);
                s.EveryNth = Int(C("every_nth"), where, "every_nth", 0, errors);
                s.Count = Int(C("count"), where, "count", 0, errors);
                if (s.ChampionPercent < 0 || s.ElitePercent < 0 || s.ChampionPercent + s.ElitePercent > 100)
                {
                    errors.Add($"{where}: the percentages must be 0 or more and add up to at most 100.");
                }
                table.Spawns.Add(s);
                if (!table.m_spawnsBySource.ContainsKey(s.Source)) { table.m_spawnsBySource[s.Source] = s; }
            }
        }

        private static bool IsColour(string text)
        {
            return text.Length == 7 && text[0] == '#' && text.Skip(1).All(c => c >= '0' && c <= '9' || c >= 'a' && c <= 'f' || c >= 'A' && c <= 'F');
        }

        private static List<string> Header(List<List<string>> rows, string file, string[] required, List<string> errors)
        {
            if (rows.Count == 0)
            {
                errors.Add($"{file} is empty.");
                return null;
            }
            var header = rows[0].Select(h => h.Trim().ToLowerInvariant()).ToList();
            var missing = required.Where(c => !header.Contains(c)).ToList();
            foreach (var column in missing)
            {
                errors.Add($"{file}: missing column '{column}'.");
            }
            return missing.Count == 0 ? header : null;
        }

        private static string Cell(List<string> row, List<string> header, string column)
        {
            int index = header.IndexOf(column);
            return index >= 0 && index < row.Count ? row[index].Trim() : "";
        }

        private static bool Blank(List<string> row) => row.All(c => c.Trim().Length == 0);

        private static void CheckStatus(string status, string where, List<string> errors)
        {
            if (!Statuses.Contains(status))
            {
                errors.Add($"{where}: status '{status}' must be one of {string.Join(", ", Statuses)}.");
            }
        }

        private static double Num(string value, string where, string column, double blank, List<string> errors)
        {
            if (value.Length == 0)
            {
                return blank;
            }
            if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && !double.IsNaN(number) && !double.IsInfinity(number))
            {
                return number;
            }
            errors.Add($"{where}: {column} '{value}' is not a number (use a dot for decimals).");
            return blank;
        }

        private static int Int(string value, string where, string column, int blank, List<string> errors)
        {
            if (value.Length == 0)
            {
                return blank;
            }
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            {
                return number;
            }
            errors.Add($"{where}: {column} '{value}' is not a whole number.");
            return blank;
        }
    }
}
