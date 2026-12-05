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
        public void TheHeldSpinTurnsAtTheClipsOwnSpeed()
        {
            // A whole turn over 0.25 of a 2 s clip at speed 1.1: 0.4545 s a turn, 792 degrees a second.
            Assert.Equal(792f, ActiveSkillRules.DanceSpinRate(0.25f, 0f, 2f, 1.1f), 0);
            // No whole turn: from the hips' quickest moment, 900 degrees per clip over a 2 s clip at 1.0 = 450 a second.
            Assert.Equal(450f, ActiveSkillRules.DanceSpinRate(-1f, 900f, 2f, 1f), 0);
            // Safety bounds.
            Assert.Equal(ActiveSkillRules.DanceSpinMin, ActiveSkillRules.DanceSpinRate(-1f, 0f, 2f, 1f));
            Assert.Equal(ActiveSkillRules.DanceSpinMax, ActiveSkillRules.DanceSpinRate(0.01f, 0f, 1f, 1f));
        }

        [Fact]
        public void TheHeldSpinEasesUpToFullSpeed()
        {
            Assert.Equal(ActiveSkillRules.DanceSpinRampFrom, ActiveSkillRules.DanceSpinRamp(0f), 4);
            Assert.InRange(ActiveSkillRules.DanceSpinRamp(ActiveSkillRules.DanceSpinRampSeconds / 2f), 0.6f, 0.7f);
            Assert.Equal(1f, ActiveSkillRules.DanceSpinRamp(ActiveSkillRules.DanceSpinRampSeconds), 4);
            Assert.Equal(1f, ActiveSkillRules.DanceSpinRamp(5f), 4);
        }

        [Fact]
        public void AHeldTurnDealsItsShareOfASpin()
        {
            // Krogon's log, 2026-12-05: the spin's clip 0.98 s at speed 2.2 (0.445 s a spin); held turns at 1440 degrees a
            // second (0.25 s a turn): each turn deals and wears 0.56 of a spin.
            Assert.Equal(0.561f, ActiveSkillRules.HeldTurnShare(0.25f, 0.98f, 2.2f), 3);
            // A held turn slower than a spin never deals more than a spin.
            Assert.Equal(1f, ActiveSkillRules.HeldTurnShare(2f, 0.98f, 2.2f), 3);
        }

        [Fact]
        public void WholeTurnsCountEach360Degrees()
        {
            Assert.Equal(0, ActiveSkillRules.WholeTurns(0f, 359f));
            Assert.Equal(1, ActiveSkillRules.WholeTurns(350f, 361f));
            Assert.Equal(2, ActiveSkillRules.WholeTurns(10f, 725f));
            Assert.Equal(0, ActiveSkillRules.WholeTurns(361f, 700f));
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
