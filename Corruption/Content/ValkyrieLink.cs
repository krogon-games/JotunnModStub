namespace Corruption.Content
{
    /// <summary>
    ///     Orlog's Valkyrie (roadmap C7, #44; Krogon, 2026-12-06, <c>docs/handoffs/claude-great-newton-ikhpot.md</c>): a
    ///     gold-armoured creature on the players' side that fights with a copy of her owner's bow, crossbow or spear,
    ///     affixes included (decisions 7-8: "she copies the weapon and its affixes"). Corruption doesn't reference Orlog; it
    ///     knows her by the owner key Orlog writes on her network object (as <c>corruption_rip_xp</c> goes the other way).
    ///     Her owner's game runs her, so her hits are made there, like her owner's.
    ///     <list type="bullet">
    ///         <item>Her hits use her weapon's affixes as her owner's hits use theirs (knockback, backstab, life steal, Skadi,
    ///         Wrath; damage affixes are on the item already); heals and buffs from them go to her (F5).</item>
    ///         <item>Her kills give her weapon's Bloodforged and Fenrir to her.</item>
    ///         <item>Corrupted creatures fight her, as they fight tames (decision 5).</item>
    ///     </list>
    /// </summary>
    internal static class ValkyrieLink
    {
        /// <summary>Her owner's player id, written by Orlog (<c>Orlog/Content/ValkyrieCharacter.cs</c>, <c>OwnerKey</c>): change both together.</summary>
        public const string OwnerKey = "orlog_valkyrie_owner";

        /// <summary>A Valkyrie (anyone's).</summary>
        public static bool Is(Character c)
        {
            return c && !c.IsPlayer() && c.m_nview && c.m_nview.IsValid() && c.m_nview.GetZDO().GetLong(OwnerKey) != 0L;
        }

        /// <summary>The local player's Valkyrie, run by this game.</summary>
        public static bool IsLocalPlayers(Character c)
        {
            var player = Player.m_localPlayer;
            return player && Is(c) && c.m_nview.IsOwner() && c.m_nview.GetZDO().GetLong(OwnerKey) == player.GetPlayerID();
        }

        /// <summary>
        ///     Whose affixes a hit from <paramref name="attacker" /> uses on this game: the local player's, or their Valkyrie's
        ///     (her weapon's). Null for anyone else.
        /// </summary>
        public static Humanoid OwnSide(Character attacker)
        {
            if (!attacker)
            {
                return null;
            }
            if (attacker == Player.m_localPlayer)
            {
                return Player.m_localPlayer;
            }
            return IsLocalPlayers(attacker) ? attacker as Humanoid : null;
        }

        /// <summary>
        ///     Her weapon's extra skill levels (the "+ to the weapon's skill" affix). Called by Orlog by reflection
        ///     (<c>Orlog/Content/ValkyrieCharacter.cs</c>), which works out her skill from her owner's: keep the name and signature.
        /// </summary>
        public static float WeaponSkillLevels(ItemDrop.ItemData item)
        {
            return item == null ? 0f : Loot.Total(item, "weapon_skill_levels");
        }
    }
}
