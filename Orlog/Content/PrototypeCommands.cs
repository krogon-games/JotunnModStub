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
    ///     (<c>orlog_bashpose</c>), another animation for Odin's Dance (<c>orlog_danceanim</c>), its held spin's speed
    ///     (<c>orlog_dancespin</c>) and held pose (<c>orlog_dancehold</c>).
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
            CommandManager.Instance.AddConsoleCommand(new DanceSpinCommand());
            CommandManager.Instance.AddConsoleCommand(new AnimListCommand());
            CommandManager.Instance.AddConsoleCommand(new BashTryCommand());
            CommandManager.Instance.AddConsoleCommand(new DanceHoldCommand());
            CommandManager.Instance.AddConsoleCommand(new DanceDamageCommand());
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

        internal sealed class BashPoseCommand : ConsoleCommand
        {
            public override string Name => "orlog_bashpose";
            public override string Help => "Orlog: try God's Rebuke's shield bash on your character: orlog_bashpose <game animation> (from orlog_anims, after the block pose), " +
                                           "or the code-drawn one: orlog_bashpose [seconds] [wind-up share] [twist] [lean] [arm]. This session only";
            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = Player.m_localPlayer;
                if (!player)
                {
                    return;
                }
                if (args.Length > 0 && !float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out _))
                {
                    // A game animation as the bash (decision 23): the block pose, then that animation.
                    string trigger = args[0];
                    bool has = player.m_animator && player.m_animator.parameters.Any(p => p.name == trigger && p.type == AnimatorControllerParameterType.Trigger);
                    player.StartCoroutine(ShowAnim(player, trigger));
                    Say($"Bash as '{trigger}': the animator {(has ? "has" : "has NO")} such trigger.");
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

            /// <summary>The block pose for a moment, then a game animation as the bash.</summary>
            internal static IEnumerator ShowAnim(Player player, string trigger)
            {
                player.m_zanim.SetBool("blocking", true);
                yield return new WaitForSeconds(0.5f);
                player.m_zanim.SetTrigger(trigger);
                yield return new WaitForSeconds(1.5f);
                if (player)
                {
                    player.m_zanim.SetBool("blocking", player.IsBlocking());
                }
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

    /// <summary>
    ///     orlog_anims: every animation your character can play, for picking God's Rebuke's bash from the game's own (Krogon,
    ///     2026-12-05, decision 23): the animator's triggers (filtered by a word), and which weapon uses which attack animation
    ///     (the game's item list), on the console and in the log. Session only.
    /// </summary>
    internal sealed class AnimListCommand : ConsoleCommand
    {
        public override string Name => "orlog_anims";
        public override string Help => "Orlog: list the animations your character can play (orlog_anims [word], e.g. orlog_anims secondary), and which weapon uses which; try one with orlog_anim <name>";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            var player = Player.m_localPlayer;
            if (!player || !player.m_animator)
            {
                return;
            }
            string word = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            var triggers = player.m_animator.parameters
                .Where(p => p.type == AnimatorControllerParameterType.Trigger && p.name.ToLowerInvariant().Contains(word))
                .Select(p => p.name).OrderBy(n => n).ToList();
            DanceSpinCommand.Tell($"{triggers.Count} animation trigger(s){(word.Length > 0 ? " with '" + word + "'" : "")}: " + string.Join(", ", triggers));
            if (!ObjectDB.instance)
            {
                return;
            }
            var uses = new System.Collections.Generic.SortedDictionary<string, System.Collections.Generic.SortedSet<string>>();
            foreach (var prefab in ObjectDB.instance.m_items)
            {
                var shared = prefab ? prefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared : null;
                if (shared == null)
                {
                    continue;
                }
                foreach (var attack in new[] { shared.m_attack, shared.m_secondaryAttack })
                {
                    string anim = attack?.m_attackAnimation;
                    if (string.IsNullOrEmpty(anim) || !anim.ToLowerInvariant().Contains(word))
                    {
                        continue;
                    }
                    if (!uses.TryGetValue(anim, out var items))
                    {
                        uses[anim] = items = new System.Collections.Generic.SortedSet<string>();
                    }
                    if (items.Count < 3)
                    {
                        items.Add(prefab.name);
                    }
                }
            }
            foreach (var pair in uses)
            {
                Jotunn.Logger.LogInfo($"Orlog: attack animation '{pair.Key}' (e.g. {string.Join(", ", pair.Value)}).");
            }
            DanceSpinCommand.Tell($"{uses.Count} weapon attack animation(s) written to the log (which weapon uses which).");
        }
    }

    /// <summary>
    ///     orlog_bashtry: plays the next likely shield-bash animation after the block pose, one per use, so God's Rebuke's
    ///     bash can be picked without reading the whole list (Krogon, 2026-12-05: "theres 110 animations listed. you cant be
    ///     serious to expect me to go through all those"). The candidates are the animator's triggers whose names suggest a
    ///     short shove or strike: secondary attacks, unarmed, punches, kicks, shields, bashes, stabs. Session only.
    /// </summary>
    internal sealed class BashTryCommand : ConsoleCommand
    {
        private static readonly string[] Words = { "unarmed", "punch", "kick", "shield", "bash", "shove", "push", "secondary", "stab" };
        private static System.Collections.Generic.List<string> s_candidates;
        private static int s_next;

        public override string Name => "orlog_bashtry";
        public override string Help => "Orlog: try the next likely shield-bash animation (orlog_bashtry; orlog_bashtry 3 replays the 3rd; orlog_bashtry list). This session only";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            var player = Player.m_localPlayer;
            if (!player || !player.m_animator)
            {
                return;
            }
            if (s_candidates == null)
            {
                s_candidates = player.m_animator.parameters
                    .Where(p => p.type == AnimatorControllerParameterType.Trigger && Words.Any(w => p.name.ToLowerInvariant().Contains(w)))
                    .Select(p => p.name)
                    .OrderBy(n => System.Array.FindIndex(Words, w => n.ToLowerInvariant().Contains(w)))
                    .ThenBy(n => n)
                    .ToList();
            }
            if (s_candidates.Count == 0)
            {
                DanceSpinCommand.Tell("No likely shield-bash animations found.");
                return;
            }
            if (args.Length > 0 && args[0] == "list")
            {
                DanceSpinCommand.Tell($"{s_candidates.Count} candidates: " + string.Join(", ", s_candidates.Select((n, i) => (i + 1) + " " + n)));
                return;
            }
            int index = s_next;
            if (args.Length > 0 && int.TryParse(args[0], out int n1) && n1 >= 1 && n1 <= s_candidates.Count)
            {
                index = n1 - 1;
            }
            index %= s_candidates.Count;
            s_next = index + 1;
            string trigger = s_candidates[index];
            player.StartCoroutine(PrototypeCommands.BashPoseCommand.ShowAnim(player, trigger));
            DanceSpinCommand.Tell($"Bash {index + 1} of {s_candidates.Count}: {trigger}. Again: orlog_bashtry {index + 1}; next: orlog_bashtry.");
        }
    }

    /// <summary>orlog_dancespin: the held spin's speed (session only).</summary>
    internal sealed class DanceSpinCommand : ConsoleCommand
    {
        public override string Name => "orlog_dancespin";
        public override string Help => "Orlog: Odin's Dance's held spin speed in degrees a second, e.g. orlog_dancespin 720 (0 = the clip's own, the default). This session only";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            if (args.Length > 0 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
            {
                DanceLoop.SpinOverride = v <= 0f ? 0f : Mathf.Clamp(v, 90f, 2160f);
            }
            Tell("Odin's Dance held spin: " + (DanceLoop.SpinOverride > 0f ? DanceLoop.SpinOverride.ToString("0", CultureInfo.InvariantCulture) + " degrees a second." : "the clip's own speed (see the log's \"Odin's Dance channelled\" line)."));
        }

        internal static void Tell(string text)
        {
            Console.instance?.Print(text);
            Jotunn.Logger.LogInfo("Orlog: " + text);
        }
    }

    /// <summary>orlog_dancedamage: each held turn's share of the spin's damage (session only).</summary>
    internal sealed class DanceDamageCommand : ConsoleCommand
    {
        public override string Name => "orlog_dancedamage";
        public override string Help => "Orlog: each held turn of Odin's Dance deals this percent of a spin's damage (and wears that share), e.g. orlog_dancedamage 40 (0 = the default, by the turn's speed). This session only";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            if (args.Length > 0 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
            {
                DanceLoop.DamageOverride = v <= 0f ? 0f : Mathf.Clamp(v, 1f, 100f);
            }
            DanceSpinCommand.Tell("Odin's Dance held turns: " + (DanceLoop.DamageOverride > 0f ? DanceLoop.DamageOverride.ToString("0", CultureInfo.InvariantCulture) + "% of a spin's damage each." : "the default share, by the turn's speed (see the log's \"Odin's Dance channelled\" line).") + " Applies from your next dance.");
        }
    }

    /// <summary>orlog_dancehold: which moment of the clip the held spin keeps (session only).</summary>
    internal sealed class DanceHoldCommand : ConsoleCommand
    {
        public override string Name => "orlog_dancehold";
        public override string Help => "Orlog: which pose Odin's Dance holds while spinning, as a share of the clip past its hit, e.g. orlog_dancehold 0.05 (0.01 default). This session only";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            if (args.Length > 0 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
            {
                DanceLoop.HoldAfterHit = Mathf.Clamp(v, 0.005f, 0.4f);
            }
            DanceSpinCommand.Tell("Odin's Dance holds the pose " + DanceLoop.HoldAfterHit.ToString("0.###", CultureInfo.InvariantCulture) + " of the clip past its hit.");
        }
    }

    /// <summary>The physics layers creatures and players move on (the game's own names; Character and Attack masks).</summary>
    internal static class GodsRebukeLayers
    {
        private static int s_characters;

        public static int Characters => s_characters != 0 ? s_characters : (s_characters = LayerMask.GetMask("character", "character_net", "character_noenv", "character_ghost"));
    }
}
