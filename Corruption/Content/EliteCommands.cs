using System;
using System.Collections.Generic;
using System.Linq;
using Corruption.Rules;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     The cheat command <c>co_elite</c> for testing champions and elites alone on a still target such as the game's
    ///     training dummy (like <c>co_stamp</c>, see <see cref="RipCommands" />). Testing only.
    /// </summary>
    internal static class EliteCommands
    {
        public static void Register()
        {
            CommandManager.Instance.AddConsoleCommand(new EliteCommand());
        }

        private sealed class EliteCommand : ConsoleCommand
        {
            public override string Name => "co_elite";

            public override string Help =>
                "Corruption: co_elite <champion|elite|lone_champion> [modifier[:value] ...] - make the creature you look at (or the nearest within 10 m) " +
                "a champion or elite, e.g. spawn TrainingDummy, then co_elite elite fleet vampiric:50. Without modifiers it rolls the rank's own number of random ones " +
                "(an elite also gets a saga name). co_elite clear takes the rank off, co_elite list shows every modifier. Testing only.";

            public override bool IsCheat => true;

            public override void Run(string[] args)
            {
                var print = Console.instance;
                var player = Player.m_localPlayer;
                if (!Elites.Loaded)
                {
                    print.Print("co_elite needs the elite tables (see the log).");
                    return;
                }
                string first = args.Length > 0 ? args[0].ToLowerInvariant() : "";
                if (first == "list")
                {
                    foreach (var m in Elites.Table.Modifiers)
                    {
                        string range = m.Ranged ? $"{m.Min:0.##}-{m.Max:0.##}{m.Unit}" : (m.Min != 0 || m.Max != 0 ? $"{m.Min:0.##}{m.Unit}" : "no value");
                        print.Print($"{m.Id} ({m.Name}, {m.Status}): {range}. {m.Line}");
                    }
                    return;
                }
                if (!player)
                {
                    print.Print("co_elite needs a loaded character.");
                    return;
                }
                var target = FindTarget(player);
                if (!target)
                {
                    print.Print("No creature under your crosshair or within 10 m. Try: spawn TrainingDummy");
                    return;
                }
                target.m_nview.ClaimOwnership();
                var zdo = target.m_nview.GetZDO();
                if (first == "clear")
                {
                    int before = Mathf.Max(1, zdo.GetInt(EliteSpawns.KeyLevelBefore, 1));
                    EliteStamp.Clear(zdo);
                    zdo.Set(EliteSpawns.KeyLevelBefore, 0);
                    target.SetLevel(before);
                    target.SetHealth(target.GetMaxHealth());
                    EliteLook.Refresh(target);
                    print.Print($"{target.m_name}: rank removed, level {target.GetLevel()}, max health {target.GetMaxHealth():0}.");
                    return;
                }
                if (first != EliteRules.Champion && first != EliteRules.Elite && first != EliteRules.LoneChampion)
                {
                    print.Print("Usage: co_elite <champion|elite|lone_champion> [modifier[:value] ...], co_elite clear, co_elite list");
                    return;
                }
                var rank = Elites.Rank(first);
                if (rank == null)
                {
                    print.Print($"The elite tables have no rank '{first}'.");
                    return;
                }
                List<EliteRoll> mods;
                if (args.Length > 1)
                {
                    var unknown = new List<string>();
                    mods = EliteRules.FixedModifiers(Elites.Table, args.Skip(1).Select(a => a.ToLowerInvariant()).ToArray(), unknown);
                    if (unknown.Count > 0)
                    {
                        print.Print($"Unknown modifiers: {string.Join(", ", unknown.ToArray())}. co_elite list shows them all.");
                        return;
                    }
                }
                else
                {
                    mods = EliteSpawns.RollModifiers(rank, EliteSpawns.MapAffixIdsOf(target));
                }
                string name = first == EliteRules.Elite ? EliteRules.SagaName(Elites.Table, EliteSpawns.Rand) : "";
                EliteSpawns.MakeRanked(target, first, mods, name);
                target.SetHealth(target.GetMaxHealth());
                print.Print($"{target.m_name}: {first}" + (name.Length > 0 ? " " + name : "") + $", level {target.GetLevel()}, max health {target.GetMaxHealth():0}, " +
                            (mods.Count > 0 ? "modifiers: " + EliteRules.ModifierLine(Elites.Table, mods) : "no modifiers") +
                            ". Your game runs it now; co_elite clear removes the rank.");
            }

            /// <summary>The creature you look at, else the nearest within 10 m (as <c>co_stamp</c> does); null when none.</summary>
            private static Character FindTarget(Player player)
            {
                var target = player.GetHoverCreature();
                if (!target || target is Player)
                {
                    target = null;
                    float best = 10f;
                    foreach (var c in Character.GetAllCharacters())
                    {
                        if (!c || c is Player || c.IsDead())
                        {
                            continue;
                        }
                        float d = Vector3.Distance(c.transform.position, player.transform.position);
                        if (d <= best)
                        {
                            best = d;
                            target = c;
                        }
                    }
                }
                return target && target.m_nview && target.m_nview.IsValid() ? target : null;
            }
        }
    }
}
