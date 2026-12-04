using Orlog.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Odin's Dance and God's Rebuke (Krogon, 2026-12-04, docs/handoffs/claude-adoring-darwin-0nriyi.md).</summary>
    public class OrlogDanceRebukeTests
    {
        [Fact]
        public void OdinsDanceRidesTheThrustAndGodsRebukeDoesNot()
        {
            Assert.True(ActiveSkillRules.Thrusts("OdinsDance"));
            Assert.True(ActiveSkillRules.IsOdinsDance("OdinsDance"));
            Assert.False(ActiveSkillRules.IsImpale("OdinsDance"));
            Assert.False(ActiveSkillRules.Thrusts("GodsRebuke"));
            Assert.True(ActiveSkillRules.IsGodsRebuke("GodsRebuke"));
            // The full circle: the game's sweep skips its "in front" test from 180 degrees up.
            Assert.True(ActiveSkillRules.OdinsDanceAngle >= 180f);
        }

        [Fact]
        public void TheBashWindsUpShovesAndComesBack()
        {
            const float w = 0.3f;
            Assert.Equal(0f, ActiveSkillRules.BashPose(0f, w));
            Assert.Equal(0f, ActiveSkillRules.BashPose(1f, w));
            // Wind-up: pulled back to -0.5 at its end.
            Assert.True(ActiveSkillRules.BashPose(0.15f, w) < 0f);
            Assert.Equal(-0.5f, ActiveSkillRules.BashPose(w, w), 3);
            // The shove peaks at 1 a quarter later, then eases back to the block pose.
            Assert.Equal(1f, ActiveSkillRules.BashPose(w + 0.25f, w), 3);
            Assert.True(ActiveSkillRules.BashPose(0.8f, w) > 0f && ActiveSkillRules.BashPose(0.8f, w) < 1f);
            Assert.True(ActiveSkillRules.BashPose(0.99f, w) < 0.05f);
            for (float t = 0f; t <= 1f; t += 0.01f)
            {
                float a = ActiveSkillRules.BashPose(t, w);
                Assert.InRange(a, -0.5f, 1f);
            }
        }
    }
}
