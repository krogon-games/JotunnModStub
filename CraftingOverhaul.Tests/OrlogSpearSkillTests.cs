using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Orlog.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Jab, Impale and Rán's Hook (C6, Krogon 2026-11-28, docs/handoffs/claude-friendly-feynman-wfriwf.md).</summary>
    public class OrlogSpearSkillTests
    {
        private static string Data(string file)
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "Orlog", "Data", file)))
            {
                dir = Path.GetDirectoryName(dir);
            }
            Assert.NotNull(dir);
            return File.ReadAllText(Path.Combine(dir, "Orlog", "Data", file));
        }

        private static SkillValueTable Values()
        {
            var errors = new List<string>();
            var t = SkillValueTable.Parse(Data("amazon_skill_values.csv"), "amazon_skill_values.csv", errors);
            Assert.True(errors.Count == 0, string.Join("\n", errors));
            return t;
        }

        [Fact]
        public void JabHasKrogonsNumbers()
        {
            var v = Values();
            // Decision 4: D2's -15% -> +42%, as 85% -> 142% of the thrust.
            Assert.Equal(85f, v.Get("Jab", "weapon_damage_pct", 1));
            Assert.Equal(142f, v.Get("Jab", "weapon_damage_pct", 20));
            // Decision 5: half of D2's 2 + 0.25 a level, per thrust.
            Assert.Equal(1f, v.Get("Jab", "mana_cost", 1));
            Assert.Equal(3.375f, v.Get("Jab", "mana_cost", 20), 3);
            // Decisions 3 and 6.
            Assert.Equal(250f, v.Get("Jab", "speed_pct", 7));
            Assert.Equal(50f, v.Get("Jab", "stamina_pct", 7));
            Assert.False(v.Has("Jab", "attack_rating_pct"));
            Assert.False(v.Has("Jab", "damage_pct"));
        }

        [Fact]
        public void ImpaleHasKrogonsNumbers()
        {
            var v = Values();
            // Decision 9: half of D2's 400% -> 875%.
            Assert.Equal(200f, v.Get("Impale", "weapon_damage_pct", 1));
            Assert.Equal(437.5f, v.Get("Impale", "weapon_damage_pct", 20));
            // Decisions 10-12 and 14.
            Assert.Equal(11f, v.Get("Impale", "slow_pct", 1));
            Assert.Equal(63f, v.Get("Impale", "slow_pct", 20));
            Assert.Equal(12f, v.Get("Impale", "slow_duration_s", 20));
            Assert.Equal(46f, v.Get("Impale", "durability_loss_chance", 1));
            Assert.Equal(25f, v.Get("Impale", "durability_loss_chance", 20));
            Assert.Equal(60f, v.Get("Impale", "speed_pct", 1));
            Assert.Equal(200f, v.Get("Impale", "stamina_pct", 1));
            Assert.Equal(3f, v.Get("Impale", "mana_cost", 20));
            Assert.False(v.Has("Impale", "damage_pct"));
        }

        [Fact]
        public void RansHookHasKrogonsNumbersAndReplacesPoisonJavelin()
        {
            var v = Values();
            Assert.Equal(75f, v.Get("RansHook", "weapon_damage_pct", 1));
            Assert.Equal(200f, v.Get("RansHook", "weapon_damage_pct", 20));
            Assert.Equal(15f, v.Get("RansHook", "reach_m", 1));
            Assert.Equal(50f, v.Get("RansHook", "reach_m", 20));
            Assert.Equal(9f, v.Get("RansHook", "mana_cost", 1));
            Assert.Equal(13.75f, v.Get("RansHook", "mana_cost", 20));
            Assert.Equal(2f, v.Get("RansHook", "stop_m", 5));
            // Doubled after Krogon's play-test (2026-11-30, hook-3).
            Assert.Equal(1.2f, v.Get("RansHook", "stun_s", 5), 3);
            Assert.Equal(20f, v.Get("RansHook", "pull_mps", 5));
            Assert.DoesNotContain("PoisonJavelin", v.SkillIds);

            var errors = new List<string>();
            var tree = SkillTable.Parse(Data("amazon_skills.csv"), "amazon_skills.csv", errors);
            Assert.Empty(errors);
            Assert.Null(tree.Find("PoisonJavelin"));
            var hook = tree.Find("RansHook");
            Assert.NotNull(hook);
            Assert.Equal("Rán's Hook", hook.Name);
            Assert.Equal("spear", hook.Needs);
            Assert.True(hook.Built);
        }

        [Fact]
        public void ThrustSkills()
        {
            Assert.True(ActiveSkillRules.Thrusts("Jab"));
            Assert.True(ActiveSkillRules.Thrusts("impale"));
            Assert.False(ActiveSkillRules.Thrusts("RansHook"));
            Assert.False(ActiveSkillRules.Thrusts(null));
            Assert.True(ActiveSkillRules.IsImpale("Impale"));
            Assert.False(ActiveSkillRules.IsImpale("Jab"));
            Assert.False(ActiveSkillRules.Throws("Jab"));
            Assert.False(ActiveSkillRules.Charges("Impale"));
        }

        [Fact]
        public void ThrustSpeedIsAppliedOnceOnTopOfWhatItFinds()
        {
            // A fresh base (the game's resting 1): times the factor.
            Assert.Equal(2.5f, ActiveSkillRules.ThrustAnimSpeed(1f, -1f, 1f, 2.5f), 4);
            // Swift already made it 1.3: 2.5 x 1.3 (decision 8).
            Assert.Equal(3.25f, ActiveSkillRules.ThrustAnimSpeed(1.3f, -1f, 1f, 2.5f), 4);
            // Already set for the same factor: unchanged (no compounding each frame).
            Assert.Equal(3.25f, ActiveSkillRules.ThrustAnimSpeed(3.25f, 3.25f, 2.5f, 2.5f), 4);
            // Jab straight into Impale: Jab's factor comes off first.
            Assert.Equal(0.78f, ActiveSkillRules.ThrustAnimSpeed(3.25f, 3.25f, 2.5f, 0.6f), 4);
            // The thrust is over: back to the base.
            Assert.Equal(1.3f, ActiveSkillRules.ThrustAnimSpeed(3.25f, 3.25f, 2.5f, 1f), 4);
            // A clip event set a new speed: that is the new base.
            Assert.Equal(1.2f, ActiveSkillRules.ThrustAnimSpeed(2f, 3.25f, 2.5f, 0.6f), 4);
        }

        [Fact]
        public void ImpaleWearAndSlow()
        {
            Assert.True(ActiveSkillRules.ImpaleWearsTwice(0.45f, 46f));
            Assert.False(ActiveSkillRules.ImpaleWearsTwice(0.46f, 46f));
            Assert.False(ActiveSkillRules.ImpaleWearsTwice(0f, 0f));
            Assert.Equal(0.89f, ActiveSkillRules.SlowFactor(11f), 4);
            Assert.Equal(0.37f, ActiveSkillRules.SlowFactor(63f), 4);
            Assert.Equal(0.1f, ActiveSkillRules.SlowFactor(150f), 4);
            Assert.Equal(1f, ActiveSkillRules.SlowFactor(-5f), 4);
        }

        [Fact]
        public void HookPullRules()
        {
            Assert.True(ActiveSkillRules.HookInReach(15f, 15f));
            Assert.False(ActiveSkillRules.HookInReach(15.1f, 15f));
            Assert.False(ActiveSkillRules.HookInReach(1f, 0f));
            // 2 m between the bodies' edges: a troll (radius 1.2) and a player (0.5).
            Assert.Equal(3.7f, ActiveSkillRules.HookStopDistance(2f, 0.5f, 1.2f), 4);
            Assert.Equal(1.75f, ActiveSkillRules.HookMaxSeconds(15f, 20f), 4);
            Assert.Equal(1f, ActiveSkillRules.HookMaxSeconds(15f, 0f), 4);
            // At 20 m/s a quarter second should close 5 m; under 1 m is stuck.
            Assert.True(ActiveSkillRules.HookStuck(0.5f, 0.25f, 20f));
            Assert.False(ActiveSkillRules.HookStuck(4f, 0.25f, 20f));
            Assert.False(ActiveSkillRules.HookStuck(0f, 0f, 20f));
        }

        [Fact]
        public void SpearSkillTooltips()
        {
            var v = Values();
            string jab = ActiveSkillRules.Describe("Jab", v, 1, 1f, 25f);
            Assert.Contains("2.5× the spear's speed", jab);
            Assert.Contains("85%", jab);
            Assert.Contains("1 eitr", jab);
            Assert.Contains("50% of the thrust's stamina", jab);
            string impale = ActiveSkillRules.Describe("Impale", v, 20, 1f, 25f);
            Assert.Contains("437.5% of the thrust's damage", impale);
            Assert.Contains("slowed by 63% for 12 s", impale);
            Assert.Contains("0.6× speed", impale);
            Assert.Contains("25% chance", impale);
            string hook = ActiveSkillRules.Describe("RansHook", v, 1, 1f, 25f);
            Assert.Contains("75% of the throw's damage", hook);
            Assert.Contains("within 15 m", hook);
            Assert.Contains("2 m in front of you", hook);
            Assert.Contains("1.2 s", hook);
            Assert.Contains("a boss pulls you to it", hook);
            Assert.Contains("50 m", ActiveSkillRules.Describe("RansHook", v, 20, 1f, 25f));
        }
    
        [Fact]
        public void HeldJabLoopsTheStretchAroundFullReach()
        {
            // Krogon's play-test, 2026-11-30: poke back and forth around full reach instead of replaying the whole thrust.
            // His log, 2026-12-04: the spear's hit comes at 0.87 of its clip, and the thrust ends soon after.
            Assert.Equal(-1f, ActiveSkillRules.JabLoopRewind(0.80f, 0.87f));
            Assert.Equal(-1f, ActiveSkillRules.JabLoopRewind(0.88f, 0.87f));
            Assert.Equal(0.71f, ActiveSkillRules.JabLoopRewind(0.89f, 0.87f), 3);
            Assert.Equal(0.71f, ActiveSkillRules.JabLoopRewind(0.95f, 0.87f), 3);
            Assert.Equal(0.71f, ActiveSkillRules.JabLoopStart(0.87f), 3);
            // A hit near the clip's start never jumps before it; no hit seen yet: no loop.
            Assert.Equal(0.001f, ActiveSkillRules.JabLoopRewind(0.2f, 0.05f), 3);
            Assert.Equal(-1f, ActiveSkillRules.JabLoopRewind(0.9f, 0f));
            // Krogon's pace, picked in game (2026-12-04): 0.6 of one poke per 2.5x thrust.
            Assert.Equal(0.6f, ActiveSkillRules.JabLoopPace, 3);
            Assert.Equal(0.108f, ActiveSkillRules.JabLoopSpeedScale, 3);
        }
    
        [Fact]
        public void TheHitPauseNeverCompoundsTheThrustSpeed()
        {
            // Krogon, 2026-12-04: held Jab's pokes sped up, then slowed down more and more. Simulate a clip with many hits:
            // each hit pauses the animator (0.0001), then the game puts back the speed it saved before the pause.
            float factor = 2.5f, lastSet = -1f, lastFactor = 1f, speed = 1f;
            speed = ActiveSkillRules.ThrustAnimSpeed(speed, lastSet, lastFactor, factor);
            lastSet = speed;
            lastFactor = factor;
            for (int hit = 0; hit < 15; hit++)
            {
                float saved = speed;
                speed = 0.0001f;
                Assert.True(ActiveSkillRules.IsHitPause(speed)); // the patch leaves the pause alone, remembering nothing
                speed = saved;                                    // the game restores it
                speed = ActiveSkillRules.ThrustAnimSpeed(speed, lastSet, lastFactor, factor);
                lastSet = speed;
            }
            Assert.Equal(2.5f, speed, 3);
            // The loop's own factor change (2.5 -> 0.45) applies once, not per poke.
            float loop = factor * ActiveSkillRules.JabLoopSpeedScale;
            speed = ActiveSkillRules.ThrustAnimSpeed(speed, lastSet, lastFactor, loop);
            lastSet = speed;
            lastFactor = loop;
            for (int hit = 0; hit < 15; hit++)
            {
                float saved = speed;
                speed = saved;
                speed = ActiveSkillRules.ThrustAnimSpeed(speed, lastSet, lastFactor, loop);
                lastSet = speed;
            }
            Assert.Equal(2.5f * ActiveSkillRules.JabLoopSpeedScale, speed, 3);
            Assert.False(ActiveSkillRules.IsHitPause(speed));
        }
    }
}
