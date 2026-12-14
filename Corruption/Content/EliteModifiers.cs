using System;
using System.Collections.Generic;
using System.Linq;
using Corruption.Rules;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     Jailer's status effect, "Shackled": holds a player in place (no walking, swimming or jumping). Its seconds come
    ///     with each hit (the hit's <c>m_skillLevel</c>, handed to <c>StatusEffect.SetLevel</c> by <c>Character.RPC_Damage</c>
    ///     on the victim's owner), so the effect is registered once and every Jailer hit sets its own time.
    /// </summary>
    internal sealed class SE_CorruptionShackled : SE_Stats
    {
        public override void SetLevel(int itemLevel, float skillLevel)
        {
            base.SetLevel(itemLevel, skillLevel);
            if (skillLevel > 0f)
            {
                m_ttl = skillLevel;
            }
        }
    }

    /// <summary>What one ranked creature's borrowed modifiers remember between hits and ticks, on the game that owns it.</summary>
    internal sealed class EliteTracker
    {
        public double LastJail = double.NegativeInfinity;
        public double LastVortex = double.NegativeInfinity;
        public double NextVortexCheck;
        public double LastCloud = double.NegativeInfinity;
        public double LastWard = double.NegativeInfinity;
        public bool HasTrail;
        public Vector3 LastTrail;
        public double LastTrailTime = double.NegativeInfinity;
        public int Seen;
    }

    /// <summary>
    ///     The six borrowed elite modifiers (elite round of 2026-12-14, decisions 6, 36, 37, 38; numbers in
    ///     <c>Corruption/Data/elite_modifiers.csv</c>), their shared parts: Jailer's hit and its "Shackled" status effect,
    ///     Vampiric's heal, and the once-every-quarter-second driver that runs Vortex, Plagued, Molten and Shielding for
    ///     the ranked creatures this game owns (<see cref="EliteVortex" />, <see cref="EliteAreas" />). Every effect reads the
    ///     creature's modifiers with <see cref="EliteStamp" /> and runs only for a ranked creature. The code that acts on
    ///     players is adapted from Orlog's Shackle Shot, Rán's Hook and ground areas (<c>Orlog/Content/ShackleShot.cs</c>,
    ///     <c>RansHook.cs</c>, <c>GroundArea.cs</c>); those act on creatures a player hit, ours on players an elite hit, so
    ///     the mechanism differs where noted.
    /// </summary>
    internal static class EliteModifiers
    {
        public const string ShackledName = "SE_CorruptionShackled";
        public static readonly int ShackledHash = ShackledName.GetStableHashCode();

        /// <summary>The driver's step: Molten's patches are 3 m apart, a creature runs at most about 8 m/s, so a quarter second is fine.</summary>
        private const float Step = 0.25f;

        /// <summary>
        ///     Vanilla icons for Shackled, tried in order (names from the 1.0.32 status effect dump: the game's own roots
        ///     and slows). Copied in a loaded world, like the proc affixes' icons (<see cref="LootProcs" />).
        /// </summary>
        private static readonly string[] IconSources = { "Immobilized", "ImmobilizedLong", "Frost", "Freezing" };

        private static readonly Dictionary<ZDOID, EliteTracker> Trackers = new Dictionary<ZDOID, EliteTracker>();
        private static readonly List<ZDOID> Gone = new List<ZDOID>();
        private static StatusEffect s_shackled;
        private static bool s_iconCopied;
        private static int s_tick;

        /// <summary>Registers Shackled on every game (so every player's game knows it). Register after ObjectDB is ready.</summary>
        public static void RegisterEffects()
        {
            var effect = ScriptableObject.CreateInstance<SE_CorruptionShackled>();
            effect.name = ShackledName;
            effect.m_name = "$corruption_se_shackled";
            effect.m_tooltip = "$corruption_se_shackled_tooltip";
            // The base time (Jailer's rolled value, elite_modifiers.csv: 1.75 s); each hit sets its own (SE_CorruptionShackled.SetLevel).
            effect.m_ttl = 1.75f;
            // Held in place (Orlog's Shackle Shot stun, ShackleShot.RegisterStatusEffects): no walking, no jumping. Swimming
            // adds half of the speed modifier and its own swim modifier (SE_Stats.ModifySpeed): -1 and -0.5 make it -1 as well.
            effect.m_speedModifier = -1f;
            effect.m_swimSpeedModifier = -0.5f;
            effect.m_jumpModifier = new Vector3(-1f, -1f, -1f);
            s_shackled = effect;
            ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(effect, false));
        }

        /// <summary>Copies Shackled's icon from a vanilla status effect, once, after a world has loaded.</summary>
        private static void CopyIcon()
        {
            if (s_iconCopied || !s_shackled || !ObjectDB.instance || ObjectDB.instance.m_StatusEffects == null)
            {
                return;
            }
            s_iconCopied = true;
            foreach (string name in IconSources)
            {
                var source = ObjectDB.instance.m_StatusEffects.FirstOrDefault(se => se && se.name == name && se.m_icon);
                if (source)
                {
                    s_shackled.m_icon = source.m_icon;
                    return;
                }
            }
            Jotunn.Logger.LogWarning("Elite modifiers: no vanilla icon found for Shackled (tried " + string.Join(", ", IconSources) + ").");
        }

        /// <summary>The cooldown of a modifier in seconds (<c>elite_modifiers.csv</c> <c>cooldown_s</c>).</summary>
        public static double CooldownOf(string id)
        {
            var modifier = Elites.Loaded ? Elites.Table.FindModifier(id) : null;
            return modifier == null ? 0.0 : modifier.CooldownS;
        }

        public static bool IsOwner(Character character)
        {
            return character && character.m_nview && character.m_nview.IsValid() && character.m_nview.IsOwner();
        }

        /// <summary>The creature's timers, made on first use. Only for creatures this game owns.</summary>
        public static EliteTracker TrackerOf(Character creature)
        {
            var id = creature.GetZDOID();
            if (!Trackers.TryGetValue(id, out var tracker))
            {
                tracker = new EliteTracker();
                Trackers[id] = tracker;
            }
            return tracker;
        }

        /// <summary>
        ///     The creature's strongest hit, as Rimeburst works it out (its strongest weapon, fighting damage only, each
        ///     times its attack's multiplier) times the stars' factor held at the rank's <c>damage_x</c> (decision 26) and the
        ///     map's damage factor (Brutal), via <see cref="EliteModifierRules.StrongestHit" />.
        /// </summary>
        public static double StrongestHitOf(Character creature)
        {
            var damages = new List<double>();
            if (creature is Humanoid humanoid && humanoid.GetInventory() != null)
            {
                foreach (var item in humanoid.GetInventory().GetAllItems())
                {
                    if (item == null || !item.IsWeapon())
                    {
                        continue;
                    }
                    var d = item.GetDamage();
                    double total = d.m_damage + d.m_blunt + d.m_slash + d.m_pierce + d.m_fire + d.m_frost + d.m_lightning + d.m_poison + d.m_spirit;
                    var shared = item.m_shared;
                    double multiplier = shared.m_attack != null ? shared.m_attack.m_damageMultiplier : 1.0;
                    if (shared.m_secondaryAttack != null && !string.IsNullOrEmpty(shared.m_secondaryAttack.m_attackAnimation))
                    {
                        multiplier = Math.Max(multiplier, shared.m_secondaryAttack.m_damageMultiplier);
                    }
                    damages.Add(total * multiplier);
                }
            }
            var rank = Elites.Rank(EliteStamp.RankOf(creature));
            double levelFactor = rank != null ? EliteRules.CappedLevelDamageFactor(creature.GetLevel(), rank.DamageX) : RipTierRules.LevelDamageFactor(creature.GetLevel());
            var affixes = RipCreatures.Of(creature);
            return EliteModifierRules.StrongestHit(damages, levelFactor, affixes != null ? affixes.Damage : 1.0);
        }

        // ------------------------------------------------------------ the driver

        /// <summary>
        ///     Runs a quarter second apart for the whole world: Vortex, Plagued, Molten and Shielding for every ranked
        ///     creature this game owns (the owner simulates a creature; the dedicated server only relays).
        /// </summary>
        internal sealed class Driver : MonoBehaviour
        {
            private float m_next;

            private void Update()
            {
                try
                {
                    if (Time.time < m_next)
                    {
                        return;
                    }
                    m_next = Time.time + Step;
                    Tick(Time.time);
                }
                catch (Exception ex)
                {
                    Safe.Report("run the borrowed elite modifiers", ex);
                }
            }
        }

        private static void Tick(double now)
        {
            if (!Elites.Loaded)
            {
                return;
            }
            s_tick++;
            var all = Character.GetAllCharacters();
            for (int i = 0; i < all.Count; i++)
            {
                var creature = all[i];
                if (!creature || creature is Player || creature.IsDead() || !IsOwner(creature) || !EliteStamp.IsRanked(creature))
                {
                    continue;
                }
                var rolls = EliteStamp.RollsOf(creature);
                if (rolls.Count == 0)
                {
                    continue;
                }
                var tracker = TrackerOf(creature);
                tracker.Seen = s_tick;
                var target = creature.m_baseAI != null ? creature.m_baseAI.GetTargetCreature() : null;
                for (int r = 0; r < rolls.Count; r++)
                {
                    try
                    {
                        Run(creature, tracker, rolls[r], target, now);
                    }
                    catch (Exception ex)
                    {
                        Safe.Report("run the elite modifier " + rolls[r].Id, ex);
                    }
                }
            }
            if (s_tick % 20 == 0)
            {
                Gone.Clear();
                foreach (var pair in Trackers)
                {
                    if (pair.Value.Seen != s_tick)
                    {
                        Gone.Add(pair.Key);
                    }
                }
                foreach (var id in Gone)
                {
                    Trackers.Remove(id);
                }
            }
        }

        private static void Run(Character creature, EliteTracker tracker, EliteRoll roll, Character target, double now)
        {
            switch (roll.Id)
            {
                case EliteModifierRules.Vortex:
                    EliteVortex.Tick(creature, tracker, roll.Value, target, now);
                    break;
                case EliteModifierRules.Plagued:
                    EliteAreas.TickPlagued(creature, tracker, roll.Value, target, now);
                    break;
                case EliteModifierRules.Molten:
                    EliteAreas.TickMolten(creature, tracker, roll.Value, target, now);
                    break;
                case EliteModifierRules.Shielding:
                    EliteAreas.TickShielding(creature, tracker, roll.Value, target, now);
                    break;
            }
        }

        // ------------------------------------------------------------ the hooks

        /// <summary>
        ///     Starts the driver and registers the messages, once a world starts (also on a dedicated server, which owns no
        ///     creatures and ignores them). A new driver per world: the old one goes with the old scene.
        ///     Game: Game.Start, Game.cs. Postfix, can't skip. Normal priority.
        /// </summary>
        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class StartDriver
        {
            private static void Postfix()
            {
                Safe.Run("start the borrowed elite modifiers", () =>
                {
                    Trackers.Clear();
                    s_tick = 0;
                    EliteVortex.Register();
                    EliteAreas.Register();
                    new GameObject("Corruption_EliteModifiers").AddComponent<Driver>();
                });
            }
        }

        /// <summary>
        ///     Copies Shackled's icon once the local player has spawned (the game's own status effects aren't there at
        ///     startup, see <see cref="LootProcs" />). Game: Player.OnSpawned, Player.cs. Postfix, can't skip. Normal priority.
        /// </summary>
        [HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
        private static class Spawned
        {
            private static void Postfix(Player __instance)
            {
                if (__instance != Player.m_localPlayer)
                {
                    return;
                }
                Safe.Run("set up the Shackled icon", CopyIcon);
            }
        }

        /// <summary>
        ///     Jailer (decision 6, cooldown decision 36): a ranked creature's hit on a player carries Shackled, at most once
        ///     every <c>cooldown_s</c> (20 s) per creature. Built on the attacker's game, which is the creature's owner (the
        ///     one that runs its attack); the game applies a hit's status effect on the victim's owner
        ///     (<c>Character.RPC_Damage</c>, Character.cs:2357: <c>m_seman.AddStatusEffect(hit.m_statusEffectHash, ..., hit.m_itemLevel,
        ///     hit.m_skillLevel)</c>), so it works wherever the player is. Only a hit with no status effect yet is changed, and
        ///     never damage over time. A blocked hit still shackles (the game applies the status effect after the block); a
        ///     dodged one doesn't (the game drops the whole hit), but the cooldown is already spent: Claude's choice, kept simple.
        ///     Game: Character.Damage, Character.cs:2233. Prefix, can't skip the original. Priority Low: after Orlog's crit
        ///     (VeryHigh), Corruption's on-hit affixes (High) and life steal (Normal), beside the map affixes' hit changes.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        private static class JailerHit
        {
            [HarmonyPriority(Priority.Low)]
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !(__instance is Player) || hit.m_statusEffectHash != 0 || hit.m_attacker.IsNone() || HitSources.IsDamageOverTime(hit))
                {
                    return;
                }
                try
                {
                    if (!Elites.Loaded)
                    {
                        return;
                    }
                    var attacker = hit.GetAttacker();
                    if (!attacker || attacker is Player || !IsOwner(attacker) || !EliteStamp.IsRanked(attacker))
                    {
                        return;
                    }
                    double seconds = EliteStamp.ValueOf(attacker, EliteModifierRules.Jailer);
                    if (seconds <= 0.0)
                    {
                        return;
                    }
                    var tracker = TrackerOf(attacker);
                    double now = Time.time;
                    if (!EliteModifierRules.CooldownReady(now, tracker.LastJail, CooldownOf(EliteModifierRules.Jailer)))
                    {
                        return;
                    }
                    tracker.LastJail = now;
                    hit.m_statusEffectHash = ShackledHash;
                    hit.m_skillLevel = (float)seconds;
                }
                catch (Exception ex)
                {
                    Safe.Report("shackle a player with Jailer", ex);
                }
            }
        }

        /// <summary>
        ///     Vampiric (decision 6, 25-75% decision 38): a ranked creature that hits a player heals by its share of the
        ///     health the player really lost. On the victim's owner, where the game applies the damage: the prefix notes the
        ///     player's health, the postfix measures what the hit took off (after armour, blocking and resistances), like
        ///     Thorns (<see cref="Thorns" /> in MapAffixEffects). Damage over time is skipped. <c>Character.Heal</c> on a
        ///     creature this game doesn't own sends the heal to its owner (<c>m_nview.InvokeRPC("RPC_Heal")</c>, Character.cs:2133),
        ///     and shows the green heal number there, as for any heal.
        ///     Game: Character.RPC_Damage, Character.cs:2242. Prefix and postfix at Normal priority; neither skips.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class VampiricHit
        {
            private sealed class Pending
            {
                public Character Attacker;
                public double Percent;
                public float Health;
            }

            private static void Prefix(Character __instance, HitData hit, out Pending __state)
            {
                __state = null;
                if (hit == null || !(__instance is Player) || hit.m_attacker.IsNone() || HitSources.IsDamageOverTime(hit))
                {
                    return;
                }
                try
                {
                    if (!Elites.Loaded || !IsOwner(__instance) || __instance.IsDead())
                    {
                        return;
                    }
                    var attacker = hit.GetAttacker();
                    if (!attacker || attacker is Player || !EliteStamp.IsRanked(attacker))
                    {
                        return;
                    }
                    double percent = EliteStamp.ValueOf(attacker, EliteModifierRules.Vampiric);
                    if (percent <= 0.0)
                    {
                        return;
                    }
                    __state = new Pending { Attacker = attacker, Percent = percent, Health = __instance.GetHealth() };
                }
                catch (Exception ex)
                {
                    Safe.Report("note a hit by a Vampiric creature", ex);
                }
            }

            private static void Postfix(Character __instance, Pending __state)
            {
                if (__state == null)
                {
                    return;
                }
                try
                {
                    var attacker = __state.Attacker;
                    if (!attacker || attacker.IsDead())
                    {
                        return;
                    }
                    // A killing blow: the player counts as left with 0 (the hit dealt all they had).
                    bool gone = !__instance || !__instance.m_nview || !__instance.m_nview.IsValid() || __instance.IsDead();
                    float after = gone ? 0f : __instance.GetHealth();
                    double lost = EliteModifierRules.HealthLost(__state.Health, after);
                    double heal = EliteModifierRules.LifeStolen(lost, __state.Percent);
                    if (heal > 0.0)
                    {
                        attacker.Heal((float)heal, true);
                    }
                }
                catch (Exception ex)
                {
                    Safe.Report("heal a Vampiric creature", ex);
                }
            }
        }
    }
}
