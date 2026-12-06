using System;

namespace Orlog.Rules
{
    /// <summary>Why a Thunderstride stops where it does.</summary>
    internal enum StrideStop
    {
        /// <summary>It ran its full length.</summary>
        Length,
        /// <summary>Something solid (a building, tree, rock or wall) is in the way.</summary>
        Wall,
        /// <summary>The ground rises more steeply than a player can walk up.</summary>
        Steep,
        /// <summary>The ground drops away (a cliff or ledge) more steeply than a player can walk down.</summary>
        Edge,
        /// <summary>No ground found under the next spot at all.</summary>
        NoGround,
        /// <summary>The water ahead is deep enough to swim in.</summary>
        Water
    }

    /// <summary>
    ///     One spot along a Thunderstride's line, probed by the game side (<c>Thunderstride</c>): the ground height
    ///     there, the water depth over it, whether something solid stands between the previous spot and this one, and
    ///     whether a creature or player would overlap you standing there.
    /// </summary>
    internal struct StrideSample
    {
        /// <summary>Distance along the line from the start, in metres.</summary>
        public float Distance;
        public bool HasGround;
        /// <summary>The height of what you'd stand on here.</summary>
        public float GroundY;
        /// <summary>How deep the water is over the ground here (0 if none).</summary>
        public float WaterDepth;
        /// <summary>Something solid blocks the way from the previous spot to this one.</summary>
        public bool BlockedBefore;
        /// <summary>A creature or player would overlap you standing here.</summary>
        public bool CreatureHere;
    }

    /// <summary>The planned dash: the last spot it reaches (<see cref="EndIndex" />, 0 = it can't move) and why it stops.</summary>
    internal struct StridePlan
    {
        public int EndIndex;
        public StrideStop Stop;
        /// <summary>The first spot it couldn't reach, or -1 if it ran its length.</summary>
        public int StopIndex;
        /// <summary>The end was moved off a creature's body (past it, or back short of it).</summary>
        public bool MovedOffCreature;
    }

    /// <summary>
    ///     Thunderstride's path with no Unity in it (Krogon, 2026-12-05: a lightning dash along a line, coming out at
    ///     the far end; the stopping rules are the recommended ones, waiting for his answers): spot by spot along the
    ///     line, it stops before something solid, ground steeper than a player can walk up or down (the game's slide
    ///     angle, 38°, as Wind Lance's gust; plus a small step allowance for stairs and roots), no ground, or water
    ///     deep enough to swim. Creatures never stop it; if it would end inside one, it comes out just past it (spots
    ///     beyond its length, up to the extension, are probed for this only), or else just short of it. Unit-tested.
    /// </summary>
    internal static class StridePath
    {
        /// <summary>The steepest ground the dash follows, in degrees: a player's slide angle (as <see cref="ActiveSkillRules.LanceMaxSlopeDegrees" />).</summary>
        public const float MaxSlopeDegrees = ActiveSkillRules.LanceMaxSlopeDegrees;

        /// <summary>
        ///     Whether the dash can step from one spot to the next: the next must have ground, no solid thing in between,
        ///     no swimming water, and a rise or drop no steeper than <paramref name="maxSlopeDegrees" /> over the step
        ///     plus <paramref name="stepAllowance" />.
        /// </summary>
        public static StrideStop Step(StrideSample from, StrideSample to, float maxSlopeDegrees, float stepAllowance, float swimDepth, out bool ok)
        {
            ok = false;
            if (to.BlockedBefore)
            {
                return StrideStop.Wall;
            }
            if (!to.HasGround)
            {
                return StrideStop.NoGround;
            }
            float flat = Math.Max(0f, to.Distance - from.Distance);
            float reach = (float)Math.Tan(maxSlopeDegrees * Math.PI / 180.0) * flat + Math.Max(0f, stepAllowance);
            float rise = to.GroundY - from.GroundY;
            if (rise > reach)
            {
                return StrideStop.Steep;
            }
            if (-rise > reach)
            {
                return StrideStop.Edge;
            }
            if (to.WaterDepth > swimDepth)
            {
                return StrideStop.Water;
            }
            ok = true;
            return StrideStop.Length;
        }

        /// <summary>
        ///     Plans the dash over <paramref name="samples" /> (index 0 is where you stand). Spots up to
        ///     <paramref name="lengthIndex" /> are its length; spots after it are only used to come out past a creature.
        /// </summary>
        public static StridePlan Plan(StrideSample[] samples, int lengthIndex, float maxSlopeDegrees, float stepAllowance, float swimDepth)
        {
            var plan = new StridePlan { EndIndex = 0, Stop = StrideStop.Length, StopIndex = -1 };
            if (samples == null || samples.Length == 0)
            {
                return plan;
            }
            lengthIndex = Math.Max(0, Math.Min(lengthIndex, samples.Length - 1));

            // How far it can go, its length and the extension both.
            int reachable = 0;
            int stopAt = -1;
            StrideStop stop = StrideStop.Length;
            for (int i = 1; i < samples.Length; i++)
            {
                stop = Step(samples[i - 1], samples[i], maxSlopeDegrees, stepAllowance, swimDepth, out bool ok);
                if (!ok)
                {
                    stopAt = i;
                    break;
                }
                reachable = i;
            }

            int end = Math.Min(reachable, lengthIndex);
            plan.Stop = stopAt >= 0 && stopAt <= lengthIndex ? stop : StrideStop.Length;
            plan.StopIndex = stopAt >= 0 && stopAt <= lengthIndex ? stopAt : -1;

            if (end > 0 && samples[end].CreatureHere)
            {
                plan.MovedOffCreature = true;
                int past = -1;
                // Past it: only when it ran its full length (a wall in front means there's no "past").
                if (end == lengthIndex)
                {
                    for (int i = end + 1; i <= reachable; i++)
                    {
                        if (!samples[i].CreatureHere)
                        {
                            past = i;
                            break;
                        }
                    }
                }
                if (past >= 0)
                {
                    end = past;
                }
                else
                {
                    while (end > 0 && samples[end].CreatureHere)
                    {
                        end--;
                    }
                }
            }
            plan.EndIndex = end;
            return plan;
        }
    }
}
