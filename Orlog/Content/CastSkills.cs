using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Skills cast from their slot's hotkey (roadmap C5). Inner Sight: every enemy within the skill's radius is marked
    ///     for the skill's duration (<see cref="InnerSightName" />, a status effect on the creature, added through the game's
    ///     own message so the creature owner's game has it) and takes more damage there: 5% at level 1, +1% per level
    ///     (<c>InnerSightDamageBase</c>, <c>InnerSightDamagePerLevel</c>); the % travels as the mark's item level. The
    ///     caster sees the marked creatures glow (a light on their own game only). Plays the game's "gpower" animation;
    ///     that animation's event (<c>CharacterAnimEvent.GPower</c>) would also switch on the Forsaken power
    ///     (<c>Player.ActivateGuardianPower</c>), so <see cref="NoPowerFromCast" /> skips that while our gesture plays.
    /// </summary>
    internal static class CastSkills
    {
        public const string InnerSightName = "Orlog_InnerSight";
        public static readonly int InnerSightHash = InnerSightName.GetStableHashCode();

        private static readonly List<Character> s_inRange = new List<Character>();

        /// <summary>
        ///     Until when the "gpower" gesture playing is ours (a cast), not the Forsaken power's. Longer than the
        ///     gesture's animation event; cleared when the event comes or the player starts their power themselves.
        /// </summary>
        private static float s_ourGestureUntil;
        private const float GestureSeconds = 3f;

        public static void RegisterStatusEffects()
        {
            var mark = ScriptableObject.CreateInstance<InnerSightMark>();
            mark.name = InnerSightName;
            mark.m_name = "Inner Sight";
            mark.m_ttl = 8f;
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(mark, false));
        }

        /// <summary>Inner Sight's mark; the game copies status effects field by field, so each mark keeps its own %.</summary>
        internal sealed class InnerSightMark : SE_Stats
        {
            public float ExtraDamagePercent;
        }

        /// <summary>The % sent in the mark's item level (an int), in hundredths so admin settings like 0.5 per level survive.</summary>
        public static int ToItemLevel(float percent)
        {
            return Mathf.RoundToInt(percent * 100f);
        }

        /// <summary>The game's Forsaken-power raise as a cast's gesture, without starting the power.</summary>
        public static void PlayGesture(Player player)
        {
            player.m_zanim.SetTrigger("gpower");
            s_ourGestureUntil = Time.time + GestureSeconds;
        }

        public static void Cast(Player player, Rules.SkillTable.Skill skill, int level, float cost)
        {
            if (skill.Id == Rules.ValkyrieRules.SkillId)
            {
                ValkyrieSummon.Cast(player, skill, level, cost);
                return;
            }
            if (skill.Id != "InnerSight")
            {
                return;
            }
            var v = SkillBar.ValuesFor(Attributes.ClassOf(player));
            if (v == null)
            {
                return;
            }
            if (cost > 0f && !player.HaveEitr(cost))
            {
                player.Message(MessageHud.MessageType.Center, "Not enough eitr");
                return;
            }
            player.UseEitr(cost);
            PlayGesture(player);
            float radius = v.Get(skill.Id, "radius_yards", level) * Rules.ActiveSkillRules.MetresPerYard;
            float seconds = v.Get(skill.Id, "duration_s", level);
            s_inRange.Clear();
            Character.GetCharactersInRange(player.transform.position, radius, s_inRange);
            int marked = 0;
            foreach (var target in s_inRange)
            {
                if (!target || target == player || target.IsPlayer() || target.IsDead() || !BaseAI.IsEnemy(player, target))
                {
                    continue;
                }
                // The seconds travel as the skill level; Duration (BowSkills) sets the time from it.
                // The % travels as the item level; Duration (BowSkills) stores it on the mark.
                target.GetSEMan().AddStatusEffect(InnerSightHash, true, ToItemLevel(SkillBar.InnerSightPercent(level)), seconds);
                Glow.Add(target, seconds);
                marked++;
            }
            player.Message(MessageHud.MessageType.TopLeft, $"Inner Sight: {marked} marked");
        }

        /// <summary>The player starts their Forsaken power themselves: the next gesture event is the power's.</summary>
        [HarmonyPatch(typeof(Player), nameof(Player.StartGuardianPower))]
        private static class PowerStarted
        {
            private static void Postfix(Player __instance, bool __result)
            {
                if (__result && __instance == Player.m_localPlayer)
                {
                    s_ourGestureUntil = 0f;
                }
            }
        }

        /// <summary>
        ///     The "gpower" gesture's animation event activates the Forsaken power (Krogon, 2026-11-15: Inner Sight on F1
        ///     "uses the boss power as well"). While the gesture is a cast's, skip it once; the power keeps its cooldown.
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.ActivateGuardianPower))]
        private static class NoPowerFromCast
        {
            private static bool Prefix(Player __instance, ref bool __result)
            {
                if (__instance != Player.m_localPlayer || Time.time >= s_ourGestureUntil)
                {
                    return true;
                }
                s_ourGestureUntil = 0f;
                __result = false;
                Jotunn.Logger.LogInfo("Orlog: a cast's gesture didn't trigger the Forsaken power.");
                return false;
            }
        }

        /// <summary>Marked creatures take more damage, on the game that owns them (where the hit is applied).</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class MoreDamage
        {
            private static void Prefix(Character __instance, HitData __1)
            {
                if (__1 == null || !__instance || __instance.IsPlayer())
                {
                    return;
                }
                Safe.Run("apply Inner Sight", () =>
                {
                    var mark = __instance.GetSEMan()?.GetStatusEffect(InnerSightHash) as InnerSightMark;
                    if (mark && mark.ExtraDamagePercent > 0f)
                    {
                        __1.ApplyModifier(1f + mark.ExtraDamagePercent / 100f);
                    }
                });
            }
        }

        /// <summary>A pale blue light on a marked creature, on the caster's game, for the mark's duration.</summary>
        private sealed class Glow : MonoBehaviour
        {
            private float m_until;

            public static void Add(Character target, float seconds)
            {
                var glow = target.GetComponentInChildren<Glow>();
                if (!glow)
                {
                    var go = new GameObject("Orlog_InnerSightGlow");
                    go.transform.SetParent(target.transform, false);
                    go.transform.position = target.GetCenterPoint();
                    var light = go.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(0.55f, 0.75f, 1f);
                    light.range = Mathf.Max(2f, target.GetRadius() * 4f);
                    light.intensity = 3f;
                    glow = go.AddComponent<Glow>();
                }
                glow.m_until = Mathf.Max(glow.m_until, Time.time + seconds);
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
