using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Jab and Impale (roadmap C6, #41; Krogon, 2026-11-28, <c>docs/handoffs/claude-friendly-feynman-wfriwf.md</c>,
    ///     decisions 2-16). Both ride the spear's own thrust (its main attack) from the skill button (<see cref="SkillButton" />):
    ///     <list type="bullet">
    ///         <item>Jab: thrust after thrust while the skill button is held, each at 2.5× the animation's speed, 85% → 142%
    ///         of the thrust's damage, 1 → 3.375 eitr and half the thrust's stamina; a faint gold streak along each thrust.</item>
    ///         <item>Impale: one thrust per click at 0.6× speed that nothing staggers out of, 200% → 437.5% of the thrust,
    ///         3 eitr and twice the thrust's stamina; Diablo 2's 46% → 25% chance to wear the spear twice; the creature hit
    ///         is slowed (moves and attacks) by Diablo 2 Resurrected's 11% → 63% for 12 s. A red glow on the wind-up, a red
    ///         flash and the heavy hit's sound on the hit, a dark-red haze on the slowed creature.</item>
    ///     </list>
    ///     <para>
    ///         Speed: the game has no attack-speed stat; attack clips set the animator's speed through
    ///         <c>CharacterAnimEvent.Speed</c> and it rests at 1 otherwise (CharacterAnimEvent.cs:161-217, 1.0.14 code). The
    ///         owner's animator speed is written to the character's network object and copied to every other game
    ///         (<c>ZSyncAnimation.SyncParameters</c>, ZSyncAnimation.cs:101-146), so other players see the faster or
    ///         slower thrust with no message of ours, as they see Corruption's Swift. Attack-speed bonuses multiply with it
    ///         (decisions 8 and 16): our factor is applied once on top of whatever speed it finds.
    ///     </para>
    ///     <para>
    ///         Damage: the attack is the game's own copy for this thrust (<c>Humanoid.StartAttack</c> clones it), so its
    ///         <c>m_damageMultiplier</c> carries the skill's share (Attack.cs:1009).
    ///     </para>
    /// </summary>
    internal static class SpearSkills
    {
        public const string SlowName = "Orlog_Impaled";
        public static readonly int SlowHash = SlowName.GetStableHashCode();

        /// <summary>The player's network object: which spear skill the player is thrusting with (0 none, 1 Jab, 2 Impale), for every game's look.</summary>
        internal static readonly int LookKey = "orlog_spear_skill".GetStableHashCode();

        /// <summary>The Impale swinging now (set around <c>Attack.DoMeleeAttack</c>), for its hits.</summary>
        private static SkillButton.Shot s_swing;
        private static bool s_wearTwice;
        private static int s_lookSent;

        // ------------------------------------------------------------ the slow

        /// <summary>Impale's slow: a speed status effect whose amount (and time) come with each hit (<see cref="OnSetLevel" />).</summary>
        internal sealed class ImpaleSlow : SE_Stats
        {
            public float SlowPercent;
            /// <summary>The attack-animation speed last set for this creature, and the factor it was set with.</summary>
            public float LastSet = -1f;
            public float LastFactor = 1f;
        }

        public static void RegisterStatusEffects()
        {
            var slow = ScriptableObject.CreateInstance<ImpaleSlow>();
            slow.name = SlowName;
            slow.m_name = "Impaled";
            slow.m_ttl = 12f;
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(slow, false));
        }

        /// <summary>From <c>StatusEffect.SetLevel</c> (BowSkills.Duration): the slow's % rides in the skill level, its seconds in the item level.</summary>
        public static void OnSetLevel(StatusEffect effect, int itemLevel, float skillLevel)
        {
            if (effect is ImpaleSlow slow && skillLevel > 0f)
            {
                slow.SlowPercent = skillLevel;
                slow.m_speedModifier = ActiveSkillRules.SlowFactor(skillLevel) - 1f;
                if (itemLevel > 0)
                {
                    slow.m_ttl = itemLevel;
                }
            }
        }

        // ------------------------------------------------------------ starting a thrust

        /// <summary>A Jab or Impale thrust has started on the local player (from SkillButton's StartAttack postfix, after paying eitr).</summary>
        public static void Begin(Player player, Attack attack, SkillTable.Skill skill, int level)
        {
            var v = SkillBar.ValuesFor(Attributes.ClassOf(player));
            if (attack == null || v == null)
            {
                return;
            }
            float pct = v.Get(skill.Id, "weapon_damage_pct", level);
            if (pct > 0f)
            {
                attack.m_damageMultiplier *= pct / 100f;
            }
            Jotunn.Logger.LogInfo($"Orlog: {skill.Name} thrust (rank {level}): {pct:0.#}% of the thrust's damage, {v.Get(skill.Id, "speed_pct", level):0}% speed, " +
                                  $"{v.Get(skill.Id, "stamina_pct", level):0}% of its stamina.");
        }

        /// <summary>The thrust skill an attack belongs to (the local player's), or null.</summary>
        private static SkillButton.Shot ThrustOf(Attack attack)
        {
            var shot = SkillButton.For(attack);
            return shot != null && ActiveSkillRules.Thrusts(shot.Skill.Id) ? shot : null;
        }

        /// <summary>The local player's thrust skill now, or null.</summary>
        private static SkillButton.Shot Thrusting(Player player)
        {
            return player && player.InAttack() ? ThrustOf(player.m_currentAttack) : null;
        }

        private static float ValueOf(SkillButton.Shot shot, string value, float fallback)
        {
            var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
            return v != null && v.Has(shot.Skill.Id, value) ? v.Get(shot.Skill.Id, value, shot.Level) : fallback;
        }

        // ------------------------------------------------------------ speed

        /// <summary>
        ///     The thrust's speed (Jab 2.5×, Impale 0.6×) on the local player, and an Impale-slowed creature's attacks on
        ///     the game that runs it. Game: CharacterAnimEvent.Speed (prefix and postfix) and CustomFixedUpdate (postfix,
        ///     last, after Corruption's Swift). None skips the game's code.
        /// </summary>
        [HarmonyPatch]
        private static class ThrustSpeed
        {
            private static float s_lastSet = -1f;
            private static float s_lastFactor = 1f;

            private static float Factor(Character c)
            {
                if (c == Player.m_localPlayer)
                {
                    var shot = Thrusting((Player)c);
                    float factor = shot != null ? Mathf.Max(0.05f, ValueOf(shot, "speed_pct", 100f) / 100f) : 1f;
                    // Jab's held pokes keep the pace of 2.5x thrusts over a shorter stretch of the clip (JabLoop).
                    return shot != null && JabLoop.LocalLooping ? Mathf.Max(0.05f, factor * ActiveSkillRules.JabLoopSpeedScaleFor(JabLoop.Pace)) : factor;
                }
                if (c is Player || !c.InAttack())
                {
                    return 1f;
                }
                var slow = c.m_seman?.GetStatusEffect(SlowHash) as ImpaleSlow;
                return slow ? ActiveSkillRules.SlowFactor(slow.SlowPercent) : 1f;
            }

            private static bool Tracked(Character c, out ImpaleSlow slow)
            {
                slow = null;
                if (c == Player.m_localPlayer)
                {
                    return true;
                }
                if (c is Player || c.m_seman == null)
                {
                    return false;
                }
                slow = c.m_seman.GetStatusEffect(SlowHash) as ImpaleSlow;
                return slow;
            }

            [HarmonyPrefix]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Speed))]
            private static void ClipSpeed(CharacterAnimEvent __instance, ref float speedScale)
            {
                try
                {
                    var c = __instance.m_character;
                    if (c && Tracked(c, out _))
                    {
                        speedScale *= Factor(c);
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("time a spear skill's thrust", ex);
                }
            }

            [HarmonyPostfix]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Speed))]
            private static void ClipSpeedSet(CharacterAnimEvent __instance)
            {
                try
                {
                    var c = __instance.m_character;
                    if (c && __instance.m_animator && Tracked(c, out var slow))
                    {
                        Remember(slow, __instance.m_animator.speed, Factor(c));
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("time a spear skill's thrust", ex);
                }
            }

            [HarmonyPostfix]
            [HarmonyPriority(Priority.Last)]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.CustomFixedUpdate))]
            private static void RestingSpeed(CharacterAnimEvent __instance)
            {
                try
                {
                    var c = __instance.m_character;
                    if (!c || !__instance.m_animator || !Tracked(c, out var slow))
                    {
                        return;
                    }
                    // The game's hit pause (CharacterAnimEvent.FreezeFrame) holds the animator at 0.0001 and then puts back the
                    // speed it saved, which already carries our factor. Leave the pause alone and don't remember it, so the
                    // restored speed is recognised as ours and not multiplied again. Before Jab's held loop each thrust hit
                    // once and the next thrust's clip reset the speed; with 10+ pokes in one clip the factor compounded on
                    // every poke (Krogon, 2026-12-04: "the pokes start really fast, and then slow down exponentially ... it
                    // was starting to hitch the game as well").
                    if (ActiveSkillRules.IsHitPause(__instance.m_animator.speed))
                    {
                        return;
                    }
                    float factor = Factor(c);
                    float lastSet = slow ? slow.LastSet : s_lastSet;
                    float lastFactor = slow ? slow.LastFactor : s_lastFactor;
                    if (Mathf.Approximately(factor, 1f) && Mathf.Approximately(lastFactor, 1f))
                    {
                        return;
                    }
                    float speed = ActiveSkillRules.ThrustAnimSpeed(__instance.m_animator.speed, lastSet, lastFactor, factor);
                    __instance.m_animator.speed = speed;
                    Remember(slow, speed, factor);
                }
                catch (System.Exception ex)
                {
                    Safe.Report("time a spear skill's thrust", ex);
                }
            }

            private static void Remember(ImpaleSlow slow, float speed, float factor)
            {
                if (slow)
                {
                    slow.LastSet = speed;
                    slow.LastFactor = factor;
                }
                else
                {
                    s_lastSet = speed;
                    s_lastFactor = factor;
                }
            }
        }

        // ------------------------------------------------------------ stamina

        /// <summary>
        ///     Jab's half and Impale's double of the thrust's stamina (decisions 6 and 14). Game: Attack.GetAttackStamina
        ///     postfix, read by the start check (Attack.Start) and the payment (Attack.Update) alike. While the attack is
        ///     starting the skill button's pending skill tells it apart from a plain thrust.
        /// </summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.GetAttackStamina))]
        private static class ThrustStamina
        {
            private static void Postfix(Attack __instance, ref float __result)
            {
                if (__result <= 0f || __instance.m_character != Player.m_localPlayer)
                {
                    return;
                }
                try
                {
                    var shot = ThrustOf(__instance);
                    string id = shot?.Skill.Id;
                    int level = shot?.Level ?? 0;
                    if (shot == null)
                    {
                        var pending = SkillButton.Pending;
                        var main = __instance.m_weapon?.m_shared?.m_attack;
                        if (pending == null || !ActiveSkillRules.Thrusts(pending.Id) || main == null || main.m_attackAnimation != __instance.m_attackAnimation)
                        {
                            return;
                        }
                        id = pending.Id;
                        level = SkillBar.LevelOf(Player.m_localPlayer, id);
                    }
                    var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
                    if (v != null && v.Has(id, "stamina_pct"))
                    {
                        __result *= Mathf.Max(0f, v.Get(id, "stamina_pct", level)) / 100f;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("work out a spear skill's stamina", ex);
                }
            }
        }

        // ------------------------------------------------------------ Impale's swing: wear and hits

        /// <summary>
        ///     Impale's swing (decisions 10, 11, 15): Diablo 2's chance to wear the spear twice, and the hits it lands.
        ///     Game: Attack.DoMeleeAttack prefix, postfix and finalizer; the game wears the weapon once there when the
        ///     thrust hits something (Attack.cs:1478-1482), and the postfix wears it once more.
        /// </summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.DoMeleeAttack))]
        private static class ImpaleSwing
        {
            private static void Prefix(Attack __instance, out float __state)
            {
                __state = __instance.m_weapon?.m_durability ?? -1f;
                s_swing = null;
                try
                {
                    var shot = ThrustOf(__instance);
                    if (shot != null && !ActiveSkillRules.IsImpale(shot.Skill.Id))
                    {
                        // Jab: its hits without the spear's camera shake (Krogon, 2026-12-04: "the screen shake is really
                        // annoying. please remove screen shake"; with held pokes the hit's shake came 10+ times a hold).
                        Calm(__instance);
                        return;
                    }
                    if (shot == null)
                    {
                        return;
                    }
                    s_swing = shot;
                    s_wearTwice = ActiveSkillRules.ImpaleWearsTwice(Random.value, ValueOf(shot, "durability_loss_chance", 0f));
                }
                catch (System.Exception ex)
                {
                    Safe.Report("start an Impale", ex);
                }
            }

            private static void Postfix(Attack __instance, float __state)
            {
                var weapon = __instance.m_weapon;
                if (s_swing == null || !s_wearTwice || weapon == null || __state < 0f || weapon.m_durability >= __state)
                {
                    return;
                }
                weapon.m_durability = Mathf.Max(0f, weapon.m_durability - (__state - weapon.m_durability));
                Jotunn.Logger.LogInfo($"Orlog: Impale wore the spear twice (durability {__state:0.#} → {weapon.m_durability:0.#}).");
            }

            private static void Finalizer(Attack __instance)
            {
                s_swing = null;
                s_wearTwice = false;
                if (s_calmed != null)
                {
                    if (s_calmed.m_weapon?.m_shared != null && s_weaponHit != null)
                    {
                        s_calmed.m_weapon.m_shared.m_hitEffect = s_weaponHit;
                    }
                    if (s_attackHit != null)
                    {
                        s_calmed.m_hitEffect = s_attackHit;
                    }
                    s_calmed = null;
                    s_weaponHit = null;
                    s_attackHit = null;
                }
            }

            private static Attack s_calmed;
            private static EffectList s_weaponHit;
            private static EffectList s_attackHit;

            /// <summary>For this swing only: the weapon's and the attack's hit effects without their camera shake (put back after).</summary>
            private static void Calm(Attack attack)
            {
                var shared = attack.m_weapon?.m_shared;
                s_calmed = attack;
                s_weaponHit = shared?.m_hitEffect;
                s_attackHit = attack.m_hitEffect;
                if (shared != null)
                {
                    shared.m_hitEffect = Javelins.WithoutShake(shared.m_hitEffect);
                }
                attack.m_hitEffect = Javelins.WithoutShake(attack.m_hitEffect);
            }
        }

        /// <summary>
        ///     A creature hit by Impale's thrust is slowed on the game that runs it (the status effect is sent there by
        ///     <c>SEMan.AddStatusEffect</c>), and the hit flashes red on the thrower's game. Game: Character.Damage prefix,
        ///     reads only (the hit's damage is the attack's own, already scaled).
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        private static class ImpaleHit
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                var shot = s_swing;
                if (shot == null || hit == null || __instance == Player.m_localPlayer || hit.GetAttacker() != Player.m_localPlayer)
                {
                    return;
                }
                Safe.Run("slow a creature with Impale", () =>
                {
                    ImpaleLook.Flash(hit.m_point);
                    if (__instance.IsPlayer() || __instance.IsDead() || !BaseAI.IsEnemy(Player.m_localPlayer, __instance))
                    {
                        return;
                    }
                    float slow = ValueOf(shot, "slow_pct", 0f);
                    float seconds = ValueOf(shot, "slow_duration_s", 12f);
                    if (slow <= 0f)
                    {
                        return;
                    }
                    __instance.GetSEMan()?.AddStatusEffect(SlowHash, true, Mathf.RoundToInt(seconds), slow);
                    ImpaleLook.Haze(__instance, seconds);
                    Jotunn.Logger.LogInfo($"Orlog: Impale (rank {shot.Level}) slowed {__instance.m_name} by {slow:0}% for {seconds:0.#} s.");
                });
            }
        }

        /// <summary>
        ///     Nothing staggers the player out of an Impale (decision 13: "Unstoppable"): a hard hit or a broken block still
        ///     deals its damage. Game: Character.RPC_Stagger prefix (every stagger ends there, on the player's own game),
        ///     skips only for the local player during an Impale.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Stagger))]
        private static class Unstoppable
        {
            private static bool Prefix(Character __instance)
            {
                if (__instance != Player.m_localPlayer)
                {
                    return true;
                }
                try
                {
                    var shot = Thrusting((Player)__instance);
                    if (shot != null && ActiveSkillRules.IsImpale(shot.Skill.Id))
                    {
                        Jotunn.Logger.LogInfo("Orlog: Impale is unstoppable: a stagger was ignored.");
                        return false;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("keep an Impale going", ex);
                }
                return true;
            }
        }

        // ------------------------------------------------------------ the look on every game

        /// <summary>
        ///     Each frame (OrlogPlugin.Update): the local player publishes which spear skill it is thrusting with on its
        ///     own network object, and every player's spear is dressed for it (Jab's gold streak, Impale's red glow).
        /// </summary>
        public static void Tick()
        {
            var local = Player.m_localPlayer;
            if (local && local.m_nview && local.m_nview.IsValid() && local.m_nview.IsOwner())
            {
                var shot = Thrusting(local);
                int look = shot == null ? 0 : ActiveSkillRules.IsImpale(shot.Skill.Id) ? 2 : ActiveSkillRules.IsOdinsDance(shot.Skill.Id) ? SpearLook.DanceLook : 1;
                // Jab with the skill button still held: every game loops its pokes (JabLoop; Krogon's play-test, 2026-11-30).
                if (look == 1 && SkillBar.KeyHeld(OrlogConfig.SkillButton.Value))
                {
                    look = JabLoop.HeldLook;
                }
                // Odin's Dance held: every game loops its spin (DanceLoop; Krogon's play-test, 2026-12-04, proto-2).
                else if (look == SpearLook.DanceLook && SkillBar.KeyHeld(OrlogConfig.SkillButton.Value))
                {
                    look = DanceLoop.HeldLook;
                }
                if (look != s_lookSent)
                {
                    s_lookSent = look;
                    local.m_nview.GetZDO().Set(LookKey, look);
                }
            }
            foreach (var player in Player.GetAllPlayers())
            {
                var zdo = player && player.m_nview && player.m_nview.IsValid() ? player.m_nview.GetZDO() : null;
                int look = zdo?.GetInt(LookKey) ?? 0;
                var dress = player ? player.GetComponent<SpearLook>() : null;
                if (look != 0 && !dress)
                {
                    dress = player.gameObject.AddComponent<SpearLook>();
                }
                if (dress)
                {
                    dress.Look = look;
                }
                // Jab's held loop: on the player's object in every game from the thrust's start, so it sees the hit's moment.
                var loop = player ? player.GetComponent<JabLoop>() : null;
                if ((look == 1 || look == JabLoop.HeldLook) && !loop)
                {
                    loop = player.gameObject.AddComponent<JabLoop>();
                }
                if (loop)
                {
                    loop.Held = look == JabLoop.HeldLook;
                }
                var dance = player ? player.GetComponent<DanceLoop>() : null;
                if ((look == SpearLook.DanceLook || look == DanceLoop.HeldLook) && !dance)
                {
                    dance = player.gameObject.AddComponent<DanceLoop>();
                }
                if (dance)
                {
                    dance.Held = look == DanceLoop.HeldLook;
                }
            }
        }
    }
}
