using HarmonyLib;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Jab held: short pokes around full reach (Krogon's play-test, 2026-11-30, step jab-2: "The animation should start and
    ///     end as normal but the inbetween when the play is essentially channeling jab - the animation should loop where the
    ///     spear is extended at its furthest to the target and short back and forth, like poking repeatedly instead of doing
    ///     the full swing").
    ///     <para>
    ///         The game fires a melee attack's hit when its clip passes the hit's moment (an animation event:
    ///         <c>CharacterAnimEvent.Hit</c>/<c>OnAttackTrigger</c> → <c>Attack.OnAttackTrigger</c> → <c>DoMeleeAttack</c>,
    ///         every time it is passed). So while Jab is held, the thrust's clip is sent back to just before that moment each
    ///         time the spear starts to come back (<see cref="ActiveSkillRules.JabLoopRewind" />): each pass is a poke, and the
    ///         game deals each poke's hit with the thrust's own attack (Jab's damage share, the streak, wear). On release the
    ///         clip plays on and ends as a normal thrust.
    ///     </para>
    ///     <para>
    ///         Every game runs the loop on its own copy of the player (sending the clip back doesn't sync): the player
    ///         publishes "Jab, held" on its network object (<see cref="SpearSkills.LookKey" /> = 3), each game notes the hit's
    ///         moment when its own copy of the clip passes it, and loops from there. The animation speed syncs by itself.
    ///         On the player's own game each poke after the first pays Jab's eitr and half the thrust's stamina; with too
    ///         little, the loop stops and the thrust ends.
    ///     </para>
    /// </summary>
    internal sealed class JabLoop : MonoBehaviour
    {
        public const int HeldLook = 3;

        /// <summary>
        ///     The pokes' pace, 1 = one poke per 2.5× thrust's time (<see cref="ActiveSkillRules.JabLoopPace" /> by default). Set
        ///     for this session with <c>orlog_jabpace</c>, so Krogon can try paces in game (2026-12-04: "jab still feels super
        ///     fast"); the one he picks becomes the default.
        /// </summary>
        public static float Pace = ActiveSkillRules.JabLoopPace;

        /// <summary>Whether the local player's Jab is looping now (read for the animation speed).</summary>
        public static bool LocalLooping { get; private set; }

        /// <summary>Set each frame from the player's network object (<see cref="SpearSkills.Tick" />).</summary>
        public bool Held;

        private Character m_character;
        private Animator m_animator;
        private int m_layer = -1;
        private int m_state;
        private float m_hitTime = -1f;
        private int m_pokes;
        private bool m_heldThisThrust;
        private bool m_reportedNoHit;

        private void Awake()
        {
            m_character = GetComponent<Character>();
            var anim = GetComponentInChildren<CharacterAnimEvent>();
            m_animator = anim ? anim.m_animator : GetComponentInChildren<Animator>();
        }

        /// <summary>The clip passed its hit's moment (on this game's copy of the player): note where.</summary>
        internal void OnHit()
        {
            if (!m_animator)
            {
                return;
            }
            for (int layer = 0; layer < m_animator.layerCount; layer++)
            {
                // At Jab's speed the hit can come while the animator is still blending into the thrust: then the thrust is
                // the state it is going to, not the one it is in (the game's own InAttack checks both). Krogon's re-test,
                // 2026-12-03: the loop never started ("it actually looks like the animation is still looping in full").
                if (!AttackState(layer, out var info))
                {
                    continue;
                }
                float t = Mathf.Min(info.normalizedTime, 0.999f);
                if (m_layer != layer || m_state != info.fullPathHash || m_hitTime < 0f)
                {
                    m_layer = layer;
                    m_state = info.fullPathHash;
                    m_hitTime = t;
                    m_pokes = 0;
                    m_reportedNoHit = false;
                    if (m_character == Player.m_localPlayer)
                    {
                        Jotunn.Logger.LogInfo($"Orlog: Jab: the thrust's hit comes at {t:0.00} of its clip (animator layer {layer}); held, it loops from {Mathf.Max(0f, t - ActiveSkillRules.JabLoopBefore):0.00} to {t + ActiveSkillRules.JabLoopAfter:0.00}.");
                    }
                }
                return;
            }
            if (m_character == Player.m_localPlayer)
            {
                Jotunn.Logger.LogInfo("Orlog: Jab: the thrust's hit came, but no animator layer was in or entering an attack; it can't loop.");
            }
        }

        /// <summary>The attack state on a layer: the one it is in, or the one it is blending into.</summary>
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
            }
            catch (System.Exception ex)
            {
                Safe.Report("loop Jab's pokes", ex);
                enabled = false;
            }
        }

        private void Step()
        {
            bool local = m_character && m_character == Player.m_localPlayer;
            if (local && Held)
            {
                m_heldThisThrust = true;
            }
            if (!m_animator || m_layer < 0 || m_layer >= m_animator.layerCount)
            {
                if (local)
                {
                    LocalLooping = false;
                    // Held through a whole thrust that never noted its hit: say so once (for the log Krogon sends).
                    if (m_heldThisThrust && !Held && !m_reportedNoHit && m_character is Humanoid h && !h.InAttack())
                    {
                        m_reportedNoHit = true;
                        m_heldThisThrust = false;
                        Jotunn.Logger.LogInfo("Orlog: Jab: a held thrust ended without its hit being noted, so it didn't loop.");
                    }
                }
                return;
            }
            bool inState = AttackState(m_layer, out var info) && info.fullPathHash == m_state;
            if (!inState)
            {
                if (local && m_pokes == 0 && m_heldThisThrust)
                {
                    Jotunn.Logger.LogInfo("Orlog: Jab: the thrust ended before it looped (released, or the clip left the thrust).");
                }
                m_heldThisThrust = false;
                // The thrust is over (or another attack began): a new thrust notes its own hit.
                m_hitTime = -1f;
                m_layer = -1;
                if (local)
                {
                    LocalLooping = false;
                }
                return;
            }
            if (local)
            {
                // The first thrust plays at Jab's speed; the pokes after it at the loop's (ActiveSkillRules.JabLoopSpeedScale).
                LocalLooping = Held && m_pokes > 0;
            }
            if (!Held)
            {
                return;
            }
            // The thrust's clip doesn't loop: its time runs 0 to 1 (and past 1 once it's over).
            float time = Mathf.Min(info.normalizedTime, 0.999f);
            float back = ActiveSkillRules.JabLoopRewind(time, m_hitTime);
            // Once past the hit, the game blending out of the thrust also sends it back (Krogon's log, 2026-12-04: the
            // thrust ended before the loop's moment came).
            if (back < 0f && time >= m_hitTime && m_animator.IsInTransition(m_layer)
                && m_animator.GetCurrentAnimatorStateInfo(m_layer).fullPathHash == m_state)
            {
                back = ActiveSkillRules.JabLoopStart(m_hitTime);
            }
            if (back < 0f)
            {
                return;
            }
            if (local && !PayPoke((Player)m_character))
            {
                Held = false;
                LocalLooping = false;
                return;
            }
            m_animator.Play(m_state, m_layer, back);
            m_pokes++;
            if (local && (m_pokes == 1 || m_pokes % 10 == 0))
            {
                Jotunn.Logger.LogInfo($"Orlog: Jab held: {m_pokes} pokes in this thrust (animation speed {m_animator.speed:0.00}).");
            }
        }

        /// <summary>The next poke's cost on the player's own game: Jab's eitr and the thrust's (halved) stamina.</summary>
        private static bool PayPoke(Player player)
        {
            var attack = player.m_currentAttack;
            var shot = SkillButton.For(attack);
            if (shot == null || !ActiveSkillRules.Thrusts(shot.Skill.Id) || ActiveSkillRules.IsImpale(shot.Skill.Id))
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

        /// <summary>
        ///     Notes the hit's moment of every player's thrust on this game. Game: <c>CharacterAnimEvent.Hit</c> and
        ///     <c>OnAttackTrigger</c> (prefixes, read only; the game's code always runs).
        /// </summary>
        [HarmonyPatch]
        private static class HitMoment
        {
            [HarmonyPrefix]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Hit))]
            private static void OnHit(CharacterAnimEvent __instance)
            {
                Note(__instance);
            }

            [HarmonyPrefix]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.OnAttackTrigger))]
            private static void OnTrigger(CharacterAnimEvent __instance)
            {
                Note(__instance);
            }

            private static void Note(CharacterAnimEvent anim)
            {
                var character = anim ? anim.m_character : null;
                if (!(character is Player))
                {
                    return;
                }
                // God's Rebuke's bash lands at its swing's hit moment (decision 29).
                Safe.Run("land God's Rebuke's bash", () => GodsRebuke.OnHitMoment(character));
                var loop = character.GetComponent<JabLoop>();
                if (loop)
                {
                    Safe.Run("note Jab's hit moment", loop.OnHit);
                }
                var dance = character.GetComponent<DanceLoop>();
                if (dance)
                {
                    Safe.Run("note Odin's Dance's hit moment", dance.OnHit);
                }
            }
        }
    }
}
