using System;
using System.Collections.Generic;
using System.IO;
using Orlog.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Thunderstride's path (Krogon, 2026-12-05, docs/handoffs/claude-lucid-dijkstra-5b9f7u.md).</summary>
    public class OrlogThunderstrideTests
    {
        private const float Slope = StridePath.MaxSlopeDegrees;
        private const float StepAllow = 0.4f;
        private const float Swim = 1.4f;

        /// <summary>Flat open ground, one spot every 0.5 m, <paramref name="count" /> spots.</summary>
        private static StrideSample[] Flat(int count)
        {
            var s = new StrideSample[count];
            for (int i = 0; i < count; i++)
            {
                s[i] = new StrideSample { Distance = i * 0.5f, HasGround = true, GroundY = 10f };
            }
            return s;
        }

        private static StridePlan Plan(StrideSample[] s, int lengthIndex)
        {
            return StridePath.Plan(s, lengthIndex, Slope, StepAllow, Swim);
        }

        [Fact]
        public void OpenGroundRunsTheFullLength()
        {
            var plan = Plan(Flat(20), 16);
            Assert.Equal(16, plan.EndIndex);
            Assert.Equal(StrideStop.Length, plan.Stop);
            Assert.Equal(-1, plan.StopIndex);
            Assert.False(plan.MovedOffCreature);
        }

        [Fact]
        public void AWallStopsItAtTheLastSpotBefore()
        {
            var s = Flat(20);
            s[7].BlockedBefore = true;
            var plan = Plan(s, 16);
            Assert.Equal(6, plan.EndIndex);
            Assert.Equal(StrideStop.Wall, plan.Stop);
            Assert.Equal(7, plan.StopIndex);
        }

        [Fact]
        public void GentleSlopesAreFollowedSteepOnesStopIt()
        {
            // 0.3 m up per 0.5 m (31 degrees): followed.
            var s = Flat(20);
            for (int i = 0; i < s.Length; i++)
            {
                s[i].GroundY = 10f + 0.3f * i;
            }
            Assert.Equal(16, Plan(s, 16).EndIndex);

            // A 2 m rise between two spots: a hillside or a wall of earth.
            s = Flat(20);
            for (int i = 5; i < s.Length; i++)
            {
                s[i].GroundY = 12f;
            }
            var plan = Plan(s, 16);
            Assert.Equal(4, plan.EndIndex);
            Assert.Equal(StrideStop.Steep, plan.Stop);
        }

        [Fact]
        public void StairsWithinTheStepAllowanceAreFine()
        {
            var s = Flat(20);
            for (int i = 0; i < s.Length; i++)
            {
                // 0.6 m up every 2nd spot: 0.39 m slope reach + 0.4 m step allowance covers it.
                s[i].GroundY = 10f + (i / 2) * 0.6f;
            }
            Assert.Equal(16, Plan(s, 16).EndIndex);
        }

        [Fact]
        public void ACliffEdgeStopsIt()
        {
            var s = Flat(20);
            for (int i = 9; i < s.Length; i++)
            {
                s[i].GroundY = 4f;
            }
            var plan = Plan(s, 16);
            Assert.Equal(8, plan.EndIndex);
            Assert.Equal(StrideStop.Edge, plan.Stop);
        }

        [Fact]
        public void NoGroundStopsIt()
        {
            var s = Flat(20);
            s[3].HasGround = false;
            var plan = Plan(s, 16);
            Assert.Equal(2, plan.EndIndex);
            Assert.Equal(StrideStop.NoGround, plan.Stop);
        }

        [Fact]
        public void ShallowWaterIsWadedDeepWaterStopsIt()
        {
            var s = Flat(20);
            for (int i = 4; i < s.Length; i++)
            {
                s[i].WaterDepth = 0.8f;
            }
            Assert.Equal(16, Plan(s, 16).EndIndex);
            for (int i = 10; i < s.Length; i++)
            {
                s[i].WaterDepth = 2f;
            }
            var plan = Plan(s, 16);
            Assert.Equal(9, plan.EndIndex);
            Assert.Equal(StrideStop.Water, plan.Stop);
        }

        [Fact]
        public void CreaturesOnTheWayNeverStopIt()
        {
            var s = Flat(20);
            for (int i = 3; i <= 8; i++)
            {
                s[i].CreatureHere = true;
            }
            var plan = Plan(s, 16);
            Assert.Equal(16, plan.EndIndex);
            Assert.False(plan.MovedOffCreature);
        }

        [Fact]
        public void EndingInsideACreatureComesOutPastIt()
        {
            var s = Flat(22);
            for (int i = 14; i <= 18; i++)
            {
                s[i].CreatureHere = true;
            }
            var plan = Plan(s, 16);
            Assert.Equal(19, plan.EndIndex);
            Assert.True(plan.MovedOffCreature);
        }

        [Fact]
        public void EndingInsideACreatureWithNoRoomPastComesOutShortOfIt()
        {
            // The creature fills the extension too.
            var s = Flat(20);
            for (int i = 14; i < s.Length; i++)
            {
                s[i].CreatureHere = true;
            }
            var plan = Plan(s, 16);
            Assert.Equal(13, plan.EndIndex);
            Assert.True(plan.MovedOffCreature);

            // A wall right behind the creature: short of it, too.
            s = Flat(22);
            for (int i = 14; i <= 16; i++)
            {
                s[i].CreatureHere = true;
            }
            s[17].BlockedBefore = true;
            plan = Plan(s, 16);
            Assert.Equal(13, plan.EndIndex);
        }

        [Fact]
        public void AWallBeforeTheLengthMeansNoComingOutPastACreature()
        {
            // Stopped by a wall at spot 10 with a creature pinned against it: back off, never through the wall.
            var s = Flat(22);
            s[10].BlockedBefore = true;
            s[8].CreatureHere = true;
            s[9].CreatureHere = true;
            var plan = Plan(s, 16);
            Assert.Equal(7, plan.EndIndex);
            Assert.Equal(StrideStop.Wall, plan.Stop);
        }

        [Fact]
        public void ObstaclesInTheExtensionDontCountAsAStop()
        {
            var s = Flat(22);
            s[18].BlockedBefore = true;
            var plan = Plan(s, 16);
            Assert.Equal(16, plan.EndIndex);
            Assert.Equal(StrideStop.Length, plan.Stop);
        }

        private static SkillValueTable Values()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "Orlog", "Data", "amazon_skill_values.csv")))
            {
                dir = Path.GetDirectoryName(dir);
            }
            Assert.NotNull(dir);
            var errors = new List<string>();
            var t = SkillValueTable.Parse(File.ReadAllText(Path.Combine(dir, "Orlog", "Data", "amazon_skill_values.csv")), "amazon_skill_values.csv", errors);
            Assert.True(errors.Count == 0, string.Join("\n", errors));
            return t;
        }

        [Fact]
        public void ThunderstrideHasKrogonsNumbers()
        {
            var v = Values();
            // Decision 7: "9 eitr + 1 per level", "10 sec cooldown"; a thrust's stamina.
            Assert.Equal(9f, v.Get("Thunderstride", "mana_cost", 1));
            Assert.Equal(28f, v.Get("Thunderstride", "mana_cost", 20));
            Assert.Equal(10f, v.Get("Thunderstride", "cooldown_s", 5));
            Assert.Equal(100f, v.Get("Thunderstride", "stamina_pct", 5));
            // Decision 6: Odin's Dance's 110% -> 225% of a thrust.
            Assert.Equal(110f, v.Get("Thunderstride", "weapon_damage_pct", 1));
            Assert.Equal(225f, v.Get("Thunderstride", "weapon_damage_pct", 20));
            // Decision 3: the length grows with level; doubled after the play-test (decision 12): 12 m -> 24 m.
            // Wind Lance's 0.75 m either side.
            Assert.Equal(12f, v.Get("Thunderstride", "length_m", 1));
            Assert.Equal(24f, v.Get("Thunderstride", "length_m", 20));
            Assert.Equal(0.75f, v.Get("Thunderstride", "width_m", 20));
            Assert.Equal(32f, v.Get("Thunderstride", "speed_mps", 1));
            Assert.NotNull(ActiveSkillRules.Describe("Thunderstride", v, 1, 1f, 0f));
        }

        [Fact]
        public void TheSkillIsKnownByItsId()
        {
            Assert.True(ActiveSkillRules.IsThunderstride("Thunderstride"));
            Assert.False(ActiveSkillRules.Thrusts("Thunderstride"));
            Assert.False(ActiveSkillRules.Throws("Thunderstride"));
            Assert.False(ActiveSkillRules.IsThunderstride("LightningStrike"));
        }

        [Fact]
        public void BlockedRightAwayMeansNoDash()
        {
            var s = Flat(20);
            s[1].BlockedBefore = true;
            Assert.Equal(0, Plan(s, 16).EndIndex);
            Assert.Equal(0, Plan(new StrideSample[1], 0).EndIndex);
            Assert.Equal(0, Plan(null, 5).EndIndex);
        }
    }
}
