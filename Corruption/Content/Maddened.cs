using System.Collections.Generic;
using Corruption.Rules;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     Maddened creatures (rip waves, and creatures near a rip when it opens): tinted red, a status effect that
    ///     raises damage and speed, no fleeing, and they fight players and players' tamed creatures only, never each other
    ///     or normal creatures (Krogon, 2026-11-28, decisions 20-22; it was "every other creature and player" in the design). Talismans don't repel them (user, 2026-10-28). The flag lives on the
    ///     creature's ZDO, so every player's game agrees and it survives reloads.
    /// </summary>
    internal static class Maddened
    {
        public const string KeyMaddened = "corruption_maddened";
        public const string StatusEffectName = "SE_CorruptionMaddened";

        // Vanilla sources of the effect's numbers, read when the effect is made (game data, not our guesses).
        private const string DamageSource = "SE_Dvergr_buff";   // Dvergr power: the game's own creature damage buff
        private const string SpeedSource = "Potion_hasty";      // Tonic of Ratatosk: the strongest vanilla speed buff

        private static readonly Color Red = new Color(0.7f, 0.09f, 0.05f);
        private static readonly HashSet<Character> Active = new HashSet<Character>();
        private static readonly HashSet<Character> Summons = new HashSet<Character>();
        private static int s_effectHash;
        private static SE_Stats s_effect;
        private static bool s_sourcesCopied;

        public static bool IsMaddened(Character character)
        {
            return character && Active.Contains(character);
        }

        /// <summary>A corrupted boss's summon (its ZDO names the boss that called it).</summary>
        public static bool IsSummon(Character character)
        {
            return character && Summons.Contains(character);
        }

        /// <summary>Makes a creature maddened. Takes ownership first: only the owner may change its data.</summary>
        public static void Madden(Character character)
        {
            if (!character || character.IsPlayer() || character.IsBoss() || !character.m_nview || !character.m_nview.IsValid())
            {
                return;
            }
            character.m_nview.ClaimOwnership();
            character.m_nview.GetZDO().Set(KeyMaddened, true);
            if (!character.GetComponent<MaddenedCreature>())
            {
                character.gameObject.AddComponent<MaddenedCreature>();
            }
            // Other players' games that already have this creature loaded only check the flag when it loads: tell them.
            ZRoutedRpc.instance?.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcMaddened, character.GetZDOID());
        }

        private const string RpcMaddened = "Corruption_Maddened";

        private static void RPC_Maddened(long sender, ZDOID id)
        {
            Safe.Run("show a creature maddened", () =>
            {
                var instance = ZNetScene.instance ? ZNetScene.instance.FindInstance(id) : null;
                var character = instance ? instance.GetComponent<Character>() : null;
                if (character && !character.GetComponent<MaddenedCreature>())
                {
                    character.gameObject.AddComponent<MaddenedCreature>();
                }
            });
        }

        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                Safe.Run("register the maddened message", () => ZRoutedRpc.instance.Register<ZDOID>(RpcMaddened, RPC_Maddened));
            }
        }

        /// <summary>The status effect, built from the vanilla effects named above. Register after ObjectDB is ready.</summary>
        public static void RegisterEffect()
        {
            var effect = ScriptableObject.CreateInstance<SE_Stats>();
            effect.name = StatusEffectName;
            effect.m_name = "$corruption_maddened";
            effect.m_tooltip = "$corruption_maddened_tooltip";
            effect.m_ttl = 0f;   // lasts until the creature dies
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, false));
            s_effect = effect;
            s_effectHash = StatusEffectName.GetStableHashCode();
        }

        /// <summary>
        ///     Copies the numbers from the vanilla effects. Done in a loaded world, the first time a creature is
        ///     maddened: at startup the game hasn't made its status effects available yet (play-test 2026-10-29 log:
        ///     "not found" for both).
        /// </summary>
        private static void CopySources()
        {
            if (s_sourcesCopied || !s_effect || !ObjectDB.instance || ObjectDB.instance.m_StatusEffects == null)
            {
                return;
            }
            s_sourcesCopied = true;
            SE_Stats Find(string name)
            {
                foreach (var se in ObjectDB.instance.m_StatusEffects)
                {
                    if (se && se.name == name)
                    {
                        return se as SE_Stats;
                    }
                }
                return null;
            }
            var damage = Find(DamageSource);
            if (damage)
            {
                s_effect.m_modifyAttackSkill = damage.m_modifyAttackSkill;
                s_effect.m_damageModifier = damage.m_damageModifier;
            }
            var speed = Find(SpeedSource);
            if (speed)
            {
                s_effect.m_speedModifier = speed.m_speedModifier;
            }
            Jotunn.Logger.LogInfo($"Maddened: damage ×{s_effect.m_damageModifier} (from {(damage ? DamageSource : "nothing, not found")}), " +
                                  $"speed +{s_effect.m_speedModifier * 100f}% (from {(speed ? SpeedSource : "nothing, not found")}).");
        }

        /// <summary>Creatures loaded with the flag (another player maddened them, or after a reload) get the behaviour too.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class AddOnLoad
        {
            private static void Postfix(Character __instance)
            {
                Safe.Run("restore a maddened creature", () =>
                {
                    var zdo = __instance.m_nview ? __instance.m_nview.GetZDO() : null;
                    if (zdo != null && zdo.GetBool(KeyMaddened) && !__instance.GetComponent<MaddenedCreature>())
                    {
                        __instance.gameObject.AddComponent<MaddenedCreature>();
                    }
                    // A rip's wave creature loaded here: counted by this game too, should the waves pass to it.
                    string rip = zdo != null ? zdo.GetString(RipWaves.KeyFromRip, "") : "";
                    if (rip.Length > 0)
                    {
                        BossArmies.Remember(RipWaves.KeyFromRip, rip, zdo.m_uid);
                    }
                });
            }
        }

        /// <summary>
        ///     Corrupted creatures fight players and players' tamed creatures only (Krogon's decisions 20-22 of 2026-11-28,
        ///     replacing "maddened creatures are everyone's enemy" and the summons' own rule of 2026-10-31, which it
        ///     contains): never each other, a corrupted boss or normal creatures, and normal creatures leave them alone.
        ///     Corrupted = maddened (rip waves, creatures near the heart when they start, a corrupted boss's summons) or a
        ///     corrupted boss. Between two creatures that aren't corrupted the game's answer stands. Runs after the talisman
        ///     patch, so a talisman can't make a corrupted creature ignore its wearer. The game uses this check both for
        ///     targeting and for who melee, area and projectile hits can damage. Rule: <see cref="CorruptedTargeting" />.
        /// </summary>
        [HarmonyPatch(typeof(BaseAI), nameof(BaseAI.IsEnemy), typeof(Character), typeof(Character))]
        private static class Enemies
        {
            [HarmonyPriority(Priority.Last)]
            private static void Postfix(Character a, Character b, ref bool __result)
            {
                if (a == b || !a || !b)
                {
                    return;
                }
                try
                {
                    __result = CorruptedTargeting.IsEnemy(SideOf(a), SideOf(b), __result);
                }
                catch (System.Exception ex)
                {
                    Safe.Report("decide who corrupted creatures fight", ex);
                }
            }

            private static CorruptedTargeting.Side SideOf(Character c)
            {
                bool player = c.IsPlayer();
                return new CorruptedTargeting.Side
                {
                    Player = player,
                    // Orlog's Valkyrie counts as a tame: corrupted creatures fight her (Krogon, 2026-12-06, decision 5).
                    Tamed = !player && (c.IsTamed() || ValkyrieLink.Is(c)),
                    Corrupted = !player && (IsMaddened(c) || c.IsBoss() && CorruptedBosses.IsCorrupted(c))
                };
            }
        }

        private sealed class MaddenedCreature : MonoBehaviour
        {
            private Character m_character;

            private void Awake()
            {
                m_character = GetComponent<Character>();
                Active.Add(m_character);
                var zdo = m_character && m_character.m_nview ? m_character.m_nview.GetZDO() : null;
                if (zdo != null && zdo.GetString(CorruptedSummons.KeySummonedBy, "").Length > 0)
                {
                    Summons.Add(m_character);
                }
                Safe.Run("make a creature maddened", () =>
                {
                    Corrupted.Tint(gameObject, Red, CorruptionConfig.CorruptedTintStrength.Value);
                    // No fleeing (design): the flee settings are per instance.
                    var monster = GetComponent<MonsterAI>();
                    if (monster)
                    {
                        monster.m_fleeIfHurtWhenTargetCantBeReached = false;
                        monster.m_fleeIfLowHealth = 0f;
                        monster.m_fleeIfNotAlerted = false;
                    }
                });
                InvokeRepeating(nameof(KeepEffect), 0.2f, 2f);
            }

            private void OnDestroy()
            {
                Active.Remove(m_character);
                Summons.Remove(m_character);
            }

            /// <summary>The owner (who simulates the creature) keeps the effect on, also after ownership changes.</summary>
            private void KeepEffect()
            {
                Safe.Run("keep a creature maddened", () =>
                {
                    if (s_effectHash == 0 || !m_character || !m_character.m_nview || !m_character.m_nview.IsOwner())
                    {
                        return;
                    }
                    var seman = m_character.GetSEMan();
                    if (seman == null)
                    {
                        return;
                    }
                    if (!seman.HaveStatusEffect(s_effectHash))
                    {
                        CopySources();
                        seman.AddStatusEffect(s_effectHash, true);
                    }
                    // Once its rip has closed, a rip creature leaves like a vanilla raid's when nobody is fighting it
                    // (the game's event-creature despawn; MP review, 2026-11-27). Rips opened before this build carry no time.
                    var zdo = m_character.m_nview.GetZDO();
                    if (zdo != null && zdo.GetLong(Rips.KeyClose, 0L) > 0 && Rips.IsExpired(zdo))
                    {
                        var ai = GetComponent<MonsterAI>();
                        if (ai && !ai.IsEventCreature())
                        {
                            ai.SetEventCreature(true);
                        }
                    }
                });
            }
        }
    }
}
