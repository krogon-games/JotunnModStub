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
                var info = m_animator.GetCurrentAnimatorStateInfo(layer);
                if (info.tagHash != Humanoid.s_animatorTagAttack)
                {
                    continue;
                }
                float t = info.normalizedTime % 1f;
                if (m_layer != layer || m_state != info.fullPathHash || m_hitTime < 0f)
                {
                    m_layer = layer;
                    m_state = info.fullPathHash;
                    m_hitTime = t;
                    m_pokes = 0;
                }
                return;
            }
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
            if (!m_animator || m_layer < 0 || m_layer >= m_animator.layerCount)
            {
                if (local)
                {
                    LocalLooping = false;
                }
                return;
            }
            var info = m_animator.GetCurrentAnimatorStateInfo(m_layer);
            if (info.fullPathHash != m_state || info.tagHash != Humanoid.s_animatorTagAttack)
            {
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
            if (!Held || m_animator.IsInTransition(m_layer))
            {
                return;
            }
            float back = ActiveSkillRules.JabLoopRewind(info.normalizedTime % 1f, m_hitTime);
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
            if (local && m_pokes % 10 == 0)
            {
                Jotunn.Logger.LogInfo($"Orlog: Jab held: {m_pokes} pokes in this thrust.");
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
                var loop = character.GetComponent<JabLoop>();
                if (loop)
                {
                    Safe.Run("note Jab's hit moment", loop.OnHit);
                }
            }
        }
    }
}
