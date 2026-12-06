using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The Valkyrie herself (Krogon, 2026-12-06, <c>docs/handoffs/claude-great-newton-ikhpot.md</c>): the player prefab's
    ///     body run as a creature (<see cref="ValkyriePrefab" />). What a player has and a creature doesn't comes from her
    ///     owner, whose game runs her: their armour (decision 4), their weapon skill (F4: her hit is the hit they would
    ///     make), a loaded crossbow between her reloads. Her owner and her look travel on her network object (the keys
    ///     below) so every game shows her the same.
    /// </summary>
    internal sealed class ValkyrieCharacter : Humanoid
    {
        /// <summary>
        ///     Her owner's player id (a long). Corruption reads this key by name to let her weapon's affixes work on her
        ///     hits (Corruption/Content/ValkyrieHits.cs): change both together.
        /// </summary>
        public const string OwnerKey = "orlog_valkyrie_owner";
        /// <summary>Her owner's name, for her hover name ("Name's Valkyrie", decision 2).</summary>
        public const string OwnerNameKey = "orlog_valkyrie_name";
        /// <summary>Her armour: her owner's when she was cast (decision 4).</summary>
        public const string ArmourKey = "orlog_valkyrie_armour";
        /// <summary>Her max health, kept for when the game makes her again (it would reset her to the prefab's).</summary>
        public const string MaxHealthKey = "orlog_valkyrie_maxhp";
        /// <summary>Counts her taunts; every game plays the red burst when it goes up (<see cref="ValkyrieLook" />).</summary>
        public const string TauntKey = "orlog_valkyrie_taunts";
        /// <summary>Her taunt's reach, so every game draws the red ring to the same size.</summary>
        public const string TauntRadiusKey = "orlog_valkyrie_taunt_r";

        /// <summary>Her owner's game only: her crossbow is loaded (<see cref="ValkyrieAI" /> reloads it).</summary>
        public bool Loaded;

        public override void Awake()
        {
            base.Awake();
            // The game grows creatures with its "enemy speed and size" and world-level settings; she is player-sized.
            transform.localScale = Vector3.one;
        }

        public long OwnerId => m_nview && m_nview.IsValid() ? m_nview.GetZDO().GetLong(OwnerKey) : 0L;

        /// <summary>Hers, run by this game, and the local player's.</summary>
        public bool IsLocalPlayers()
        {
            return m_nview && m_nview.IsValid() && m_nview.IsOwner() && Player.m_localPlayer &&
                   OwnerId == Player.m_localPlayer.GetPlayerID();
        }

        public static ValkyrieCharacter Of(Character character)
        {
            return character as ValkyrieCharacter;
        }

        public override string GetHoverName()
        {
            string owner = m_nview && m_nview.IsValid() ? m_nview.GetZDO().GetString(OwnerNameKey) : "";
            return string.IsNullOrEmpty(owner) ? "Valkyrie" : owner + "'s Valkyrie";
        }

        public override float GetBodyArmor()
        {
            return m_nview && m_nview.IsValid() ? m_nview.GetZDO().GetFloat(ArmourKey) : 0f;
        }

        /// <summary>
        ///     Her owner's skill with her weapon's kind (draw speed, accuracy, reload, damage roll; F4: her hit is the hit they
        ///     would make), with her weapon's own "+ to the weapon's skill" affix in place of the one in their hands.
        /// </summary>
        public override float GetSkillFactor(Skills.SkillType skill)
        {
            var owner = Player.m_localPlayer;
            if (!owner || !IsLocalPlayers() || skill == Skills.SkillType.None)
            {
                return 0f;
            }
            float level = owner.GetSkillLevel(skill);
            var held = owner.GetCurrentWeapon();
            if (held != null && held.m_shared.m_skillType == skill)
            {
                level -= CorruptionSkillLevels(held);
            }
            level += CorruptionSkillLevels(GetCurrentWeapon());
            return Mathf.Clamp01(level / 100f);
        }

        /// <summary>The game's damage roll for a skill factor (<c>Skills.GetRandomSkillFactor</c>), on her owner's skill.</summary>
        public override float GetRandomSkillFactor(Skills.SkillType skill)
        {
            if (!IsLocalPlayers())
            {
                return base.GetRandomSkillFactor(skill);
            }
            float middle = Mathf.Lerp(0.4f, 1f, GetSkillFactor(skill));
            return Mathf.Lerp(Mathf.Clamp01(middle - 0.15f), Mathf.Clamp01(middle + 0.15f), Random.value);
        }

        private static System.Reflection.MethodInfo s_skillLevels;
        private static bool s_skillLevelsSearched;

        /// <summary>
        ///     A weapon's extra skill levels from Corruption's affix (Corruption's <c>ValkyrieLink.WeaponSkillLevels</c>, by
        ///     reflection: Orlog doesn't reference Corruption). 0 without Corruption.
        /// </summary>
        private static float CorruptionSkillLevels(ItemDrop.ItemData item)
        {
            if (item == null)
            {
                return 0f;
            }
            if (!s_skillLevelsSearched)
            {
                s_skillLevelsSearched = true;
                foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
                {
                    var type = assembly.GetType("Corruption.Content.ValkyrieLink", false);
                    if (type != null)
                    {
                        s_skillLevels = type.GetMethod("WeaponSkillLevels", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                        break;
                    }
                }
                Jotunn.Logger.LogInfo($"Orlog: Valkyrie's weapon skill affix: {(s_skillLevels != null ? "read from Corruption" : "Corruption not found")}.");
            }
            if (s_skillLevels == null)
            {
                return 0f;
            }
            try
            {
                return (float)s_skillLevels.Invoke(null, new object[] { item });
            }
            catch (System.Exception e)
            {
                Jotunn.Logger.LogWarning("Orlog: couldn't read a weapon's skill affix for the Valkyrie: " + e.Message);
                s_skillLevels = null;
                return 0f;
            }
        }

        public override bool IsWeaponLoaded()
        {
            return Loaded;
        }

        public override void ResetLoadedWeapon()
        {
            Loaded = false;
        }

        /// <summary>She never blocks (decision 7).</summary>
        public override bool BlockAttack(HitData hit, Character attacker)
        {
            return false;
        }

        /// <summary>Her hits are her own (decision 7): the game's own swing scales by <see cref="ValkyrieAI" />'s share.</summary>
        public override bool StartAttack(Character target, bool secondaryAttack)
        {
            if (!base.StartAttack(target, secondaryAttack))
            {
                return false;
            }
            if (m_currentAttack != null)
            {
                m_currentAttack.m_damageMultiplier *= ValkyrieSummon.DamageFactor;
            }
            return true;
        }

        public override void OnDeath()
        {
            Safe.Run("show the Valkyrie's end", () => ValkyrieLook.SendFlash(transform.position, ValkyrieLook.FlashKind.Death));
            if (IsLocalPlayers())
            {
                ValkyrieSummon.OnDied();
            }
            base.OnDeath();
        }
    }
}
