using System;
using System.Globalization;

namespace Corruption.Rules
{
    /// <summary>
    ///     The small game-independent pieces of how elites and champions look: how many stars the health bar shows, the
    ///     colours, and where each star sits. No game dependencies, so it is unit-tested.
    /// </summary>
    internal static class EliteLookRules
    {
        /// <summary>The glow around an elite: the preview's gold (<c>docs/images/elites_preview.png</c>); the table's name colour #FFFF77 read as lime as a glow.</summary>
        public const string EliteGlowHex = "#FFD24A";

        /// <summary>The fewest and most stars the bar shows for a ranked creature (Krogon: 3 or 4; the table's stars column).</summary>
        public const int MinRankedStars = 3;

        /// <summary>The game shows stars for levels 2 and 3 only (EnemyHud.UpdateHuds: level_2 for level 2, level_3 for level 3).</summary>
        public static int StarsFor(int level, int rankStars)
        {
            if (rankStars > 0)
            {
                return rankStars;
            }
            return level >= 2 ? level - 1 : 0;
        }

        /// <summary>The glow colour of a rank: gold for an elite, the rank's own colour for the others.</summary>
        public static string GlowHex(string rankId, string rankColour)
        {
            return rankId == EliteRules.Elite || rankId == EliteRules.RoamingElite ? EliteGlowHex : rankColour;
        }

        /// <summary>Reads "#RRGGBB" or "#RRGGBBAA"; false (and white) when it isn't one.</summary>
        public static bool TryParseHex(string hex, out int r, out int g, out int b, out int a)
        {
            r = g = b = a = 255;
            if (string.IsNullOrEmpty(hex) || hex[0] != '#' || (hex.Length != 7 && hex.Length != 9))
            {
                return false;
            }
            int[] parts = new int[4] { 255, 255, 255, 255 };
            for (int i = 0; i < (hex.Length - 1) / 2; i++)
            {
                if (!int.TryParse(hex.Substring(1 + i * 2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out parts[i]))
                {
                    r = g = b = a = 255;
                    return false;
                }
            }
            r = parts[0];
            g = parts[1];
            b = parts[2];
            a = parts[3];
            return true;
        }

        /// <summary>
        ///     The horizontal offsets of <paramref name="count" /> stars in a row of the given spacing, centred on
        ///     <paramref name="centre" /> (the way the game's own level_3 is centred on its two).
        /// </summary>
        public static double[] StarOffsets(int count, double spacing, double centre)
        {
            if (count < 1)
            {
                return new double[0];
            }
            var offsets = new double[count];
            double first = centre - (count - 1) * spacing / 2.0;
            for (int i = 0; i < count; i++)
            {
                offsets[i] = first + i * spacing;
            }
            return offsets;
        }

        /// <summary>The light's range around a creature: about its height x 2 (Claude's choice, look approved from the preview).</summary>
        public static double LightRange(double height)
        {
            return Math.Max(2.0, height * 2.0);
        }
    }
}
