using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Odin's Dance held: channelled like Diablo 2's Whirlwind (Krogon's play-test, 2026-12-04, step proto-2, decisions
    ///     19-21 of <c>docs/handoffs/claude-adoring-darwin-0nriyi.md</c>: "the character does the initial windup of the spin,
    ///     and then continues spinning as long as the right click is pressed down, channeling ... movement enabled using the
    ///     normal player movement controls of W A S D"; "65% of normal speed"; "Per turn").
    ///     <para>
    ///         The spin's clip plays its wind-up and its turn up to the hit. While the skill button is held, the clip then
    ///         holds the pose of that moment (spear out) and the body keeps turning by code, at the clip's own spin speed
    ///         (its quickest whole turn of the hips, measured as it played: <see cref="ActiveSkillRules.SpinLoop" />,
    ///         <see cref="ActiveSkillRules.DanceSpinRate" />): the hips bone, and so the whole skeleton with the spear and
    ///         shield, turns about the body after the animator has posed it. Each whole turn sweeps every enemy in reach
    ///         once (the attack's own hit, triggered by code). On release, or out of eitr or stamina, the turn in progress
    ///         finishes, and the clip plays on from the held pose to its end.
    ///     </para>
    ///     <para>
    ///         Looping a stretch of the clip (the first builds) could never be smooth: the clip slows round its hit, so every
    ///         loop held a stall, and every jump back a snap (Krogon's videos, 2026-12-04: "needs smoothing out"; "nothing
    ///         looks smooth").
    ///     </para>
    ///     <para>
    ///         Every game runs this on its own copy of the player: the player publishes "Odin's Dance, held" on its network
    ///         object (<see cref="SpearSkills.LookKey" /> = <see cref="HeldLook" />). Only the player's own game pays (the
    ///         dance's eitr and a thrust's stamina per turn, paid as each turn starts) and hits; the attack's movement factor
    ///         is held at the dance's walk while spinning (the clip's own "stop moving" event would plant the feet).
    ///     </para>
    /// </summary>
    internal sealed class DanceLoop : MonoBehaviour
    {
        public const int HeldLook = 5;
        private const int MaxSamples = 512;

        /// <summary>Session only (<c>orlog_dancespin</c>): the spin's speed in degrees a second; 0 = the clip's own.</summary>
        public static float SpinOverride;

        /// <summary>Session only (<c>orlog_dancehold</c>): how far past the hit (share of the clip) the held pose is.</summary>
        public static float HoldAfterHit = 0.01f;

        /// <summary>Session only (<c>orlog_dancedamage</c>): each held turn's share of the spin's damage and wear, percent; 0 = the table's <c>held_turn_pct</c>.</summary>
        public static float DamageOverride;

        /// <summary>Set each frame from the player's network object (<see cref="SpearSkills.Tick" />).</summary>
        public bool Held;

        private Character m_character;
        private Animator m_animator;
        private Transform m_hips;
        private int m_layer = -1;
        private int m_state;
        private float m_hitTime = -1f;
        private readonly float[] m_times = new float[MaxSamples];
        private readonly float[] m_yaws = new float[MaxSamples];
        private int m_count;
        private float m_lastYawRaw;
        private float m_yaw;
        private float m_peakRate;
        private float m_peakSign = 1f;

        // The held spin.
        private bool m_spinning;
        private float m_holdTime;
        private float m_spinRate;
        private float m_spinDir;
        private float m_spin;
        private float m_spinFor;
        private bool m_paidTurn;
        private float m_turnShare = 1f;
        private float m_wearDue;
        private bool m_spent;
        private int m_turns;
        private bool m_logged;

        private void Awake()
        {
            m_character = GetComponent<Character>();
            var anim = GetComponentInChildren<CharacterAnimEvent>();
            m_animator = anim ? anim.m_animator : GetComponentInChildren<Animator>();
            m_hips = m_animator ? Utils.GetBoneTransform(m_animator, HumanBodyBones.Hips) : null;
        }

        private bool Local => m_character && m_character == Player.m_localPlayer;

        /// <summary>The clip passed its hit's moment (on this game's copy of the player): note where and on which state.</summary>
        internal void OnHit()
        {
            if (!m_animator || m_hitTime >= 0f)
            {
                return;
            }
            for (int layer = 0; layer < m_animator.layerCount; layer++)
            {
                if (!AttackState(layer, out var info))
                {
                    continue;
                }
                m_layer = layer;
                m_state = info.fullPathHash;
                m_hitTime = Mathf.Min(info.normalizedTime, 0.98f);
                return;
            }
        }

        private bool AttackState(int layer, out AnimatorStateInfo info)
        {
            if (m_animator.IsInTransition(layer))
            {
                info = m_animator.GetNextAnimatorStateInfo(layer);
                if (info.tagHash == Humanoid.s_animatorTagAttack)
                {
                    return true;
                }
            }
            info = m_animator.GetCurrentAnimatorStateInfo(layer);
            return info.tagHash == Humanoid.s_animatorTagAttack;
        }

        private void Update()
        {
            try
            {
                Step(Time.deltaTime);
                KeepWalking();
            }
            catch (System.Exception ex)
            {
                Safe.Report("spin Odin's Dance", ex);
                StopSpinning();
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            try
            {
                KeepWalking();
                // After the animator has posed the body: turn the whole skeleton (from the hips) by the held spin.
                if (m_spinning && m_hips && m_character)
                {
                    m_hips.rotation = Quaternion.AngleAxis(m_spinDir * m_spin, m_character.transform.up) * m_hips.rotation;
                }
            }
            catch (System.Exception ex)
            {
                Safe.Report("turn Odin's Dance", ex);
                StopSpinning();
                enabled = false;
            }
        }

        /// <summary>The local player: while spinning, the dance's attack moves at the dance's walk, turning freely.</summary>
        private void KeepWalking()
        {
            if (!(Held || m_spinning) || !(m_character is Player player) || !Local || !player.InAttack())
            {
                return;
            }
            var attack = player.m_currentAttack;
            var shot = SkillButton.For(attack);
            if (shot == null || !ActiveSkillRules.IsOdinsDance(shot.Skill.Id))
            {
                return;
            }
            var v = SkillBar.ValuesFor(Attributes.ClassOf(player));
            float move = v != null && v.Has(shot.Skill.Id, "move_pct") ? v.Get(shot.Skill.Id, "move_pct", shot.Level) / 100f : 0.65f;
            attack.m_speedFactor = move;
            attack.m_speedFactorRotation = 1f;
        }

        private void Reset()
        {
            StopSpinning();
            m_layer = -1;
            m_hitTime = -1f;
            m_count = 0;
            m_peakRate = 0f;
            m_spent = false;
            m_turns = 0;
        }

        private void StopSpinning()
        {
            m_spinning = false;
            m_spin = 0f;
            m_spinFor = 0f;
            m_paidTurn = false;
        }

        private void Step(float dt)
        {
            if (!m_animator)
            {
                return;
            }
            int layer = m_layer;
            AnimatorStateInfo info = default;
            bool inState = false;
            if (layer >= 0 && layer < m_animator.layerCount)
            {
                inState = AttackState(layer, out info) && info.fullPathHash == m_state;
            }
            else
            {
                for (int l = 0; l < m_animator.layerCount && !inState; l++)
                {
                    inState = AttackState(l, out info);
                }
            }
            if (!inState)
            {
                if (m_count > 0 || m_hitTime >= 0f || m_spinning)
                {
                    Reset();
                }
                return;
            }
            float time = info.normalizedTime;
            if (!m_spinning)
            {
                Record(time);
            }
            bool wantSpin = Held && !m_spent;
            if (!m_spinning)
            {
                if (!wantSpin || m_hitTime < 0f || time < m_hitTime + HoldAfterHit)
                {
                    return;
                }
                StartSpinning(info);
                if (!m_spinning)
                {
                    return;
                }
            }
            // Hold the clip at the hit's pose (the animator moves on from it by one frame each update; nothing in between
            // fires, the hit itself lies before it) and turn.
            m_animator.Play(m_state, m_layer, m_holdTime);
            float before = m_spin;
            m_spinFor += dt;
            m_spin += m_spinRate * ActiveSkillRules.DanceSpinRamp(m_spinFor) * dt;
            int done = ActiveSkillRules.WholeTurns(before, m_spin);
            if (done <= 0)
            {
                return;
            }
            // A whole turn: its sweep (the player's own game, a paid turn), then the next turn or the end.
            if (Local && m_paidTurn)
            {
                Sweep(((Player)m_character).m_currentAttack);
                m_turns++;
                if (m_turns == 1 || m_turns % 10 == 0)
                {
                    Jotunn.Logger.LogInfo($"Orlog: Odin's Dance held: {m_turns} turn(s) after the first.");
                }
            }
            m_paidTurn = false;
            if (Held && !m_spent && (!Local || (m_paidTurn = PayTurn((Player)m_character))))
            {
                return;
            }
            if (Local && Held)
            {
                m_spent = true;
            }
            // Released (or out of eitr or stamina): the body is back where the clip left it; the clip plays on.
            StopSpinning();
            m_animator.Play(m_state, m_layer, m_holdTime);
        }

        private void StartSpinning(AnimatorStateInfo info)
        {
            if (Local && !PayTurn((Player)m_character))
            {
                m_spent = true;
                return;
            }
            m_paidTurn = Local;
            float clipSeconds = info.length > 0.01f ? info.length : 1f;
            float animSpeed = m_animator.speed > 0.01f ? m_animator.speed : 1f;
            bool turned = ActiveSkillRules.SpinLoop(m_times, m_yaws, m_count, m_hitTime, out float from, out float to);
            float sign = turned ? Mathf.Sign(Sample(to) - Sample(from)) : m_peakSign;
            m_spinDir = sign == 0f ? 1f : sign;
            m_spinRate = SpinOverride > 0f ? SpinOverride : ActiveSkillRules.DanceSpinRate(turned ? to - from : -1f, m_peakRate, clipSeconds, animSpeed);
            m_turnShare = DamageOverride > 0f ? DamageOverride / 100f : HeldTurnShare();
            m_wearDue = 0f;
            m_holdTime = Mathf.Min(m_hitTime + HoldAfterHit, 0.98f);
            m_spin = 0f;
            m_spinFor = 0f;
            m_spinning = true;
            if (Local && !m_logged)
            {
                m_logged = true;
                Jotunn.Logger.LogInfo($"Orlog: Odin's Dance channelled: the spin's hit at {m_hitTime:0.00} of its {clipSeconds:0.00} s clip (speed {animSpeed:0.00}); " +
                                      (turned ? $"its quickest whole turn {from:0.00} → {to:0.00}" : $"no whole turn (peak {m_peakRate:0} ° per clip)") +
                                      $"; held at {m_holdTime:0.00}, turning {m_spinRate:0} ° a second ({(m_spinDir > 0 ? "clockwise" : "anticlockwise")}); " +
                                      $"each turn deals and wears {m_turnShare * 100f:0}% of a spin.");
            }
        }

        /// <summary>
        ///     Each held turn's share of the spin's damage and wear: the table's <c>held_turn_pct</c> (Krogon, 2026-12-05,
        ///     decision 25: "Set to orlog_dancedamage 10"; the held spin turns four times a second).
        /// </summary>
        private float HeldTurnShare()
        {
            var player = m_character as Player;
            var shot = player ? SkillButton.For(player.m_currentAttack) : null;
            var v = player ? SkillBar.ValuesFor(Attributes.ClassOf(player)) : null;
            if (shot == null || v == null || !v.Has(shot.Skill.Id, "held_turn_pct"))
            {
                return 0.1f;
            }
            return Mathf.Clamp(v.Get(shot.Skill.Id, "held_turn_pct", shot.Level) / 100f, 0.01f, 1f);
        }

        /// <summary>
        ///     One held turn's sweep on the player's own game: the attack's own hit at the turn's share of its damage, and the
        ///     spear worn only once a whole spin's worth of turns has added up (the game wears it on every hit that lands).
        /// </summary>
        private void Sweep(Attack attack)
        {
            if (attack == null)
            {
                return;
            }
            var weapon = attack.m_weapon;
            float durability = weapon != null ? weapon.m_durability : 0f;
            m_wearDue += m_turnShare;
            bool wear = m_wearDue >= 1f;
            if (wear)
            {
                m_wearDue -= 1f;
            }
            float multiplier = attack.m_damageMultiplier;
            attack.m_damageMultiplier = multiplier * m_turnShare;
            try
            {
                attack.OnAttackTrigger();
            }
            finally
            {
                attack.m_damageMultiplier = multiplier;
                if (!wear && weapon != null && weapon.m_durability < durability)
                {
                    weapon.m_durability = durability;
                }
            }
        }

        /// <summary>Notes the hips' turn about the body at this moment of the clip (before the hold).</summary>
        private void Record(float time)
        {
            if (!m_hips || !m_character)
            {
                return;
            }
            var body = m_character.transform;
            var flat = Vector3.ProjectOnPlane(m_hips.forward, body.up);
            float raw = flat.sqrMagnitude > 1e-6f ? Vector3.SignedAngle(body.forward, flat, body.up) : m_lastYawRaw;
            if (m_count == 0)
            {
                m_yaw = raw;
            }
            else
            {
                float step = Mathf.DeltaAngle(m_lastYawRaw, raw);
                m_yaw += step;
                float dt = time - m_times[m_count - 1];
                if (dt > 1e-4f && Mathf.Abs(step / dt) > m_peakRate)
                {
                    m_peakRate = Mathf.Abs(step / dt);
                    m_peakSign = Mathf.Sign(step);
                }
            }
            m_lastYawRaw = raw;
            if (m_count >= MaxSamples || (m_count > 0 && time <= m_times[m_count - 1]))
            {
                return;
            }
            m_times[m_count] = time;
            m_yaws[m_count] = m_yaw;
            m_count++;
        }

        private float Sample(float time)
        {
            for (int i = 1; i < m_count; i++)
            {
                if (m_times[i] >= time)
                {
                    float f = (time - m_times[i - 1]) / Mathf.Max(1e-5f, m_times[i] - m_times[i - 1]);
                    return Mathf.Lerp(m_yaws[i - 1], m_yaws[i], f);
                }
            }
            return m_count > 0 ? m_yaws[m_count - 1] : 0f;
        }

        /// <summary>The next turn's cost on the player's own game: the dance's eitr and a thrust's stamina.</summary>
        private static bool PayTurn(Player player)
        {
            var attack = player.m_currentAttack;
            var shot = SkillButton.For(attack);
            if (shot == null || !ActiveSkillRules.IsOdinsDance(shot.Skill.Id))
            {
                return false;
            }
            float eitr = SkillBar.CostOf(player, shot.Skill);
            float stamina = attack.GetAttackStamina();
            if (eitr > 0f && !player.HaveEitr(eitr))
            {
                player.Message(MessageHud.MessageType.Center, "Not enough eitr");
                return false;
            }
            if (stamina > 0f && !player.HaveStamina(stamina))
            {
                return false;
            }
            player.UseEitr(eitr);
            player.UseStamina(stamina);
            return true;
        }
    }
}
