using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     God's Rebuke (Krogon's design, 2026-11-29, <c>docs/class-design.md</c> §5b; it replaces Charged Strike; decisions
    ///     8-17 and 23-26 of <c>docs/handoffs/claude-adoring-darwin-0nriyi.md</c>; plan <c>docs/plan-odins-dance-gods-rebuke.md</c>).
    ///     Hold the skill button with a spear to brace behind the shield:
    ///     <list type="bullet">
    ///         <item>the block pose (the animator's own <c>blocking</c> bool, shown on every game) without the game's block,
    ///         so its rules (front half, block power, parry) never run; the block key does nothing (decision 17);</item>
    ///         <item>the facing locked at the start while the camera moves; walking at 65% (no running, decision 12; no
    ///         dodging, decision 11); passing through creatures and players (decision 15) but not terrain or buildings;
    ///         attacks, throws and other skills do nothing;</item>
    ///         <item>hits from within 240° of the facing that a block could meet (melee and projectiles from enemies) lose
    ///         half their physical damage; fire, frost, lightning, poison and spirit go through; the half cut off charges the
    ///         bash (decision 10), full at 35% of max health;</item>
    ///         <item>those hits fill the stagger bar as much as an unguarded hit would (before the 50% and armour), and the bar
    ///         doesn't empty in the stance (decision 9); when a guarded hit fills it (that hit guarded too, decision 16), the
    ///         Amazon bashes instead of staggering: the game's mace secondary attack's animation (decision 26), every enemy
    ///         within 3 m and 120° in front hit once for pure blunt, 100% → 180% of a thrust at no charge to 200% → 360% at full,
    ///         a sure critical (Critical Strike doesn't roll again), knocked back except bosses. An unguarded stagger ends
    ///         the stance;</item>
    ///         <item>the stance ends on the bash, on release, after 10 s (decision 28), on death or a weapon or shield swap, and a 4 s cooldown
    ///         starts (shown on the skill's slot); 4 → 8.75 eitr and a thrust's stamina on entry. No shield in hand but one on
    ///         the hotbar: the game's own equip, then the stance if the button is still held (decision 14).</item>
    ///     </list>
    ///     Its look (a gold glow on the shield, flashes, the bash's burst) is <see cref="RebukeLook" />.
    /// </summary>
    internal static class GodsRebuke
    {
        public const string StatusName = "Orlog_Rebuke";
        /// <summary>The bash's animation (Krogon, 2026-12-05, decision 26: <c>orlog_bashtry</c> 16, "looks good").</summary>
        public const string BashAnimation = "mace_secondary";

        /// <summary>On the player's network object: 0 none, 1 + charge × 100 while braced (<see cref="RebukeLook" />).</summary>
        internal static readonly int ChargeKey = "orlog_rebuke".GetStableHashCode();
        /// <summary>Counts the guarded hits (each one flashes the shield on every game).</summary>
        internal static readonly int HitsKey = "orlog_rebuke_hits".GetStableHashCode();
        /// <summary>Counts the bashes (each one bursts on every game).</summary>
        internal static readonly int BashKey = "orlog_rebuke_bash".GetStableHashCode();

        private static readonly RebukeStance s_stance = new RebukeStance();
        private static Player s_player;
        private static SkillTable.Skill s_skill;
        private static int s_level;
        private static Vector3 s_facing;
        private static ItemDrop.ItemData s_weapon;
        private static ItemDrop.ItemData s_shield;
        private static LayerMask s_excludedBefore;
        private static bool s_collisionOff;
        private static ItemDrop.ItemData s_equipping;
        private static float s_equipSince;
        private static float s_lastRefusal;
        private static float s_pendingStagger;
        private static Vector3 s_pendingStaggerDir;
        private static bool s_fillingFromGuard;
        private static readonly List<Character> s_near = new List<Character>();

        /// <summary>The local player is braced in God's Rebuke now.</summary>
        public static bool Active => s_stance.Active && s_player && s_player == Player.m_localPlayer;

        /// <summary>The bash's hits are being made now (Critical Strike doesn't roll on them: <see cref="Passives" />).</summary>
        public static bool Bashing { get; private set; }

        /// <summary>Seconds left on the cooldown, and its whole length (for the slot's sweep).</summary>
        public static float CooldownLeft => s_stance.CooldownLeft(Time.time);
        public static float CooldownTotal => s_stance.CooldownTotal;

        public static void RegisterStatusEffects()
        {
            var se = ScriptableObject.CreateInstance<SE_Stats>();
            se.name = StatusName;
            se.m_name = "God's Rebuke";
            se.m_ttl = 6f;
            se.m_speedModifier = -0.35f;
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(se, false));
        }

        private static float Value(string value, float fallback)
        {
            var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
            return v != null && s_skill != null && v.Has(s_skill.Id, value) ? v.Get(s_skill.Id, value, s_level) : fallback;
        }

        private static ItemDrop.ItemData HeldShield(Player player)
        {
            var left = player.GetLeftItem();
            return left != null && left.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield ? left : null;
        }

        private static ItemDrop.ItemData HotbarShield(Player player)
        {
            foreach (var item in player.GetInventory().GetHotbar())
            {
                if (item != null && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
                {
                    return item;
                }
            }
            return null;
        }

        private static void Refuse(Player player, string text)
        {
            if (Time.time - s_lastRefusal > 0.5f)
            {
                s_lastRefusal = Time.time;
                player.Message(MessageHud.MessageType.Center, text);
            }
        }

        // ------------------------------------------------------------ starting

        /// <summary>
        ///     The skill button is held on God's Rebuke (from <see cref="SkillButton" />, each frame, before the stance starts):
        ///     on the press (or once the hotbar shield is in hand), pay and brace.
        /// </summary>
        public static void Hold(Player player, SkillTable.Skill skill, bool pressed)
        {
            if (Active)
            {
                return;
            }
            var shield = HeldShield(player);
            if (s_equipping != null)
            {
                // Waiting for the game's own equip (decision 14): brace once it's in hand, if the button is still held.
                if (shield == null)
                {
                    if (Time.time - s_equipSince > 3f)
                    {
                        s_equipping = null;
                    }
                    return;
                }
                s_equipping = null;
            }
            else if (!pressed)
            {
                return;
            }
            if (!s_stance.CanStart(Time.time))
            {
                Refuse(player, "Not ready yet");
                return;
            }
            if (shield == null)
            {
                var hot = HotbarShield(player);
                if (hot == null)
                {
                    Refuse(player, "Needs a shield");
                    return;
                }
                player.QueueEquipAction(hot);
                s_equipping = hot;
                s_equipSince = Time.time;
                return;
            }
            var weapon = player.GetCurrentWeapon();
            if (weapon == null || weapon.m_shared.m_skillType != Skills.SkillType.Spears || weapon.m_shared.m_attack == null)
            {
                Refuse(player, "Needs a spear");
                return;
            }
            Start(player, skill, weapon, shield);
        }

        private static void Start(Player player, SkillTable.Skill skill, ItemDrop.ItemData weapon, ItemDrop.ItemData shield)
        {
            s_player = player;
            s_skill = skill;
            s_level = SkillBar.LevelOf(player, skill.Id);
            float eitr = SkillBar.CostOf(player, skill);
            float stamina = weapon.m_shared.m_attack.m_attackStamina * Value("stamina_pct", 100f) / 100f;
            if (eitr > 0f && !player.HaveEitr(eitr))
            {
                Refuse(player, "Not enough eitr");
                return;
            }
            if (stamina > 0f && !player.HaveStamina(stamina))
            {
                player.Message(MessageHud.MessageType.Center, "$msg_staminarequired");
                return;
            }
            if (!s_stance.Start(Time.time, Value("duration_s", 5f)))
            {
                return;
            }
            player.UseEitr(eitr);
            player.UseStamina(stamina);
            s_weapon = weapon;
            s_shield = shield;
            var forward = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up);
            s_facing = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            // The walk (decision 12): the game's own speed effect, -35%.
            var se = player.GetSEMan().AddStatusEffect(StatusName.GetStableHashCode(), true) as SE_Stats;
            if (se != null)
            {
                se.m_speedModifier = Value("move_pct", 65f) / 100f - 1f;
                se.m_ttl = s_stance.Duration + 1f;
            }
            // Through creatures and players, not terrain or buildings (decision 15; prototype proto-5 passed).
            if (player.m_collider)
            {
                s_excludedBefore = player.m_collider.excludeLayers;
                player.m_collider.excludeLayers = s_excludedBefore | GodsRebukeLayers.Characters;
                s_collisionOff = true;
            }
            player.m_zanim.SetBool("blocking", true);
            Publish(player, 0f);
            Jotunn.Logger.LogInfo($"Orlog: God's Rebuke braced (rank {s_level}): {eitr:0.##} eitr, {stamina:0.#} stamina; " +
                                  $"guards {Value("guard_pct", 50f):0}% of the physical damage within {Value("arc_deg", 240f):0}°, for {s_stance.Duration:0.#} s.");
        }

        // ------------------------------------------------------------ each frame and the end

        /// <summary>Each frame (OrlogPlugin.Update): keep the stance, or end it (release, time, death, swap).</summary>
        public static void Tick()
        {
            RebukeLook.Tick();
            BashFallback();
            if (!s_stance.Active)
            {
                return;
            }
            var player = s_player;
            if (!player || player != Player.m_localPlayer)
            {
                End(RebukeEnd.Dead);
                return;
            }
            bool held = SkillBar.TakesInput(player) && SkillBar.KeyHeld(OrlogConfig.SkillButton.Value);
            bool swapped = player.GetCurrentWeapon() != s_weapon || player.GetLeftItem() != s_shield;
            var why = s_stance.Check(Time.time, held, player.IsDead(), swapped);
            if (why != RebukeEnd.None)
            {
                End(why);
                return;
            }
            // The block pose stays up (the game only sets it when its own block starts or stops).
            if (!player.m_animator || !player.m_animator.GetBool("blocking"))
            {
                player.m_zanim.SetBool("blocking", true);
            }
        }

        /// <summary>Ends the stance and gives back facing, movement, collision and input; the cooldown starts.</summary>
        public static void End(RebukeEnd why)
        {
            if (!s_stance.End(Time.time, why, Value("cooldown_s", 4f)))
            {
                return;
            }
            var player = s_player;
            s_equipping = null;
            s_pendingStagger = 0f;
            if (player)
            {
                Safe.Run("end God's Rebuke", () =>
                {
                    if (s_collisionOff && player.m_collider)
                    {
                        player.m_collider.excludeLayers = s_excludedBefore;
                    }
                    player.GetSEMan()?.RemoveStatusEffect(StatusName.GetStableHashCode(), true);
                    player.m_zanim.SetBool("blocking", player.IsBlocking());
                    Publish(player, -1f);
                });
            }
            s_collisionOff = false;
            Jotunn.Logger.LogInfo($"Orlog: God's Rebuke ended ({why}); {s_stance.CooldownTotal:0.#} s cooldown.");
        }

        /// <summary>The look on every game: 0 none, else 1 + the charge in percent.</summary>
        private static void Publish(Player player, float charge)
        {
            var zdo = player.m_nview && player.m_nview.IsValid() ? player.m_nview.GetZDO() : null;
            zdo?.Set(ChargeKey, charge < 0f ? 0 : 1 + Mathf.RoundToInt(Mathf.Clamp01(charge) * 100f));
        }

        private static void Count(Player player, int key)
        {
            var zdo = player.m_nview && player.m_nview.IsValid() ? player.m_nview.GetZDO() : null;
            zdo?.Set(key, zdo.GetInt(key) + 1);
        }

        private static float Charge(Player player)
        {
            return ActiveSkillRules.RebukeCharge(s_stance.Absorbed, player.GetMaxHealth(), Value("full_charge_health_pct", 35f));
        }

        // ------------------------------------------------------------ the guard

        /// <summary>
        ///     A hit on the braced Amazon (on her own game, where every hit on her ends): from inside the arc, a hit a block
        ///     could meet, from an enemy, with physical damage → the physical half is cut off and charges the bash; the bar
        ///     fills as an unguarded hit would (added in the postfix, after the hit, so a hit that never lands adds nothing).
        ///     Game: Character.RPC_Damage prefix and postfix, after Orlog's Dodge, Avoid and Evade (an avoided hit never gets
        ///     here) and before Corruption's damage changes.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class Guard
        {
            [HarmonyPriority(Priority.VeryHigh)]
            private static void Prefix(Character __instance, HitData __1, bool __runOriginal)
            {
                s_pendingStagger = 0f;
                if (!__runOriginal || !Active || __instance != s_player || __1 == null)
                {
                    return;
                }
                try
                {
                    var hit = __1;
                    var d = hit.m_damage;
                    if (!hit.m_blockable || hit.m_hitType != HitData.HitType.EnemyHit || d.m_blunt + d.m_slash + d.m_pierce <= 0f)
                    {
                        return;
                    }
                    Vector3 toAttacker = -hit.m_dir;
                    if (!ActiveSkillRules.RebukeGuards(toAttacker.x, toAttacker.z, s_facing.x, s_facing.z, Value("arc_deg", 240f)))
                    {
                        return;
                    }
                    // The bar fills as much as an unguarded hit would (decision 9): its stagger before the guard and armour.
                    float stagger = d.GetTotalStaggerDamage() * hit.m_staggerMultiplier;
                    float prevented = ActiveSkillRules.RebukeSplit(ref hit.m_damage.m_blunt, ref hit.m_damage.m_slash, ref hit.m_damage.m_pierce, Value("guard_pct", 50f));
                    hit.m_staggerMultiplier = 0f;
                    s_pendingStagger = stagger;
                    s_pendingStaggerDir = hit.m_dir;
                    s_stance.Absorbed += prevented;
                    var player = s_player;
                    float charge = Charge(player);
                    Publish(player, charge);
                    Count(player, HitsKey);
                    Jotunn.Logger.LogInfo($"Orlog: God's Rebuke guarded a hit: {prevented:0.#} physical prevented (charge {charge * 100f:0}%), " +
                                          $"{stagger:0.#} to the stagger bar.");
                }
                catch (System.Exception ex)
                {
                    s_pendingStagger = 0f;
                    Safe.Report("guard with God's Rebuke", ex);
                }
            }

            private static void Postfix(Character __instance)
            {
                if (s_pendingStagger <= 0f || !Active || __instance != s_player)
                {
                    s_pendingStagger = 0f;
                    return;
                }
                float stagger = s_pendingStagger;
                s_pendingStagger = 0f;
                Safe.Run("fill the stagger bar in God's Rebuke", () =>
                {
                    s_fillingFromGuard = true;
                    try
                    {
                        __instance.AddStaggerDamage(stagger, s_pendingStaggerDir, null);
                    }
                    finally
                    {
                        s_fillingFromGuard = false;
                    }
                });
            }
        }

        /// <summary>The stagger bar doesn't empty while braced (decision 9). Game: Character.UpdateStagger prefix.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateStagger))]
        private static class HoldBar
        {
            private static bool Prefix(Character __instance)
            {
                return !(Active && __instance == s_player);
            }
        }

        /// <summary>
        ///     A full bar while braced: filled by a guarded hit, the bash instead of the stagger; any other stagger (an
        ///     unguarded hit) ends the stance and staggers as usual. Game: Character.RPC_Stagger prefix (the player's own
        ///     game; Impale's prefix on the same method only acts during an Impale).
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Stagger))]
        private static class BashInstead
        {
            private static bool Prefix(Character __instance)
            {
                if (!Active || __instance != s_player)
                {
                    return true;
                }
                if (!s_fillingFromGuard)
                {
                    End(RebukeEnd.Staggered);
                    return true;
                }
                Safe.Run("bash with God's Rebuke", () => Bash(s_player));
                return false;
            }
        }

        /// <summary>The braced Amazon's facing stays locked (the camera still moves). Game: Character.UpdateRotation prefix.</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateRotation))]
        private static class LockFacing
        {
            private static bool Prefix(Character __instance, ref float __result)
            {
                if (!Active || __instance != s_player)
                {
                    return true;
                }
                __instance.transform.rotation = Quaternion.LookRotation(s_facing, Vector3.up);
                __result = 0f;
                return false;
            }
        }

        // ------------------------------------------------------------ the bash

        /// <summary>A bash waiting for its animation's hit moment (decision 29: the damage and shockwave land with the swing).</summary>
        private sealed class PendingBash
        {
            public float Since;
            public bool ShowOnly;
            public float Blunt;
            public float Push;
            public float Pct;
            public float Charge;
            public float Thrust;
            public float Arc;
            public float Range;
            public Vector3 Facing;
            public ItemDrop.ItemData Weapon;
        }

        private static PendingBash s_bash;

        /// <summary>If the animation's hit moment never comes (another mod, a changed clip), the bash lands after this.</summary>
        private const float BashHitFallback = 1.5f;

        /// <summary>
        ///     The bar is full: the bash's animation starts now and the stance ends; its damage and shockwave wait for the
        ///     animation's own hit moment (<see cref="OnHitMoment" />; Krogon's play-test, 2026-12-05: "the animation and damage
        ///     are not synched. the damage from the shockwave/shield blast comes out way too early").
        /// </summary>
        private static void Bash(Player player)
        {
            float charge = Charge(player);
            var weapon = s_weapon ?? player.GetCurrentWeapon();
            var bash = new PendingBash
            {
                Since = Time.time,
                Charge = charge,
                Pct = ActiveSkillRules.RebukeBashPercent(Value("bash_min_pct", 100f), Value("bash_max_pct", 200f), charge),
                Arc = Value("bash_arc_deg", 120f),
                Range = Value("bash_range_m", 3f),
                Facing = s_facing,
                Weapon = weapon
            };
            if (weapon != null)
            {
                // A thrust's damage (the spear's damage, the skill's roll, the thrust's own multiplier), all blunt.
                var dmg = weapon.GetDamage();
                bash.Thrust = (dmg.m_damage + dmg.m_blunt + dmg.m_slash + dmg.m_pierce + dmg.m_fire + dmg.m_frost + dmg.m_lightning + dmg.m_poison + dmg.m_spirit)
                              * player.GetRandomSkillFactor(Skills.SkillType.Spears) * (weapon.m_shared.m_attack?.m_damageMultiplier ?? 1f);
                // The knock-back: the spear's own push, as strong as the game's own knock-back sweep (the atgeir's spin, ×5).
                bash.Push = weapon.m_shared.m_attackForce * (OdinsDance.AtgeirSpin()?.m_forceMultiplier ?? 5f);
            }
            bash.Blunt = ActiveSkillRules.ShareOfShot(bash.Thrust, bash.Pct, SkillBar.DamageMultiplier());
            s_bash = bash;
            player.m_staggerDamage = 0f;
            player.m_zanim.SetTrigger(BashAnimation);
            End(RebukeEnd.Bashed);
        }

        /// <summary>Plays the bash's animation and, at its hit moment, the shockwave, with no damage (<c>orlog_shockwave</c>).</summary>
        public static void ShowBash(Player player)
        {
            s_bash = new PendingBash { Since = Time.time, ShowOnly = true };
            player.m_zanim.SetTrigger(BashAnimation);
        }

        /// <summary>The local player's animation reached a hit moment (<c>JabLoop.HitMoment</c>): a waiting bash lands now.</summary>
        public static void OnHitMoment(Character character)
        {
            if (s_bash != null && character == Player.m_localPlayer)
            {
                Strike((Player)character, "its swing's hit moment");
            }
        }

        /// <summary>Each frame: a waiting bash whose hit moment never came lands anyway.</summary>
        private static void BashFallback()
        {
            if (s_bash == null)
            {
                return;
            }
            var player = Player.m_localPlayer;
            if (!player || player.IsDead())
            {
                s_bash = null;
                return;
            }
            if (Time.time - s_bash.Since >= BashHitFallback)
            {
                Strike(player, $"no hit moment within {BashHitFallback:0.#} s");
            }
        }

        private static void Strike(Player player, string when)
        {
            var bash = s_bash;
            s_bash = null;
            if (bash == null)
            {
                return;
            }
            if (bash.ShowOnly)
            {
                RebukeShockwave.Spawn(player, player.GetComponent<VisEquipment>()?.m_leftItemInstance);
                return;
            }
            Vector3 origin = player.transform.position;
            BowSkills.CharactersInBlast(origin, bash.Range, null, s_near);
            int hits = 0;
            Bashing = true;
            try
            {
                foreach (var target in s_near)
                {
                    if (!target || target == player || target.IsPlayer() || target.IsDead() || !BaseAI.IsEnemy(player, target))
                    {
                        continue;
                    }
                    Vector3 nearest = target.m_collider ? target.m_collider.ClosestPoint(origin) : target.transform.position;
                    Vector3 to = nearest - origin;
                    if (!ActiveSkillRules.InBashArc(to.x, to.z, bash.Facing.x, bash.Facing.z, bash.Arc, bash.Range))
                    {
                        continue;
                    }
                    Vector3 point = target.GetCenterPoint();
                    var dir = Vector3.ProjectOnPlane(point - origin, Vector3.up);
                    var hit = new HitData();
                    hit.m_damage.m_blunt = bash.Blunt;
                    hit.m_point = point;
                    hit.m_dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : bash.Facing;
                    hit.m_pushForce = target.IsBoss() ? 0f : bash.Push;
                    hit.m_skill = Skills.SkillType.Spears;
                    hit.m_hitType = HitData.HitType.PlayerHit;
                    hit.m_blockable = true;
                    hit.m_toolTier = bash.Weapon != null ? (short)bash.Weapon.m_shared.m_toolTier : (short)0;
                    hit.SetAttacker(player);
                    target.Damage(hit);
                    // The sure critical shows as one.
                    target.m_critHitEffects?.Create(point, Quaternion.identity, target.transform);
                    hits++;
                }
            }
            finally
            {
                Bashing = false;
            }
            // The shockwave on every game (RebukeLook counts the bashes).
            Count(player, BashKey);
            Jotunn.Logger.LogInfo($"Orlog: God's Rebuke bashed at {when}, {Time.time - bash.Since:0.00} s after the bar filled (rank {s_level}, charge {bash.Charge * 100f:0}%): " +
                                  $"{bash.Pct:0}% of a thrust {bash.Thrust:0.#} = {bash.Blunt:0.#} blunt, a sure critical, on {hits} enem{(hits == 1 ? "y" : "ies")} " +
                                  $"within {bash.Range:0.#} m and {bash.Arc:0}°.");
        }
    }
}
