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
    ///         As with Jab's held pokes (<see cref="JabLoop" />), the spin's clip is sent back while the skill button is held:
    ///         the wind-up plays once, then one full turn of the spin loops, and on release the clip plays on to its end. To
    ///         make the loop seamless, this game's copy of the player records how far the hips have turned about the body as
    ///         the clip plays, and the loop jumps back to the moment before the hit where the hips stood exactly one turn
    ///         behind (<see cref="ActiveSkillRules.SpinLoopStart" />); each loop passes the hit once, so the game sweeps every
    ///         enemy in reach once per turn with the dance's own attack. If the clip turns less than a full circle, it falls
    ///         back to a fixed stretch round the hit.
    ///     </para>
    ///     <para>
    ///         Every game runs the loop on its own copy of the player: the player publishes "Odin's Dance, held" on its
    ///         network object (<see cref="SpearSkills.LookKey" /> = <see cref="HeldLook" />). On the player's own game each
    ///         turn after the first pays the dance's eitr and a thrust's stamina (stopping when either runs short), and the
    ///         attack's movement factor is held at the dance's walk (the clip's own "stop moving" event would plant the feet).
    ///     </para>
    /// </summary>
    internal sealed class DanceLoop : MonoBehaviour
    {
        public const int HeldLook = 5;
        private const int MaxSamples = 512;

        /// <summary>Set each frame from the player's network object (<see cref="SpearSkills.Tick" />).</summary>
        public bool Held;

        private Character m_character;
        private Animator m_animator;
        private Transform m_hips;
        private int m_layer = -1;
        private int m_state;
        private float m_hitTime = -1f;
        private float m_loopFrom = -1f;
        private float m_loopTo = -1f;
        private int m_turns;
        private readonly float[] m_times = new float[MaxSamples];
        private readonly float[] m_yaws = new float[MaxSamples];
        private int m_count;
        private float m_lastYawRaw;
        private float m_yaw;
        private bool m_logged;

        private void Awake()
        {
            m_character = GetComponent<Character>();
            var anim = GetComponentInChildren<CharacterAnimEvent>();
            m_animator = anim ? anim.m_animator : GetComponentInChildren<Animator>();
            m_hips = m_animator ? Utils.GetBoneTransform(m_animator, HumanBodyBones.Hips) : null;
        }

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
                if (m_layer >= 0 && (m_layer != layer || m_state != info.fullPathHash))
                {
                    continue;
                }
                m_layer = layer;
                m_state = info.fullPathHash;
                m_hitTime = Mathf.Min(info.normalizedTime, 0.999f);
                return;
            }
        }

        private bool AttackState(int layer, out AnimatorStateInfo info)
        {
            info = m_animator.GetCurrentAnimatorStateInfo(layer);
            if (info.tagHash == Humanoid.s_animatorTagAttack)
            {
                return true;
            }
            if (m_animator.IsInTransition(layer))
            {
                info = m_animator.GetNextAnimatorStateInfo(layer);
                return info.tagHash == Humanoid.s_animatorTagAttack;
            }
            return false;
        }

        private void Update()
        {
            try
            {
                Step();
                KeepWalking();
            }
            catch (System.Exception ex)
            {
                Safe.Report("loop Odin's Dance", ex);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            try
            {
                KeepWalking();
            }
            catch (System.Exception ex)
            {
                Safe.Report("keep Odin's Dance walking", ex);
                enabled = false;
            }
        }

        /// <summary>The local player: while held, the dance's attack moves at the dance's walk, turning freely.</summary>
        private void KeepWalking()
        {
            if (!Held || !(m_character is Player player) || player != Player.m_localPlayer || !player.InAttack())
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
            m_layer = -1;
            m_hitTime = -1f;
            m_loopFrom = -1f;
            m_loopTo = -1f;
            m_turns = 0;
            m_count = 0;
        }

        private void Step()
        {
            if (!m_animator)
            {
                return;
            }
            // Which attack state to follow: the one whose hit was noted, else whatever attack is playing.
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
                    if (AttackState(l, out info))
                    {
                        inState = true;
                        layer = l;
                    }
                }
            }
            if (!inState)
            {
                if (m_count > 0 || m_hitTime >= 0f)
                {
                    Reset();
                }
                return;
            }
            float time = Mathf.Min(info.normalizedTime, 0.999f);
            Record(time);
            if (!Held || m_hitTime < 0f)
            {
                return;
            }
            float back = -1f;
            if (m_loopFrom >= 0f)
            {
                if (time >= m_loopTo)
                {
                    back = m_loopFrom;
                }
            }
            else
            {
                float from = ActiveSkillRules.SpinLoopStart(m_times, m_yaws, m_count, m_hitTime, time, m_yaw, ActiveSkillRules.SpinLoopMinAfter);
                if (from < 0f && time >= Mathf.Min(0.98f, m_hitTime + ActiveSkillRules.SpinLoopAfter))
                {
                    from = Mathf.Max(0.001f, m_hitTime - ActiveSkillRules.SpinLoopBefore);
                }
                if (from >= 0f)
                {
                    m_loopFrom = from;
                    m_loopTo = time;
                    back = from;
                    if (m_character == Player.m_localPlayer && !m_logged)
                    {
                        m_logged = true;
                        Jotunn.Logger.LogInfo($"Orlog: Odin's Dance channelled: the spin's hit at {m_hitTime:0.00} of its clip; it loops {m_loopFrom:0.00} → {m_loopTo:0.00} " +
                                              $"(the hips turned {m_yaw - Sample(m_loopFrom):0}° over it; a full turn is 360°).");
                    }
                }
            }
            if (back < 0f)
            {
                return;
            }
            if (m_character == Player.m_localPlayer && !PayTurn((Player)m_character))
            {
                Held = false;
                return;
            }
            m_animator.Play(m_state, m_layer, back);
            m_turns++;
            if (m_character == Player.m_localPlayer && (m_turns == 1 || m_turns % 10 == 0))
            {
                Jotunn.Logger.LogInfo($"Orlog: Odin's Dance held: {m_turns} turn(s) after the first.");
            }
        }

        /// <summary>Notes the hips' turn about the body at this moment of the clip (first pass only, until the loop is set).</summary>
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
                m_yaw += Mathf.DeltaAngle(m_lastYawRaw, raw);
            }
            m_lastYawRaw = raw;
            if (m_loopFrom >= 0f || m_count >= MaxSamples || (m_count > 0 && time <= m_times[m_count - 1]))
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
                    return m_yaws[i - 1];
                }
            }
            return m_count > 0 ? m_yaws[0] : 0f;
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
