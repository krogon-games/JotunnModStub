using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     God's Rebuke's shield bash, drawn by code (Krogon, 2026-12-04, <c>docs/handoffs/claude-adoring-darwin-0nriyi.md</c>
    ///     decision 13: "Code-drawn bash"; the game has no shield bash). On top of whatever the animator posed this frame (the
    ///     block pose during the stance), the spine turns the left shoulder and shield forward and leans in, and the shield
    ///     arm swings forward with it: a wind-up, a fast shove and an ease back (<see cref="ActiveSkillRules.BashPose" />).
    ///     It runs in <c>LateUpdate</c>, after the animator and its IK, on the bones the game's humanoid avatar names
    ///     (<c>Utils.GetBoneTransform</c>, as the game finds the head). Every game that draws the player runs it.
    ///     The speed and the angles can be tried in game with <c>orlog_bashpose</c> (session only).
    /// </summary>
    internal sealed class RebukeBash : MonoBehaviour
    {
        /// <summary>The whole bash, seconds (decision 13: "about 0.4 s").</summary>
        public static float Duration = 0.4f;
        /// <summary>The wind-up's share of the bash.</summary>
        public static float WindUp = 0.3f;
        /// <summary>How far the shoulders turn the shield side forward at the full shove, degrees.</summary>
        public static float Twist = 35f;
        /// <summary>How far the body leans in at the full shove, degrees.</summary>
        public static float Lean = 15f;
        /// <summary>How far the shield arm swings forward (out from the chest) at the full shove, degrees.</summary>
        public static float Arm = 40f;

        private Character m_character;
        private Transform m_spine;
        private Transform m_arm;
        private float m_start = -10f;
        private bool m_failed;

        /// <summary>Starts a bash on this character's game (adds the component if needed).</summary>
        public static void Play(Character character)
        {
            if (!character)
            {
                return;
            }
            var bash = character.GetComponent<RebukeBash>() ?? character.gameObject.AddComponent<RebukeBash>();
            bash.m_start = Time.time;
        }

        private void Awake()
        {
            m_character = GetComponent<Character>();
        }

        private void LateUpdate()
        {
            if (m_failed)
            {
                return;
            }
            float t = (Time.time - m_start) / Mathf.Max(0.05f, Duration);
            if (t <= 0f || t >= 1f)
            {
                return;
            }
            try
            {
                if (!m_spine && m_character && m_character.m_animator)
                {
                    m_spine = Utils.GetBoneTransform(m_character.m_animator, HumanBodyBones.Spine);
                    m_arm = Utils.GetBoneTransform(m_character.m_animator, HumanBodyBones.LeftUpperArm);
                    if (!m_spine)
                    {
                        m_failed = true;
                        Jotunn.Logger.LogWarning("Orlog: God's Rebuke's bash found no spine bone on " + m_character.m_name + ".");
                        return;
                    }
                }
                if (!m_spine)
                {
                    return;
                }
                float a = ActiveSkillRules.BashPose(t, WindUp);
                var body = m_character.transform;
                // Positive yaw brings the left (shield) shoulder forward; positive pitch about the right axis leans forward.
                m_spine.rotation = Quaternion.AngleAxis(Twist * a, body.up) * Quaternion.AngleAxis(Lean * Mathf.Max(0f, a), body.right) * m_spine.rotation;
                if (m_arm)
                {
                    // Forward and up, out from the chest: a negative turn about the body's right axis swings a hanging arm
                    // forward. (A turn about the up axis swung the shield across the body, towards the player: play-test
                    // proto-6, 2026-12-04.)
                    m_arm.rotation = Quaternion.AngleAxis(-Arm * a, body.right) * m_arm.rotation;
                }
            }
            catch (System.Exception ex)
            {
                m_failed = true;
                Safe.Report("draw God's Rebuke's bash", ex);
            }
        }
    }
}
