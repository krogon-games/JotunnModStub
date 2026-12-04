using System.Collections.Generic;
using HarmonyLib;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Pierce (Krogon, 2026-11-29, <c>docs/handoffs/claude-trusting-tesla-f8nozb.md</c>, decisions 12-14): a passive chance
    ///     for an arrow or javelin to pass through the enemy it hits and fly on to the next, Diablo 2's 23% → 85%, rolled
    ///     again at each enemy, at full damage. Plain hits only (<see cref="ActiveSkillRules.CanPierce" />).
    ///     <para>
    ///         On the shooter's game, which runs the projectile: before the game's hit on a creature, a successful roll
    ///         sets the game's own "only stop on terrain" switch for that hit (Wind Lance uses the same switch), so the
    ///         game deals its hit and the projectile flies on. A creature the projectile already struck is passed by
    ///         without a second hit; while that skipped call runs, <see cref="Skipping" /> tells our other hit patches
    ///         (the bursts, blasts and pulls) to ignore it.
    ///     </para>
    /// </summary>
    internal static class Pierce
    {
        /// <summary>True during a projectile hit that Pierce skipped (a creature already struck).</summary>
        public static bool Skipping { get; private set; }

        /// <summary>The creatures one projectile has struck so far.</summary>
        internal sealed class Struck : MonoBehaviour
        {
            public readonly HashSet<Character> Creatures = new HashSet<Character>();
            public int Pierced;
        }

        [HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
        private static class PassThrough
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Projectile __instance, Collider collider, out bool __state)
            {
                __state = false;
                Skipping = false;
                if (!__instance || !collider || __instance.m_owner != Player.m_localPlayer || !Player.m_localPlayer)
                {
                    return true;
                }
                bool run = true;
                bool restore = false;
                try
                {
                    var hitObject = Projectile.FindHitObject(collider);
                    var target = hitObject ? hitObject.GetComponent<Character>() : null;
                    var owner = __instance.m_owner;
                    if (!target || target == owner || target.IsPlayer() || target.IsDead() || !BaseAI.IsEnemy(owner, target))
                    {
                        return true;
                    }
                    var tag = __instance.GetComponent<BowSkills.ShotTag>();
                    if (!ActiveSkillRules.CanPierce(tag ? tag.SkillId : null, IsBowShot(__instance)))
                    {
                        return true;
                    }
                    var struck = __instance.GetComponent<Struck>() ?? __instance.gameObject.AddComponent<Struck>();
                    if (!struck.Creatures.Add(target))
                    {
                        // Still inside a creature it passed through: no second hit.
                        Skipping = true;
                        run = false;
                        return false;
                    }
                    if (__instance.m_onlyStopOnTerrain || !Passives.Roll(Passives.Chance((Player)owner, "pierce")))
                    {
                        return true;
                    }
                    __instance.m_onlyStopOnTerrain = true;
                    restore = true;
                    struck.Pierced++;
                    Passives.Tell("Pierce");
                    Jotunn.Logger.LogInfo($"Orlog: Pierce: {(tag ? tag.SkillId : "a shot")} passes through {target.m_name} ({struck.Pierced} so far).");
                }
                catch (System.Exception ex)
                {
                    Safe.Report("roll Pierce", ex);
                }
                finally
                {
                    __state = restore;
                }
                return run;
            }

            private static void Finalizer(Projectile __instance, bool __state)
            {
                Skipping = false;
                if (__state && __instance)
                {
                    __instance.m_onlyStopOnTerrain = false;
                }
            }
        }

        /// <summary>A plain shot from a bow or crossbow (no skill): the weapon in the shooter's hand.</summary>
        private static bool IsBowShot(Projectile projectile)
        {
            var weapon = projectile.m_owner is Humanoid h ? h.GetCurrentWeapon() : null;
            var skill = weapon?.m_shared?.m_skillType;
            return skill == Skills.SkillType.Bows || skill == Skills.SkillType.Crossbows;
        }
    }
}
