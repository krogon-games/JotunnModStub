using System;
using System.Collections.Generic;
using System.IO;
using Orlog.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Lightning Bolt's sky strike, Lightning Fury and Pierce (C6, Krogon 2026-11-29, docs/handoffs/claude-trusting-tesla-f8nozb.md).</summary>
    public class OrlogLightningSkillTests
    {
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
        public void SkyStrikeHasKrogonsNumbers()
        {
            var v = Values();
            // Decisions 3, 4, 7 and 8.
            Assert.Equal(4f, v.Get("LightningBolt", "strike_radius_m", 1));
            Assert.Equal(25f, v.Get("LightningBolt", "strike_damage_pct", 1));
            Assert.Equal(100f, v.Get("LightningBolt", "strike_damage_pct", 20));
            Assert.Equal(0.5f, v.Get("LightningBolt", "strike_delay_s", 10));
            Assert.Equal(15f, v.Get("LightningBolt", "shake_m", 10));
            // Decision 6: the eitr stays D2's.
            Assert.Equal(6f, v.Get("LightningBolt", "mana_cost", 1));
            Assert.Equal(10.75f, v.Get("LightningBolt", "mana_cost", 20));
        }

        [Fact]
        public void LightningFuryHasTheDesignsNumbers()
        {
            var v = Values();
            // Krogon's design: rank + 1 bolts (2, 6, 11, 21 at ranks 1, 5, 10, 20), D2R's 10 + 0.5 eitr, 25% -> 60% a bolt.
            Assert.Equal(2f, v.Get("LightningFury", "bolts", 1));
            Assert.Equal(6f, v.Get("LightningFury", "bolts", 5));
            Assert.Equal(11f, v.Get("LightningFury", "bolts", 10));
            Assert.Equal(21f, v.Get("LightningFury", "bolts", 20));
            Assert.Equal(10f, v.Get("LightningFury", "mana_cost", 1));
            Assert.Equal(19.5f, v.Get("LightningFury", "mana_cost", 20));
            Assert.Equal(25f, v.Get("LightningFury", "bolt_damage_pct", 1));
            Assert.Equal(60f, v.Get("LightningFury", "bolt_damage_pct", 20));
            Assert.Equal(100f, v.Get("LightningFury", "weapon_damage_pct", 20));
            Assert.Equal(9f, v.Get("LightningFury", "burst_radius_m", 1));
            Assert.Equal(9f, v.Get("LightningFury", "bolt_range_m", 1));
            // Decisions 16-17.
            Assert.Equal(200f, v.Get("LightningFury", "speed_pct", 1));
            Assert.Equal(50f, v.Get("LightningFury", "range_m", 1));
            Assert.False(v.Has("LightningFury", "lightning_damage_max"));
        }

        [Fact]
        public void TheChargeGlowRisesToTheStrike()
        {
            Assert.Equal(0f, ActiveSkillRules.StrikeCharge(0f, 0.5f));
            Assert.Equal(0.25f, ActiveSkillRules.StrikeCharge(0.25f, 0.5f), 3);
            Assert.Equal(1f, ActiveSkillRules.StrikeCharge(0.5f, 0.5f));
            Assert.Equal(1f, ActiveSkillRules.StrikeCharge(2f, 0.5f));
            Assert.Equal(1f, ActiveSkillRules.StrikeCharge(0f, 0f));
        }

        [Fact]
        public void PlainHitsPierceAndStoppingShotsDont()
        {
            // Decision 13.
            foreach (var id in new[] { "MultipleShot", "Strafe", "Snipe", "ForkedLightning", "GungnirsThrow", "LightningFury" })
            {
                Assert.True(ActiveSkillRules.CanPierce(id, true), id);
            }
            foreach (var id in new[] { "FreezingArrow", "ImmolationArrow", "VenomStrike", "ShackleShot", "PlagueJavelin", "LightningBolt", "RansHook", "WindLance" })
            {
                Assert.False(ActiveSkillRules.CanPierce(id, true), id);
            }
            // A plain bow shot pierces; a plain spear throw (the game's own, middle mouse) doesn't.
            Assert.True(ActiveSkillRules.CanPierce(null, true));
            Assert.False(ActiveSkillRules.CanPierce(null, false));
        }

        [Fact]
        public void TheBurstPicksTheClosestEnemiesUpToItsBolts()
        {
            var distances = new List<float> { 8f, 2f, 10f, 0f, 5f };
            // Rank 1: two bolts, the closest two within 9 m (the struck creature, at 0 m, can take one).
            Assert.Equal(new List<int> { 3, 1 }, ActiveSkillRules.FuryTargets(distances, 9f, 2));
            // Enough bolts: everyone within 9 m, never the one at 10 m.
            Assert.Equal(new List<int> { 3, 1, 4, 0 }, ActiveSkillRules.FuryTargets(distances, 9f, 21));
            // A lone target gets one bolt; a pack gets more (the design's "a crowded pack should visibly produce more bolts").
            Assert.Single(ActiveSkillRules.FuryTargets(new List<float> { 0f }, 9f, 21));
        }

        [Fact]
        public void ABoltSkipsTheImpactCreatureUnlessItIsTheTarget()
        {
            Assert.False(ActiveSkillRules.FuryBoltMayHit(true, false, false));
            Assert.True(ActiveSkillRules.FuryBoltMayHit(true, true, false));
            Assert.True(ActiveSkillRules.FuryBoltMayHit(false, false, false));
            Assert.False(ActiveSkillRules.FuryBoltMayHit(false, true, true));
        }

        [Fact]
        public void TooltipsShowTheNewNumbers()
        {
            var v = Values();
            string bolt = ActiveSkillRules.Describe("LightningBolt", v, 1, 1f, 25f);
            Assert.Contains("a bolt from the sky strikes it 0.5 s later", bolt);
            Assert.Contains("within 4 m", bolt);
            string fury = ActiveSkillRules.Describe("LightningFury", v, 20, 1f, 25f);
            Assert.Contains("up to 21 enemies within 9 m", fury);
            Assert.Contains("50 m", fury);
            Assert.True(ActiveSkillRules.Throws("LightningFury"));
        }
    }
}
