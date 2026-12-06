using HarmonyLib;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The local player's four skill slots and the skill on the skill button (roadmap C5, <c>class-design.md</c> §4).
    ///     Slots are saved in the character's custom data (<c>orlog_slots</c>, <c>id0;id1;id2;id3</c>); the slot on the skill
    ///     button is remembered per weapon kind (<c>orlog_selected</c>, <c>bow:0;spear:2</c>; user 2026-11-11). Each slot's
    ///     hotkey puts an attack skill on the skill button or casts a cast skill. The numbers come from
    ///     <c>Orlog/Data/&lt;class&gt;_skill_values.csv</c>.
    /// </summary>
    internal static class SkillBar
    {
        public const string SlotsKey = "orlog_slots";
        public const string SelectedKey = "orlog_selected";
        public const string QuickCastOffKey = "orlog_quickcast_off";

        private static readonly Dictionary<string, SkillValueTable> Values = new Dictionary<string, SkillValueTable>(System.StringComparer.OrdinalIgnoreCase);

        // ------------------------------------------------------------ data

        public static SkillValueTable ValuesFor(ClassTable.Class cls)
        {
            if (cls == null)
            {
                return null;
            }
            if (!Values.TryGetValue(cls.Name, out var table))
            {
                string file = cls.Name.ToLowerInvariant() + "_skill_values.csv";
                string csv = Progress.ReadData(file);
                var errors = new List<string>();
                table = csv.Length > 0 ? SkillValueTable.Parse(csv, file, errors) : null;
                Report(errors);
                Values[cls.Name] = table;
            }
            return table;
        }

        private static void Report(List<string> errors)
        {
            foreach (var error in errors)
            {
                Jotunn.Logger.LogError("Orlog data: " + error);
            }
        }

        /// <summary>
        ///     The admin's multiplier on the damage skills add as a share of the shot (Freezing Arrow's blast, Forked
        ///     Lightning's forks). Skill damage scales off the weapon since 2026-11-16 (Krogon, #72).
        /// </summary>
        public static float DamageMultiplier()
        {
            return Mathf.Max(0f, OrlogConfig.SkillDamageMultiplier.Value);
        }

        /// <summary>The player's level in a skill (the hard points: no +skills yet); a basic skill is always level 1.</summary>
        public static int LevelOf(Player player, string skillId)
        {
            var skill = SkillPoints.TableOf(player)?.Find(skillId);
            return skill != null ? SkillRules.LevelIn(SkillPoints.Points(player), skill) : SkillRules.PointsIn(SkillPoints.Points(player), skillId);
        }

        public static float CostOf(Player player, SkillTable.Skill skill)
        {
            return ActiveSkillRules.EitrCost(skill, ValuesFor(Attributes.ClassOf(player)), LevelOf(player, skill?.Id));
        }

        /// <summary>The tooltip line of an active skill at a level, or null.</summary>
        public static string Describe(Player player, string skillId, int level)
        {
            return ActiveSkillRules.Describe(skillId, ValuesFor(Attributes.ClassOf(player)), level, DamageMultiplier(),
                InnerSightPercent(level));
        }

        /// <summary>Inner Sight's extra damage taken at a skill level, in % (admin settings).</summary>
        public static float InnerSightPercent(int level)
        {
            return ActiveSkillRules.InnerSightPercent(level, OrlogConfig.InnerSightDamageBase.Value, OrlogConfig.InnerSightDamagePerLevel.Value);
        }

        /// <summary><c>bow</c> for a bow or crossbow in hand, <c>spear</c> for a spear, else "".</summary>
        public static string WeaponKind(Player player)
        {
            var type = player ? player.GetCurrentWeapon()?.m_shared?.m_skillType ?? Skills.SkillType.None : Skills.SkillType.None;
            return type == Skills.SkillType.Bows || type == Skills.SkillType.Crossbows ? "bow" : type == Skills.SkillType.Spears ? "spear" : "";
        }

        // ------------------------------------------------------------ slots

        /// <summary>The skills in the four slots; a skill without points (after a respec) reads as an empty slot.</summary>
        public static string[] Slots(Player player)
        {
            var saved = ActiveSkillRules.ParseSlots(player && player.m_customData.TryGetValue(SlotsKey, out string text) ? text : "");
            return player ? ActiveSkillRules.OnlyLearned(saved, id => LevelOf(player, id)) : saved;
        }

        /// <summary>A respec empties the slots and the skill button (the skills are unlearned); quick cast choices stay.</summary>
        public static void ClearSlots(Player player)
        {
            player.m_customData.Remove(SlotsKey);
            player.m_customData.Remove(SelectedKey);
        }

        /// <summary>The skills this character turned quick cast off for (user, 2026-11-13: on by default).</summary>
        public static HashSet<string> QuickCastOff(Player player)
        {
            return ActiveSkillRules.ParseIds(player && player.m_customData.TryGetValue(QuickCastOffKey, out string saved) ? saved : "");
        }

        /// <summary>Turns quick cast on or off for a slot's skill (right click on the skill cross); "" on success, otherwise why not.</summary>
        public static string ToggleQuickCast(Player player, int slot)
        {
            if (slot < 0 || slot >= ActiveSkillRules.Slots)
            {
                return "No such slot";
            }
            var skill = SkillPoints.TableOf(player)?.Find(Slots(player)[slot]);
            if (skill == null)
            {
                return "Empty slot";
            }
            if (!ActiveSkillRules.CanQuickCast(skill))
            {
                return skill.Needs.Length > 0 ? "Needs a " + skill.Needs + ": it fires from the skill button" : "Fires from the skill button";
            }
            var off = QuickCastOff(player);
            bool nowOn = off.Contains(skill.Id);
            if (nowOn)
            {
                off.Remove(skill.Id);
            }
            else
            {
                off.Add(skill.Id);
            }
            player.m_customData[QuickCastOffKey] = ActiveSkillRules.FormatIds(off);
            // A skill whose quick cast comes back on leaves the skill button.
            if (nowOn)
            {
                var selected = Selected(player);
                foreach (var kind in new List<string>(selected.Keys))
                {
                    if (selected[kind] == slot)
                    {
                        selected[kind] = -1;
                    }
                }
                player.m_customData[SelectedKey] = ActiveSkillRules.FormatSelected(selected);
            }
            Progress.NotifyChanged();
            player.Message(MessageHud.MessageType.TopLeft, skill.Name + (nowOn ? ": quick cast on" : ": quick cast off, it goes on the skill button"));
            return "";
        }

        private static Dictionary<string, int> Selected(Player player)
        {
            return ActiveSkillRules.ParseSelected(player && player.m_customData.TryGetValue(SelectedKey, out string saved) ? saved : "");
        }

        /// <summary>The slot on the skill button for the weapon in hand (-1 for none).</summary>
        public static int SelectedSlot(Player player)
        {
            var selected = Selected(player);
            if (!selected.TryGetValue(WeaponKind(player), out int slot) || slot < 0 || slot >= ActiveSkillRules.Slots)
            {
                return -1;
            }
            var skill = SkillPoints.TableOf(player)?.Find(Slots(player)[slot]);
            return ActiveSkillRules.OnSkillButton(skill, QuickCastOff(player)) ? slot : -1;
        }

        /// <summary>The attack skill on the skill button for the weapon in hand, or null.</summary>
        public static SkillTable.Skill SelectedSkill(Player player)
        {
            int slot = SelectedSlot(player);
            return slot < 0 ? null : SkillPoints.TableOf(player)?.Find(Slots(player)[slot]);
        }

        /// <summary>Puts a skill in a slot ("" clears it); "" on success, otherwise why not.</summary>
        public static string SetSlot(Player player, int slot, string skillId)
        {
            if (slot < 0 || slot >= ActiveSkillRules.Slots)
            {
                return "No such slot";
            }
            var table = SkillPoints.TableOf(player);
            if (table == null)
            {
                return "Choose a class at the Orlog stone first";
            }
            if (!string.IsNullOrEmpty(skillId))
            {
                var skill = table.Find(skillId);
                string refused = ActiveSkillRules.SlotRefusal(skill, LevelOf(player, skill?.Id));
                if (refused.Length > 0)
                {
                    return refused;
                }
                // Only skills that already act can go in a slot (a skill with no text yet: "Doesn't work yet").
                if (Describe(player, skill.Id, 1) == null)
                {
                    return "Doesn't work yet";
                }
                skillId = skill.Id;
            }
            player.m_customData[SlotsKey] = ActiveSkillRules.FormatSlots(ActiveSkillRules.Place(Slots(player), slot, skillId));
            Progress.NotifyChanged();
            return "";
        }

        public static SlotState StateOf(Player player, int slot)
        {
            var skill = SkillPoints.TableOf(player)?.Find(Slots(player)[slot]);
            var state = ActiveSkillRules.State(skill, WeaponKind(player), player.GetEitr(), CostOf(player, skill));
            // God's Rebuke's 4 s cooldown after its stance ends (Krogon's design, 2026-11-29).
            if (skill != null && ActiveSkillRules.IsGodsRebuke(skill.Id) && GodsRebuke.CooldownLeft > 0f)
            {
                state.Blocked = "cooldown";
                state.Usable = false;
            }
            // Valkyrie's 60 s cooldown (Krogon, 2026-12-06, decision 11).
            if (skill != null && skill.Id == ValkyrieRules.SkillId && ValkyrieSummon.CooldownLeft > 0f)
            {
                state.Blocked = "cooldown";
                state.Usable = false;
            }
            // Thunderstride's 10 s cooldown (Krogon, 2026-12-05, decision 7).
            if (skill != null && ActiveSkillRules.IsThunderstride(skill.Id) && Thunderstride.CooldownLeft > 0f)
            {
                state.Blocked = "cooldown";
                state.Usable = false;
            }
            return state;
        }

        /// <summary>A slot's hotkey: an attack skill goes on the skill button for its weapon kind, a cast skill casts.</summary>
        public static void Use(Player player, int slot)
        {
            var skill = SkillPoints.TableOf(player)?.Find(Slots(player)[slot]);
            if (skill == null || LevelOf(player, skill.Id) < 1 || GodsRebuke.Active)
            {
                return;
            }
            if (ActiveSkillRules.IsQuickCast(skill, QuickCastOff(player)))
            {
                var state = StateOf(player, slot);
                if (!state.Usable)
                {
                    player.Message(MessageHud.MessageType.Center, ActiveSkillRules.BlockedMessage(state));
                    return;
                }
                CastSkills.Cast(player, skill, LevelOf(player, skill.Id), state.EitrCost);
                return;
            }
            // On the skill button: an attack skill for its weapon; a cast skill (quick cast off) for the weapon in hand.
            var selected = Selected(player);
            selected[skill.Needs.Length > 0 ? skill.Needs : WeaponKind(player)] = slot;
            player.m_customData[SelectedKey] = ActiveSkillRules.FormatSelected(selected);
            Progress.NotifyChanged();
        }

        /// <summary>
        ///     Why the local player's keys don't go to the game now ("" when they do): chat, console, menu, text input,
        ///     the map, the inventory, a store or the build menu open. Not the game's "gamepad active" state: with a
        ///     controller connected it can be on while playing with keyboard and mouse (keys didn't work, Krogon 2026-11-13).
        /// </summary>
        public static string InputBlocked(Player player)
        {
            if (!player)
            {
                return "no player";
            }
            if (Chat.instance && Chat.instance.HasFocus())
            {
                return "chat";
            }
            if (Console.IsVisible())
            {
                return "console";
            }
            if (Menu.IsVisible())
            {
                return "menu";
            }
            if (TextInput.IsVisible() || Minimap.InTextInput())
            {
                return "text input";
            }
            if (Minimap.IsOpen())
            {
                return "map";
            }
            if (InventoryGui.IsVisible())
            {
                return "inventory";
            }
            if (StoreGui.IsVisible())
            {
                return "store";
            }
            if (Hud.IsPieceSelectionVisible() || Hud.InRadial())
            {
                return "build or radial menu";
            }
            return "";
        }

        public static bool TakesInput(Player player)
        {
            return InputBlocked(player).Length == 0;
        }

        private static bool s_legacyInputOff;

        /// <summary>A key is held: the game's input (ZInput), or Unity's legacy input where the game has it on.</summary>
        public static bool KeyHeld(KeyCode key)
        {
            return key != KeyCode.None && (ZInput.GetKey(key, false) || Legacy(key, false));
        }

        public static bool KeyPressed(KeyCode key)
        {
            return key != KeyCode.None && (ZInput.GetKeyDown(key, false) || Legacy(key, true));
        }

        /// <summary>Unity's legacy input, as a second reading; switched off for good the first time it throws (input system only).</summary>
        private static bool Legacy(KeyCode key, bool down)
        {
            // The side buttons are named the other way round in Unity's legacy input (Mouse3 = back) than in the game's
            // ZInput (Mouse4 = back, Mouse3 = forward); only the game's reading counts, so Mouse4 is one button.
            if (s_legacyInputOff || key == KeyCode.Mouse3 || key == KeyCode.Mouse4)
            {
                return false;
            }
            try
            {
                return down ? Input.GetKeyDown(key) : Input.GetKey(key);
            }
            catch (System.Exception)
            {
                s_legacyInputOff = true;
                return false;
            }
        }

        private static float s_lastIgnoredLog = -100f;

        /// <summary>Logs (at most every 2 s) why a skill key press was ignored, for play-tests.</summary>
        public static void LogIgnored(string key, string why)
        {
            if (Time.time - s_lastIgnoredLog > 2f)
            {
                s_lastIgnoredLog = Time.time;
                Jotunn.Logger.LogInfo($"Orlog: {key} ignored ({why}).");
            }
        }

        private static bool CtrlHeld()
        {
            return KeyHeld(KeyCode.LeftControl) || KeyHeld(KeyCode.RightControl);
        }

        /// <summary>
        ///     The game's F2 toggles its network-stats panel (<c>ConnectPanel.Update</c>). While F2 is a skill slot key and the
        ///     character has a class, plain F2 is the slot's; Ctrl+F2 still opens the panel (Krogon, 2026-11-15: "We need the
        ///     F1 F2 F3 F4 buttons for skills").
        ///     <para>
        ///         Since Krogon's play-test of 2026-12-03 ("pressing F2 brings up the game stats window again"): the panel's
        ///         update is skipped for the one frame F2 goes down. The first version put the panel's root back after the
        ///         game toggled it, through <c>ConnectPanel.m_root</c>, which Valheim 1.0.30 removed, so it had switched itself
        ///         off. Skipping that frame needs no field: the panel only misses one refresh of its numbers.
        ///     </para>
        /// </summary>
        [HarmonyPatch(typeof(ConnectPanel), nameof(ConnectPanel.Update))]
        private static class NoStatsPanelOnSlotKey
        {
            private static bool s_logged;

            private static bool Prefix()
            {
                bool run = true;
                Safe.Run("keep F2 for a skill slot", () =>
                {
                    if (CtrlHeld() || !ZInput.GetKeyDown(KeyCode.F2) || !IsSlotKey(KeyCode.F2)
                        || !Player.m_localPlayer || Attributes.ClassOf(Player.m_localPlayer) == null)
                    {
                        return;
                    }
                    run = false;
                    if (!s_logged)
                    {
                        s_logged = true;
                        Jotunn.Logger.LogInfo("Orlog: F2 is a skill slot key: the game's network panel stays shut (Ctrl+F2 opens it).");
                    }
                });
                return run;
            }
        }

        private static bool IsSlotKey(KeyCode key)
        {
            foreach (var entry in OrlogConfig.SlotKeys)
            {
                if (entry != null && entry.Value == key)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Called every frame: the slot hotkeys.</summary>
        public static void Tick()
        {
            var player = Player.m_localPlayer;
            if (!player || !Progress.Ready)
            {
                return;
            }
            for (int i = 0; i < ActiveSkillRules.Slots; i++)
            {
                var key = OrlogConfig.SlotKeys[i].Value;
                // Ctrl+F1/F2/F3 stay the game's own (mouse capture, the F2 network panel, hiding the HUD).
                if (!KeyPressed(key) || CtrlHeld())
                {
                    continue;
                }
                string why = Attributes.ClassOf(player) == null ? "no class" : InputBlocked(player);
                if (why.Length == 0 && Slots(player)[i].Length == 0)
                {
                    why = "slot " + (i + 1) + " is empty";
                }
                if (why.Length > 0)
                {
                    LogIgnored(key.ToString(), why);
                    continue;
                }
                int slot = i;
                Safe.Run("use a skill slot", () => Use(player, slot));
            }
        }

        // ------------------------------------------------------------ the UI's answers (classes-ui-brief.md §3)

        public static string BarJson(Player player)
        {
            var slots = Slots(player);
            var json = new StringBuilder("{");
            for (int i = 0; i < ActiveSkillRules.Slots; i++)
            {
                json.Append("\"slot").Append(i).Append("\":\"").Append(slots[i]).Append("\",");
                json.Append("\"key").Append(i).Append("\":\"").Append(KeyLabel(OrlogConfig.SlotKeys[i].Value)).Append("\",");
            }
            var table = SkillPoints.TableOf(player);
            var off = QuickCastOff(player);
            for (int i = 0; i < ActiveSkillRules.Slots; i++)
            {
                var skill = table?.Find(slots[i]);
                json.Append("\"quick").Append(i).Append("\":").Append(ActiveSkillRules.IsQuickCast(skill, off) ? "true" : "false").Append(',');
                json.Append("\"quickable").Append(i).Append("\":").Append(ActiveSkillRules.CanQuickCast(skill) ? "true" : "false").Append(',');
            }
            json.Append("\"skillButton\":\"").Append(KeyLabel(OrlogConfig.SkillButton.Value)).Append("\",");
            json.Append("\"selected\":").Append(SelectedSlot(player).ToString(CultureInfo.InvariantCulture));
            return json.Append('}').ToString();
        }

        public static string SlotStateJson(Player player, int slot)
        {
            if (slot < 0 || slot >= ActiveSkillRules.Slots || Slots(player)[slot].Length == 0)
            {
                return "";
            }
            var state = StateOf(player, slot);
            var json = new StringBuilder("{");
            json.Append("\"usable\":").Append(state.Usable ? "true" : "false").Append(',');
            json.Append("\"blocked\":\"").Append(state.Blocked).Append("\",");
            json.Append("\"needs\":\"").Append(state.Needs).Append("\",");
            // God's Rebuke (4 s), Thunderstride (10 s) and Valkyrie (60 s) have a cooldown; D2's bow skills and Inner Sight have none.
            var skill = SkillPoints.TableOf(player)?.Find(Slots(player)[slot]);
            bool rebuke = skill != null && ActiveSkillRules.IsGodsRebuke(skill.Id);
            bool stride = skill != null && ActiveSkillRules.IsThunderstride(skill.Id);
            bool valkyrie = skill != null && skill.Id == ValkyrieRules.SkillId;
            float left = rebuke ? GodsRebuke.CooldownLeft : stride ? Thunderstride.CooldownLeft : valkyrie ? ValkyrieSummon.CooldownLeft : 0f;
            float total = rebuke ? GodsRebuke.CooldownTotal : stride ? Thunderstride.CooldownTotal : valkyrie ? ValkyrieSummon.CooldownTotal : 0f;
            json.Append("\"cooldown\":").Append(left.ToString("0.###", CultureInfo.InvariantCulture))
                .Append(",\"cooldownTotal\":").Append(total.ToString("0.###", CultureInfo.InvariantCulture)).Append(',');
            json.Append("\"eitrCost\":").Append(state.EitrCost.ToString("0.###", CultureInfo.InvariantCulture));
            return json.Append('}').ToString();
        }

        private static string KeyLabel(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0:
                    return "Left click";
                case KeyCode.Mouse1:
                    return "Right click";
                case KeyCode.Mouse2:
                    return "Middle click";
                case KeyCode.Mouse3:
                    return "Mouse 5";
                case KeyCode.Mouse4:
                    return "Mouse 4";
                case KeyCode.None:
                    return "none";
                default:
                    return key.ToString();
            }
        }
    }
}
