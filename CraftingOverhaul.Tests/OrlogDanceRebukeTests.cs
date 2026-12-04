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

        /// <summary>A clip whose hips turn 720 degrees evenly over its time: the loop starts one turn behind "now".</summary>
        [Fact]
        public void TheSpinLoopsOneWholeTurnAroundTheHit()
        {
            int n = 101;
            var times = new float[n];
            var yaws = new float[n];
            for (int i = 0; i < n; i++)
            {
                times[i] = i / 100f;
                yaws[i] = 720f * times[i];
            }
            // Hit at 0.5; at 0.8 the hips stand at 576 degrees: a turn behind is 216 degrees, at 0.3.
            float from = ActiveSkillRules.SpinLoopStart(times, yaws, 81, 0.5f, 0.8f, 576f, 0.02f);
            Assert.Equal(0.3f, from, 3);
            // Not yet past the hit (plus the margin): no loop.
            Assert.Equal(-1f, ActiveSkillRules.SpinLoopStart(times, yaws, 51, 0.5f, 0.51f, 367.2f, 0.02f));
            // Just past the hit: a turn behind 396 degrees is 36, near the clip's start.
            Assert.Equal(0.05f, ActiveSkillRules.SpinLoopStart(times, yaws, 56, 0.5f, 0.55f, 396f, 0.02f), 3);
            // A clip that turns less than a whole circle before "now": nothing to loop to.
            Assert.Equal(-1f, ActiveSkillRules.SpinLoopStart(times, yaws, 56, 0.5f, 0.55f, 300f, 0.02f));
            // A spin the other way (negative yaw) works the same.
            for (int i = 0; i < n; i++)
            {
                yaws[i] = -yaws[i];
            }
            Assert.Equal(0.3f, ActiveSkillRules.SpinLoopStart(times, yaws, 81, 0.5f, 0.8f, -576f, 0.02f), 3);
            // Never a moment after the hit.
            Assert.Equal(-1f, ActiveSkillRules.SpinLoopStart(times, yaws, 81, 0.1f, 0.8f, -576f, 0.02f));
        }
    }
}
