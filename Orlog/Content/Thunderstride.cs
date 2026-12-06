using System.Collections.Generic;
using System.Globalization;
using HarmonyLib;
using Jotunn.Entities;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Thunderstride (Krogon, 2026-12-05; <c>docs/class-design.md</c> §5, replaces Lightning Strike): a lightning dash
    ///     along a line through every enemy in the way, coming out at the far end.
    ///     <para>
    ///         On the skill button with a spear (decisions 2-10 of <c>docs/handoffs/claude-lucid-dijkstra-5b9f7u.md</c>): a tap
    ///         dashes 12 → 24 m (by skill level; doubled after the play-test, decision 12) where the camera faces at 32 m/s, untouchable on the way (the game's dodge
    ///         rule); every enemy within 0.75 m of the path is struck once for 110% → 225% of a thrust, all lightning; 9 → 28
    ///         eitr, a thrust's stamina, 10 s cooldown; the spear wears once. Its look is <see cref="ThunderstrideLook" />.
    ///     </para>
    ///     <para>
    ///         <b>The movement (prototyped first, the round's riskiest part):</b> the line is probed in the world
    ///         (<see cref="Probe" />) and planned by the pure rules in <see cref="StridePath" />: solid things (the player's
    ///         own collision layers, less creatures and players), slopes past the slide angle, cliff edges, no ground and
    ///         swimming water stop it; creatures never do, and it never ends inside one. The local player is then carried
    ///         along the planned points by setting the body's position after the game's own movement each physics step
    ///         (<see cref="Carry" />), with creatures and players taken out of the player's collisions (God's Rebuke's
    ///         tested trick) and the fall-damage height reset each step. Tried with <c>orlog_stride</c>.
    ///     </para>
    ///     The prototype command's numbers (8 m in 0.25 s) are its own; the skill's come from the table.
    /// </summary>
    internal static class Thunderstride
    {
        /// <summary>Spots along the line are probed this far apart.</summary>
        private const float Spacing = 0.25f;
        /// <summary>A dash that never ends (it shouldn't happen) is ended after its time plus this.</summary>
        private const float Overrun = 1f;

        // The prototype's settings (orlog_stride), the recommended answers: 8 m (Shackle Shot's reach) in 0.25 s.
        internal static float Length = 8f;
        internal static float Seconds = 0.25f;
        internal static float StepAllowance = 0.4f;
        internal static float Extension = 3f;

        // ------------------------------------------------------------ the dash in progress

        private static Player s_player;
        private static readonly List<Vector3> s_points = new List<Vector3>();
        private static float s_started;
        private static float s_duration;
        private static LayerMask s_excludedBefore;
        private static bool s_collisionOff;
        private static int s_addedLayers;

        public static bool Dashing => s_player;

        // ------------------------------------------------------------ probing and planning

        /// <summary>The probed line and its plan.</summary>
        internal sealed class Probed
        {
            public StrideSample[] Samples;
            public Vector3[] Points;
            public int LengthIndex;
            public StridePlan Plan;
            public string Blocker = "";
            public Vector3 Direction;
        }

        /// <summary>What the player normally bumps into, less creatures and players.</summary>
        private static int SolidMask(Player player)
        {
            int layer = player.m_collider ? player.m_collider.gameObject.layer : player.gameObject.layer;
            int mask = 0;
            for (int other = 0; other < 32; other++)
            {
                if (!Physics.GetIgnoreLayerCollision(layer, other))
                {
                    mask |= 1 << other;
                }
            }
            return mask & ~GodsRebukeLayers.Characters;
        }

        /// <summary>Probes the line from where the player stands along <paramref name="direction" /> (flat) and plans it.</summary>
        internal static Probed Probe(Player player, Vector3 direction, float length, float extension)
        {
            direction = Vector3.ProjectOnPlane(direction, Vector3.up);
            direction = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
            int lengthIndex = Mathf.Max(1, Mathf.RoundToInt(length / Spacing));
            int count = lengthIndex + Mathf.Max(0, Mathf.RoundToInt(extension / Spacing)) + 1;
            var samples = new StrideSample[count];
            var points = new Vector3[count];
            var result = new Probed { Samples = samples, Points = points, LengthIndex = lengthIndex, Direction = direction };

            var capsule = player.m_collider as CapsuleCollider;
            float radius = capsule ? capsule.radius * 0.9f : 0.4f;
            float height = capsule ? capsule.height : 1.8f;
            int solids = SolidMask(player);
            int ground = Character.s_groundRayMask;
            float swimDepth = player.m_swimDepth;
            float reach = Mathf.Tan(StridePath.MaxSlopeDegrees * Mathf.Deg2Rad) * Spacing + StepAllowance;
            var overlaps = new Collider[16];

            Vector3 start = player.transform.position;
            samples[0] = new StrideSample { Distance = 0f, HasGround = true, GroundY = start.y };
            points[0] = start;
            bool blockerNamed = false;
            for (int i = 1; i < count; i++)
            {
                float d = i * Spacing;
                Vector3 flat = start + direction * d;
                var prev = samples[i - 1];
                var s = new StrideSample { Distance = d };

                // The ground: looked for from a step above the last spot's, down well past a cliff edge.
                var from = new Vector3(flat.x, prev.GroundY + reach + 0.3f, flat.z);
                if (Physics.Raycast(from, Vector3.down, out RaycastHit hit, reach + 0.3f + 8f, ground, QueryTriggerInteraction.Ignore))
                {
                    s.HasGround = true;
                    s.GroundY = hit.point.y;
                    float water = Floating.GetLiquidLevel(new Vector3(flat.x, s.GroundY, flat.z));
                    s.WaterDepth = water > -1000f ? Mathf.Max(0f, water - s.GroundY) : 0f;
                }
                else
                {
                    s.GroundY = prev.GroundY;
                }
                Vector3 here = new Vector3(flat.x, s.GroundY, flat.z);
                Vector3 there = points[i - 1];

                // Something solid between the last spot and this one: the player's body, lifted over small steps.
                float low = StepAllowance + radius;
                float high = Mathf.Max(low, height - radius);
                Vector3 move = here - there;
                float moveLength = move.magnitude;
                if (moveLength > 1e-4f &&
                    Physics.CapsuleCast(there + Vector3.up * low, there + Vector3.up * high, radius, move / moveLength, out RaycastHit wall,
                        moveLength, solids, QueryTriggerInteraction.Ignore))
                {
                    s.BlockedBefore = true;
                    if (!blockerNamed)
                    {
                        result.Blocker = $"{Name(wall.collider)} at {N(d)} m";
                        blockerNamed = true;
                    }
                }

                // A creature or player where you'd stand.
                int n = Physics.OverlapCapsuleNonAlloc(here + Vector3.up * radius, here + Vector3.up * high, radius, overlaps,
                    GodsRebukeLayers.Characters, QueryTriggerInteraction.Ignore);
                for (int k = 0; k < n; k++)
                {
                    var c = overlaps[k] ? overlaps[k].GetComponentInParent<Character>() : null;
                    if (c && c != player)
                    {
                        s.CreatureHere = true;
                        break;
                    }
                }

                samples[i] = s;
                points[i] = here;
            }
            result.Plan = StridePath.Plan(samples, lengthIndex, StridePath.MaxSlopeDegrees, StepAllowance, swimDepth);
            return result;
        }

        private static string Name(Collider c)
        {
            if (!c)
            {
                return "something";
            }
            var view = c.GetComponentInParent<ZNetView>();
            string name = view ? view.gameObject.name : c.gameObject.name;
            return name.Replace("(Clone)", "") + " (layer " + LayerMask.LayerToName(c.gameObject.layer) + ")";
        }

        private static string N(float v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------ the skill

        /// <summary>The dash's strike: set for the skill, null for the movement prototype (no cost, no damage).</summary>
        internal sealed class Strike
        {
            public int Level;
            public float Lightning;
            public float Width;
            public float Push;
            public float Thrust;
            public float Pct;
            public ItemDrop.ItemData Weapon;
            public readonly HashSet<Character> Hit = new HashSet<Character>();
        }

        private static Strike s_strike;
        private static float s_cooldownUntil = float.MinValue;
        private static float s_cooldownTotal;
        private static float s_lastRefusal;
        private static Vector3 s_lastCarried;
        private static readonly Collider[] s_sweep = new Collider[32];
        private static int s_hitMask;

        /// <summary>Seconds left on the cooldown, and its whole length (for the slot's sweep).</summary>
        public static float CooldownLeft => Mathf.Max(0f, s_cooldownUntil - Time.time);
        public static float CooldownTotal => s_cooldownTotal;

        private static int HitMask => s_hitMask != 0 ? s_hitMask : (s_hitMask = LayerMask.GetMask("character", "character_net", "character_ghost", "hitbox", "character_noenv"));

        private static float Value(SkillTable.Skill skill, int level, string value, float fallback)
        {
            var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
            return v != null && skill != null && v.Has(skill.Id, value) ? v.Get(skill.Id, value, level) : fallback;
        }

        private static void Refuse(Player player, string text)
        {
            if (Time.time - s_lastRefusal > 0.5f)
            {
                s_lastRefusal = Time.time;
                player.Message(MessageHud.MessageType.Center, text);
            }
        }

        /// <summary>
        ///     The skill button with Thunderstride on it (from <see cref="SkillButton" />, each frame it's held): on the press,
        ///     dash where the camera faces (decision 2: tap, no aiming line). Pays 9 → 28 eitr and a thrust's stamina and starts
        ///     the 10 s cooldown (decision 7) only when it can move at all.
        /// </summary>
        public static void Use(Player player, SkillTable.Skill skill, bool pressed)
        {
            if (!pressed || Dashing)
            {
                return;
            }
            if (CooldownLeft > 0f)
            {
                Refuse(player, "Not ready yet");
                return;
            }
            var weapon = player.GetCurrentWeapon();
            if (weapon == null || weapon.m_shared.m_skillType != Skills.SkillType.Spears || weapon.m_shared.m_attack == null)
            {
                Refuse(player, "Needs a spear");
                return;
            }
            if (player.InAttack() || player.IsStaggering() || player.InDodge())
            {
                return;
            }
            // Ground only (decision 5).
            if (!player.IsOnGround() || player.IsSwimming())
            {
                Refuse(player, "Needs solid ground");
                return;
            }
            int level = SkillBar.LevelOf(player, skill.Id);
            float eitr = SkillBar.CostOf(player, skill);
            float stamina = weapon.m_shared.m_attack.m_attackStamina * Value(skill, level, "stamina_pct", 100f) / 100f;
            if (eitr > 0f && !player.HaveEitr(eitr))
            {
                Refuse(player, "Not enough eitr");
                return;
            }
            if (stamina > 0f && !player.HaveStamina(stamina))
            {
                player.Message(MessageHud.MessageType.Center, "$msg_staminarequired");
                return;
            }
            float length = Value(skill, level, "length_m", 12f);
            float speed = Mathf.Max(1f, Value(skill, level, "speed_mps", 32f));
            Vector3 aim = GameCamera.instance ? GameCamera.instance.transform.forward : player.transform.forward;
            var probed = Probe(player, aim, length, Extension);
            if (probed.Plan.EndIndex <= 0)
            {
                Refuse(player, "No room to dash");
                return;
            }

            // A thrust's damage (the spear's damage, the skill's roll, the thrust's own multiplier), as God's Rebuke's bash.
            var dmg = weapon.GetDamage();
            float thrust = (dmg.m_damage + dmg.m_blunt + dmg.m_slash + dmg.m_pierce + dmg.m_fire + dmg.m_frost + dmg.m_lightning + dmg.m_poison + dmg.m_spirit)
                           * player.GetRandomSkillFactor(Skills.SkillType.Spears) * weapon.m_shared.m_attack.m_damageMultiplier;
            float pct = Value(skill, level, "weapon_damage_pct", 110f);
            var strike = new Strike
            {
                Level = level,
                Thrust = thrust,
                Pct = pct,
                // All lightning (decision 6).
                Lightning = ActiveSkillRules.ShareOfShot(thrust, pct, SkillBar.DamageMultiplier()),
                Width = Value(skill, level, "width_m", 0.75f),
                // The thrust's own push; no extra effect (decision 6).
                Push = weapon.m_shared.m_attackForce,
                Weapon = weapon
            };
            if (!Start(player, probed, speed, strike))
            {
                return;
            }
            player.UseEitr(eitr);
            player.UseStamina(stamina);
            s_cooldownTotal = Value(skill, level, "cooldown_s", 10f);
            s_cooldownUntil = Time.time + s_cooldownTotal;
            var plan = probed.Plan;
            Jotunn.Logger.LogInfo($"Orlog: Thunderstride (rank {level}): {eitr:0.##} eitr, {stamina:0.#} stamina; {N(probed.Samples[plan.EndIndex].Distance)} of {N(length)} m " +
                                  $"at {N(speed)} m/s ({(plan.Stop == StrideStop.Length ? "its length" : "stopped: " + plan.Stop + (plan.Stop == StrideStop.Wall ? " by " + probed.Blocker : ""))}" +
                                  $"{(plan.MovedOffCreature ? ", moved off a creature" : "")}); {pct:0}% of a thrust {thrust:0.#} = {strike.Lightning:0.#} lightning per enemy; " +
                                  $"{s_cooldownTotal:0.#} s cooldown.");
        }

        // ------------------------------------------------------------ the dash

        /// <summary>
        ///     Starts the dash along a probed line's plan at <paramref name="speed" /> m/s, with a strike (the skill) or
        ///     without (the movement prototype). Returns false when it can't move at all.
        /// </summary>
        internal static bool Start(Player player, Probed probed, float speed, Strike strike)
        {
            int end = probed.Plan.EndIndex;
            if (end <= 0 || Dashing)
            {
                return false;
            }
            s_points.Clear();
            for (int i = 0; i <= end; i++)
            {
                s_points.Add(probed.Points[i]);
            }
            float distance = probed.Samples[end].Distance;
            s_duration = distance / Mathf.Max(1f, speed);
            s_started = Time.fixedTime;
            s_player = player;
            s_strike = strike;
            s_lastCarried = s_points[0];
            player.transform.rotation = Quaternion.LookRotation(probed.Direction);
            player.SetLookDir(probed.Direction);
            // Through creatures and players: only the layers this dash adds are taken off again at the end, so another
            // skill's own exclusion (God's Rebuke's) is never undone by it.
            if (player.m_collider)
            {
                s_excludedBefore = player.m_collider.excludeLayers;
                s_addedLayers = GodsRebukeLayers.Characters & ~s_excludedBefore.value;
                player.m_collider.excludeLayers = s_excludedBefore | GodsRebukeLayers.Characters;
                s_collisionOff = true;
            }
            // The look on every game (decisions 8 and 9): the bolt along these points, the player hidden meanwhile.
            ThunderstrideLook.Send(player, s_points, s_duration);
            return true;
        }

        /// <summary>Where the dash is after <paramref name="t" /> (0 to 1) of its time, along the planned points.</summary>
        private static Vector3 At(float t)
        {
            if (s_points.Count == 1)
            {
                return s_points[0];
            }
            float f = Mathf.Clamp01(t) * (s_points.Count - 1);
            int i = Mathf.Min(s_points.Count - 2, Mathf.FloorToInt(f));
            return Vector3.Lerp(s_points[i], s_points[i + 1], f - i);
        }

        /// <summary>
        ///     Each frame (OrlogPlugin.Update): a dash the physics step never carried (the patch missing after a game
        ///     update) or that overran its time is ended here, so collisions always come back.
        /// </summary>
        public static void Tick()
        {
            if (s_player && Time.fixedTime - s_started > s_duration + Overrun)
            {
                Jotunn.Logger.LogWarning("Orlog: Thunderstride overran its time; ended from the frame update (is the Humanoid.CustomFixedUpdate patch working?).");
                Finish(false);
            }
        }

        /// <summary>
        ///     Strikes every enemy within the strike's width of the stretch just travelled, once a dash (decision 6):
        ///     creatures only, lightning, the thrust's push. A creature run by another player's game takes it through the
        ///     game's own damage message.
        /// </summary>
        private static void Sweep(Player player, Vector3 from, Vector3 to)
        {
            var strike = s_strike;
            if (strike == null)
            {
                return;
            }
            Vector3 lift = Vector3.up * 0.9f;
            int n = Physics.OverlapCapsuleNonAlloc(from + lift, to + lift, strike.Width, s_sweep, HitMask, QueryTriggerInteraction.Ignore);
            Vector3 dir = Vector3.ProjectOnPlane(to - from, Vector3.up);
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : player.transform.forward;
            for (int k = 0; k < n; k++)
            {
                var target = s_sweep[k] ? s_sweep[k].GetComponentInParent<Character>() : null;
                if (!target || target == player || target.IsPlayer() || target.IsDead() || strike.Hit.Contains(target) || !BaseAI.IsEnemy(player, target))
                {
                    continue;
                }
                strike.Hit.Add(target);
                var hit = new HitData();
                hit.m_damage.m_lightning = strike.Lightning;
                hit.m_point = target.GetCenterPoint();
                hit.m_dir = dir;
                hit.m_pushForce = strike.Push;
                hit.m_skill = Skills.SkillType.Spears;
                hit.m_hitType = HitData.HitType.PlayerHit;
                hit.m_blockable = true;
                hit.m_dodgeable = true;
                hit.m_toolTier = strike.Weapon != null ? (short)strike.Weapon.m_shared.m_toolTier : (short)0;
                hit.SetAttacker(player);
                target.Damage(hit);
            }
        }

        /// <summary>Ends the dash where it stands (or at its end) and gives back collisions.</summary>
        private static void Finish(bool atEnd)
        {
            var player = s_player;
            var strike = s_strike;
            s_player = null;
            s_strike = null;
            if (!player)
            {
                s_collisionOff = false;
                return;
            }
            Safe.Run("end Thunderstride", () =>
            {
                if (atEnd && s_points.Count > 0 && player.m_body)
                {
                    Vector3 end = s_points[s_points.Count - 1];
                    if (strike != null)
                    {
                        Sweep(player, s_lastCarried, end);
                    }
                    player.m_body.position = end;
                    player.transform.position = end;
                    player.m_body.velocity = Vector3.zero;
                    player.m_maxAirAltitude = end.y;
                }
                if (s_collisionOff && player.m_collider)
                {
                    player.m_collider.excludeLayers = player.m_collider.excludeLayers.value & ~s_addedLayers;
                }
                int hits = strike?.Hit.Count ?? 0;
                if (hits > 0 && strike.Weapon != null)
                {
                    // The spear wears once a dash (decision 6), as one thrust that hits; the skill rises as for one.
                    if (strike.Weapon.m_shared.m_useDurability)
                    {
                        strike.Weapon.m_durability = Mathf.Max(0f, strike.Weapon.m_durability - strike.Weapon.m_shared.m_useDurabilityDrain);
                    }
                    player.RaiseSkill(Skills.SkillType.Spears, 1f);
                }
                Vector3 first = s_points.Count > 0 ? s_points[0] : player.transform.position;
                Jotunn.Logger.LogInfo($"Orlog: Thunderstride ended {(atEnd ? "at its end" : "early")} after {N(Time.fixedTime - s_started)} s, " +
                                      $"{N(Vector3.Distance(first, player.transform.position))} m from its start" +
                                      (strike != null ? $"; struck {hits} enem{(hits == 1 ? "y" : "ies")}." : " (prototype, no strike)."));
            });
            s_collisionOff = false;
        }

        /// <summary>
        ///     Carries the dashing local player along the line after the game's own movement each physics step, and strikes
        ///     what the stretch passed. Game: Humanoid.CustomFixedUpdate (postfix, after Character's own movement; reads and
        ///     moves only the local player while dashing).
        /// </summary>
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.CustomFixedUpdate))]
        private static class Carry
        {
            [HarmonyPostfix]
            private static void Postfix(Humanoid __instance)
            {
                if (!s_player || __instance != s_player)
                {
                    return;
                }
                Safe.Run("carry Thunderstride", () =>
                {
                    var player = s_player;
                    if (player != Player.m_localPlayer || player.IsDead() || player.IsTeleporting() || !player.m_body)
                    {
                        Finish(false);
                        return;
                    }
                    float elapsed = Time.fixedTime - s_started;
                    if (elapsed >= s_duration)
                    {
                        Finish(true);
                        return;
                    }
                    Vector3 p = At(s_duration > 0f ? elapsed / s_duration : 1f);
                    Sweep(player, s_lastCarried, p);
                    s_lastCarried = p;
                    player.m_body.position = p;
                    player.m_body.velocity = Vector3.zero;
                    player.m_maxAirAltitude = p.y;
                });
            }
        }

        /// <summary>
        ///     Untouchable during the dash (decision 4): the game's own dodge rule, so every hit a dodge roll avoids misses.
        ///     Game: Player.IsDodgeInvincible (postfix, only the local player while dashing).
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.IsDodgeInvincible))]
        private static class Untouchable
        {
            private static void Postfix(Player __instance, ref bool __result)
            {
                if (!__result && s_player && __instance == s_player)
                {
                    __result = true;
                }
            }
        }

        // ------------------------------------------------------------ the prototype command

        /// <summary>
        ///     <c>orlog_stride [length] [seconds] [step] [extension]</c>: dash where the camera faces with these settings
        ///     (kept for the next use), or <c>orlog_stride show</c> to draw the planned line without moving. A key can be
        ///     bound with the game's own <c>bind</c> (e.g. <c>bind g orlog_stride</c>). Cheat, this session only.
        /// </summary>
        internal sealed class StrideCommand : ConsoleCommand
        {
            public override string Name => "orlog_stride";
            public override string Help => "Orlog: Thunderstride's movement prototype: orlog_stride [length m] [seconds] [step m] [extension m] dashes where the camera faces; " +
                                           "orlog_stride show only draws the line. Bind a key: bind g orlog_stride";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = Player.m_localPlayer;
                if (!player)
                {
                    return;
                }
                bool show = args.Length > 0 && args[0].Equals("show", System.StringComparison.OrdinalIgnoreCase);
                if (!show)
                {
                    if (args.Length > 0) Length = Mathf.Clamp(F(args[0], Length), 0.5f, 40f);
                    if (args.Length > 1) Seconds = Mathf.Clamp(F(args[1], Seconds), 0.02f, 3f);
                    if (args.Length > 2) StepAllowance = Mathf.Clamp(F(args[2], StepAllowance), 0f, 2f);
                    if (args.Length > 3) Extension = Mathf.Clamp(F(args[3], Extension), 0f, 10f);
                }
                if (Dashing)
                {
                    Say("Already dashing.");
                    return;
                }
                if (!show && (!player.IsOnGround() || player.IsSwimming() || player.InAttack() || player.IsDead()))
                {
                    Say("Thunderstride needs you standing on the ground (not jumping, falling, swimming or attacking).");
                    return;
                }
                Vector3 aim = GameCamera.instance ? GameCamera.instance.transform.forward : player.transform.forward;
                var probed = Probe(player, aim, Length, Extension);
                var plan = probed.Plan;
                float went = probed.Samples[plan.EndIndex].Distance;
                StrideLine.Draw(probed);
                string why = plan.Stop == StrideStop.Length ? "ran its length" : "stopped: " + plan.Stop + (plan.Stop == StrideStop.Wall ? " (" + probed.Blocker + ")" : "");
                string report = $"Thunderstride {(show ? "line" : "dash")}: {N(Length)} m in {N(Seconds)} s (step {N(StepAllowance)} m, extension {N(Extension)} m): " +
                                $"{N(went)} m, {why}{(plan.MovedOffCreature ? ", moved off a creature" : "")}; " +
                                $"height {N(probed.Points[0].y)} -> {N(probed.Points[plan.EndIndex].y)}.";
                if (!show && !Start(player, probed, Length / Mathf.Max(0.02f, Seconds), null))
                {
                    report += " No room to move.";
                }
                Say(report);
            }

            private static float F(string s, float fallback)
            {
                return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
            }

            private static void Say(string text)
            {
                global::Console.instance?.Print(text);
                Jotunn.Logger.LogInfo("Orlog: " + text);
            }
        }

        /// <summary>The prototype's line on the ground for a few seconds: green where it goes, red where it stops, grey past it.</summary>
        private sealed class StrideLine : MonoBehaviour
        {
            private const float Life = 4f;
            private float m_until;

            public static void Draw(Probed probed)
            {
                var material = BowSkills.ForkLine.Material();
                if (!material)
                {
                    return;
                }
                var go = new GameObject("Orlog_StrideLine");
                go.AddComponent<StrideLine>().m_until = Time.time + Life;
                int end = probed.Plan.EndIndex;
                int stop = probed.Plan.StopIndex;
                int last = stop >= 0 ? stop : probed.LengthIndex;
                Part(go, material, probed.Points, 0, end, Color.green);
                if (last > end)
                {
                    Part(go, material, probed.Points, end, last, stop >= 0 ? Color.red : new Color(1f, 0.6f, 0f));
                }
                if (probed.Points.Length - 1 > last)
                {
                    Part(go, material, probed.Points, last, probed.Points.Length - 1, Color.grey);
                }
            }

            private static void Part(GameObject parent, Material material, Vector3[] points, int from, int to, Color colour)
            {
                var go = new GameObject("part");
                go.transform.SetParent(parent.transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.useWorldSpace = true;
                line.startWidth = line.endWidth = 0.08f;
                line.startColor = line.endColor = colour;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.positionCount = to - from + 1;
                for (int i = from; i <= to; i++)
                {
                    line.SetPosition(i - from, points[i] + Vector3.up * 0.1f);
                }
            }

            private void Update()
            {
                if (Time.time > m_until)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
