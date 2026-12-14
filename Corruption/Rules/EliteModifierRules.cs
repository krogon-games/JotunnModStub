using System;
using System.Collections.Generic;

namespace Corruption.Rules
{
    /// <summary>
    ///     The game-independent numbers behind the six borrowed elite modifiers (Jailer, Vortex, Plagued, Molten, Shielding,
    ///     Vampiric; <c>elite_modifiers.csv</c>, decisions 6, 36, 37, 38): cooldown checks, the strongest-hit share, the
    ///     trail spacing, the pull maths and the ward amount. The in-game parts are in <c>EliteModifiers.cs</c>,
    ///     <c>EliteAreas.cs</c> and <c>EliteVortex.cs</c> (<c>Corruption/Content</c>).
    ///     The pull and area maths are copied from Orlog's Rán's Hook and ground areas (<c>Orlog/Rules/ActiveSkillRules.cs</c>:
    ///     <c>HookStopDistance</c>, <c>HookMaxSeconds</c>, <c>HookStuck</c>, <c>SpreadRadius</c>, <c>AreaTicks</c>), because
    ///     Corruption can't reference Orlog.
    /// </summary>
    internal static class EliteModifierRules
    {
        /// <summary>The ids of the six borrowed modifiers (<c>elite_modifiers.csv</c> column <c>id</c>).</summary>
        public const string Jailer = "jailer";
        public const string Vortex = "vortex";
        public const string Plagued = "plagued";
        public const string Molten = "molten";
        public const string Shielding = "shielding";
        public const string Vampiric = "vampiric";

        /// <summary>
        ///     Rán's Hook's pull stops this many metres between the two bodies' edges (<c>amazon_skill_values.csv</c> row
        ///     <c>RansHook,stop_m</c> = 2) and pulls at <see cref="PullSpeed" /> (row <c>pull_mps</c> = 20), the numbers
        ///     the Vortex row of <c>elite_modifiers.csv</c> names.
        /// </summary>
        public const double PullStopMetres = 2.0;

        public const double PullSpeed = 20.0;

        /// <summary>Plague Javelin's cloud (<c>amazon_skill_values.csv</c> <c>PlagueJavelin</c> rows: <c>radius_m</c> 4, <c>poison_duration_s</c> 3 = the cloud's lifetime in <c>Javelins.StartCloud</c>).</summary>
        public const double CloudRadius = 4.0;

        public const double CloudSeconds = 3.0;

        /// <summary>Immolation Arrow's burning ground (<c>ImmolationArrow</c> rows <c>radius_m</c> 3, <c>burn_duration_s</c> 4).</summary>
        public const double FireRadius = 3.0;

        public const double FireSeconds = 4.0;

        /// <summary>Orlog's area hits once a second (<c>ActiveSkillRules.AreaInterval</c>); the modifiers' damage is "per second".</summary>
        public const double AreaInterval = 1.0;

        /// <summary>The Fuling Shaman's ward radius when the game's own can't be read (<c>weapon_attacks.csv</c> row <c>GoblinShaman_attack_protect</c>: 10).</summary>
        public const double WardRadiusFallback = 10.0;

        /// <summary>A cooldown has passed: <paramref name="lastStart" /> is when it began (negative infinity: never used).</summary>
        public static bool CooldownReady(double now, double lastStart, double cooldownSeconds)
        {
            return now - lastStart >= cooldownSeconds;
        }

        /// <summary>The damage of one second of a ground effect: <paramref name="percent" /> % of the creature's strongest hit.</summary>
        public static double Share(double strongestHit, double percent)
        {
            return strongestHit <= 0.0 || percent <= 0.0 ? 0.0 : strongestHit * percent / 100.0;
        }

        /// <summary>
        ///     The creature's strongest hit, as <see cref="RipTierRules.StrongestHit" /> works it out for Rimeburst, with the
        ///     stars' factor given directly (a ranked creature's is held at its rank's <c>damage_x</c>, decision 26:
        ///     <see cref="EliteRules.CappedLevelDamageFactor" />) and the map's damage factor (Brutal) on top.
        /// </summary>
        public static double StrongestHit(IEnumerable<double> weaponDamages, double levelFactor, double mapDamageFactor)
        {
            return RipTierRules.StrongestHit(weaponDamages, 1, Math.Max(0.0, levelFactor) * Math.Max(0.0, mapDamageFactor));
        }

        /// <summary>How many once-a-second hits an area gives over its life (4 s = 4, 3 s = 3).</summary>
        public static int AreaTicks(double duration, double interval = AreaInterval)
        {
            if (duration <= 0.0 || interval <= 0.0)
            {
                return 0;
            }
            return (int)Math.Floor(duration / interval + 1e-4);
        }

