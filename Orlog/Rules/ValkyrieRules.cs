using System;

namespace Orlog.Rules
{
    /// <summary>
    ///     Valkyrie's game-independent rules (roadmap C7, #44; Krogon, 2026-12-06,
    ///     <c>docs/handoffs/claude-great-newton-ikhpot.md</c>, decisions 2-14). The numbers live in
    ///     <c>Orlog/Data/amazon_skill_values.csv</c> (rows <c>Valkyrie,…</c>); this file only says how they are used.
    /// </summary>
    internal static class ValkyrieRules
    {
        public const string SkillId = "Valkyrie";

        /// <summary>The weapon kinds she can wield (decision 7: "she can wield a bow, crossbow or spear").</summary>
        public enum WeaponKind
        {
            Other = 0,
            Bow = 1,
            Crossbow = 2,
            Spear = 3
        }

        /// <summary>One weapon the caster has: its kind, whether it is in their hands, and its total damage.</summary>
        public struct Candidate
        {
            public WeaponKind Kind;
            public bool InHand;
            public float Damage;

            public Candidate(WeaponKind kind, bool inHand, float damage)
            {
                Kind = kind;
                InHand = inHand;
                Damage = damage;
            }
        }

        public static bool CanWield(WeaponKind kind)
        {
            return kind == WeaponKind.Bow || kind == WeaponKind.Crossbow || kind == WeaponKind.Spear;
        }

        public static bool IsRanged(WeaponKind kind)
        {
            return kind == WeaponKind.Bow || kind == WeaponKind.Crossbow;
        }

