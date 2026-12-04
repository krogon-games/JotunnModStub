using System.Collections;
using System.Globalization;
using System.Linq;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Dev commands for the Odin's Dance and God's Rebuke round (<c>docs/plan-odins-dance-gods-rebuke.md</c> → Prototypes),
    ///     cheats, this session only: watch any animator trigger on your character (<c>orlog_anim</c>), log the game numbers
    ///     the round needs (<c>orlog_proto</c>), walk through creatures (<c>orlog_ghostwalk</c>), try the code-drawn shield bash
    ///     (<c>orlog_bashpose</c>), another animation for Odin's Dance (<c>orlog_danceanim</c>) and its loop's blend
    ///     (<c>orlog_danceblend</c>).
    /// </summary>
    internal static class PrototypeCommands
    {
        public static void Register()
        {
            CommandManager.Instance.AddConsoleCommand(new AnimCommand());
            CommandManager.Instance.AddConsoleCommand(new ProtoCommand());
            CommandManager.Instance.AddConsoleCommand(new GhostWalkCommand());
            CommandManager.Instance.AddConsoleCommand(new BashPoseCommand());
            CommandManager.Instance.AddConsoleCommand(new DanceAnimCommand());
            CommandManager.Instance.AddConsoleCommand(new DanceBlendCommand());
        }

        private static void Say(string text)
        {
            Console.instance?.Print(text);
            Jotunn.Logger.LogInfo("Orlog: " + text);
        }

        private static float F(string s, float fallback)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }

        private static string N(float v)
        {
            return v.ToString("0.###", CultureInfo.InvariantCulture);
        }

        // ------------------------------------------------------------ orlog_anim

        private sealed class AnimCommand : ConsoleCommand
        {
            public override string Name => "orlog_anim";
            public override string Help => "Orlog: play an animation trigger on your character, e.g. orlog_anim atgeir_secondary 1.1 (speed optional). This session only";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = Player.m_localPlayer;
                if (!player || args.Length < 1)
                {
                    Say("Usage: orlog_anim <trigger> [speed], e.g. orlog_anim atgeir_secondary 1.1");
                    return;
                }
                string trigger = args[0];
                float speed = args.Length > 1 ? Mathf.Clamp(F(args[1], 1f), 0.05f, 5f) : 1f;
                bool has = player.m_animator && player.m_animator.parameters.Any(p => p.name == trigger && p.type == AnimatorControllerParameterType.Trigger);
                player.m_zanim.SetTrigger(trigger);
                player.StartCoroutine(HoldSpeed(player, speed, 2.5f));
                Say($"Played '{trigger}' at {N(speed)}x: the animator {(has ? "has" : "has NO")} such trigger.");
            }

            private static IEnumerator HoldSpeed(Player player, float speed, float seconds)
            {
                float end = Time.time + seconds;
                while (player && Time.time < end)
                {
                    if (player.m_animator)
                    {
                        player.m_animator.speed = speed;
                    }
                    yield return null;
                }
            }
        }

        // ------------------------------------------------------------ orlog_proto

        private sealed class ProtoCommand : ConsoleCommand
        {
            public override string Name => "orlog_proto";
            public override string Help => "Orlog: log the game numbers the Odin's Dance and God's Rebuke round needs (stagger bar, the atgeir's spin, the spear's thrust)";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = Player.m_localPlayer;
                if (player)
                {
                    Say($"Player: stagger factor {N(player.m_staggerDamageFactor)}, bar top {N(player.GetMaxHealth() * player.m_staggerDamageFactor)} " +
                        $"(max health {N(player.GetMaxHealth())}), bar now {N(player.GetStaggerPercentage() * 100f)}%, collider layer {LayerMask.LayerToName(player.m_collider.gameObject.layer)}.");
                    var shield = player.GetLeftItem();
                    if (shield != null)
                    {
                        Say($"Left hand: {shield.m_shared.m_name}, block power {N(shield.GetBlockPower(player.GetSkillFactor(Skills.SkillType.Blocking)))}.");
                    }
                }
                Describe("Atgeir spin (AtgeirBronze secondary)", OdinsDance.AtgeirSpin());
                var spear = ObjectDB.instance?.GetItemPrefab("SpearBronze")?.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
                Describe("Spear thrust (SpearBronze primary)", spear?.m_attack);
                Describe("Spear throw (SpearBronze secondary)", spear?.m_secondaryAttack);
                var weapon = player ? player.GetCurrentWeapon() : null;
                if (weapon != null)
                {
                    Describe("In hand (" + weapon.m_shared.m_name + ") primary", weapon.m_shared.m_attack);
                }
            }

            private static void Describe(string label, Attack a)
            {
                if (a == null)
                {
                    Say(label + ": none.");
                    return;
                }
                Say($"{label}: anim '{a.m_attackAnimation}' (random {a.m_attackRandomAnimations}, chain {a.m_attackChainLevels}), type {a.m_attackType}, " +
                    $"angle {N(a.m_attackAngle)}, range {N(a.m_attackRange)}, height {N(a.m_attackHeight)}, offset {N(a.m_attackOffset)}, ray {N(a.m_attackRayWidth)} " +
                    $"(+{N(a.m_attackRayWidthCharExtra)}, char heights {N(a.m_attackHeightChar1)}/{N(a.m_attackHeightChar2)}), origin '{a.m_attackOriginJoint}', maxY {N(a.m_maxYAngle)}, " +
                    $"multiHit {a.m_multiHit}, lowerPerHit {a.m_lowerDamagePerHit}, hitTerrain {a.m_hitTerrain}, damage x{N(a.m_damageMultiplier)}, force x{N(a.m_forceMultiplier)}, " +
                    $"stagger x{N(a.m_staggerMultiplier)}, stamina {N(a.m_attackStamina)}, speed factor {N(a.m_speedFactor)}/{N(a.m_speedFactorRotation)}.");
            }
        }

        // ------------------------------------------------------------ orlog_ghostwalk

        private sealed class GhostWalkCommand : ConsoleCommand
        {
            private static bool s_on;
            private static LayerMask s_before;

            public override string Name => "orlog_ghostwalk";
            public override string Help => "Orlog: toggle walking through creatures and players (God's Rebuke's prototype). This session only";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = Player.m_localPlayer;
                if (!player || !player.m_collider)
                {
                    return;
                }
                s_on = !s_on;
                if (s_on)
                {
                    s_before = player.m_collider.excludeLayers;
                    player.m_collider.excludeLayers = s_before | GodsRebukeLayers.Characters;
                }
                else
                {
                    player.m_collider.excludeLayers = s_before;
                }
                Say("Walking through creatures: " + (s_on ? "on" : "off") + $" (excluded layers {player.m_collider.excludeLayers.value}).");
            }
        }

        // ------------------------------------------------------------ orlog_bashpose

        private sealed class BashPoseCommand : ConsoleCommand
        {
            public override string Name => "orlog_bashpose";
            public override string Help => "Orlog: try God's Rebuke's shield bash on your character: orlog_bashpose [seconds] [wind-up share] [twist] [lean] [arm], " +
                                           "e.g. orlog_bashpose 0.4 0.3 35 15 40 (the defaults). This session only";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = Player.m_localPlayer;
                if (!player)
                {
                    return;
                }
                if (args.Length > 0) RebukeBash.Duration = Mathf.Clamp(F(args[0], RebukeBash.Duration), 0.1f, 3f);
                if (args.Length > 1) RebukeBash.WindUp = Mathf.Clamp(F(args[1], RebukeBash.WindUp), 0.05f, 0.6f);
                if (args.Length > 2) RebukeBash.Twist = Mathf.Clamp(F(args[2], RebukeBash.Twist), -90f, 90f);
                if (args.Length > 3) RebukeBash.Lean = Mathf.Clamp(F(args[3], RebukeBash.Lean), -60f, 60f);
                if (args.Length > 4) RebukeBash.Arm = Mathf.Clamp(F(args[4], RebukeBash.Arm), -120f, 120f);
                player.StartCoroutine(Show(player));
                Say($"Bash: {N(RebukeBash.Duration)} s, wind-up {N(RebukeBash.WindUp)}, twist {N(RebukeBash.Twist)}, lean {N(RebukeBash.Lean)}, arm {N(RebukeBash.Arm)}.");
            }

            /// <summary>The block pose for a moment, the bash in its middle.</summary>
            private static IEnumerator Show(Player player)
            {
                player.m_zanim.SetBool("blocking", true);
                yield return new WaitForSeconds(0.5f);
                RebukeBash.Play(player);
                yield return new WaitForSeconds(RebukeBash.Duration + 0.5f);
                if (player)
                {
                    player.m_zanim.SetBool("blocking", player.IsBlocking());
                }
            }
        }

        // ------------------------------------------------------------ orlog_danceanim

        private sealed class DanceAnimCommand : ConsoleCommand
        {
            public override string Name => "orlog_danceanim";
            public override string Help => "Orlog: try another animation for Odin's Dance, e.g. orlog_danceanim battleaxe_secondary (or 'clear'). This session only";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                OdinsDance.AnimationOverride = args.Length == 0 || args[0] == "clear" ? null : args[0];
                Say("Odin's Dance animation: " + (OdinsDance.AnimationOverride ?? "the atgeir's spin (default)") + ".");
            }
        }
    }

    /// <summary>orlog_danceblend: how long each of Odin's Dance's held turns blends into the next (session only).</summary>
    internal sealed class DanceBlendCommand : ConsoleCommand
    {
        public override string Name => "orlog_danceblend";
        public override string Help => "Orlog: how long Odin's Dance blends each held turn into the next, seconds, e.g. orlog_danceblend 0.1 (0 = a cut). This session only";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            if (args.Length > 0 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
            {
                DanceLoop.BlendSeconds = Mathf.Clamp(v, 0f, 0.5f);
            }
            string text = "Odin's Dance blend: " + DanceLoop.BlendSeconds.ToString("0.###", CultureInfo.InvariantCulture) + " s.";
            Console.instance?.Print(text);
            Jotunn.Logger.LogInfo("Orlog: " + text);
        }
    }

    /// <summary>The physics layers creatures and players move on (the game's own names; Character and Attack masks).</summary>
    internal static class GodsRebukeLayers
    {
        private static int s_characters;

        public static int Characters => s_characters != 0 ? s_characters : (s_characters = LayerMask.GetMask("character", "character_net", "character_noenv", "character_ghost"));
    }
}
