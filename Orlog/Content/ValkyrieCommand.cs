using System.Globalization;
using System.Linq;
using Jotunn.Entities;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     <c>orlog_valkyrie</c> (cheat): the Valkyrie round's test command
    ///     (<c>docs/playtests/claude-great-newton-ikhpot.md</c>). <c>orlog_valkyrie [level]</c> brings her out at a skill level
    ///     (default 1) with no eitr and no cooldown; <c>orlog_valkyrie dismiss</c> sends her away; <c>orlog_valkyrie info</c>
    ///     prints what she is made of and how she is doing; <c>orlog_valkyrie ready</c> clears the cooldown.
    /// </summary>
    internal sealed class ValkyrieCommand : ConsoleCommand
    {
        public override string Name => "orlog_valkyrie";
        public override string Help => "Orlog: orlog_valkyrie [level 1-20] brings out your Valkyrie for free; orlog_valkyrie dismiss | info | ready";
        public override bool IsCheat => true;

        public override void Run(string[] args)
        {
            var player = Player.m_localPlayer;
            if (!player)
            {
                return;
            }
            string first = args.Length > 0 ? args[0].ToLowerInvariant() : "";
            switch (first)
            {
                case "dismiss":
                    ValkyrieSummon.Dismiss(true);
                    Say("Valkyrie sent away.");
                    return;
                case "ready":
                    player.m_customData.Remove("orlog_valkyrie_ready");
                    Say("Valkyrie's cooldown cleared.");
                    return;
                case "info":
                    Info();
                    return;
            }
            int level = 1;
            if (first.Length > 0 && !int.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out level))
            {
                Say(Help);
                return;
            }
            level = Mathf.Clamp(level, 1, Rules.SkillValueTable.Levels);
            Say(ValkyrieSummon.Summon(player, level)
                ? $"Valkyrie at skill level {level}."
                : ValkyriePrefab.Prefab ? "She needs a bow, crossbow or spear in your hands or bag." : "The Valkyrie wasn't made: see the log.");
        }

        private static void Info()
        {
            var prefab = ValkyriePrefab.Prefab;
            Say(prefab ? "Prefab parts: " + string.Join(", ", prefab.GetComponents<Component>().Select(c => c ? c.GetType().Name : "?")) : "No prefab (see the log).");
            var me = ValkyrieSummon.Current;
            if (!me)
            {
                Say("No Valkyrie out.");
                return;
            }
            var weapon = me.GetCurrentWeapon();
            var ammo = me.GetAmmoItem();
            var ai = me.GetBaseAI();
            var target = ai ? ai.GetTargetCreature() : null;
            Say($"{me.GetHoverName()}: health {me.GetHealth():0}/{me.GetMaxHealth():0}, armour {me.GetBodyArmor():0}, " +
                $"weapon {(weapon != null ? weapon.m_shared.m_name : "none")} ({ValkyrieSummon.KindOf(weapon)}), ammo {(ammo != null ? ammo.m_shared.m_name + " x" + ammo.m_stack : "none")}, " +
                $"her share {ValkyrieSummon.DamageFactor * 100f:0}%, target {(target ? target.GetHoverName() : "none")}, " +
                $"{Vector3.Distance(me.transform.position, Player.m_localPlayer.transform.position):0.#} m from you, cooldown {ValkyrieSummon.CooldownLeft:0} s.");
        }

        private static void Say(string text)
        {
            Console.instance?.Print(text);
            Jotunn.Logger.LogInfo("Orlog: " + text);
        }
    }
}
