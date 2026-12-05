using System;

namespace Orlog.Rules
{
    /// <summary>How God's Rebuke's stance ended.</summary>
    internal enum RebukeEnd
    {
        None,
        Released,
        TimedOut,
        Bashed,
        Staggered,
        Dead,
        Swapped
    }

    /// <summary>
    ///     God's Rebuke's stance with no Unity in it (Krogon's design, 2026-11-29, <c>docs/class-design.md</c> §5b): it ends on
    ///     the bash, on release, after its time (5 s), on an unguarded stagger, on death or a weapon or shield swap; a
    ///     cooldown (4 s) starts whichever way it ends. The game side restores facing, movement, collision and input on every
    ///     end (<c>GodsRebuke</c>). Unit-tested.
    /// </summary>
    internal sealed class RebukeStance
    {
        public bool Active { get; private set; }
        public float StartedAt { get; private set; }
        public float Duration { get; private set; }
        public float CooldownUntil { get; private set; } = float.MinValue;
        public float CooldownTotal { get; private set; }
        /// <summary>The physical damage the guard has prevented in this stance (the bash's charge).</summary>
        public float Absorbed;
        public RebukeEnd LastEnd { get; private set; }

        public bool CanStart(float now)
        {
            return !Active && now >= CooldownUntil;
        }

        public float CooldownLeft(float now)
        {
            return Active ? 0f : Math.Max(0f, CooldownUntil - now);
        }

        public bool Start(float now, float duration)
        {
            if (!CanStart(now))
            {
                return false;
            }
            Active = true;
            StartedAt = now;
            Duration = Math.Max(0f, duration);
            Absorbed = 0f;
            LastEnd = RebukeEnd.None;
            return true;
        }

        /// <summary>Why the stance must end now (in this order: death, swap, release, time), or None to go on.</summary>
        public RebukeEnd Check(float now, bool held, bool dead, bool swapped)
        {
            if (!Active)
            {
                return RebukeEnd.None;
            }
            if (dead)
            {
                return RebukeEnd.Dead;
            }
            if (swapped)
            {
                return RebukeEnd.Swapped;
            }
            if (!held)
            {
                return RebukeEnd.Released;
            }
            return now - StartedAt >= Duration ? RebukeEnd.TimedOut : RebukeEnd.None;
        }

        /// <summary>Ends the stance (once) and starts the cooldown. False if it wasn't active.</summary>
        public bool End(float now, RebukeEnd why, float cooldown)
        {
            if (!Active)
            {
                return false;
            }
            Active = false;
            LastEnd = why;
            CooldownTotal = Math.Max(0f, cooldown);
            CooldownUntil = now + CooldownTotal;
            return true;
        }
    }
}
