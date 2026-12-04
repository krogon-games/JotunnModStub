using System.Globalization;
using System.Linq;
using Jotunn.Entities;
using Orlog.Rules;
using Jotunn.Managers;

namespace Orlog.Content
{
    /// <summary>Console commands for testing levels (cheats: need devcommands).</summary>
    internal static class Commands
    {
        public static void Register()
        {
            CommandManager.Instance.AddConsoleCommand(new XpCommand());
            CommandManager.Instance.AddConsoleCommand(new LevelCommand());
            CommandManager.Instance.AddConsoleCommand(new InfoCommand());
            CommandManager.Instance.AddConsoleCommand(new ClassCommand());
            CommandManager.Instance.AddConsoleCommand(new StatCommand());
            CommandManager.Instance.AddConsoleCommand(new RespecCommand());
            CommandManager.Instance.AddConsoleCommand(new JabPaceCommand());
            CommandManager.Instance.AddConsoleCommand(new StrikeShakeCommand());
            CommandManager.Instance.AddConsoleCommand(new SkillCommand());
            CommandManager.Instance.AddConsoleCommand(new PassiveCommand());
            CommandManager.Instance.AddConsoleCommand(new SlotCommand());
            PrototypeCommands.Register();
        }

        private static Player LocalPlayer()
        {
            var player = Player.m_localPlayer;
            if (!player || !Progress.Ready)
            {
                Console.instance.Print("This needs a loaded world.");
                return null;
            }
            return player;
        }

        private sealed class XpCommand : ConsoleCommand
        {
            public override string Name => "orlog_xp";

