using HarmonyLib;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Odin's Dance (Krogon's design, 2026-11-29, <c>docs/class-design.md</c> §5b; it replaces Fend; decisions 1-7 of
    ///     <c>docs/handoffs/claude-adoring-darwin-0nriyi.md</c>). Like Jab and Impale it rides the spear's own thrust from the
    ///     skill button (<see cref="SkillButton" />, <see cref="SpearSkills" />), but before the thrust starts its copy of the
    ///     attack becomes the atgeir's spin:
    ///     <list type="bullet">
    ///         <item>the atgeir's secondary animation (<c>atgeir_secondary</c>), at 1.1× (<see cref="SpearSkills" />'s speed
    ///         rule, attack-speed bonuses on top, decision 4);</item>
    ///         <item>a 360° sweep out to 2.5 m: the game's melee sweep skips its "in front" test from 180° up
    ///         (Attack.DoMeleeAttack), so every enemy round the Amazon is hit once (multi-hit), the damage not split among
    ///         them (<c>m_lowerDamagePerHit</c> off);</item>
    ///         <item>the thrust's own push and stagger ("No extra stagger or knockback"), wear and stamina; hold to keep
    ///         spinning (decision 3), the game wearing the spear once per spin (decision 2);</item>
    ///         <item>creatures only (decision 5): for this sweep the game's hit mask is its character mask, so trees, rocks
    ///         and buildings round the Amazon are untouched.</item>
    ///     </list>
    ///     The spin's sweep geometry (where it starts, its height and width) is the atgeir's own, read from the game's bronze
    ///     atgeir at run time; only the angle and the reach are the design's.
    /// </summary>
    internal static class OdinsDance
    {
        private const string AtgeirPrefab = "AtgeirBronze";
        private const string FallbackAnimation = "atgeir_secondary";

        /// <summary>Session only (dev command <c>orlog_danceanim</c>): another animation to try for the spin.</summary>
        public static string AnimationOverride;

        private static Attack s_atgeirSpin;
        private static bool s_looked;

        /// <summary>
        ///     The player is spinning in Odin's Dance now: no running (the game lets a player run during an attack; the dance
        ///     walks at 65%, Krogon 2026-12-04, decision 20).
        /// </summary>
        public static bool Spinning(Player player)
        {
            var shot = player && player.InAttack() ? SkillButton.For(player.m_currentAttack) : null;
            return shot != null && ActiveSkillRules.IsOdinsDance(shot.Skill.Id);
        }

        /// <summary>The bronze atgeir's secondary attack (the game's spin), or null.</summary>
        public static Attack AtgeirSpin()
        {
            if (!s_looked && ObjectDB.instance)
            {
                s_looked = true;
                var prefab = ObjectDB.instance.GetItemPrefab(AtgeirPrefab);
                s_atgeirSpin = prefab ? prefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_secondaryAttack : null;
                if (s_atgeirSpin == null)
                {
                    Jotunn.Logger.LogWarning("Orlog: Odin's Dance found no atgeir spin (" + AtgeirPrefab + "); it uses '" + FallbackAnimation + "' with the spear's own sweep.");
                }
            }
            return s_atgeirSpin;
        }

        /// <summary>
        ///     The spear's thrust is about to start for Odin's Dance: turn this copy of the attack into the spin. Game:
        ///     Attack.Start prefix (the game sets the animation trigger inside Start, so the change has to come first).
        ///     Only for the local player, the main attack of a spear, with Odin's Dance pending on the skill button and its
        ///     eitr in hand (else the skill button's StartAttack postfix lets it go as a plain thrust).
        /// </summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
        private static class Spin
        {
            private static void Prefix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon)
            {
                if (character != Player.m_localPlayer || weapon?.m_shared?.m_attack == null)
                {
                    return;
                }
                try
                {
                    var skill = SkillButton.Pending;
                    if (skill == null || !ActiveSkillRules.IsOdinsDance(skill.Id) || __instance.m_attackAnimation != weapon.m_shared.m_attack.m_attackAnimation ||
                        weapon.m_shared.m_skillType != Skills.SkillType.Spears)
                    {
                        return;
                    }
                    var player = (Player)character;
                    float cost = SkillBar.CostOf(player, skill);
                    if (cost > 0f && !player.HaveEitr(cost))
                    {
                        return;
                    }
                    var v = SkillBar.ValuesFor(Attributes.ClassOf(player));
                    int level = SkillBar.LevelOf(player, skill.Id);
                    float radius = v != null && v.Has(skill.Id, "radius_m") ? v.Get(skill.Id, "radius_m", level) : 2.5f;
                    MakeSpin(__instance, radius);
                }
                catch (System.Exception ex)
                {
                    Safe.Report("start Odin's Dance", ex);
                }
            }
        }

        private static void MakeSpin(Attack attack, float radius)
        {
            var spin = AtgeirSpin();
            attack.m_attackAnimation = !string.IsNullOrEmpty(AnimationOverride) ? AnimationOverride : spin != null ? spin.m_attackAnimation : FallbackAnimation;
            attack.m_attackRandomAnimations = 0;
            attack.m_attackChainLevels = 0;
            attack.m_attackType = Attack.AttackType.Horizontal;
            attack.m_attackAngle = ActiveSkillRules.OdinsDanceAngle;
            attack.m_attackRange = radius;
            if (spin != null)
            {
                attack.m_attackOriginJoint = spin.m_attackOriginJoint;
                attack.m_attackHeight = spin.m_attackHeight;
                attack.m_attackOffset = spin.m_attackOffset;
                attack.m_attackRayWidth = spin.m_attackRayWidth;
                attack.m_attackRayWidthCharExtra = spin.m_attackRayWidthCharExtra;
                attack.m_attackHeightChar1 = spin.m_attackHeightChar1;
                attack.m_attackHeightChar2 = spin.m_attackHeightChar2;
                attack.m_maxYAngle = spin.m_maxYAngle;
                attack.m_hitPointtype = spin.m_hitPointtype;
                attack.m_triggerEffect = spin.m_triggerEffect;
                attack.m_speedFactor = spin.m_speedFactor;
                attack.m_speedFactorRotation = spin.m_speedFactorRotation;
            }
            attack.m_multiHit = true;
            attack.m_lowerDamagePerHit = false;
            attack.m_hitTerrain = false;
            attack.m_pickaxeSpecial = false;
        }

        /// <summary>
        ///     Creatures only (decision 5): during Odin's Dance's sweep the game's shared hit mask is its character mask
        ///     without vehicles, so the 360° sweep finds no trees, rocks, buildings, carts or ships. Game: Attack.DoMeleeAttack
        ///     prefix and finalizer (the finalizer puts the mask back even if the sweep throws).
        /// </summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
        private static class CreaturesOnly
        {
            private static int s_mask;

            private static void Prefix(Attack __instance, out bool __state)
            {
                __state = false;
                try
                {
                    var shot = SkillButton.For(__instance);
                    if (shot == null || !ActiveSkillRules.IsOdinsDance(shot.Skill.Id))
                    {
                        return;
                    }
                    s_mask = Attack.m_attackMask;
                    Attack.m_attackMask = LayerMask.GetMask("character", "character_net", "character_ghost", "hitbox", "character_noenv");
                    __state = true;
                }
                catch (System.Exception ex)
                {
                    Safe.Report("keep Odin's Dance to creatures", ex);
                }
            }

            private static void Finalizer(bool __state)
            {
                if (__state)
                {
                    Attack.m_attackMask = s_mask;
                }
            }
        }
    }
}
