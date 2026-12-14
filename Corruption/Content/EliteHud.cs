using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Corruption.Rules;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Corruption.Content
{
    /// <summary>
    ///     The enemy health bar of champions and elites (Krogon approved the preview): 3 or 4 stars instead of the game's
    ///     none above level 3, the name in the rank's colour (an elite shows its saga name) and a line of its modifiers
    ///     under the stars. Plain creatures and boss bars are never touched. Work is redone only when the rank, name or
    ///     modifiers change.
    /// </summary>
    internal static class EliteHud
    {
        private const string StarsName = "CorruptionStars";
        private const string ModsName = "CorruptionMods";

        // Claude's choice (look approved from the preview): the modifier line is 70% of the name's size (brief D).
        private const float ModsFontScale = 0.7f;
        private static readonly Color ModsColour = new Color(0xD8 / 255f, 0xD8 / 255f, 0xD8 / 255f, 1f);

        /// <summary>What was done to one health bar.</summary>
        private sealed class HudState
        {
            public string Rank = "";
            public EliteTable.Rank RankRow;
            public bool HasNameColour;
            public Color NameColour;
            public string SagaName = "";
            public List<EliteRoll> Rolls;
            public int Stars;
            public bool NameColoured;
            public Color OriginalNameColour;
            public GameObject StarsObject;
            public TextMeshProUGUI ModsText;
            public string LastName = "";
            public bool StarWarned;
        }

        private static readonly ConditionalWeakTable<EnemyHud.HudData, HudState> States = new ConditionalWeakTable<EnemyHud.HudData, HudState>();

        /// <summary>Called once per frame for every health bar the game keeps.</summary>
        private static void Update(EnemyHud.HudData hud)
        {
            var character = hud.m_character;
            if (!character || !hud.m_gui || hud.m_isMount || character.IsBoss() || character is Player)
            {
                return;
            }
            string rankId = EliteStamp.RankOf(character);
            States.TryGetValue(hud, out var state);
            if (rankId.Length == 0)
            {
                if (state != null && state.Rank.Length > 0)
                {
                    Restore(hud, state);
                }
                return;
            }
            if (!hud.m_gui.activeSelf || !Elites.Loaded)
            {
                return;
            }
            // The size and glow normally come from Character.Awake and the stamp; this catches a creature whose look is stale.
            if (EliteLook.AppliedRank(character) != rankId)
            {
                EliteLook.Refresh(character);
            }
            if (state == null)
            {
                state = new HudState();
                States.Add(hud, state);
            }
            // The rank's table row and its name colour are looked up and parsed only when something changed, not every frame.
            string saga = EliteStamp.NameOf(character);
            var rolls = EliteStamp.RollsOf(character);
            bool changed = state.RankRow == null || state.Rank != rankId || state.SagaName != saga || !ReferenceEquals(state.Rolls, rolls);
            if (changed)
            {
                var rank = Elites.Rank(rankId);
                if (rank == null)
                {
                    return;
                }
                state.RankRow = rank;
                state.HasNameColour = TryColour(rank.Colour, out state.NameColour);
                state.Rank = rankId;
                state.SagaName = saga;
                state.Rolls = rolls;
                Build(hud, state, rank, rolls);
            }
            // The game rewrites the level objects and the name every frame it shows the bar, so these are set again after it.
            if (state.StarsObject)
            {
                if (hud.m_level2) { hud.m_level2.gameObject.SetActive(false); }
                if (hud.m_level3) { hud.m_level3.gameObject.SetActive(false); }
                if (!state.StarsObject.activeSelf) { state.StarsObject.SetActive(true); }
            }
            if (hud.m_name)
            {
                if (!state.NameColoured)
                {
                    state.OriginalNameColour = hud.m_name.color;
                    state.NameColoured = true;
                }
                // Claude's choice: an elite without a saga name (an unstamped name) keeps the creature's name, in the rank colour.
                if (saga.Length > 0 && hud.m_name.text != saga)
                {
                    hud.m_name.text = saga;
                }
                if (state.HasNameColour && hud.m_name.color != state.NameColour)
                {
                    hud.m_name.color = state.NameColour;
                }
            }
        }

        private static bool TryColour(string hex, out Color colour)
        {
            colour = Color.white;
            if (!EliteLookRules.TryParseHex(hex, out int r, out int g, out int b, out int a))
            {
                return false;
            }
            colour = new Color(r / 255f, g / 255f, b / 255f, a / 255f);
            return true;
        }

        /// <summary>Makes the star row and the modifier line for the current rank.</summary>
        private static void Build(EnemyHud.HudData hud, HudState state, EliteTable.Rank rank, List<EliteRoll> rolls)
        {
            int stars = EliteLookRules.StarsFor(rank.Level, rank.Stars);
            state.Stars = stars;
            RectTransform row = null;
            if (hud.m_level3)
            {
                row = BuildStars(hud, state, stars);
            }
            else if (!state.StarWarned)
            {
                state.StarWarned = true;
                Jotunn.Logger.LogWarning("Corruption: the enemy health bar has no level_3 object to copy, so champions and elites show no stars.");
            }
            BuildModifierLine(hud, state, row, rolls);
        }

        /// <summary>
        ///     A copy of the hud's level_3 object (made once per hud) with as many stars as the rank has, at the spacing of
        ///     level_3's own two stars, centred the way level_3 is.
        /// </summary>
        private static RectTransform BuildStars(EnemyHud.HudData hud, HudState state, int count)
        {
            if (state.StarsObject)
            {
                Object.Destroy(state.StarsObject);
                state.StarsObject = null;
            }
            var source = hud.m_level3;
            var copyObject = Object.Instantiate(source.gameObject, source.parent);
            copyObject.name = StarsName;
            var copy = (RectTransform)copyObject.transform;
            var stars = new List<RectTransform>();
            for (int i = 0; i < copy.childCount; i++)
            {
                var child = copy.GetChild(i) as RectTransform;
                if (child && child.GetComponent<Image>())
                {
                    stars.Add(child);
                }
            }
            if (stars.Count == 0)
            {
                Object.Destroy(copyObject);
                return null;
            }
            double spacing;
            double centre;
            if (stars.Count >= 2)
            {
                spacing = stars[1].anchoredPosition.x - stars[0].anchoredPosition.x;
                centre = (stars[0].anchoredPosition.x + stars[stars.Count - 1].anchoredPosition.x) / 2.0;
            }
            else
            {
                // Claude's choice: with a single star to read from, space them by the star's own width plus a little.
                spacing = stars[0].sizeDelta.x + 2f;
                centre = stars[0].anchoredPosition.x;
            }
            while (stars.Count < count)
            {
                var more = Object.Instantiate(stars[0].gameObject, copy);
                more.name = stars[0].name + "_extra" + stars.Count;
                stars.Add((RectTransform)more.transform);
            }
            for (int i = stars.Count - 1; i >= count; i--)
            {
                Object.Destroy(stars[i].gameObject);
                stars.RemoveAt(i);
            }
            double[] offsets = EliteLookRules.StarOffsets(count, spacing, centre);
            float y = stars[0].anchoredPosition.y;
            for (int i = 0; i < count; i++)
            {
                stars[i].anchoredPosition = new Vector2((float)offsets[i], y);
                stars[i].gameObject.SetActive(true);
            }
            copyObject.SetActive(true);
            state.StarsObject = copyObject;
            return copy;
        }

        private static void BuildModifierLine(EnemyHud.HudData hud, HudState state, RectTransform row, List<EliteRoll> rolls)
        {
            string line = EliteRules.ModifierLine(Elites.Table, rolls);
            if (line.Length == 0 || !hud.m_name)
            {
                if (state.ModsText)
                {
                    state.ModsText.gameObject.SetActive(false);
                }
                return;
            }
            if (!state.ModsText)
            {
                var copy = Object.Instantiate(hud.m_name.gameObject, hud.m_name.transform.parent);
                copy.name = ModsName;
                state.ModsText = copy.GetComponent<TextMeshProUGUI>();
                state.ModsText.fontSize = hud.m_name.fontSize * ModsFontScale;
                state.ModsText.color = ModsColour;
                state.ModsText.alignment = TextAlignmentOptions.Center;
                state.ModsText.enableWordWrapping = false;
                state.ModsText.raycastTarget = false;
            }
            var rect = state.ModsText.rectTransform;
            var nameRect = hud.m_name.rectTransform;
            if (row)
            {
                // Under the star row: same anchors as the stars, one star height lower.
                float starHeight = row.childCount > 0 && row.GetChild(0) is RectTransform first ? Mathf.Max(first.sizeDelta.y, 12f) : 16f;
                rect.anchorMin = row.anchorMin;
                rect.anchorMax = row.anchorMax;
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = row.anchoredPosition + new Vector2(0f, -starHeight * 0.6f);
                rect.sizeDelta = new Vector2(Mathf.Max(nameRect.sizeDelta.x, 200f), state.ModsText.fontSize * 1.4f);
            }
            else
            {
                // Claude's choice: with no star row to hang it from, the line goes just under the name.
                rect.anchorMin = nameRect.anchorMin;
                rect.anchorMax = nameRect.anchorMax;
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = nameRect.anchoredPosition + new Vector2(0f, -nameRect.sizeDelta.y * 0.5f);
                rect.sizeDelta = new Vector2(Mathf.Max(nameRect.sizeDelta.x, 200f), state.ModsText.fontSize * 1.4f);
            }
            state.ModsText.text = line;
            state.ModsText.gameObject.SetActive(true);
        }

        /// <summary>The creature lost its rank (or the hud is shown for a plain creature again): put the bar back as the game has it.</summary>
        private static void Restore(EnemyHud.HudData hud, HudState state)
        {
            if (state.StarsObject)
            {
                Object.Destroy(state.StarsObject);
                state.StarsObject = null;
            }
            if (state.ModsText)
            {
                Object.Destroy(state.ModsText.gameObject);
                state.ModsText = null;
            }
            if (state.NameColoured && hud.m_name)
            {
                hud.m_name.color = state.OriginalNameColour;
            }
            state.NameColoured = false;
            state.Rank = "";
            state.RankRow = null;
            state.HasNameColour = false;
            state.SagaName = "";
            state.Rolls = null;
            state.Stars = 0;
            // Level objects and the name are set by the game each frame, so they are right again next frame.
        }

        /// <summary>
        ///     Shows champions and elites on the health bar: after the game has set each bar's level stars and name this
        ///     frame, hides its level_2/level_3, shows 3 or 4 stars, colours the name (an elite shows its saga name) and adds
        ///     the modifier line. Per frame, so it does no work for plain creatures beyond one ZDO read, and never touches
        ///     boss, player or mount bars.
        ///     Game: <c>EnemyHud.UpdateHuds</c>, EnemyHud.cs:166 (the level_2/level_3 lines at :192); postfix, cannot skip
        ///     the original, default priority. No other mod in the group patches <c>EnemyHud</c> (docs/mod-compatibility.md).
        /// </summary>
        [HarmonyPatch(typeof(EnemyHud), nameof(EnemyHud.UpdateHuds))]
        private static class UpdateHuds
        {
            private static void Postfix(EnemyHud __instance)
            {
                if (__instance == null || __instance.m_huds == null)
                {
                    return;
                }
                foreach (var pair in __instance.m_huds)
                {
                    try
                    {
                        Update(pair.Value);
                    }
                    catch (System.Exception ex)
                    {
                        Safe.Report("show a champion or elite on the enemy health bar", ex);
                    }
                }
            }
        }
    }
}