        /// <summary>A spreading cloud's reach <paramref name="elapsed" /> seconds in: 0 growing evenly to <paramref name="maxRadius" /> over <paramref name="duration" />.</summary>
        public static double SpreadRadius(double maxRadius, double elapsed, double duration)
        {
            if (maxRadius <= 0.0)
            {
                return 0.0;
            }
            if (duration <= 0.0)
            {
                return maxRadius;
            }
            return maxRadius * Math.Max(0.0, Math.Min(1.0, elapsed / duration));
        }

        /// <summary>Molten: a new patch is due once the creature has moved the patch radius since its last one (decision: "each time it has moved Immolation Arrow's radius").</summary>
        public static bool TrailDue(double movedMetres, double spacing)
        {
            return spacing > 0.0 && movedMetres >= spacing;
        }

        /// <summary>
        ///     Molten: a patch is due when the creature has moved the spacing AND at least <see cref="AreaInterval" /> (1 s, the
        ///     burning ground's tick) has passed since the last, so one creature has at most four alive (burn 4 s). Claude's
        ///     choice, to keep the fire to what Immolation Arrow's once-a-second ground can show.
        /// </summary>
        public static bool TrailPatchDue(double movedMetres, double spacing, double secondsSinceLast)
        {
            return TrailDue(movedMetres, spacing) && secondsSinceLast >= AreaInterval;
        }

        private static bool Finite(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }

        /// <summary>
        ///     A routed ground-area message is sane: radius and seconds finite, above 0 and no more than the biggest the tables
        ///     give (cloud radius 4, longest life 4), damage finite and not negative. Anything else is ignored.
        /// </summary>
        public static bool AreaMessageValid(double radius, double seconds, double damagePerSecond)
        {
            return Finite(radius) && radius > 0.0 && radius <= Math.Max(CloudRadius, FireRadius) &&
                   Finite(seconds) && seconds > 0.0 && seconds <= Math.Max(CloudSeconds, FireSeconds) &&
                   Finite(damagePerSecond) && damagePerSecond >= 0.0;
        }

        /// <summary>A routed ward message is sane: the absorb is finite and above 0.</summary>
        public static bool WardMessageValid(double absorb)
        {
            return Finite(absorb) && absorb > 0.0;
        }

        /// <summary>A routed pull message is sane: speed and stop distance finite and above 0.</summary>
        public static bool PullMessageValid(double stop, double speed)
        {
            return Finite(stop) && stop > 0.0 && Finite(speed) && speed > 0.0;
        }

        /// <summary>Vortex: the player is in the pull's reach and farther than the stop distance (centre to centre).</summary>
        public static bool PullInReach(double distance, double reach, double stopDistance)
        {
            return reach > 0.0 && distance <= reach && distance > stopDistance;
        }

        /// <summary>The centre-to-centre distance at which the pull ends: the stop distance between the two bodies' edges.</summary>
        public static double PullStopDistance(double stop, double radiusA, double radiusB)
        {
            return Math.Max(0.0, stop) + Math.Max(0.0, radiusA) + Math.Max(0.0, radiusB);
        }

        /// <summary>The longest a pull may take: the distance at the pull's speed, plus a second's grace (Orlog's <c>HookMaxSeconds</c>).</summary>
        public static double PullMaxSeconds(double distance, double speed)
        {
            return speed <= 0.0 ? 1.0 : Math.Max(0.0, distance) / speed + 1.0;
        }

        /// <summary>A pull that hasn't closed a fifth of what its speed should have in the last check is stuck (a wall, tree or rock in the way).</summary>
        public static bool PullStuck(double closedSinceCheck, double secondsSinceCheck, double speed)
        {
            return secondsSinceCheck > 0.0 && closedSinceCheck < speed * secondsSinceCheck * 0.2;
        }

        /// <summary>Shielding: what a ward absorbs, <paramref name="percent" /> % of the warded creature's own max health (decision 37).</summary>
        public static double WardAmount(double maxHealth, double percent)
        {
            return maxHealth <= 0.0 || percent <= 0.0 ? 0.0 : maxHealth * percent / 100.0;
        }

        /// <summary>Vampiric: the health the victim really lost (never negative), the part its hit dealt.</summary>
        public static double HealthLost(double before, double after)
        {
            return Math.Max(0.0, before - Math.Max(0.0, after));
        }

        /// <summary>Vampiric: what the attacker heals, <paramref name="percent" /> % of the health the victim lost.</summary>
        public static double LifeStolen(double healthLost, double percent)
        {
            return healthLost <= 0.0 || percent <= 0.0 ? 0.0 : healthLost * percent / 100.0;
        }

        /// <summary>Whether the id is one of the six modifiers this round builds (borrowed from Orlog's code or the game's ward).</summary>
        public static bool IsBorrowed(string id)
        {
            return id == Jailer || id == Vortex || id == Plagued || id == Molten || id == Shielding || id == Vampiric;
        }
    }
}
