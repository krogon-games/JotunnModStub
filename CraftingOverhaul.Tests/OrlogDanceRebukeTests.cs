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

        /// <summary>
        ///     A clip like the atgeir's spin: a slow wind-up (0 to 0.2, 30 degrees), a fast spin (0.2 to 0.6, 540 degrees),
        ///     a slow settle (0.6 to 1, 20 degrees). The loop is the quickest whole turn that holds the hit, inside the fast spin.
        /// </summary>
        [Fact]
        public void TheSpinLoopsItsQuickestWholeTurnHoldingTheHit()
        {
            int n = 101;
            var times = new float[n];
            var yaws = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / 100f;
                times[i] = t;
                yaws[i] = t < 0.2f ? 150f * t : t < 0.6f ? 30f + 1350f * (t - 0.2f) : 570f + 50f * (t - 0.6f);
            }
            Assert.True(ActiveSkillRules.SpinLoop(times, yaws, n, 0.4f, out float from, out float to));
            // A whole turn at 1350 degrees per unit takes 0.2667; it must hold the hit at 0.4 and sit inside the fast spin.
            Assert.InRange(to - from, 0.26f, 0.28f);
            Assert.True(from <= 0.4f && to >= 0.4f);
            Assert.True(from >= 0.2f - 1e-3f && to <= 0.6f + 1e-3f);
            // The hip turn over the loop is one whole turn.
            Assert.InRange(Yaw(times, yaws, to) - Yaw(times, yaws, from), 355f, 365f);

            // Not yet a whole turn recorded (only up to 0.4): nothing.
            Assert.False(ActiveSkillRules.SpinLoop(times, yaws, 41, 0.3f, out _, out _));
            // A hit before any whole turn could start (in the wind-up at 0.05, with only 30 degrees turned by 0.2): the
            // loop must hold it, so it starts at or before 0.05.
            Assert.True(ActiveSkillRules.SpinLoop(times, yaws, n, 0.05f, out from, out to));
            Assert.True(from <= 0.05f && to >= 0.05f);
            // No hit noted: nothing.
            Assert.False(ActiveSkillRules.SpinLoop(times, yaws, n, -1f, out _, out _));

            // A spin the other way works the same.
            for (int i = 0; i < n; i++)
            {
                yaws[i] = -yaws[i];
            }
            Assert.True(ActiveSkillRules.SpinLoop(times, yaws, n, 0.4f, out from, out to));
            Assert.InRange(to - from, 0.26f, 0.28f);
        }

        [Fact]
        public void TheLoopCarriesOnByWhatTheClipOverran()
        {
            Assert.Equal(0.3f, ActiveSkillRules.LoopOn(0.3f, 0.6f, 0.6f), 4);
            Assert.Equal(0.32f, ActiveSkillRules.LoopOn(0.3f, 0.6f, 0.62f), 4);
            // Overran by more than a loop: wraps.
            Assert.Equal(0.35f, ActiveSkillRules.LoopOn(0.3f, 0.6f, 0.95f), 4);
            // Before the end, or an empty loop: the start.
            Assert.Equal(0.3f, ActiveSkillRules.LoopOn(0.3f, 0.6f, 0.5f), 4);
            Assert.Equal(0.3f, ActiveSkillRules.LoopOn(0.3f, 0.3f, 0.5f), 4);
        }

        [Fact]
        public void TheSpinLoopsOnceItsTurnSlowsPastTheHit()
        {
            // Before the hit: never.
            Assert.False(ActiveSkillRules.SpinLoopReady(0.3f, 0.4f, 0f, 1000f));
            // Past the hit, still turning fast: not yet.
            Assert.False(ActiveSkillRules.SpinLoopReady(0.5f, 0.4f, 900f, 1000f));
            // Slowed to a third: now (either direction).
            Assert.True(ActiveSkillRules.SpinLoopReady(0.5f, 0.4f, 300f, 1000f));
            Assert.True(ActiveSkillRules.SpinLoopReady(0.5f, 0.4f, -300f, 1000f));
            // The clip nearly over: now, however fast.
            Assert.True(ActiveSkillRules.SpinLoopReady(0.96f, 0.4f, 900f, 1000f));
            // No hit noted: never.
            Assert.False(ActiveSkillRules.SpinLoopReady(0.96f, -1f, 0f, 1000f));
        }

        private static float Yaw(float[] times, float[] yaws, float t)
        {
            for (int i = 1; i < times.Length; i++)
            {
                if (times[i] >= t)
                {
                    float f = (t - times[i - 1]) / (times[i] - times[i - 1]);
                    return yaws[i - 1] + (yaws[i] - yaws[i - 1]) * f;
                }
            }
            return yaws[yaws.Length - 1];
        }
    }
}
