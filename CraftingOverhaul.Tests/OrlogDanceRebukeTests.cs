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
        public void TheGuardCoversTheFrontAndSidesNotTheBack()
        {
            // Facing +Z, a 240-degree arc: up to 120 degrees either side.
            Assert.True(ActiveSkillRules.RebukeGuards(0f, 1f, 0f, 1f, 240f));
            Assert.True(ActiveSkillRules.RebukeGuards(1f, 0f, 0f, 1f, 240f));
            Assert.True(ActiveSkillRules.RebukeGuards(-1f, 0f, 0f, 1f, 240f));
            // Just inside 120 degrees off (the arc's edge): guarded; 150 and straight behind: not.
            Assert.True(ActiveSkillRules.RebukeGuards(0.87f, -0.49f, 0f, 1f, 240f));
            Assert.False(ActiveSkillRules.RebukeGuards(0.5f, -0.866f, 0f, 1f, 240f));
            Assert.False(ActiveSkillRules.RebukeGuards(0f, -1f, 0f, 1f, 240f));
            // No direction: from the front.
            Assert.True(ActiveSkillRules.RebukeGuards(0f, 0f, 0f, 1f, 240f));
        }

        [Fact]
        public void TheGuardHalvesOnlyThePhysicalParts()
        {
            float blunt = 20f, slash = 10f, pierce = 0f;
            float prevented = ActiveSkillRules.RebukeSplit(ref blunt, ref slash, ref pierce, 50f);
            Assert.Equal(15f, prevented, 3);
            Assert.Equal(10f, blunt, 3);
            Assert.Equal(5f, slash, 3);
            Assert.Equal(0f, pierce, 3);
        }

        [Fact]
        public void TheChargeFillsAt35PercentOfMaxHealthAndScalesTheBash()
        {
            // 200 health: full at 70 prevented.
            Assert.Equal(0f, ActiveSkillRules.RebukeCharge(0f, 200f, 35f), 3);
            Assert.Equal(0.5f, ActiveSkillRules.RebukeCharge(35f, 200f, 35f), 3);
            Assert.Equal(1f, ActiveSkillRules.RebukeCharge(500f, 200f, 35f), 3);
            // Rank 1: 100% at no charge, 200% at full; halfway 150%.
            Assert.Equal(100f, ActiveSkillRules.RebukeBashPercent(100f, 200f, 0f), 3);
            Assert.Equal(150f, ActiveSkillRules.RebukeBashPercent(100f, 200f, 0.5f), 3);
            Assert.Equal(200f, ActiveSkillRules.RebukeBashPercent(100f, 200f, 2f), 3);
        }

        [Fact]
        public void TheBashReachesThreeMetresInAFrontalArc()
        {
            Assert.True(ActiveSkillRules.InBashArc(0f, 2.5f, 0f, 1f, 120f, 3f));
            Assert.True(ActiveSkillRules.InBashArc(1.2f, 2f, 0f, 1f, 120f, 3f));
            // 60 degrees off is the edge; 90 is out; too far is out; behind is out.
            Assert.False(ActiveSkillRules.InBashArc(2f, 0f, 0f, 1f, 120f, 3f));
            Assert.False(ActiveSkillRules.InBashArc(0f, 3.5f, 0f, 1f, 120f, 3f));
            Assert.False(ActiveSkillRules.InBashArc(0f, -2f, 0f, 1f, 120f, 3f));
            // Right on top of the Amazon: in.
            Assert.True(ActiveSkillRules.InBashArc(0.1f, -0.1f, 0f, 1f, 120f, 3f));
        }

        [Fact]
        public void TheStanceEndsEveryWayAndStartsTheCooldown()
        {
            var stance = new RebukeStance();
            Assert.True(stance.Start(10f, 5f));
            Assert.False(stance.Start(10.5f, 5f));
            Assert.Equal(RebukeEnd.None, stance.Check(12f, true, false, false));
            Assert.Equal(RebukeEnd.TimedOut, stance.Check(15f, true, false, false));
            Assert.Equal(RebukeEnd.Released, stance.Check(12f, false, false, false));
            Assert.Equal(RebukeEnd.Swapped, stance.Check(12f, false, false, true));
            Assert.Equal(RebukeEnd.Dead, stance.Check(12f, false, true, true));
            // Ending starts the 4 s cooldown; it can't start again until then.
            Assert.True(stance.End(12f, RebukeEnd.Bashed, 4f));
            Assert.False(stance.End(12f, RebukeEnd.Released, 4f));
            Assert.Equal(RebukeEnd.Bashed, stance.LastEnd);
            Assert.Equal(3f, stance.CooldownLeft(13f), 3);
            Assert.False(stance.Start(15.9f, 5f));
            Assert.True(stance.Start(16f, 5f));
            Assert.Equal(0f, stance.Absorbed);
            Assert.Equal(RebukeEnd.None, stance.Check(16f, true, false, false));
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
