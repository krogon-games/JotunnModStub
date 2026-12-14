using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Corruption.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Elites and champions: the tables, the rolls and which spawn entries a rip runs (Krogon's elites round, claude/admiring-faraday-8i6ekw).</summary>
    public class EliteTests
    {
        private static string Repo()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "Corruption", "Data", "elite_ranks.csv")))
            {
                dir = Path.GetDirectoryName(dir);
            }
            Assert.NotNull(dir);
            return dir;
        }

        private static string DataFile(string name) => File.ReadAllText(Path.Combine(Repo(), "Corruption", "Data", name));

        private static EliteTable Table(List<string> errors = null)
        {
            errors = errors ?? new List<string>();
            var table = EliteTable.Parse(DataFile("elite_ranks.csv"), DataFile("elite_modifiers.csv"), DataFile("elite_names.csv"), DataFile("elite_spawns.csv"), errors);
            table.Validate(MapAffixTable.Parse(DataFile("map_affixes.csv"), errors), errors);
            Assert.Empty(errors);
            return table;
        }

        private static DropTable Drops()
        {
            var errors = new List<string>();
            var drops = DropTable.Parse(DataFile("drop_chances.csv"), DataFile("drop_modifiers.csv"), errors);
            Assert.Empty(errors);
            return drops;
        }

        private static Func<double> Seq(params double[] values)
        {
            int i = 0;
            return () => values[Math.Min(i++, values.Length - 1)];
        }

        private static Func<double> Rng(int seed)
        {
            var random = new Random(seed);
            return random.NextDouble;
        }

        [Fact]
        public void TablesLoadWithoutErrors()
        {
            var table = Table();
            Assert.Equal(4, table.Ranks.Count);
            Assert.Equal(18, table.Modifiers.Count);
            Assert.All(table.Modifiers, m => Assert.True(m.Approved));
            Assert.All(table.Ranks, r => Assert.True(r.Stars >= 3));
            Assert.Equal(30, table.Names.Count);
            Assert.Equal(30, table.Bynames.Count);
            Assert.Equal(4, table.FindRank("champion").Level);
            Assert.Equal(5, table.FindRank("elite").Level);
            Assert.Equal(2, table.FindRank("elite").MinionStars);
            Assert.Equal(3.0, table.FindRank("champion").LootX);
            Assert.Equal(6.0, table.FindRank("champion").HealthX);
            Assert.Equal(10.0, table.FindRank("elite").HealthX);
            Assert.Equal(1.5, table.FindRank("champion").ExtraHealthX);
            Assert.Equal(2.0, table.FindRank("elite").DamageX);
            Assert.Equal(16.0, table.FindSpawn("rip_tier_4").ChampionPercent);
            Assert.Equal(4, table.FindSpawn("boss_summon").EveryNth);
        }

        [Fact]
        public void EveryMapAffixLinkMatchesItsEffect()
        {
            var table = Table();
            Assert.Equal("ironskin", table.FindModifier("stoneskin").MapAffix);
            Assert.Equal("warded", table.FindModifier("spellwarded").MapAffix);
            Assert.Equal(12, table.Modifiers.Count(m => m.MapAffix.Length > 0));
            // The six borrowed modifiers have no map affix.
            foreach (string id in new[] { "jailer", "vortex", "plagued", "molten", "shielding", "vampiric" })
            {
                Assert.Equal("", table.FindModifier(id).MapAffix);
                Assert.Contains(table.FindModifier(id).Effect, EliteTable.BorrowedEffects);
            }
        }

        [Fact]
        public void ValidationCatchesBrokenRows()
        {
            var errors = new List<string>();
            string ranks = DataFile("elite_ranks.csv").Replace("#8888FF", "blue");
            EliteTable.Parse(ranks, DataFile("elite_modifiers.csv"), DataFile("elite_names.csv"), DataFile("elite_spawns.csv"), errors);
            Assert.Contains(errors, e => e.Contains("colour"));

            errors.Clear();
            string mods = DataFile("elite_modifiers.csv").Replace("map_affixes.csv fleet (fixed 25%)", "x").Replace(",fleet,x,", ",nosuch,x,");
            var table = EliteTable.Parse(DataFile("elite_ranks.csv"), mods, DataFile("elite_names.csv"), DataFile("elite_spawns.csv"), errors);
            table.Validate(MapAffixTable.Parse(DataFile("map_affixes.csv"), errors), errors);
            Assert.Contains(errors, e => e.Contains("nosuch"));

            errors.Clear();
            EliteTable.Parse(DataFile("elite_ranks.csv").Replace("champion,approved,3,", "champion,approved,2,"), DataFile("elite_modifiers.csv"),
                DataFile("elite_names.csv"), DataFile("elite_spawns.csv"), errors);
            Assert.Contains(errors, e => e.Contains("stars"));
        }

        [Fact]
        public void RoamingElitesUseKnownModifiers()
        {
            var table = Table();
            var rows = Csv.ReadRows(DataFile("roaming_elites.csv"));
            int column = rows[0].IndexOf("modifiers");
            Assert.True(column > 0);
            foreach (var row in rows.Skip(1).Where(r => r.Count > column))
            {
                var ids = row[column].Split(';');
                Assert.Equal(3, ids.Length);
                Assert.All(ids, id => Assert.NotNull(table.FindModifier(id)));
            }
        }

        [Fact]
        public void RankRollThresholds()
        {
            Assert.Equal("elite", EliteRules.RollRank(16, 4, 0.0399));
            Assert.Equal("champion", EliteRules.RollRank(16, 4, 0.04));
            Assert.Equal("champion", EliteRules.RollRank(16, 4, 0.1999));
            Assert.Equal("", EliteRules.RollRank(16, 4, 0.20));
            Assert.Equal("", EliteRules.RollRank(0, 0, 0.0));
        }

        [Fact]
        public void ModifierRollRespectsCountAndMap()
        {
            var table = Table();
            var champion = table.FindRank("champion");
            var elite = table.FindRank("elite");
            for (int seed = 0; seed < 300; seed++)
            {
                var one = EliteRules.RollModifiers(table, champion, new string[0], Rng(seed));
                Assert.Single(one);
                var rolls = EliteRules.RollModifiers(table, elite, new[] { "ironskin", "brutal" }, Rng(seed));
                Assert.InRange(rolls.Count, 2, 3);
                Assert.Equal(rolls.Count, rolls.Select(r => r.Id).Distinct().Count());
                Assert.DoesNotContain(rolls, r => r.Id == "stoneskin" || r.Id == "brutal" || r.Id == "ruthless");
                Assert.True(rolls.Count(r => r.Id == "jailer" || r.Id == "vortex") <= 1);
                foreach (var roll in rolls)
                {
                    var m = table.FindModifier(roll.Id);
                    Assert.InRange(roll.Value, m.Min, m.Max);
                }
            }
        }

        [Fact]
        public void GroupsAndBothSkinsOnlyAsRulesSay()
        {
            var table = Table();
            var roamer = table.FindRank("roaming_elite");
            bool bothSkins = false;
            for (int seed = 0; seed < 2000; seed++)
            {
                var rolls = EliteRules.RollModifiers(table, roamer, new string[0], Rng(seed));
                Assert.Equal(3, rolls.Count);
                Assert.True(rolls.Count(r => r.Id == "brutal" || r.Id == "ruthless") <= 1);
                Assert.True(rolls.Count(r => r.Id == "jailer" || r.Id == "vortex") <= 1);
                bothSkins |= rolls.Any(r => r.Id == "stoneskin") && rolls.Any(r => r.Id == "spellwarded");
            }
            Assert.True(bothSkins, "stoneskin and spellwarded may roll together (decision 32)");
        }

        [Fact]
        public void FewCandidatesGiveFewModifiers()
        {
            var table = Table();
            // Only two approved modifiers are left once everything else is dropped.
            foreach (var m in table.Modifiers.Where(m => m.Id != "fleet" && m.Id != "frenzied"))
            {
                m.Status = "draft";
            }
            var rolls = EliteRules.RollModifiers(table, table.FindRank("roaming_elite"), new string[0], Rng(1));
            Assert.Equal(2, rolls.Count);
        }

        [Fact]
        public void ValuesAreWholeOrTwoDecimals()
        {
            var table = Table();
            var jailer = table.FindModifier("jailer");
            for (int seed = 0; seed < 50; seed++)
            {
                foreach (var roll in EliteRules.RollModifiers(table, new EliteTable.Rank { ModifiersMin = 3, ModifiersMax = 3 }, new string[0], Rng(seed)))
                {
                    var m = table.FindModifier(roll.Id);
                    if (m.Min == Math.Floor(m.Min) && m.Max == Math.Floor(m.Max))
                    {
                        Assert.Equal(Math.Floor(roll.Value), roll.Value);
                    }
                }
            }
            var fixedRolls = EliteRules.FixedModifiers(table, new[] { "jailer" });
            Assert.Equal(1.75, fixedRolls[0].Value);
            Assert.Equal(1.75, jailer.Max);
        }

        [Fact]
        public void FixedModifiersClampAndReportUnknown()
        {
            var table = Table();
            var unknown = new List<string>();
            var rolls = EliteRules.FixedModifiers(table, new[] { "frenzied:500", "venomous:1", "nonsense", "fleet", "fleet:30" }, unknown);
            Assert.Equal(new[] { "frenzied", "venomous", "fleet" }, rolls.Select(r => r.Id).ToArray());
            Assert.Equal(100, rolls[0].Value);
            Assert.Equal(25, rolls[1].Value);
            Assert.Equal(new[] { "nonsense" }, unknown.ToArray());
        }

        [Fact]
        public void JoinAndParseRoundTrip()
        {
            var table = Table();
            var rolls = new List<EliteRoll>
            {
                new EliteRoll { Id = "frenzied", Value = 40 }, new EliteRoll { Id = "jailer", Value = 1.75 }, new EliteRoll { Id = "stoneskin", Value = 50 }
            };
            string joined = EliteRules.Join(rolls);
            Assert.Equal("frenzied:40;jailer:1.75;stoneskin:50", joined);
            var back = EliteRules.Parse(table, joined + ";bogus:3;frenzied:90");
            Assert.Equal(3, back.Count);
            Assert.Equal(1.75, back[1].Value);
            Assert.Equal(40, back[0].Value);
            Assert.Equal(100.0, EliteRules.Parse(table, "frenzied:900")[0].Value);
            Assert.Equal(25.0, EliteRules.Parse(table, "frenzied")[0].Value);
            Assert.Empty(EliteRules.Parse(table, ""));
            Assert.Equal("", EliteRules.Join(null));
        }

        [Fact]
        public void MapRollsLeaveOutBorrowedEffectsAndAggregate()
        {
            var table = Table();
            var rolls = EliteRules.FixedModifiers(table, new[] { "frenzied:50", "stoneskin", "jailer", "vortex", "plagued", "molten", "shielding", "vampiric", "brutal:100", "thorns:10" });
            var mapRolls = EliteRules.AsMapRolls(table, rolls);
            Assert.Equal(new[] { "frenzied", "stoneskin", "brutal", "thorns" }, mapRolls.Select(r => r.Affix.Id).ToArray());
            Assert.Equal(1.5, RipTierRules.AttackSpeedFactor(mapRolls), 6);
            Assert.Equal(2.0, RipTierRules.DamageFactor(mapRolls), 6);
            Assert.Equal(0.5, RipTierRules.PhysicalTaken(mapRolls), 6);
            // Added to a map's own affixes: Ironskin 95% and Stoneskin 50% multiply.
            var combined = new List<MapAffixRoll>(mapRolls);
            Assert.Equal(1.0, RipTierRules.ElementalTaken(combined), 6);
        }

        [Fact]
        public void SagaNameAndModifierLine()
        {
            var table = Table();
            Assert.Equal("Arngrim the Unbowed", EliteRules.SagaName(table, Seq(0.0, 0.0)));
            Assert.Equal("Thorgerd Corpse-Eater", EliteRules.SagaName(table, Seq(0.9999, 0.9999)));
            string line = EliteRules.ModifierLine(table, EliteRules.FixedModifiers(table, new[] { "fleet", "jailer", "vampiric" }));
            Assert.Equal("Fleet · Jailer · Vampiric", line);
            Assert.Equal("", EliteRules.ModifierLine(table, null));
        }

        [Fact]
        public void DamageIsHeldAtTheRanksFactor()
        {
            Assert.Equal(2.0, EliteRules.CappedLevelDamageFactor(4, 2.0));
            Assert.Equal(2.0, EliteRules.CappedLevelDamageFactor(5, 2.0));
            Assert.Equal(1.5, EliteRules.CappedLevelDamageFactor(2, 2.0));
            Assert.Equal(1.0, EliteRules.CappedLevelDamageFactor(1, 2.0));
            Assert.Equal(1.0, EliteRules.CappedLevelDamageFactor(0, 2.0));
            Assert.Equal(RipTierRules.LevelDamageFactor(3), EliteRules.CappedLevelDamageFactor(3, 2.0));
        }

        [Fact]
        public void TierHealthReadsTheRipTierRows()
        {
            var drops = Drops();
            Assert.Equal(1.0, EliteRules.TierHealth(drops, 0));
            Assert.Equal(1.25, EliteRules.TierHealth(drops, 1));
            Assert.Equal(2.5, EliteRules.TierHealth(drops, 6));
            Assert.Equal(1.0, EliteRules.TierHealth(drops, 7));
            Assert.Equal(1.0, EliteRules.TierHealth(null, 3));
            // Health reads the magic column: a split between the columns must be noticed here.
            for (int tier = 1; tier <= 6; tier++)
            {
                var row = drops.Modifiers["rip_tier_" + tier];
                Assert.Equal(row["magic"], row["rare"]);
                Assert.Equal(row["magic"], row["unique"]);
                Assert.Equal(row["magic"], row["orb"]);
            }
        }

        [Fact]
        public void LootRowsAndGuaranteedItem()
        {
            var table = Table();
            var drops = Drops();
            Assert.Equal("champion", EliteRules.LootSource("champion"));
            Assert.Equal("champion", EliteRules.LootSource("lone_champion"));
            Assert.Equal("elite", EliteRules.LootSource("elite"));
            Assert.Equal("elite", EliteRules.LootSource("roaming_elite"));
            Assert.Null(EliteRules.LootSource(""));
            Assert.Null(EliteRules.LootSource("boss"));
            Assert.Equal(3f, drops.Multiplier("unique", new[] { "champion" }));
            Assert.Equal(3f, drops.Multiplier("magic", new[] { "star_3" }));
            Assert.Equal(5f, drops.Multiplier("orb", new[] { "elite" }));
            Assert.Equal(2f, drops.Multiplier("unique", new[] { "elite" }));
            Assert.Equal(1f, drops.Multiplier("rare", new[] { "elite" }));

            var elite = table.FindRank("elite");
            Assert.Null(EliteRules.GuaranteedRarity(table.FindRank("champion"), 0.0));
            Assert.Equal("rare", EliteRules.GuaranteedRarity(elite, 0.0));
            Assert.Equal("rare", EliteRules.GuaranteedRarity(elite, 0.3333));
            Assert.Equal("magic", EliteRules.GuaranteedRarity(elite, 0.3334));
            Assert.Equal("rare", EliteRules.GuaranteedRarity(table.FindRank("roaming_elite"), 0.99));
        }

        [Fact]
        public void PackAndMinionCounts()
        {
            var table = Table();
            var champion = table.FindRank("champion");
            var elite = table.FindRank("elite");
            Assert.Equal(2, EliteRules.PackSize(champion, Seq(0.0)));
            Assert.Equal(3, EliteRules.PackSize(champion, Seq(0.5)));
            Assert.Equal(4, EliteRules.PackSize(champion, Seq(0.9999)));
            Assert.Equal(1, EliteRules.PackSize(elite, Seq(0.7)));
            Assert.Equal(2, EliteRules.MinionCount(elite, Seq(0.0)));
            Assert.Equal(4, EliteRules.MinionCount(elite, Seq(0.9999)));
            Assert.Equal(0, EliteRules.MinionCount(champion, Seq(0.5)));
            Assert.Equal(4, EliteRules.Level(champion));
            Assert.Equal(5, EliteRules.Level(elite));
        }

        // ---- Rip spawn entries ----

        private const int Meadows = 1, Swamp = 2, Mountain = 4, BlackForest = 8, Plains = 16, AshLands = 32, DeepNorth = 64, Mistlands = 512;
        private static readonly string[] BossKeys =
            { "defeated_eikthyr", "defeated_gdking", "defeated_bonemass", "defeated_dragon", "defeated_goblinking", "defeated_queen", "defeated_fader", "defeated_frozenking" };

        private static int BiomeFlags(string names)
        {
            int flags = 0;
            foreach (string raw in names.Split(','))
            {
                switch (raw.Trim())
                {
                    case "Meadows": flags |= 1; break;
                    case "Swamp": flags |= 2; break;
                    case "Mountain": flags |= 4; break;
                    case "BlackForest": flags |= 8; break;
                    case "Plains": flags |= 16; break;
                    case "AshLands": flags |= 32; break;
                    case "DeepNorth": flags |= 64; break;
                    case "Ocean": flags |= 256; break;
                    case "Mistlands": flags |= 512; break;
                    case "-1": flags |= -1; break;
                    default: throw new InvalidOperationException("Unknown biome " + raw);
                }
            }
            return flags;
        }

        private static List<SpawnInfo> Spawns()
        {
            string dir = Path.Combine(Repo(), "data", "game-dump-1.0.31");
            var creatures = new HashSet<string>();
            var creatureRows = Csv.ReadRows(File.ReadAllText(Path.Combine(dir, "creatures.csv")));
            foreach (var row in creatureRows.Skip(1).Where(r => r.Count > 0 && r[0].Length > 0))
            {
                creatures.Add(row[0]);
            }
            var rows = Csv.ReadRows(File.ReadAllText(Path.Combine(dir, "spawns.csv")));
            var header = rows[0];
            int Col(string name) => header.IndexOf(name);
            var list = new List<SpawnInfo>();
            foreach (var row in rows.Skip(1).Where(r => r.Count > Col("m_foldout")))
            {
                list.Add(new SpawnInfo
                {
                    Name = row[Col("m_name")],
                    Prefab = row[Col("m_prefab")],
                    Biome = BiomeFlags(row[Col("m_biome")]),
                    Enabled = row[Col("m_enabled")] == "True",
                    DevDisabled = row[Col("m_devDisabled")] == "True",
                    RequiredGlobalKey = row[Col("m_requiredGlobalKey")],
                    RequiredPersistentEvent = row[Col("m_requiredPersistentEvent")],
                    MaxSpawned = int.Parse(row[Col("m_maxSpawned")]),
                    IsCreature = creatures.Contains(row[Col("m_prefab")])
                });
            }
            return list;
        }

        private static List<SpawnInfo> Select(int biome, string bossKey)
        {
            var all = Spawns();
            var keys = RipSpawnRules.StageKeys(BossKeys, bossKey);
            return RipSpawnRules.SelectBiomeEntries(all, biome, keys).Select(i => all[i]).ToList();
        }

        [Fact]
        public void StageKeysRunUpToTheBiomesBoss()
        {
            Assert.Equal(new[] { "defeated_eikthyr", "defeated_gdking", "defeated_bonemass" }, RipSpawnRules.StageKeys(BossKeys, "defeated_bonemass").ToArray());
            Assert.Equal(new[] { "defeated_eikthyr" }, RipSpawnRules.StageKeys(BossKeys, "defeated_eikthyr").ToArray());
            Assert.Empty(RipSpawnRules.StageKeys(BossKeys, "jotun_killed"));
            Assert.Empty(RipSpawnRules.StageKeys(BossKeys, null));
            Assert.DoesNotContain("jotun_killed", RipSpawnRules.StageKeys(BossKeys, "defeated_frozenking"));
        }

        [Fact]
        public void SwampAtBonemassStage()
        {
            var prefabs = Select(Swamp, "defeated_bonemass").Select(s => s.Prefab).ToList();
            foreach (string wanted in new[] { "Draugr", "Draugr_Elite", "Skeleton_Swamps", "Skeleton", "Blob", "BlobElite", "Leech", "Wraith", "Abomination" })
            {
                Assert.Contains(wanted, prefabs);
            }
            foreach (string unwanted in new[] { "Seeker", "Charred_Melee", "Charred_Archer", "Surtling", "odin", "Fish6" })
            {
                Assert.DoesNotContain(unwanted, prefabs);
            }
            // The night Skeleton is the entry that needs Bonemass's key.
            Assert.Contains(Select(Swamp, "defeated_bonemass"), s => s.Prefab == "Skeleton" && s.RequiredGlobalKey == "defeated_bonemass");
            Assert.DoesNotContain("Skeleton", Select(Swamp, "defeated_gdking").Select(s => s.Prefab));
        }

        [Fact]
        public void LaterBossKeysOpenLaterEntries()
        {
            Assert.Contains("Seeker", Select(Swamp, "defeated_queen").Select(s => s.Prefab));
            Assert.DoesNotContain("Charred_Melee", Select(Swamp, "defeated_queen").Select(s => s.Prefab));
            Assert.Contains("Charred_Melee", Select(Swamp, "defeated_fader").Select(s => s.Prefab));
        }

        [Fact]
        public void MeadowsKeepsOneNeckAndTheStrongerOne()
        {
            var necks = Select(Meadows, "defeated_eikthyr").Where(s => s.Prefab == "Neck").ToList();
            Assert.Single(necks);
            Assert.Equal(8, necks[0].MaxSpawned);
            Assert.DoesNotContain("odin", Select(Meadows, "defeated_eikthyr").Select(s => s.Prefab));
            Assert.DoesNotContain("Fish1", Select(Meadows, "defeated_eikthyr").Select(s => s.Prefab));
            Assert.DoesNotContain("Seagull", Select(Meadows, "defeated_eikthyr").Select(s => s.Prefab));
        }

        [Fact]
        public void DeepNorthLeavesOutInvasionAndJotunKeys()
        {
            var entries = Select(DeepNorth, "defeated_frozenking");
            Assert.NotEmpty(entries);
            Assert.All(entries, s => Assert.Equal("", s.RequiredPersistentEvent));
            Assert.All(entries, s => Assert.NotEqual("jotun_killed", s.RequiredGlobalKey));
            Assert.DoesNotContain(entries, s => s.Prefab == "JotunWarrior" || s.Prefab == "JotunWitch");
            Assert.DoesNotContain("projectile_FimbulvinterMeteor", entries.Select(s => s.Prefab));
            Assert.Contains("Barka", entries.Select(s => s.Prefab));
        }

        [Fact]
        public void BlackForestAtTheElderStageHasTrolls()
        {
            var prefabs = Select(BlackForest, "defeated_gdking").Select(s => s.Prefab).ToList();
            Assert.Contains("Troll", prefabs);
            Assert.Contains("Greydwarf_Elite", prefabs);
            Assert.DoesNotContain("Fish5", prefabs);
            Assert.DoesNotContain("FireFlies", prefabs);
            // Greydwarf: several entries, one kept.
            Assert.Single(prefabs.Where(p => p == "Greydwarf").ToList());
        }

        [Fact]
        public void KeptEntriesComeInInputOrderAndMistlandsWork()
        {
            var all = Spawns();
            var kept = RipSpawnRules.SelectBiomeEntries(all, Mistlands, RipSpawnRules.StageKeys(BossKeys, "defeated_queen"));
            Assert.Equal(kept.OrderBy(i => i).ToList(), kept);
            Assert.Contains(kept, i => all[i].Prefab == "Seeker" && all[i].MaxSpawned == 6);
            Assert.DoesNotContain(kept, i => all[i].Prefab == "Seeker" && all[i].MaxSpawned == 2);
        }
    }
}
