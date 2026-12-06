using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Orlog.Rules
{
    /// <summary>
    ///     Per-level values of a class's active skills (<c>Orlog/Data/&lt;class&gt;_skill_values.csv</c>, Diablo 2's numbers
    ///     from <c>data/d2-reference/amazon_levels.csv</c>). No game dependencies, so it is unit-tested.
    /// </summary>
    internal sealed class SkillValueTable
    {
        public const int Levels = 20;

        private readonly Dictionary<string, float[]> _values = new Dictionary<string, float[]>(StringComparer.OrdinalIgnoreCase);

        private static string Key(string id, string value) => id + "|" + value;

        public bool Has(string id, string value) => _values.ContainsKey(Key(id, value));

        /// <summary>The value at a skill level (0 below level 1 or when missing; past the table, its last value).</summary>
        public float Get(string id, string value, int level)
        {
            if (level < 1 || !_values.TryGetValue(Key(id, value), out var row))
            {
                return 0f;
            }
            return row[Math.Min(level, Levels) - 1];
        }

        public IEnumerable<string> SkillIds => _values.Keys.Select(k => k.Substring(0, k.IndexOf('|'))).Distinct(StringComparer.OrdinalIgnoreCase);

        public static SkillValueTable Parse(string csv, string file, List<string> errors)
        {
            var columns = new List<string> { "id", "value" };
            for (int i = 1; i <= Levels; i++)
            {
                columns.Add("l" + i.ToString(CultureInfo.InvariantCulture));
            }
            var table = new SkillValueTable();
            foreach (var row in Table.Read(csv, file, columns.ToArray(), errors))
            {
                string id = row["id"].Trim(), value = row["value"].Trim();
                if (id.Length == 0 || value.Length == 0 || table._values.ContainsKey(Key(id, value)))
                {
                    errors.Add($"{file}: '{id}' '{value}' is empty or listed twice.");
                    continue;
                }
                var levels = new float[Levels];
                for (int i = 0; i < Levels; i++)
                {
                    levels[i] = Table.Float(row, "l" + (i + 1).ToString(CultureInfo.InvariantCulture), errors);
                }
                table._values[Key(id, value)] = levels;
            }
            return table;
        }
    }

    /// <summary>Why a skill slot can't be used right now (<c>classes-ui-brief.md</c> §3, <c>GetSlotStateJson</c>).</summary>
    internal struct SlotState
    {
        public bool Usable;
        /// <summary><c>""</c>, <c>weapon</c>, <c>eitr</c> or <c>cooldown</c>.</summary>
        public string Blocked;
        public string Needs;
        public float EitrCost;
    }

    /// <summary>The four skill slots, the skill button and the active skills' numbers (roadmap C5). Unit-tested.</summary>
    internal static class ActiveSkillRules
    {
        public const int Slots = 4;

        /// <summary>One D2 yard in metres.</summary>
        public const float MetresPerYard = 0.9144f;

        /// <summary>Multishot's fan: 5° between arrows, at most 60° in all (agreed by Krogon, 2026-11-15).</summary>
        public const float FanSpacing = 5f;
        public const float FanMax = 60f;

        // ------------------------------------------------------------ slots

        /// <summary>The saved slots, <c>id0;id1;id2;id3</c>; always 4 entries ("" = empty).</summary>
        public static string[] ParseSlots(string saved)
        {
            var slots = new string[Slots];
            var parts = (saved ?? "").Split(';');
            for (int i = 0; i < Slots; i++)
            {
                slots[i] = i < parts.Length ? parts[i].Trim() : "";
            }
            return slots;
        }

        /// <summary>
        ///     The slots with every skill the character has no points in emptied (after a respec the cross kept the old
        ///     skills: Krogon, 2026-11-15).
        /// </summary>
        public static string[] OnlyLearned(string[] slots, Func<string, int> levelOf)
        {
            var result = ParseSlots(FormatSlots(slots));
            for (int i = 0; i < Slots; i++)
            {
                if (result[i].Length > 0 && levelOf(result[i]) < 1)
                {
                    result[i] = "";
                }
            }
            return result;
        }

        public static string FormatSlots(string[] slots)
        {
            return string.Join(";", Enumerable.Range(0, Slots).Select(i => slots != null && i < slots.Length ? slots[i] ?? "" : ""));
        }

        /// <summary>Why <paramref name="skill" /> can't go in a slot, "" if it can.</summary>
        public static string SlotRefusal(SkillTable.Skill skill, int points)
        {
            if (skill == null)
            {
                return "Unknown skill";
            }
            if (skill.Kind == "passive")
            {
                return "Passive skills don't take a slot";
            }
            if (!skill.Works)
            {
                return "Coming later";
            }
            return points > 0 || skill.IsBasic ? "" : "Not learned yet";
        }

        /// <summary>The slots with <paramref name="id" /> in <paramref name="slot" /> ("" clears it); a skill in another slot moves.</summary>
        public static string[] Place(string[] slots, int slot, string id)
        {
            var result = ParseSlots(FormatSlots(slots));
            if (slot < 0 || slot >= Slots)
            {
                return result;
            }
            id = id ?? "";
            for (int i = 0; i < Slots; i++)
            {
                if (id.Length > 0 && string.Equals(result[i], id, StringComparison.OrdinalIgnoreCase))
                {
                    result[i] = "";
                }
            }
            result[slot] = id;
            return result;
        }

        /// <summary>
        ///     Whether a slot's skill can be used now. In order: the weapon it needs isn't in hand (attack skills only;
        ///     <paramref name="weaponKind" /> is <c>bow</c>, <c>spear</c> or ""), then not enough eitr.
        /// </summary>
        public static SlotState State(SkillTable.Skill skill, string weaponKind, float eitr, float cost)
        {
            var state = new SlotState { Blocked = "", Needs = skill?.Needs ?? "", EitrCost = cost };
            if (skill == null)
            {
                state.Blocked = "weapon";
                return state;
            }
            if (skill.Needs.Length > 0 && !string.Equals(skill.Needs, weaponKind, StringComparison.OrdinalIgnoreCase))
            {
                state.Blocked = "weapon";
            }
            else if (cost > 0f && eitr < cost)
            {
                state.Blocked = "eitr";
            }
            state.Usable = state.Blocked.Length == 0;
            return state;
        }

        /// <summary>The message for a blocked skill button press.</summary>
        public static string BlockedMessage(SlotState state)
        {
            switch (state.Blocked)
            {
                case "weapon":
                    return state.Needs.Length > 0 ? "Need " + state.Needs : "Wrong weapon";
                case "eitr":
                    return "Not enough eitr";
                case "cooldown":
                    return "Not ready yet";
                default:
                    return "";
            }
        }

        /// <summary>The slot each weapon kind last had on the skill button, saved as <c>bow:0;spear:2</c> (user, 2026-11-11).</summary>
        public static Dictionary<string, int> ParseSelected(string saved)
        {
            var result = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var part in (saved ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int colon = part.IndexOf(':');
                if (colon > 0 && int.TryParse(part.Substring(colon + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out int slot)
                    && slot >= -1 && slot < Slots)
                {
                    result[part.Substring(0, colon).Trim()] = slot;
                }
            }
            return result;
        }

        public static string FormatSelected(IDictionary<string, int> selected)
        {
            return string.Join(";", selected.OrderBy(p => p.Key, StringComparer.Ordinal)
                .Select(p => p.Key + ":" + p.Value.ToString(CultureInfo.InvariantCulture)));
        }

        // ------------------------------------------------------------ quick cast (user, 2026-11-13)

        /// <summary>Only a skill that needs no weapon can quick cast (cast from its slot key); one that needs a weapon goes on right click.</summary>
        public static bool CanQuickCast(SkillTable.Skill skill)
        {
            return skill != null && skill.Kind == "cast" && skill.Needs.Length == 0;
        }

        /// <summary>Quick cast is on unless the player turned it off for that skill (saved as the skills with it off).</summary>
        public static bool IsQuickCast(SkillTable.Skill skill, ICollection<string> quickCastOff)
        {
            return CanQuickCast(skill) && (quickCastOff == null || !quickCastOff.Contains(skill.Id));
        }

        /// <summary>Whether a slot's skill can be on the skill button: an attack skill, or a cast skill with quick cast off.</summary>
        public static bool OnSkillButton(SkillTable.Skill skill, ICollection<string> quickCastOff)
        {
            return skill != null && (skill.Kind == "attack" || (skill.Kind == "cast" && !IsQuickCast(skill, quickCastOff)));
        }

        public static HashSet<string> ParseIds(string saved)
        {
            return new HashSet<string>((saved ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()).Where(s => s.Length > 0),
                StringComparer.OrdinalIgnoreCase);
        }

        public static string FormatIds(IEnumerable<string> ids)
        {
            return string.Join(";", ids.OrderBy(i => i, StringComparer.Ordinal));
        }

        // ------------------------------------------------------------ numbers

        /// <summary>The eitr cost: D2's mana per level from the values table (D2R where it differs), else the tree's formula.</summary>
        public static float EitrCost(SkillTable.Skill skill, SkillValueTable values, int level)
        {
            if (skill == null || skill.Kind == "passive")
            {
                return 0f;
            }
            if (values != null && values.Has(skill.Id, "mana_cost"))
            {
                return Math.Max(0f, values.Get(skill.Id, "mana_cost", Math.Max(1, level)));
            }
            return SkillRules.EitrCost(skill, level);
        }

        /// <summary>
        ///     The damage a skill adds, as a share of the shot's own damage (bow + arrow, as the game worked it out for
        ///     this shot): <paramref name="percent" /> from the values table × the admin's multiplier. Krogon, 2026-11-16
        ///     (#72): "All scale off the weapon"; Diablo 2's fixed points and the table that converted them are gone.
        /// </summary>
        public static float ShareOfShot(float shotDamage, float percent, float multiplier = 1f)
        {
            return Math.Max(0f, shotDamage) * Math.Max(0f, percent) / 100f * Math.Max(0f, multiplier);
        }

        /// <summary>Multishot's angle for arrow <paramref name="index" /> of <paramref name="count" />, centred on the aim.</summary>
        public static float FanAngle(int index, int count, float spacing = FanSpacing, float max = FanMax)
        {
            if (count <= 1)
            {
                return 0f;
            }
            float step = Math.Min(spacing, max / (count - 1));
            return (index - (count - 1) / 2f) * step;
        }

        // ------------------------------------------------------------ the ghost javelin (Krogon, 2026-11-28, C6)

        public const string GungnirsThrowId = "GungnirsThrow";
        public const string LightningBoltId = "LightningBolt";
        public const string PlagueJavelinId = "PlagueJavelin";
        /// <summary>Rán's Hook (Krogon, 2026-11-28): Poison Javelin's place on the spear tab.</summary>
        public const string RansHookId = "RansHook";
        /// <summary>Lightning Fury (Krogon's design, 2026-11-29, <c>docs/class-design.md</c> §5b).</summary>
        public const string LightningFuryId = "LightningFury";

        /// <summary>How long a ghost spear stays where it stuck, fading out (decision 8: "Sticks, then fades", about a second).</summary>
        public const float GhostFadeSeconds = 1f;

        /// <summary>
        ///     A skill thrown as a ghost copy of the spear from the spear's own throw (the game's secondary attack): Gungnir's
        ///     Throw and the javelin skills built so far (Lightning Bolt, Plague Javelin). The spear stays in hand.
        /// </summary>
        public static bool Throws(string skillId)
        {
            return string.Equals(skillId, GungnirsThrowId, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(skillId, LightningBoltId, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(skillId, PlagueJavelinId, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(skillId, RansHookId, StringComparison.OrdinalIgnoreCase)
                   || string.Equals(skillId, LightningFuryId, StringComparison.OrdinalIgnoreCase);
        }

        // ------------------------------------------------------------ the sky strike, Lightning Fury and Pierce (Krogon, 2026-11-29)

        /// <summary>
        ///     Lightning Bolt's sky strike falls this long after the ghost sticks (decision 7: Krogon approved "about half a
        ///     second" of gathering static and brightening glow). A constant, not a table row: every player's game draws it.
        /// </summary>
        public const float SkyStrikeDelay = 0.5f;

        /// <summary>
        ///     Players within this many metres of a sky strike feel the camera shake (decision 8: "about 15 m"; 20 m since the stronger shake of 2026-12-04, so it carries a little further; the strike is the
        ///     one skill effect of ours that shakes since 2026-12-04, decision 28).
        /// </summary>
        public const float SkyStrikeShakeRange = 20f;

        /// <summary>
        ///     The sky strike's shake strength (the game's: it fades by 1 a second, and the camera turns by strength³ degrees,
        ///     less with distance). 2.5 since Krogon's check of 2026-12-04 ("screenshake is back, but super weak"; it was 1.5).
        /// </summary>
        public const float SkyStrikeShakeStrength = 2.5f;

        /// <summary>
        ///     How bright Lightning Bolt's stuck ghost glows while the sky strike gathers (decision 7: "glow brighter and
        ///     brighter until it is struck"): 0 when it sticks, rising faster towards the end, 1 at the strike.
        /// </summary>
        public static float StrikeCharge(float sinceStuck, float delay)
        {
            if (delay <= 0f || sinceStuck >= delay)
            {
                return 1f;
            }
            if (sinceStuck <= 0f)
            {
                return 0f;
            }
            float f = sinceStuck / delay;
            return f * f;
        }

        /// <summary>
        ///     Whether a shot can pass through an enemy with Pierce (decision 13: "plain hits"): a plain bow or crossbow
        ///     shot (no skill), Multishot, Strafe, Snipe, Forked Lightning, Gungnir's Throw and Lightning Fury. Shots built
        ///     around stopping (the blasts, clouds, Shackle Shot, Lightning Bolt, Rán's Hook) don't, and Wind Lance already
        ///     passes through everything. <paramref name="skillId" /> is null or empty for a plain shot.
        /// </summary>
        public static bool CanPierce(string skillId, bool bowShot)
        {
            if (string.IsNullOrEmpty(skillId))
            {
                return bowShot;
            }
            switch (skillId)
            {
                case "MultipleShot":
                case "Strafe":
                case "Snipe":
                case "ForkedLightning":
                case GungnirsThrowId:
                case LightningFuryId:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        ///     Lightning Fury's burst (Krogon's design): the enemies it sends a bolt at, by their index in
        ///     <paramref name="distances" /> (each enemy's distance from the burst): those within <paramref name="radius" />,
        ///     closest first, at most <paramref name="bolts" /> (rank + 1). The struck creature can be one of them.
        /// </summary>
        public static List<int> FuryTargets(IList<float> distances, float radius, int bolts)
        {
            return ForkTargets(distances, radius, bolts);
        }

        /// <summary>
        ///     Whether a Lightning Fury bolt may hit a creature: never the one the javelin struck at this burst unless that
        ///     creature is the bolt's own target (Krogon's design: "Handle the impact target explicitly so an overlapping spawn
        ///     collider can't make every outgoing bolt hit it for free"), and never twice.
        /// </summary>
        public static bool FuryBoltMayHit(bool isImpactCreature, bool isBoltsTarget, bool alreadyHit)
        {
            return !alreadyHit && (!isImpactCreature || isBoltsTarget);
        }

        /// <summary>
        ///     Plague Javelin's cloud: its radius <paramref name="elapsed" /> seconds after the javelin landed, spreading
        ///     evenly from nothing to <paramref name="maxRadius" /> over the cloud's <paramref name="duration" /> (decision 14:
        ///     "Grows to 4 m", over D2's poison time). The full radius with no duration.
        /// </summary>
        public static float SpreadRadius(float maxRadius, float elapsed, float duration)
        {
            if (maxRadius <= 0f)
            {
                return 0f;
            }
            if (duration <= 0f)
            {
                return maxRadius;
            }
            return maxRadius * Math.Max(0f, Math.Min(1f, elapsed / duration));
        }

        // ------------------------------------------------------------ Jab and Impale (Krogon, 2026-11-28, C6)

        public const string JabId = "Jab";
        public const string ImpaleId = "Impale";
        public const string OdinsDanceId = "OdinsDance";
        public const string GodsRebukeId = "GodsRebuke";
        public const string ThunderstrideId = "Thunderstride";

        /// <summary>
        ///     A skill that rides the spear's own thrust (its main attack) from the skill button: Jab (thrust after thrust
        ///     while held, decision 2), Impale (one heavy thrust, decision 12) and Odin's Dance (the thrust replaced by the
        ///     atgeir's spin, spin after spin while held: Krogon, 2026-12-04, docs/handoffs/claude-adoring-darwin-0nriyi.md
        ///     decision 3).
        /// </summary>
        public static bool Thrusts(string skillId)
        {
            return string.Equals(skillId, JabId, StringComparison.OrdinalIgnoreCase) || string.Equals(skillId, ImpaleId, StringComparison.OrdinalIgnoreCase) ||
                   IsOdinsDance(skillId);
        }

        public static bool IsOdinsDance(string skillId)
        {
            return string.Equals(skillId, OdinsDanceId, StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsGodsRebuke(string skillId)
        {
            return string.Equals(skillId, GodsRebukeId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Thunderstride (Krogon, 2026-12-05): a dash on the press, no attack of the spear's own.</summary>
        public static bool IsThunderstride(string skillId)
        {
            return string.Equals(skillId, ThunderstrideId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     Odin's Dance's sweep: the full circle (Krogon's design: "a 360° sweep"). The game's melee sweep skips its
        ///     "in front" test from 180° up (Attack.DoMeleeAttack), so enemies behind are hit too.
        /// </summary>
        public const float OdinsDanceAngle = 360f;

        // ------------------------------------------------------------ Odin's Dance channelled (decisions 19-21)

        /// <summary>
        ///     Odin's Dance held loops one full turn of the spin's clip (Krogon, 2026-12-04, decision 19: "the character does the
        ///     initial windup of the spin, and then continues spinning as long as the right click is pressed down"). The clip's
        ///     turn is read as it plays: <paramref name="times" /> and <paramref name="yaws" /> are the first
        ///     <paramref name="count" /> samples of this pass (the clip's normalised time and the hips' turn about the body,
        ///     unwrapped, degrees), and the hit comes at <paramref name="hitTime" />. The loop is the quickest stretch of the
        ///     clip over which the hips turn exactly one whole turn (360°) and that holds the hit: so the pose at its end matches
        ///     its start, each loop passes the hit once, and the wind-up and the clip's slow settle at the end are left out (they
        ///     made the loop stall: play-test video, 2026-12-04, "needs smoothing out"). False when the clip has no such stretch
        ///     yet.
        /// </summary>
        public static bool SpinLoop(float[] times, float[] yaws, int count, float hitTime, out float from, out float to)
        {
            from = -1f;
            to = -1f;
            if (times == null || yaws == null || hitTime < 0f)
            {
                return false;
            }
            int n = Math.Min(count, Math.Min(times.Length, yaws.Length));
            float best = float.MaxValue;
            for (int j = 1; j < n; j++)
            {
                if (times[j] < hitTime)
                {
                    continue;
                }
                // The latest sample a whole turn behind this one, then the exact moment between it and the next.
                for (int k = j - 1; k >= 0; k--)
                {
                    float turned = yaws[j] - yaws[k];
                    if (Math.Abs(turned) < 360f)
                    {
                        continue;
                    }
                    float target = yaws[j] - (turned > 0f ? 360f : -360f);
                    float a = yaws[k], b = yaws[k + 1];
                    float f = Math.Abs(b - a) > 1e-4f ? (target - a) / (b - a) : 0f;
                    float start = times[k] + (times[k + 1] - times[k]) * Math.Max(0f, Math.Min(1f, f));
                    if (start <= hitTime && times[j] - start < best)
                    {
                        best = times[j] - start;
                        from = start;
                        to = times[j];
                    }
                    break;
                }
            }
            return from >= 0f;
        }

        /// <summary>
        ///     The held spin's speed, degrees a second: the clip's own, so the turn by code carries on as the clip turned.
        ///     From the clip's quickest whole turn (<paramref name="turnShare" /> of the clip, <see cref="SpinLoop" />) when it
        ///     has one, else from the hips' quickest moment (<paramref name="peakPerClip" />, degrees per whole clip); the clip
        ///     lasts <paramref name="clipSeconds" /> at speed 1 and plays at <paramref name="animSpeed" />. Kept within
        ///     <see cref="DanceSpinMin" /> to <see cref="DanceSpinMax" /> (safety bounds against a bad measurement, not tuning).
        /// </summary>
        public static float DanceSpinRate(float turnShare, float peakPerClip, float clipSeconds, float animSpeed)
        {
            clipSeconds = Math.Max(0.01f, clipSeconds);
            animSpeed = Math.Max(0.01f, animSpeed);
            float rate = turnShare > 1e-3f ? 360f / (turnShare * clipSeconds / animSpeed) : Math.Abs(peakPerClip) * animSpeed / clipSeconds;
            if (float.IsNaN(rate) || rate <= 0f)
            {
                rate = DanceSpinMin;
            }
            return Math.Max(DanceSpinMin, Math.Min(DanceSpinMax, rate));
        }

        /// <summary>The slowest held spin, degrees a second (half a turn a second).</summary>
        public const float DanceSpinMin = 180f;

        /// <summary>The fastest held spin, degrees a second (four turns a second).</summary>
        public const float DanceSpinMax = 1440f;

        /// <summary>
        ///     The held spin's share of its full speed <paramref name="seconds" /> after the hold began: from
        ///     <see cref="DanceSpinRampFrom" /> up to full over <see cref="DanceSpinRampSeconds" /> (the clip turns slowly round
        ///     its hit; starting at full speed jerks).
        /// </summary>
        public static float DanceSpinRamp(float seconds)
        {
            if (seconds >= DanceSpinRampSeconds)
            {
                return 1f;
            }
            float t = Math.Max(0f, seconds) / DanceSpinRampSeconds;
            return DanceSpinRampFrom + (1f - DanceSpinRampFrom) * t;
        }

        public const float DanceSpinRampFrom = 0.3f;
        public const float DanceSpinRampSeconds = 0.2f;

        /// <summary>How many whole turns (360°) the spin completed going from <paramref name="before" /> to <paramref name="after" /> degrees.</summary>
        public static int WholeTurns(float before, float after)
        {
            return (int)Math.Floor(after / 360f) - (int)Math.Floor(before / 360f);
        }

        // ------------------------------------------------------------ God's Rebuke (Krogon's design, 2026-11-29, §5b)

        /// <summary>
        ///     A hit is guarded when the direction to its attacker (<paramref name="toAttackerX" />, <paramref name="toAttackerZ" />,
        ///     flat) lies within the arc (<paramref name="arcDeg" />, 240° in the table) centred on the locked facing: the
        ///     angle between them at most half the arc. Rear hits (outside it) follow the normal rules. A hit with no
        ///     direction counts as from the front.
        /// </summary>
        public static bool RebukeGuards(float toAttackerX, float toAttackerZ, float facingX, float facingZ, float arcDeg)
        {
            float a = (float)Math.Sqrt(toAttackerX * toAttackerX + toAttackerZ * toAttackerZ);
            float f = (float)Math.Sqrt(facingX * facingX + facingZ * facingZ);
            if (a < 1e-4f || f < 1e-4f)
            {
                return true;
            }
            float cos = (toAttackerX * facingX + toAttackerZ * facingZ) / (a * f);
            return cos >= (float)Math.Cos(Math.Max(0f, Math.Min(360f, arcDeg)) / 2f * Math.PI / 180f) - 1e-5f;
        }

        /// <summary>
        ///     The guard on a mixed hit: only the physical parts (blunt, slash, pierce) lose <paramref name="guardPct" /> (50%);
        ///     fire, frost, lightning, poison and spirit go through. Returns the damage prevented (the bash's charge, decision 10:
        ///     "the half cut off, before armour").
        /// </summary>
        public static float RebukeSplit(ref float blunt, ref float slash, ref float pierce, float guardPct)
        {
            float keep = 1f - Math.Max(0f, Math.Min(100f, guardPct)) / 100f;
            float before = Math.Max(0f, blunt) + Math.Max(0f, slash) + Math.Max(0f, pierce);
            blunt = Math.Max(0f, blunt) * keep;
            slash = Math.Max(0f, slash) * keep;
            pierce = Math.Max(0f, pierce) * keep;
            return before - (blunt + slash + pierce);
        }

        /// <summary>How full the bash's charge is, 0 to 1: the damage prevented against <paramref name="fullPct" /> (35%) of max health.</summary>
        public static float RebukeCharge(float absorbed, float maxHealth, float fullPct)
        {
            float full = Math.Max(0f, maxHealth) * Math.Max(0f, fullPct) / 100f;
            if (full <= 1e-4f)
            {
                return absorbed > 0f ? 1f : 0f;
            }
            return Math.Max(0f, Math.Min(1f, absorbed / full));
        }

        /// <summary>The bash's share of a thrust's damage, percent: the even line from <paramref name="minPct" /> (no charge) to <paramref name="maxPct" /> (full).</summary>
        public static float RebukeBashPercent(float minPct, float maxPct, float charge)
        {
            float c = Math.Max(0f, Math.Min(1f, charge));
            return minPct + (maxPct - minPct) * c;
        }

        /// <summary>
        ///     Whether a creature is in the bash's reach: within <paramref name="rangeM" /> (3 m) and inside the frontal arc
        ///     (<paramref name="arcDeg" />, 120°) of the facing. <paramref name="toX" />, <paramref name="toZ" /> point to it, flat.
        /// </summary>
        public static bool InBashArc(float toX, float toZ, float facingX, float facingZ, float arcDeg, float rangeM)
        {
            float d = (float)Math.Sqrt(toX * toX + toZ * toZ);
            if (d > Math.Max(0f, rangeM))
            {
                return false;
            }
            return d < 0.3f || RebukeGuards(toX, toZ, facingX, facingZ, arcDeg);
        }

        // ------------------------------------------------------------ Jab's held loop (Krogon's play-test, 2026-11-30)

        /// <summary>
        ///     Jab held: the thrust plays as normal up to full reach, then only the stretch around full reach loops (short pokes
        ///     back and forth), and the thrust ends as normal on release (Krogon: "the animation should loop where the spear
        ///     is extended at its furthest to the target and short back and forth, like poking repeatedly instead of doing the
        ///     full swing"). Each loop goes back this far before the hit's moment (a share of the clip)…
        /// </summary>
        public const float JabLoopBefore = 0.16f;

        /// <summary>
        ///     …from this far past it (the spear just starting to come back). 0.02 since Krogon's log of 2026-12-04: the spear's
        ///     hit comes at 0.87 of its clip and the game starts ending the thrust soon after, so at 0.06 past it (0.93) the
        ///     thrust had already ended in all but one of about 40 held thrusts.
        /// </summary>
        public const float JabLoopAfter = 0.02f;

        /// <summary>
        ///     The loop's animation speed against the thrust's: the loop covers a smaller stretch of the clip, so it plays slower
        ///     to keep the decided pace of thrusts a second (Jab's 2.5× full thrusts, decision 3 of the Jab round): one poke
        ///     takes as long as one 2.5× thrust did, so damage a second is unchanged.
        /// </summary>
        public const float JabLoopSpeedScale = (JabLoopBefore + JabLoopAfter) * JabLoopPace;

        /// <summary>The loop's animation speed against the thrust's for a given pace (1 = one poke per 2.5× thrust's time).</summary>
        public static float JabLoopSpeedScaleFor(float pace)
        {
            return (JabLoopBefore + JabLoopAfter) * Math.Max(0.05f, pace);
        }

        /// <summary>
        ///     The pokes' pace against one poke per 2.5× thrust: 0.6, Krogon's pick after trying paces in game with
        ///     <c>orlog_jabpace</c> (2026-12-04, phone page step rt6-pace: "0.6 default"; 0.85 before felt "super fast"). Damage
        ///     per poke is unchanged, so damage a second is 40% below the old thrusts'.
        /// </summary>
        public const float JabLoopPace = 0.6f;

        /// <summary>
        ///     Where a held Jab's clip goes next: -1 to let it play on, else the normalised time to jump back to. It jumps once
        ///     the clip is <see cref="JabLoopAfter" /> past the hit (<paramref name="hitTime" />), back to
        ///     <see cref="JabLoopBefore" /> before it (never before the clip's start).
        /// </summary>
        public static float JabLoopRewind(float time, float hitTime)
        {
            if (hitTime <= 0f || time < hitTime + JabLoopAfter)
            {
                return -1f;
            }
            return JabLoopStart(hitTime);
        }

        /// <summary>Where a held Jab's loop starts: <see cref="JabLoopBefore" /> before the hit, never before the clip's start.</summary>
        public static float JabLoopStart(float hitTime)
        {
            return Math.Max(0.001f, hitTime - JabLoopBefore);
        }

        public static bool IsImpale(string skillId)
        {
            return string.Equals(skillId, ImpaleId, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     The animator speed a thrust skill should play at now. The game sets the animator's speed from the attack
        ///     clip's events and rests it at 1 otherwise (other mods, Corruption's Swift among them, scale it on top), so the
        ///     skill's factor is applied once to whatever base it finds: <paramref name="current" /> is the animator's speed,
        ///     <paramref name="lastSet" /> what this rule last set (or a negative number) and <paramref name="lastFactor" />
        ///     the factor it was set with. When the speed is still what was last set for the same factor nothing changes;
        ///     when the factor changed (Jab to Impale) the old one is taken back off first; any other value is a new base.
        /// </summary>
        /// <summary>The game's hit pause: <c>CharacterAnimEvent.FreezeFrame</c> sets the animator's speed to 0.0001 (below 0.01 counts as paused).</summary>
        public static bool IsHitPause(float animatorSpeed)
        {
            return animatorSpeed < 0.01f;
        }

        public static float ThrustAnimSpeed(float current, float lastSet, float lastFactor, float factor)
        {
            if (factor <= 0f)
            {
                return current;
            }
            bool same = lastSet > 0f && Math.Abs(current - lastSet) < 0.001f;
            if (same && Math.Abs(lastFactor - factor) < 0.001f)
            {
                return current;
            }
            float baseSpeed = same && lastFactor > 0f ? current / lastFactor : current;
            return baseSpeed * factor;
        }

        /// <summary>Impale's double wear (decision 11): true when the roll (0 to 1) falls inside the chance (in %).</summary>
        public static bool ImpaleWearsTwice(float roll, float chancePercent)
        {
            return chancePercent > 0f && roll * 100f < chancePercent;
        }

        /// <summary>A creature slowed by Impale moves and attacks at 1 − slow% of its speed (never below a tenth).</summary>
        public static float SlowFactor(float slowPercent)
        {
            return Math.Max(0.1f, 1f - Math.Max(0f, slowPercent) / 100f);
        }

        // ------------------------------------------------------------ Rán's Hook (Krogon, 2026-11-28, decisions 17-25)

        /// <summary>A hit within the hook's reach pulls (decision 20; the reach grows 15 → 50 m with skill level).</summary>
        public static bool HookInReach(float distance, float reach)
        {
            return reach > 0f && distance <= reach;
        }

        /// <summary>
        ///     The centre-to-centre distance at which the pull ends: <paramref name="stop" /> metres between the two
        ///     bodies' edges (decision 23: "about 2 m in front of you"), so a troll doesn't end up inside the thrower.
        /// </summary>
        public static float HookStopDistance(float stop, float radiusA, float radiusB)
        {
            return Math.Max(0f, stop) + Math.Max(0f, radiusA) + Math.Max(0f, radiusB);
        }

        /// <summary>The longest a pull may take: the distance at the pull's speed, plus a second's grace.</summary>
        public static float HookMaxSeconds(float distance, float speed)
        {
            return speed <= 0f ? 1f : Math.Max(0f, distance) / speed + 1f;
        }

        /// <summary>
        ///     A pull that hasn't closed at least a fifth of what its speed should have in the last check is stuck
        ///     (a wall, a tree or a rock in the way: decision 23 stops it there).
        /// </summary>
        public static bool HookStuck(float closedSinceCheck, float secondsSinceCheck, float speed)
        {
            return secondsSinceCheck > 0f && closedSinceCheck < speed * secondsSinceCheck * 0.2f;
        }

        /// <summary>How visible a stuck ghost spear is, <paramref name="sinceStuck" /> seconds after it stuck: 1 → 0 over <paramref name="fade" />.</summary>
        public static float GhostAlpha(float sinceStuck, float fade = GhostFadeSeconds)
        {
            if (sinceStuck <= 0f)
            {
                return 1f;
            }
            return fade <= 0f ? 0f : Math.Max(0f, 1f - sinceStuck / fade);
        }

        // ------------------------------------------------------------ Wind Lance and Forked Lightning (user, 2026-11-16)

        /// <summary>
        ///     A skill whose shot is charged: held on the skill button past full draw (Wind Lance; Snipe since
        ///     2026-11-18).
        /// </summary>
        public static bool Charges(string skillId)
        {
            return string.Equals(skillId, "WindLance", StringComparison.OrdinalIgnoreCase) || IsSnipe(skillId);
        }

        public static bool IsSnipe(string skillId)
        {
            return string.Equals(skillId, "Snipe", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        ///     The values-table row with a charged skill's charge time: Wind Lance must be held <c>hold_s</c>; Snipe's
        ///     charge fills over <c>charge_s</c>.
        /// </summary>
        public static string ChargeTimeValue(string skillId)
        {
            return IsSnipe(skillId) ? "charge_s" : "hold_s";
        }

        /// <summary>
        ///     Whether a charged shot released now is the skill's shot (and pays its eitr), or a normal one for free.
        ///     Wind Lance: only once its hold is complete (user, 2026-11-16). Snipe: any charge at all (Krogon,
        ///     2026-11-18: "pay on any charge"); let go at full draw with no charge, it is a normal arrow.
        /// </summary>
        public static bool ChargeFires(string skillId, float heldPastFullDraw, float holdSeconds)
        {
            return IsSnipe(skillId) ? heldPastFullDraw > 0f : ChargeReady(heldPastFullDraw, holdSeconds);
        }

        // ------------------------------------------------------------ Snipe (Krogon, 2026-11-18)

        /// <summary>
        ///     Snipe's damage, in % of the shot's own, at a charge of <paramref name="charge" /> (0 to 1): a square curve
        ///     from a normal arrow (100%) to the full share (decisions 5-6: "Slow start, big finish", "Square curve"),
        ///     so half a charge gives a quarter of the extra.
        /// </summary>
        public static float SnipeDamagePercent(float charge, float fullPercent)
        {
            float c = Math.Max(0f, Math.Min(1f, charge));
            return 100f + (fullPercent - 100f) * c * c;
        }

        /// <summary>
        ///     Snipe's arrow speed, in % of a normal arrow's, at a charge (0 to 1): rising evenly to the full charge's
        ///     (decision 10: "Faster with the charge"; evenly, not on the damage's curve, is Claude's choice).
        /// </summary>
        public static float SnipeSpeedPercent(float charge, float fullPercent)
        {
            float c = Math.Max(0f, Math.Min(1f, charge));
            return 100f + (fullPercent - 100f) * c;
        }

        /// <summary>
        ///     The camera's view angle, in degrees, for Snipe's zoom (decision 7: "3× at full charge"): things look
        ///     <c>1 + (zoom − 1) × charge</c> times as close, so the zoom closes in evenly as the charge fills.
        ///     A magnification m narrows a view of angle a to <c>2·atan(tan(a/2) / m)</c> (65° at 3× is about 24°).
        /// </summary>
        public static float ZoomFov(float baseFov, float zoom, float charge)
        {
            float c = Math.Max(0f, Math.Min(1f, charge));
            float magnification = 1f + (Math.Max(1f, zoom) - 1f) * c;
            double half = Math.Tan(baseFov * Math.PI / 360.0) / magnification;
            return (float)(Math.Atan(half) * 360.0 / Math.PI);
        }

        // ------------------------------------------------------------ Shackle Shot (Krogon, 2026-11-18)

        /// <summary>
        ///     Shackle Shot's anchor (decisions 11 and 15, after Dota 2's Shackleshot): of the candidates (enemies and
        ///     trees), given by their offset on the ground from the struck creature, the nearest one behind it, at most
        ///     <paramref name="reach" /> away and within <paramref name="coneDegrees" /> of the line from the shooter
        ///     through it (<paramref name="dirX" />, <paramref name="dirZ" />, on the ground). -1 when none is.
        ///     On a tie, the earlier candidate wins (the caller lists enemies before trees).
        /// </summary>
        public static int ShackleAnchor(IList<float> offsetX, IList<float> offsetZ, float dirX, float dirZ, float reach, float coneDegrees)
        {
            float length = (float)Math.Sqrt(dirX * dirX + dirZ * dirZ);
            if (offsetX == null || offsetZ == null || length < 1e-4f || reach <= 0f)
            {
                return -1;
            }
            dirX /= length;
            dirZ /= length;
            double cosCone = Math.Cos(Math.Max(0f, Math.Min(180f, coneDegrees)) * Math.PI / 180.0);
            int best = -1;
            float bestDistance = float.MaxValue;
            int count = Math.Min(offsetX.Count, offsetZ.Count);
            for (int i = 0; i < count; i++)
            {
                float x = offsetX[i], z = offsetZ[i];
                float distance = (float)Math.Sqrt(x * x + z * z);
                if (distance < 1e-3f || distance > reach)
                {
                    continue;
                }
                double cos = (x * dirX + z * dirZ) / distance;
                if (cos < cosCone - 1e-6 || distance >= bestDistance)
                {
                    continue;
                }
                best = i;
                bestDistance = distance;
            }
            return best;
        }

        /// <summary>
        ///     Whether a charged shot is ready: held for <paramref name="holdSeconds" /> after the bow reached full draw
        ///     (a crossbow has no draw, so from the press). A skill with no hold time is ready at once.
        /// </summary>
        public static bool ChargeReady(float heldPastFullDraw, float holdSeconds)
        {
            return holdSeconds <= 0f || heldPastFullDraw >= holdSeconds;
        }

        /// <summary>How far a charged shot's hold has come, 0 to 1 (1 with no hold time).</summary>
        public static float ChargeProgress(float heldPastFullDraw, float holdSeconds)
        {
            return holdSeconds <= 0f ? 1f : Math.Max(0f, Math.Min(1f, heldPastFullDraw / holdSeconds));
        }

        /// <summary>
        ///     The bow's draw circle while a charged shot is held (Krogon, 2026-11-16: "Just like the yellow circle
        ///     narrows in normally when you do a charge on the bow, it should continue to narrow in and maybe turn a
        ///     different colour"). The game shrinks the circle from 1 to <see cref="DrawCircleEnd" /> over the draw
        ///     (<c>Hud.UpdateCrosshair</c>); the charge shrinks it on to <see cref="ChargeCircleEnd" /> (our choice). A
        ///     crossbow has no draw, so its circle runs the whole way from 1 during the hold.
        /// </summary>
        public const float DrawCircleEnd = 0.15f;
        public const float ChargeCircleEnd = 0.06f;

        public static float ChargeCircleScale(float progress, bool bowDraws)
        {
            float from = bowDraws ? DrawCircleEnd : 1f;
            float t = Math.Max(0f, Math.Min(1f, progress));
            return from + (ChargeCircleEnd - from) * t;
        }

        /// <summary>What the ground does to a Wind Lance on its next step.</summary>
        public enum LanceGround
        {
            /// <summary>It flies on straight, clear of the ground.</summary>
            Free,
            /// <summary>It runs along the ground (or water) at its floor height.</summary>
            Skim,
            /// <summary>The ground is in its way (a dive or a rise steeper than it can follow): it flies on straight and strikes it.</summary>
            Blocked
        }

        /// <summary>
        ///     The steepest ground a Wind Lance follows, in degrees: the slope a player can stand on before sliding
        ///     (<c>Character.GetSlideAngle</c>: 38 for players, game code).
        /// </summary>
        public const float LanceMaxSlopeDegrees = 38f;

        /// <summary>
        ///     Where the ground lets a Wind Lance go on its next step (Krogon, 2026-11-16: "Run along the ground": where
        ///     it would dig in, it levels out and rushes on just above the ground, following gentle slopes; steep
        ///     hillsides still stop it; shot at something in the air it flies straight).
        ///     <paramref name="y" /> is its height now, <paramref name="straightNextY" /> its height after a straight
        ///     step, <paramref name="floorY" /> the lowest it may fly at the next spot (ground or water plus the gust's
        ///     half width), <paramref name="flatStep" /> the step's horizontal length. A lance in free flight that would
        ///     dip under the floor starts skimming, unless it dives, or the ground rises, more steeply than
        ///     <paramref name="maxSlopeDegrees" />. A skimming lance follows the floor up and down, at most that steeply.
        /// </summary>
        public static LanceGround LanceGroundStep(bool skimming, float y, float straightNextY, float floorY, float flatStep, float maxSlopeDegrees, out float nextY)
        {
            float reach = Math.Max(0f, (float)Math.Tan(maxSlopeDegrees * Math.PI / 180.0) * flatStep);
            if (!skimming)
            {
                nextY = straightNextY;
                if (straightNextY >= floorY)
                {
                    return LanceGround.Free;
                }
                if (y - straightNextY > reach || floorY - y > reach)
                {
                    return LanceGround.Blocked;
                }
                nextY = floorY;
                return LanceGround.Skim;
            }
            if (floorY - y > reach)
            {
                nextY = y;
                return LanceGround.Blocked;
            }
            nextY = Math.Max(floorY, y - reach);
            return LanceGround.Skim;
        }

        /// <summary>
        ///     Whether a breakable thing growing in the world is a small plant a Wind Lance passes through (Krogon,
        ///     2026-11-16: "Pass through bushes"; trees, logs, rocks and buildings still stop it). Told from the game's own
        ///     data: the game doesn't class it as a tree (its destructible type), and everything it drops is something
        ///     trees drop (wood and the like), so not a rock. Something that drops nothing isn't one (the game's bare
        ///     rocks and cliffs drop nothing too).
        /// </summary>
        public static bool IsSmallPlant(bool gameCallsItATree, IEnumerable<string> drops, ICollection<string> treeDrops)
        {
            if (gameCallsItATree || drops == null || treeDrops == null)
            {
                return false;
            }
            bool any = false;
            foreach (string drop in drops)
            {
                if (string.IsNullOrEmpty(drop) || !treeDrops.Contains(drop))
                {
                    return false;
                }
                any = true;
            }
            return any;
        }

        /// <summary>
        ///     Forked Lightning's targets: of the enemies at these distances from the struck enemy's body, the nearest
        ///     <paramref name="forks" /> within <paramref name="reach" />, nearest first (their indexes). One fork each.
        /// </summary>
        public static List<int> ForkTargets(IList<float> distances, float reach, int forks)
        {
            var result = new List<int>();
            if (distances == null || forks < 1)
            {
                return result;
            }
            for (int i = 0; i < distances.Count; i++)
            {
                if (distances[i] <= reach)
                {
                    result.Add(i);
                }
            }
            // Nearest first; equal distances keep their order.
            var ordered = result.OrderBy(i => distances[i]).ThenBy(i => i).Take(forks).ToList();
            return ordered;
        }

        // ------------------------------------------------------------ Strafe, Immolation Arrow and Venom Strike (user, 2026-11-16)

        /// <summary>
        ///     Seconds between the hits of an area on the ground (Immolation Arrow's burning ground, Venom Strike's cloud):
        ///     Krogon, 2026-11-16, "every second".
        /// </summary>
        public const float AreaInterval = 1f;

        /// <summary>
        ///     How many times an area on the ground hits what stands in it: one hit every <paramref name="interval" /> seconds
        ///     for <paramref name="duration" /> seconds (4 s at 1 s = 4). 0 when either is not positive.
        /// </summary>
        public static int AreaTicks(float duration, float interval = AreaInterval)
        {
            if (duration <= 0f || interval <= 0f)
            {
                return 0;
            }
            return (int)Math.Floor(duration / interval + 1e-4f);
        }

        /// <summary>
        ///     Strafe, remade after Diablo 3's Rapid Fire (Krogon, 2026-11-17): once the bow is fully drawn and the skill
        ///     button is still held, arrows stream out at <paramref name="perSecond" /> a second. How many arrows of the
        ///     stream are due after <paramref name="firingSeconds" /> seconds of firing: the first at once, then one each
        ///     1 / <paramref name="perSecond" /> seconds (6 a second: 1 at 0 s, 6 by 0.84 s, 7 at 1 s). 0 before the stream
        ///     starts (negative time); with no rate, only the first.
        /// </summary>
        public static int StreamDue(float firingSeconds, float perSecond)
        {
            if (firingSeconds < 0f)
            {
                return 0;
            }
            if (perSecond <= 0f)
            {
                return 1;
            }
            return (int)Math.Floor(firingSeconds * perSecond + 1e-4f) + 1;
        }

        /// <summary>
        ///     Strafe: whether arrow <paramref name="index" /> of the stream (0 = the first) takes an arrow from the quiver,
        ///     at <paramref name="ammoPerSecond" /> from the quiver a second while <paramref name="arrowsPerSecond" /> fly
        ///     (Krogon, 2026-11-17: "One per second"). The first always does; after it, the one that starts each new
        ///     second's share (6 a second, 1 from the quiver: arrows 0, 6, 12 …). With no stream rate every arrow does.
        /// </summary>
        public static bool StreamTakesAmmo(int index, float arrowsPerSecond, float ammoPerSecond)
        {
            if (index <= 0 || arrowsPerSecond <= 0f)
            {
                return index >= 0;
            }
            if (ammoPerSecond <= 0f)
            {
                return false;
            }
            float at = index / arrowsPerSecond, before = (index - 1) / arrowsPerSecond;
            return StreamDue(at, ammoPerSecond) > StreamDue(before, ammoPerSecond);
        }

        private static string N(float value)
        {
            return value.ToString("0.#", CultureInfo.InvariantCulture);
        }

        /// <summary>A skill's share of the shot's damage as the tooltip shows it: the table's % × the admin's multiplier.</summary>
        private static string Share(SkillValueTable v, string id, string value, int level, float multiplier)
        {
            return N(ShareOfShot(100f, v.Get(id, value, level), multiplier)) + "%";
        }

        /// <summary>
        ///     Inner Sight's extra damage taken, in %: <paramref name="basePercent" /> at level 1 plus
        ///     <paramref name="perLevel" /> for each level above it, with no cap, so +skills can raise it past 20's
        ///     (Krogon, 2026-11-15: "start at 5% and add 1% per level"; 5% → 24% at 20).
        /// </summary>
        public static float InnerSightPercent(int level, float basePercent, float perLevel)
        {
            return level < 1 ? 0f : Math.Max(0f, basePercent + perLevel * (level - 1));
        }

        /// <summary>
        ///     The tooltip line of an active skill at a level (<paramref name="damageMultiplier" /> = the admin's
        ///     <c>SkillDamageMultiplier</c>, applied to the shares of the shot's damage), or null if the skill has no text here.
        /// </summary>
        public static string Describe(string id, SkillValueTable v, int level, float damageMultiplier, float innerSightPercent)
        {
            if (v == null || level < 1)
            {
                return null;
            }
            switch (id)
            {
                case "MultipleShot":
                    return $"Fires {N(v.Get(id, "arrows", level))} arrows in a fan for one arrow, each at {N(v.Get(id, "weapon_damage_pct", level))}% damage";
                case "FreezingArrow":
                    return $"Explodes on impact: frost damage equal to {Share(v, id, "blast_damage_pct", level, damageMultiplier)} of the shot's damage within {N(v.Get(id, "radius_yards", level) * MetresPerYard)} m, " +
                           $"freezing for {N(v.Get(id, "freeze_s", level))} s (bosses are only slowed)";
                case "ForkedLightning":
                    return $"Lightning strikes the enemy the arrow hits and forks to up to {N(v.Get(id, "forks", level))} other enemies within {N(v.Get(id, "reach_m", level))} m: " +
                           $"each strike deals {Share(v, id, "fork_damage_pct", level, damageMultiplier)} of the shot's damage as lightning";
                case "WindLance":
                    return $"Hold {N(v.Get(id, "hold_s", level))} s past full draw, then release: a gust of wind {N(v.Get(id, "width_m", level) * 2f)} m wide at {N(v.Get(id, "weapon_damage_pct", level))}% damage " +
                           $"rushes {N(v.Get(id, "range_m", level))} m at {N(v.Get(id, "speed_pct", level) / 100f)}× an arrow's speed, along the ground and through every enemy, " +
                           $"staggering them and knocking them back (force {N(v.Get(id, "knockback", level))}). Released early: a normal shot, no eitr";
                case "Strafe":
                    return $"Hold to rapid-fire: after one full draw, fires {N(v.Get(id, "arrows_per_s", level))} arrows a second where you aim for as long as you hold " +
                           $"(a loaded crossbow: {N(v.Get(id, "crossbow_per_s", level))} bolts a second), each at {N(v.Get(id, "weapon_damage_pct", level))}% damage. " +
                           $"Costs {N(v.Get(id, "mana_cost", level))} eitr to start and {N(v.Get(id, "eitr_per_s", level))} eitr a second while firing; " +
                           $"uses {N(v.Get(id, "ammo_per_s", level))} arrow or bolt a second; you walk and lose stamina as with a drawn bow";
                case "Snipe":
                    return $"Hold past full draw to charge for up to {N(v.Get(id, "charge_s", level))} s, then release: the longer the charge, the harder and faster the arrow, " +
                           $"up to {N(v.Get(id, "weapon_damage_pct", level))}% damage at {N(v.Get(id, "speed_pct", level) / 100f)}× an arrow's speed. " +
                           $"The view zooms in up to {N(v.Get(id, "zoom_x", level))}× while charging, and stamina drains as while drawing. Released at full draw with no charge: a normal shot, no eitr";
                case "ShackleShot":
                    return $"The arrow deals {N(v.Get(id, "weapon_damage_pct", level))}% damage and shackles the enemy it hits to another enemy or a tree up to " +
                           $"{N(v.Get(id, "reach_m", level))} m behind it: both are stunned for {N(v.Get(id, "shackle_s", level))} s (with nothing behind it, {N(v.Get(id, "alone_s", level))} s). " +
                           "Bosses are only slowed";
                case "ImmolationArrow":
                    return $"Explodes on impact: fire damage equal to {Share(v, id, "blast_damage_pct", level, damageMultiplier)} of the shot's damage within {N(v.Get(id, "radius_m", level))} m; " +
                           $"the ground there burns for {N(v.Get(id, "burn_duration_s", level))} s, dealing {Share(v, id, "burn_damage_pct", level, damageMultiplier)} of the shot's damage each second to enemies in it";
                case "VenomStrike":
                    return $"Bursts into a poison cloud reaching {N(v.Get(id, "radius_m", level))} m around where it lands for {N(v.Get(id, "cloud_duration_s", level))} s: " +
                           $"everything in it is poisoned for {Share(v, id, "cloud_damage_pct", level, damageMultiplier)} of the shot's damage, again each second it stays";
                case GungnirsThrowId:
                    return "Throws a gold ghost copy of your spear where you aim, for the damage and stamina of the spear's own throw; the spear stays in your hand. No eitr, no skill points";
                case LightningBoltId:
                    return $"Throws a ghost spear wrapped in lightning at {N(v.Get(id, "speed_pct", level) / 100f)}× a thrown spear's speed: {N(v.Get(id, "weapon_damage_pct", level))}% of the throw's damage, " +
                           $"all of it lightning, to the first enemy it hits. Where it sticks, a bolt from the sky strikes it {N(SkyStrikeDelay)} s later: " +
                           $"{Share(v, id, "strike_damage_pct", level, damageMultiplier)} of the throw's damage as lightning to every enemy within {N(v.Get(id, "strike_radius_m", level))} m. " +
                           "Costs the throw's stamina too; the spear stays in your hand";
                case LightningFuryId:
                    return $"Throws a blue-white lightning javelin straight ahead at {N(v.Get(id, "speed_pct", level) / 100f)}× a thrown spear's speed, up to {N(v.Get(id, "range_m", level))} m: " +
                           $"{N(v.Get(id, "weapon_damage_pct", level))}% of the throw's damage to the enemy it hits. Wherever it hits, it sends a bolt at each of up to " +
                           $"{N(v.Get(id, "bolts", level))} enemies within {N(v.Get(id, "burst_radius_m", level))} m; each bolt flies straight through creatures for " +
                           $"{N(v.Get(id, "bolt_range_m", level))} m, dealing {Share(v, id, "bolt_damage_pct", level, damageMultiplier)} of the throw's damage as lightning. " +
                           "With Pierce it can pass through enemies and burst again. Costs the throw's stamina too; the spear stays in your hand";
                case PlagueJavelinId:
                    return $"Throws a ghost spear for {N(v.Get(id, "weapon_damage_pct", level))}% of the throw's damage; where it lands a poison cloud spreads out to {N(v.Get(id, "radius_m", level))} m " +
                           $"over {N(v.Get(id, "poison_duration_s", level))} s, poisoning everything in it for {Share(v, id, "cloud_damage_pct", level, damageMultiplier)} of the throw's damage each second. " +
                           "Costs the throw's stamina too; the spear stays in your hand";
                case JabId:
                    return $"Hold to keep thrusting at {N(v.Get(id, "speed_pct", level) / 100f)}× the spear's speed: each thrust deals {N(v.Get(id, "weapon_damage_pct", level))}% " +
                           $"of the thrust's damage and costs {N(v.Get(id, "mana_cost", level))} eitr and {N(v.Get(id, "stamina_pct", level))}% of the thrust's stamina. Attack-speed bonuses add on top";
                case ImpaleId:
                    return $"One heavy thrust at {N(v.Get(id, "speed_pct", level) / 100f)}× speed that nothing interrupts: {N(v.Get(id, "weapon_damage_pct", level))}% of the thrust's damage, " +
                           $"and the creature hit is slowed by {N(v.Get(id, "slow_pct", level))}% for {N(v.Get(id, "slow_duration_s", level))} s. Costs {N(v.Get(id, "stamina_pct", level))}% of the thrust's stamina; " +
                           $"{N(v.Get(id, "durability_loss_chance", level))}% chance to wear the spear twice as much";
                case OdinsDanceId:
                    return $"Sweep the spear all round you at {N(v.Get(id, "speed_pct", level) / 100f)}× speed: every enemy within {N(v.Get(id, "radius_m", level))} m, behind you too, " +
                           $"takes {N(v.Get(id, "weapon_damage_pct", level))}% of the thrust's damage. Hold to keep spinning, walking at {N(v.Get(id, "move_pct", level))}% speed; " +
                           $"each held turn hits for {N(v.Get(id, "held_turn_pct", level))}% of that and costs {N(v.Get(id, "mana_cost", level))} eitr and a thrust's stamina. " +
                           "Attack-speed bonuses add on top";
                case GodsRebukeId:
                    return $"Hold to brace behind your shield for up to {N(v.Get(id, "duration_s", level))} s, walking at {N(v.Get(id, "move_pct", level))}% speed through creatures: " +
                           $"hits from the front and sides ({N(v.Get(id, "arc_deg", level))}°) lose {N(v.Get(id, "guard_pct", level))}% of their physical damage. " +
                           $"When a guarded hit fills your stagger bar, you bash everything within {N(v.Get(id, "bash_range_m", level))} m in front for " +
                           $"{N(v.Get(id, "bash_min_pct", level))}% to {N(v.Get(id, "bash_max_pct", level))}% of the thrust's damage as blunt, a sure critical hit, " +
                           $"growing with the damage you held off. {N(v.Get(id, "cooldown_s", level))} s cooldown";
                case ThunderstrideId:
                    return $"Become a bolt and dash {N(v.Get(id, "length_m", level))} m along the ground where you look, untouchable on the way: every enemy within " +
                           $"{N(v.Get(id, "width_m", level))} m of your path takes {N(v.Get(id, "weapon_damage_pct", level))}% of the thrust's damage as lightning. " +
                           $"Creatures and players don't stop you; walls, trees, rocks, steep ground, cliff edges and deep water do. " +
                           $"Costs a thrust's stamina too. {N(v.Get(id, "cooldown_s", level))} s cooldown";
                case RansHookId:
                    return $"Throws a sea-green ghost spear on a line for {N(v.Get(id, "weapon_damage_pct", level))}% of the throw's damage: a creature it hits within {N(v.Get(id, "reach_m", level))} m " +
                           $"is dragged to about {N(v.Get(id, "stop_m", level))} m in front of you and stunned for {N(v.Get(id, "stun_s", level))} s; a boss pulls you to it instead. " +
                           "Costs the throw's stamina too; the spear stays in your hand";
                case "Sharpshooter":
                    return $"Gain {N(v.Get(id, "crit_per_s", level))}% critical hit chance every second, up to {N(v.Get(id, "max_bonus_pct", level))}%, " +
                           $"on top of Critical Strike's. Your first critical hit keeps it for {N(v.Get(id, "grace_s", level))} s more, then it starts again from 0";
                case ValkyrieRules.SkillId:
                    return $"Summons a gold-armoured Valkyrie beside you with a copy of your bow, crossbow or spear and its affixes (the one in your hands, " +
                           $"else your strongest): each of her hits deals {N(v.Get(id, "weapon_damage_pct", level))}% of your hit with it. She has " +
                           $"{N(v.Get(id, "health_pct", level))}% of your health and your armour, never heals, follows you and fights enemies within " +
                           $"{N(v.Get(id, "engage_m", level))} m of you. Every {N(v.Get(id, "taunt_every_s", level))} s she taunts: creatures within " +
                           $"{N(v.Get(id, "taunt_radius_m", level))} m attack only her for {N(v.Get(id, "taunt_s", level))} s. One at a time. " +
                           $"{N(v.Get(id, "cooldown_s", level))} s cooldown";
                case "InnerSight":
                    return $"Enemies within {N(v.Get(id, "radius_yards", level) * MetresPerYard)} m glow and take {N(innerSightPercent)}% more damage for {N(v.Get(id, "duration_s", level))} s";
                default:
                    return null;
            }
        }
    }
}
