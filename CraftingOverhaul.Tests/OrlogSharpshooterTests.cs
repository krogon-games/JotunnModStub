using System.Collections.Generic;
using System.IO;
using Orlog.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Sharpshooter (Krogon, 2026-12-06, docs/handoffs/claude-great-newton-ikhpot.md, decision 16).</summary>
    public class OrlogSharpshooterTests
    {
        [Fact]
        public void TheBonusBuildsEverySecondUpToTheCap()
        {
            var s = new SharpshooterState();
            s.Tick(0, 1f, 4f, 100f);
            Assert.Equal(4f, s.Bonus, 3);
            for (int i = 0; i < 40; i++)
            {
                s.Tick(i + 1, 1f, 4f, 100f);
            }
            Assert.Equal(100f, s.Bonus, 3); // 25 s at 4% a second, then held
        }

        [Fact]
        public void TheFirstCritStartsTheGraceWindowAndLaterCritsDontExtendIt()
        {
            var s = new SharpshooterState();
            s.Tick(0, 10f, 4f, 100f); // 40%
            s.OnCrit(10.0, 1.5f);
            Assert.True(s.InGrace);
            s.Tick(10.5, 0.5f, 4f, 100f);
            Assert.Equal(40f, s.Bonus, 3); // full bonus in the window, no build-up
            s.OnCrit(11.0, 1.5f); // a second crit: still ends at 11.5
            s.Tick(11.4, 0.4f, 4f, 100f);
            Assert.Equal(40f, s.Bonus, 3);
            s.Tick(11.5, 0.1f, 4f, 100f);
            Assert.False(s.InGrace);
            Assert.Equal(0f, s.Bonus, 3);
            s.Tick(12.5, 1f, 4f, 100f);
            Assert.Equal(4f, s.Bonus, 3); // builds again
        }

        [Fact]
        public void ResetAndTheTotalCap()
        {
            var s = new SharpshooterState();
            s.Tick(0, 5f, 10f, 100f);
            s.OnCrit(5, 1f);
            s.Reset();
            Assert.Equal(0f, s.Bonus);
            Assert.False(s.InGrace);
            Assert.Equal(100f, SharpshooterState.Total(68f, 50f), 3);
            Assert.Equal(36f, SharpshooterState.Total(0f, 36f), 3);
            Assert.Equal(16f, SharpshooterState.Total(16f, 0f), 3);
        }

        [Fact]
        public void TheTableHoldsKrogonsNumbers()
        {
            string dir = System.AppContext.BaseDirectory;
            while (dir != null && !File.Exists(Path.Combine(dir, "Orlog", "Data", "amazon_skill_values.csv")))
            {
                dir = Path.GetDirectoryName(dir);
            }
            Assert.NotNull(dir);
            var errors = new List<string>();
            var v = SkillValueTable.Parse(File.ReadAllText(Path.Combine(dir, "Orlog", "Data", "amazon_skill_values.csv")), "amazon_skill_values.csv", errors);
            Assert.Empty(errors);
            // His table: +4 / +6 / +8.5 / +11 / +14% a second and 1.0 / 1.2 / 1.5 / 1.8 / 2.0 s at levels 1 / 5 / 10 / 15 / 20.
            float[] gain = { 4f, 6f, 8.5f, 11f, 14f };
            float[] grace = { 1f, 1.2f, 1.5f, 1.8f, 2f };
            int[] levels = { 1, 5, 10, 15, 20 };
            for (int i = 0; i < levels.Length; i++)
            {
                Assert.Equal(gain[i], v.Get("Sharpshooter", "crit_per_s", levels[i]), 3);
                Assert.Equal(grace[i], v.Get("Sharpshooter", "grace_s", levels[i]), 3);
            }
            Assert.Equal(100f, v.Get("Sharpshooter", "max_bonus_pct", 10), 3);
            // Even steps between them.
            Assert.Equal(5f, v.Get("Sharpshooter", "crit_per_s", 3), 3);
        }
    }
}
