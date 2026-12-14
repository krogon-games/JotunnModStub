using HarmonyLib;

namespace Corruption.Content
{
    /// <summary>
    ///     Champions and elites hit like a 2-star (Krogon's elites design, decision 26, 2026-12-10): the game's level damage
    ///     factor, which grows by 0.5 per star (x2.5 at 3 stars, x3 at 4), is held at the rank's <c>damage_x</c> (x2).
    /// </summary>
    internal static class EliteCombat
    {
        /// <summary>
        ///     The factor a creature's attacks multiply their damage by is 1 + (level - 1) x 0.5 (the game's own level scaling,
        ///     which this reads and never replaces); for a ranked attacker it is held at the rank's <c>damage_x</c>. Reads
        ///     only, per hit, no allocation (the affixes are cached by <see cref="RipCreatures" />). Never changes a plain
        ///     creature, a player or a lower factor.
        ///     Game: Attack.GetLevelDamageFactor, Attack.cs:1044. Postfix at Normal priority; can't skip the original.
        /// </summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.GetLevelDamageFactor))]
        private static class CapLevelDamage
        {
            private static void Postfix(Attack __instance, ref float __result)
            {
                try
                {
                    var affixes = RipCreatures.Of(__instance.m_character);
                    if (affixes != null && affixes.DamageCap > 0f && __result > affixes.DamageCap)
                    {
                        __result = affixes.DamageCap;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("hold a ranked creature's level damage at 2 stars", ex);
                }
            }
        }
    }
}