        /// <summary>
        ///     Which weapon she copies (decision 7, F2 as recommended): the bow, crossbow or spear in the caster's hands;
        ///     otherwise the strongest of those three in the bag (by total damage; the first one on a tie). -1: none, so the
        ///     cast is refused.
        /// </summary>
        public static int PickWeapon(Candidate[] candidates)
        {
            if (candidates == null)
            {
                return -1;
            }
            for (int i = 0; i < candidates.Length; i++)
            {
                if (candidates[i].InHand && CanWield(candidates[i].Kind))
                {
                    return i;
                }
            }
            int best = -1;
            for (int i = 0; i < candidates.Length; i++)
            {
                if (CanWield(candidates[i].Kind) && (best < 0 || candidates[i].Damage > candidates[best].Damage))
                {
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Her max health: <paramref name="healthPercent" /> of the caster's (decision 4: 100% → 400%), at least 1.</summary>
        public static float MaxHealth(float casterMaxHealth, float healthPercent)
        {
            return Math.Max(1f, casterMaxHealth * healthPercent / 100f);
        }

        /// <summary>Her hit as a share of the weapon's normal hit (decision 8: 60% → 150%).</summary>
        public static float DamageFactor(float damagePercent)
        {
            return Math.Max(0f, damagePercent / 100f);
        }

        /// <summary>
        ///     The factor that takes back what the game does to every hit from a creature (its "enemy damage" world
        ///     setting and the extra damage creatures deal near several players), so her hit stays the hit her owner would
        ///     make. 1 when either is zero or missing.
        /// </summary>
        public static float UndoCreatureScaling(float difficultyScale, float worldRate)
        {
            float both = difficultyScale * worldRate;
            return both > 0.0001f ? 1f / both : 1f;
        }

        /// <summary>
        ///     Who she fights (decision 6): a living creature that is hostile to players and isn't a harmless animal (deer,
        ///     hares: the game's animal AI), a tame, a player or herself, within <paramref name="engageMetres" /> of her owner.
        ///     The training dummy counts, so she can be tried on it.
        /// </summary>
        public static bool IsTarget(bool alive, bool isPlayer, bool tamed, bool harmless, bool hostileToPlayers, bool trainingDummy,
            float metresFromOwner, float engageMetres)
        {
            if (!alive || isPlayer || tamed || metresFromOwner > engageMetres)
            {
                return false;
            }
            return trainingDummy || (hostileToPlayers && !harmless);
        }

        // ---------------------------------------------------------------- behaviour (decision 17)

        /// <summary>What she is doing: fighting, running back inside her leash, following her owner, or roaming near them.</summary>
        public enum Mode
        {
            Fight = 0,
            Return = 1,
            Follow = 2,
            Roam = 3
        }

        /// <summary>
        ///     Decision 17's modes. Outside the leash she runs back whatever else is going on; with a target she fights; a
        ///     follow carries on until she is close and her owner has stopped; she starts following once her owner is
        ///     <paramref name="followStart" /> away; otherwise she roams near them.
        /// </summary>
        public static Mode Decide(bool haveTarget, float metresFromOwner, float leash, float followStart, bool following, bool ownerStill,
            float closeEnough)
        {
            if (metresFromOwner > leash)
            {
                return Mode.Return;
            }
            if (haveTarget)
            {
                return Mode.Fight;
            }
            if (following && (metresFromOwner > closeEnough || !ownerStill))
            {
                return Mode.Follow;
            }
            return metresFromOwner > followStart ? Mode.Follow : Mode.Roam;
        }

        /// <summary>
        ///     Whether she takes a creature on (decisions 6 and 17). One that attacked her owner or her lately, or the one she
        ///     is fighting, she follows anywhere inside the leash; one that is alert (has noticed someone), or the training
        ///     dummy, within her fighting area round her owner; one that hasn't noticed anyone only when it comes close to her
        ///     owner, so she doesn't start fights with sleeping or grazing wildlife.
        /// </summary>
        public static bool Engages(bool threatening, bool current, bool alerted, bool trainingDummy, float metresFromOwner, float engage,
            float idleEngage, float leash)
        {
            if (threatening || current)
            {
                return metresFromOwner <= leash;
            }
            if (alerted || trainingDummy)
            {
                return metresFromOwner <= engage;
            }
            return metresFromOwner <= idleEngage;
        }

        /// <summary>
        ///     Her choice among the creatures she engages (lower is better): the nearest to her, but one attacking her owner
        ///     comes before anything else anywhere inside her leash (80 m outweighs any distance there), one attacking her
        ///     before the rest within 20 m; she sticks a little (3 m) to the one she fights, so she doesn't flick between two.
        /// </summary>
        public static float TargetScore(float metresFromHer, bool attackingOwner, bool attackingHer, bool current)
        {
            return metresFromHer - (attackingOwner ? 80f : 0f) - (attackingHer ? 20f : 0f) - (current ? 3f : 0f);
        }

        /// <summary>
        ///     Her taunt when it is ready (decisions 5 and 17): to pull a creature off her owner, or into a crowd (three or
        ///     more enemies in reach), or at a boss; not on a lone creature already fighting her.
        /// </summary>
        public static bool ShouldTaunt(bool ready, int onOwnerInReach, int foesInReach, bool bossInReach)
        {
            return ready && (onOwnerInReach > 0 || foesInReach >= 3 || bossInReach);
        }

        /// <summary>
        ///     She reappears at her owner's side (decision 17, replacing decision 10's 40 m): only when she is farther than
        ///     <paramref name="teleport" />, or has been outside her leash for <paramref name="stuckSeconds" /> (a boat, a
        ///     portal, a cliff she can't get round).
        /// </summary>
        public static bool ShouldReappear(float metresFromOwner, float teleport, float secondsOutsideLeash, float stuckSeconds)
        {
            return metresFromOwner > teleport || secondsOutsideLeash >= stuckSeconds;
        }

        /// <summary>
        ///     Her taunt (decision 5: "she can cast on a 15 second cooldown"): when she appears and then every
        ///     <paramref name="everySeconds" />, but only with an enemy near (F1 as recommended).
        /// </summary>
        public static bool TauntDue(float now, float lastTaunt, float everySeconds, bool enemyNear)
        {
            return enemyNear && now - lastTaunt >= everySeconds;
        }

        /// <summary>Seconds left until <paramref name="until" /> (never negative).</summary>
        public static double SecondsLeft(double now, double until)
        {
            return Math.Max(0.0, until - now);
        }

        /// <summary>
        ///     The aim for an arrow or bolt: the pitch (radians, up positive) that lands a shot at
        ///     <paramref name="speed" /> metres a second on a point <paramref name="horizontal" /> metres away and
        ///     <paramref name="height" /> metres higher, under <paramref name="gravity" /> (positive, metres a second
        ///     squared). The flatter of the two arcs; straight at the point when it is out of reach or nothing falls.
        /// </summary>
        public static float LaunchPitch(float horizontal, float height, float speed, float gravity)
        {
            float direct = (float)Math.Atan2(height, Math.Max(0.001f, horizontal));
            if (gravity <= 0f || speed <= 0f || horizontal <= 0.001f)
            {
                return direct;
            }
            double v2 = (double)speed * speed;
            double root = v2 * v2 - gravity * (gravity * (double)horizontal * horizontal + 2.0 * height * v2);
            if (root < 0.0)
            {
                return direct;
            }
            return (float)Math.Atan((v2 - Math.Sqrt(root)) / (gravity * horizontal));
        }

        /// <summary>Time of flight on that arc (for leading a moving target), in seconds.</summary>
        public static float FlightTime(float horizontal, float speed, float pitch)
        {
            double along = speed * Math.Cos(pitch);
            return along > 0.001 ? (float)(horizontal / along) : 0f;
        }
    }
}
