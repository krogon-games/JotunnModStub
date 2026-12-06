using System;

namespace Orlog.Rules
{
    /// <summary>
    ///     Sharpshooter (Krogon, 2026-12-06, <c>docs/handoffs/claude-great-newton-ikhpot.md</c>, decision 16; Diablo 3's demon
    ///     hunter passive, replacing Decoy): critical hit chance builds every second (<c>crit_per_s</c>, 4% → 14% by skill
    ///     level) up to <c>max_bonus_pct</c> (100%), all the time (S3). The first critical hit starts the grace window
    ///     (<c>grace_s</c>, 1 s → 2 s): every hit in it keeps the full bonus; crits in it don't extend it (S4); then the bonus
    ///     drops to 0 and builds again. The bonus adds to Critical Strike's chance, the total capped at 100% (S2). No game
    ///     dependencies, so it is unit-tested.
    /// </summary>
    internal sealed class SharpshooterState
    {
        public const float Cap = 100f;

        /// <summary>The bonus in percent (0..<see cref="Cap" />).</summary>
        public float Bonus { get; private set; }

        /// <summary>When the grace window ends (game seconds); negative: no window running.</summary>
        public double ResetAt { get; private set; } = -1.0;

        public bool InGrace => ResetAt >= 0.0;

        /// <summary>Time passes: the window may end (bonus back to 0), else the bonus builds (not during a window).</summary>
        public void Tick(double now, float seconds, float gainPerSecond, float maxBonus)
        {
            if (InGrace)
            {
                if (now >= ResetAt)
                {
                    Bonus = 0f;
                    ResetAt = -1.0;
                }
                return;
            }
            if (seconds > 0f && gainPerSecond > 0f)
            {
                Bonus = Math.Min(Math.Min(Cap, maxBonus <= 0f ? Cap : maxBonus), Bonus + gainPerSecond * seconds);
            }
        }

        /// <summary>A critical hit landed: the first one starts the grace window; later ones in it change nothing.</summary>
        public void OnCrit(double now, float graceSeconds)
        {
            if (!InGrace)
            {
                ResetAt = now + Math.Max(0f, graceSeconds);
            }
        }

        /// <summary>Dying, logging out, or no points: back to nothing (S9).</summary>
        public void Reset()
        {
            Bonus = 0f;
            ResetAt = -1.0;
        }

        /// <summary>Critical Strike's chance with the bonus, never past 100% (S2).</summary>
        public static float Total(float critChance, float bonus)
        {
            return Math.Min(Cap, Math.Max(0f, critChance) + Math.Max(0f, bonus));
        }
    }
}