            public override string Help => "Orlog: add XP to your character, e.g. orlog_xp 500";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                if (args.Length < 1 || !long.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out long amount) || amount <= 0)
                {
                    Console.instance.Print("Usage: orlog_xp <amount>");
                    return;
                }
                Progress.AddXp(player, amount);
                Print(player);
            }
        }

        private sealed class LevelCommand : ConsoleCommand
        {
            public override string Name => "orlog_level";

            public override string Help => "Orlog: set your character's level (XP set to the start of it), e.g. orlog_level 10";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                if (args.Length < 1 || !int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int level) || level < 1)
                {
                    Console.instance.Print("Usage: orlog_level <level>");
                    return;
                }
                Progress.SetXp(player, Progress.Levels.TotalFor(System.Math.Min(level, Progress.MaxLevel)));
                Print(player);
            }
        }

        private sealed class InfoCommand : ConsoleCommand
        {
            public override string Name => "orlog_info";

            public override string Help => "Orlog: show your level, XP, class and attributes, and the level creatures have here";

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                Print(player);
                var position = player.transform.position;
                string biome = WorldGenerator.instance != null ? WorldGenerator.instance.GetBiome(position).ToString() : "?";
                foreach (var b in Progress.Biomes.All)
                {
                    if (b.Name == biome)
                    {
                        Console.instance.Print($"Biome {biome}: creatures level {b.MinLevel}-{b.MaxLevel}, boss level {b.BossLevel}.");
                        return;
                    }
                }
                Console.instance.Print($"Biome {biome}: no level range; creatures count as the players' level.");
            }
        }

        private sealed class ClassCommand : ConsoleCommand
        {
            public override string Name => "orlog_class";

            public override string Help => "Orlog: set your class for testing until the Orlog stone exists, e.g. orlog_class Amazon (or none)";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                if (args.Length < 1)
                {
                    Console.instance.Print("Usage: orlog_class <class|none>. Playable: " + string.Join(", ", Attributes.Classes.Playable.Select(c => c.Name)));
                    return;
                }
                if (string.Equals(args[0], "none", System.StringComparison.OrdinalIgnoreCase))
                {
                    Attributes.SetClass(player, null);
                    Print(player);
                    return;
                }
                var cls = Attributes.Classes.Find(args[0]);
                if (cls == null || !cls.Playable)
                {
                    Console.instance.Print("Not a playable class. Playable: " + string.Join(", ", Attributes.Classes.Playable.Select(c => c.Name)));
                    return;
                }
                Attributes.SetClass(player, cls);
                Print(player);
            }
        }

        private sealed class StatCommand : ConsoleCommand
        {
            public override string Name => "orlog_stat";

            public override string Help => "Orlog: spend stat points until the UI exists, e.g. orlog_stat vitality 5 (str, dex, vit, ene)";

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                int count = 1;
                if (args.Length < 1 || !Attributes.TryParse(args[0], out var attribute) ||
                    (args.Length > 1 && (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count < 1)))
                {
                    Console.instance.Print("Usage: orlog_stat <strength|dexterity|vitality|energy> [points]");
                    return;
                }
                string refused = Attributes.Spend(player, attribute, count);
                Console.instance.Print(refused.Length > 0 ? refused : "Spent.");
                Print(player);
            }
        }

        private sealed class SkillCommand : ConsoleCommand
        {
            public override string Name => "orlog_skill";

            public override string Help => "Orlog: spend skill points, e.g. orlog_skill MultipleShot 2 (the skills panel does the same)";

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                int count = 1;
                if (args.Length < 1 || (args.Length > 1 && (!int.TryParse(args[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out count) || count < 1)))
                {
                    var table = SkillPoints.TableOf(player);
                    Console.instance.Print("Usage: orlog_skill <skill id> [points]" +
                                           (table != null ? ". Skills: " + string.Join(", ", table.Skills.Where(s => s.Built).Select(s => s.Id)) : ""));
                    return;
                }
                for (int i = 0; i < count; i++)
                {
                    string refused = SkillPoints.Spend(player, args[0]);
                    if (refused.Length > 0)
                    {
                        Console.instance.Print(refused);
                        break;
                    }
                }
                Print(player);
            }
        }

        private sealed class PassiveCommand : ConsoleCommand
        {
            private static readonly string[] Effects = { "crit", "penetrate", "dodge", "avoid", "evade", "pierce" };

            public override string Name => "orlog_passive";

            public override string Help => "Orlog: test a passive with a set chance until you quit, e.g. orlog_passive crit 100 (crit, penetrate, dodge, avoid, evade, pierce); orlog_passive off";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                if (args.Length == 1 && args[0].ToLowerInvariant() == "off")
                {
                    Passives.ClearTestChances();
                }
                else if (args.Length == 2 && Effects.Contains(args[0].ToLowerInvariant())
                         && float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float chance) && chance >= 0f && chance <= 100f)
                {
                    Passives.SetTestChance(args[0].ToLowerInvariant(), chance);
                }
                else if (args.Length != 0)
                {
                    Console.instance.Print("Usage: orlog_passive <crit|penetrate|dodge|avoid|evade> <chance 0-100>, or orlog_passive off");
                    return;
                }
                foreach (string effect in Effects)
                {
                    Console.instance.Print($"{effect}: {Passives.Chance(player, effect):0.#}%" + (Passives.HasTestChance(effect) ? " (test chance)" : ""));
                }
            }
        }

        private sealed class SlotCommand : ConsoleCommand
        {
            public override string Name => "orlog_slot";

            public override string Help => "Orlog: put a skill in a skill slot, e.g. orlog_slot 1 MultipleShot (orlog_slot 1 to clear; the skills panel does the same by dragging)";

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                if (args.Length < 1 || !int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int slot) || slot < 1 || slot > 4)
                {
                    Console.instance.Print("Usage: orlog_slot <1-4> [skill id]");
                    return;
                }
                string refused = SkillBar.SetSlot(player, slot - 1, args.Length > 1 ? args[1] : "");
                Console.instance.Print(refused.Length > 0 ? refused : "Slots: " + string.Join(", ", SkillBar.Slots(player).Select((id, i) => (i + 1) + " " + (id.Length > 0 ? id : "-"))));
            }
        }

        private sealed class RespecCommand : ConsoleCommand
        {
            public override string Name => "orlog_respec";

            public override string Help => "Orlog: take back every spent stat and skill point (until the respec item exists)";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var player = LocalPlayer();
                if (!player)
                {
                    return;
                }
                Attributes.Respec(player);
                Print(player);
            }
        }

        /// <summary>
        ///     Tries Jab's held-poke pace in game, this session only (Krogon, 2026-12-04: "jab still feels super fast"): 1 = one poke
        ///     per 2.5× thrust's time, 0.5 = half as many. Damage per poke stays the same.
        /// </summary>
        private sealed class JabPaceCommand : ConsoleCommand
        {
            public override string Name => "orlog_jabpace";

            public override string Help => "Orlog: try Jab's held-poke pace, e.g. orlog_jabpace 0.5 (1 = one poke per old 2.5x thrust; default " +
                                           ActiveSkillRules.JabLoopPace.ToString("0.##", CultureInfo.InvariantCulture) + "). This session only";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                if (args.Length == 1 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float pace) && pace >= 0.1f && pace <= 2f)
                {
                    JabLoop.Pace = pace;
                }
                else if (args.Length > 0)
                {
                    Console.instance.Print("Usage: orlog_jabpace <0.1 to 2>, e.g. orlog_jabpace 0.5");
                    return;
                }
                string text = $"Jab's held pokes: pace {JabLoop.Pace.ToString("0.##", CultureInfo.InvariantCulture)} " +
                              $"(animation speed {(2.5f * ActiveSkillRules.JabLoopSpeedScaleFor(JabLoop.Pace)).ToString("0.00", CultureInfo.InvariantCulture)} while poking; default " +
                              $"{ActiveSkillRules.JabLoopPace.ToString("0.##", CultureInfo.InvariantCulture)}).";
                Console.instance.Print(text);
                Jotunn.Logger.LogInfo("Orlog: " + text);
            }
        }

        /// <summary>Tries the sky strike's camera shake strength in game, this session only (Krogon, 2026-12-04: "super weak").</summary>
        private sealed class StrikeShakeCommand : ConsoleCommand
        {
            public override string Name => "orlog_strikeshake";

            public override string Help => "Orlog: try the sky strike's screen shake, e.g. orlog_strikeshake 3 (default " +
                                           ActiveSkillRules.SkyStrikeShakeStrength.ToString("0.##", CultureInfo.InvariantCulture) + "; the camera turns by strength^3 degrees up close, fading by 1 a second). This session only";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                if (args.Length == 1 && float.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float strength) && strength >= 0f && strength <= 5f)
                {
                    SkyBoltLook.ShakeStrength = strength;
                }
                else if (args.Length > 0)
                {
                    Console.instance.Print("Usage: orlog_strikeshake <0 to 5>, e.g. orlog_strikeshake 3");
                    return;
                }
                string text = $"Sky strike shake: strength {SkyBoltLook.ShakeStrength.ToString("0.##", CultureInfo.InvariantCulture)} " +
                              $"(default {ActiveSkillRules.SkyStrikeShakeStrength.ToString("0.##", CultureInfo.InvariantCulture)}).";
                Console.instance.Print(text);
                Jotunn.Logger.LogInfo("Orlog: " + text);
            }
        }

        private static void Print(Player player)
        {
            int level = Progress.GetLevel(player);
            long xp = Progress.GetXp(player);
            long start = Progress.Levels.TotalFor(level);
            long toNext = Progress.Levels.ToNext(level, Progress.MaxLevel);
            Console.instance.Print(toNext > 0
                ? $"Level {level}: {xp - start} / {toNext} XP to level {level + 1} ({xp} total)."
                : $"Level {level} (the max): {xp} XP in total.");
            var cls = Attributes.ClassOf(player);
            if (cls == null)
            {
                Console.instance.Print("No class yet (orlog_class Amazon to test).");
                return;
            }
            var bonuses = Attributes.BonusesOf(player);
            Console.instance.Print($"{cls.Name}: Strength {Attributes.Value(player, Attribute.Strength)}, Dexterity {Attributes.Value(player, Attribute.Dexterity)}, " +
                                   $"Vitality {Attributes.Value(player, Attribute.Vitality)}, Energy {Attributes.Value(player, Attribute.Energy)}; " +
                                   $"{Attributes.Unspent(player)} stat points to spend.");
            var skills = SkillPoints.Points(player);
            Console.instance.Print($"Skills: {(skills.Count > 0 ? string.Join(", ", skills.Select(p => p.Key + " " + p.Value)) : "none yet")}; " +
                                   $"{SkillPoints.Unspent(player)} skill points to spend.");
            Console.instance.Print($"From the class: +{bonuses.Health:0.#} health, +{bonuses.Stamina:0.#} stamina, +{bonuses.Eitr:0.#} eitr, " +
                                   $"+{bonuses.MeleeDamage * 100f:0.#}% melee and thrown damage, +{bonuses.RangedDamage * 100f:0.#}% bow damage.");
            // Roadmap C3-C5 (2026-11-11): what a play-test needs to see at a glance.
            var slots = SkillBar.Slots(player);
            int selected = SkillBar.SelectedSlot(player);
            Console.instance.Print("Skill slots: " + string.Join(", ", slots.Select((id, i) =>
                $"{OrlogConfig.SlotKeys[i].Value} {(id.Length > 0 ? id : "-")}{(i == selected ? " (on the skill button)" : "")}")) +
                $"; skill button {OrlogConfig.SkillButton.Value}, block {OrlogConfig.BlockKey.Value}.");
            Console.instance.Print("Passives: " + string.Join(", ", new[] { "crit", "penetrate", "dodge", "avoid", "evade" }
                .Select(e => $"{e} {Passives.Chance(player, e):0.#}%{(Passives.HasTestChance(e) ? " (test)" : "")}")) +
                $"; skill damage multiplier ×{SkillBar.DamageMultiplier():0.##} (the skills' shares of the shot's damage).");
            var kills = SkillPoints.BossKills(player);
            Console.instance.Print($"Boss first kills: {(kills.Count > 0 ? string.Join(", ", kills) : "none yet")} (+{SkillPoints.BossBonus(player)} skill points).");
        }
    }
}
