using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Corruption.Rules;
using HarmonyLib;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>What a rip creature's stamp adds up to, worked out once and kept until the stamp changes (see <see cref="RipCreatures" />).</summary>
    internal sealed class CreatureAffixes
    {
        /// <summary>The rip's affix stamp text these numbers were worked out from ("" without a rip stamp).</summary>
        public string Raw;

        /// <summary>The rip tier these numbers were worked out from (0 without a rip stamp).</summary>
        public int Tier;

        /// <summary>The champion or elite rank (<see cref="EliteStamp.KeyRank" />) these numbers were worked out from; "" for an unranked creature.</summary>
        public string Rank = "";

        /// <summary>The modifier list the numbers were worked out from (the shared list <see cref="EliteStamp.RollsOf" /> returns), compared by reference.</summary>
        public List<EliteRoll> Mods;

        /// <summary>
        ///     A known rank's damage factor ceiling (<c>damage_x</c>; decision 26: ranked creatures hit like a 2-star), held
        ///     on <c>Attack.GetLevelDamageFactor</c> by <see cref="EliteCombat" />; 0 for an unranked creature.
        /// </summary>
        public float DamageCap;

        public float Damage = 1f;
        public float DoubleChance;
        public float PoisonShare;
        public float FireShare;
        public float LightningShare;
        public float PhysicalTaken = 1f;
        public float ElementalTaken = 1f;
        public float Health = 1f;
        public float MoveBonus;
        public float AttackSpeed = 1f;
        public bool NoStagger;

        /// <summary>Thorns (#97): the share (0 to 1) of the damage a player's hit deals that comes back to them.</summary>
        public float Thorns;

        /// <summary>Rimeburst (#97): the share of its own strongest hit the creature's death burst deals as frost (0 = none).</summary>
        public float IceBurst;

        /// <summary>Whether the creature's own hits are changed at all.</summary>
        public bool ChangesHits => Damage != 1f || DoubleChance > 0f || PoisonShare > 0f || FireShare > 0f || LightningShare > 0f;
    }

    /// <summary>
    ///     Reads a creature's stamps for the hooks below: the rip's (<see cref="MapTiers.KeyTier" />,
    ///     <see cref="MapTiers.KeyAffixes" />) and the champion or elite rank's (<see cref="EliteStamp" />: rank and
    ///     modifiers). A ranked creature's modifiers act like map affixes (<see cref="EliteRules.AsMapRolls" />), so the
    ///     two are added together. The stamp text is parsed once per creature and again only when it changes: a hook that
    ///     runs every frame costs the tier and rank reads (plus the affix text and the modifier list for a stamped
    ///     creature, compared by reference first) and no allocation. Creatures that carry neither stamp (wild ones, a
    ///     corrupted boss's summons) and players give <c>null</c>; a ranked creature without a rip stamp (a lone champion
    ///     in the wild, a boss's champion pack) gives affixes too, so <c>affixes != null</c> no longer means "rip creature".
    /// </summary>
    internal static class RipCreatures
    {
        private static readonly int HashTier = MapTiers.KeyTier.GetStableHashCode();
        private static readonly int HashAffixes = MapTiers.KeyAffixes.GetStableHashCode();
        private static readonly ConditionalWeakTable<Character, CreatureAffixes> Cache = new ConditionalWeakTable<Character, CreatureAffixes>();

        public static CreatureAffixes Of(Character character)
        {
            bool ripLoaded = MapTiers.Loaded, eliteLoaded = Elites.Loaded;
            if ((!ripLoaded && !eliteLoaded) || !character || character is Player)
            {
                return null;
            }
            var view = character.m_nview;
            var zdo = view ? view.GetZDO() : null;
            if (zdo == null)
            {
                return null;
            }
            int tier = ripLoaded ? zdo.GetInt(HashTier, 0) : 0;
            if (tier < 0)
            {
                tier = 0;
            }
            string rank = eliteLoaded ? EliteStamp.RankOf(zdo) : "";
            if (tier <= 0 && rank.Length == 0)
            {
                return null;
            }
            string raw = tier > 0 ? zdo.GetString(HashAffixes, "") : "";
            var mods = rank.Length > 0 ? EliteStamp.RollsOf(character) : null;
            if (Cache.TryGetValue(character, out var known) && known.Tier == tier && string.Equals(known.Raw, raw) &&
                string.Equals(known.Rank, rank) && ReferenceEquals(known.Mods, mods))
            {
                return known;
            }
            var rankRow = rank.Length > 0 ? Elites.Rank(rank) : null;
            var rolls = tier > 0 ? MapTiers.RollsOf(raw) : new List<MapAffixRoll>();
            if (rankRow != null && mods != null)
            {
                rolls.AddRange(EliteRules.AsMapRolls(Elites.Table, mods));
            }
            // Health: the map's health affixes, times the rank's extra health (decision 3: champion x1.5, elite x2, on top of the
            // game's star health), times the rip tier's step for every rip creature, ranked or not (decision 16). No cap
            // (decisions 33-34).
            double health = RipTierRules.HealthFactor(rolls) * (rankRow != null ? rankRow.ExtraHealthX : 1.0) *
                            (tier > 0 ? EliteRules.TierHealth(Loot.Drops, tier) : 1.0);
            var affixes = new CreatureAffixes
            {
                Raw = raw,
                Tier = tier,
                Rank = rank,
                Mods = mods,
                DamageCap = rankRow != null ? (float)rankRow.DamageX : 0f,
                Damage = (float)RipTierRules.DamageFactor(rolls),
                DoubleChance = (float)RipTierRules.DoubleDamageChance(rolls),
                PoisonShare = (float)RipTierRules.PoisonShare(rolls),
                FireShare = (float)RipTierRules.FireShare(rolls),
                LightningShare = (float)RipTierRules.LightningShare(rolls),
                PhysicalTaken = (float)RipTierRules.PhysicalTaken(rolls),
                ElementalTaken = (float)RipTierRules.ElementalTaken(rolls),
                Health = (float)health,
                MoveBonus = (float)RipTierRules.MoveSpeedBonus(rolls),
                AttackSpeed = (float)RipTierRules.AttackSpeedFactor(rolls),
                NoStagger = RipTierRules.NoStagger(rolls),
                Thorns = (float)RipTierRules.ThornsShare(rolls),
                IceBurst = (float)RipTierRules.IceBurstShare(rolls)
            };
            Cache.Remove(character);
            Cache.Add(character, affixes);
            return affixes;
        }

        /// <summary>Whether this game owns the creature (it simulates its movement, attacks and health).</summary>
        public static bool IsOwner(Character character)
        {
            return character.m_nview && character.m_nview.IsValid() && character.m_nview.IsOwner();
        }
    }

    /// <summary>
    ///     The map affixes that change how rip creatures fight (rips round, 2026-11-26, decisions 8 and 10; Krogon's affix
    ///     list 2026-11-27). Each reads the rip's stamp on the creature itself, never the heart, so it holds wherever the
    ///     creature goes. Density (Teeming) is in <see cref="RipWaves" />, experience (Glorious) is read by Orlog from the
    ///     stamp's <see cref="MapTiers.KeyExperience" />, the affixes that act on players near the heart are in
    ///     <see cref="RipCurse" />. Every patch class below is applied on its own, so one broken by a game update only
    ///     disables its own affix. Hooks that run every frame avoid closures (no <see cref="Safe.Run" /> allocation) and report
    ///     through <see cref="Safe.Report" />.
    /// </summary>
    internal static class MapAffixEffects
    {
        /// <summary>
        ///     Called right after a creature gets its stamp (the game that stamped it owns it): the Health affixes raise its
        ///     maximum, and a creature that was at full health starts at the new full health.
        /// </summary>
        public static void OnStamped(Character character)
        {
            Safe.Run("raise a stamped creature's health", () =>
            {
                if (!character || !RipCreatures.IsOwner(character))
                {
                    return;
                }
                var affixes = RipCreatures.Of(character);
                if (affixes != null && affixes.Health != 1f)
                {
                    character.SetupMaxHealth();   // base x level, then RaiseHealth below
                }
            });
        }

        /// <summary>
        ///     Damage, Ruthless (double damage) and the poison, fire and lightning shares: one prefix on a stamped creature's
        ///     hit, replacing the old Smouldering patch. On the attacker's game, before the hit is sent to the victim's owner.
        ///     In order: the share of the hit's physical damage (blunt, slash, pierce) is added as poison, fire and
        ///     lightning, then the whole hit is multiplied by the damage factor, and by 2 on the Ruthless roll. The roll
        ///     happens once per hit, on whichever game builds it (melee and projectiles on the creature's owner, some area
        ///     hits on the victim's owner), so there is no owner check (Opus review, 2026-11-26). Damage-over-time hits
        ///     (<see cref="HitSources.IsDamageOverTime" />) are skipped so burning and poison never feed themselves; the
        ///     creature never hurts itself; players are never changed.
        ///     Priority Low: after Orlog's crit (VeryHigh), Corruption's on-hit affixes (High) and life steal (Normal), which
        ///     only act on a player's hits anyway; they see the hit as before and ours is added last, from the final damage.
        ///     Game: Character.Damage, Character.cs:2233. Can't skip the original.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
        private static class RipCreatureHits
        {
            [HarmonyPriority(Priority.Low)]
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || hit.m_attacker.IsNone() || HitSources.IsDamageOverTime(hit))
                {
                    return;
                }
                try
                {
                    var attacker = hit.GetAttacker();
                    if (!attacker || attacker == __instance || attacker.IsPlayer())
                    {
                        return;
                    }
                    var affixes = RipCreatures.Of(attacker);
                    if (affixes == null || !affixes.ChangesHits)
                    {
                        return;
                    }
                    var d = hit.m_damage;
                    float physical = d.m_blunt + d.m_slash + d.m_pierce;
                    if (physical > 0f)
                    {
                        hit.m_damage.m_poison += physical * affixes.PoisonShare;
                        hit.m_damage.m_fire += physical * affixes.FireShare;
                        hit.m_damage.m_lightning += physical * affixes.LightningShare;
                    }
                    float factor = affixes.Damage;
                    if (affixes.DoubleChance > 0f && Random.value < affixes.DoubleChance)
                    {
                        factor *= 2f;
                    }
                    if (factor != 1f)
                    {
                        hit.ApplyModifier(factor);
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("change a rip creature's hit", ex);
                }
            }
        }

        /// <summary>
        ///     Ironskin and Warded: a stamped creature takes the affix's share of physical (blunt, slash, pierce) or elemental
        ///     (fire, frost, lightning, poison) damage; spirit, chop and pickaxe are untouched. On the game that owns the
        ///     creature, where vanilla applies damage, so the fire and poison that turn into burning and poison are cut too.
        ///     Players are never changed. Normal priority, never skips (replaced the old Hardened patch).
        ///     Game: Character.RPC_Damage, Character.cs:2242; poison and fire become damage over time at Character.cs:2400-2412.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class RipCreatureTaken
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || __instance is Player)
                {
                    return;
                }
                try
                {
                    if (!RipCreatures.IsOwner(__instance))
                    {
                        return;
                    }
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes == null)
                    {
                        return;
                    }
                    if (affixes.PhysicalTaken != 1f)
                    {
                        hit.m_damage.m_blunt *= affixes.PhysicalTaken;
                        hit.m_damage.m_slash *= affixes.PhysicalTaken;
                        hit.m_damage.m_pierce *= affixes.PhysicalTaken;
                    }
                    if (affixes.ElementalTaken != 1f)
                    {
                        hit.m_damage.m_fire *= affixes.ElementalTaken;
                        hit.m_damage.m_frost *= affixes.ElementalTaken;
                        hit.m_damage.m_lightning *= affixes.ElementalTaken;
                        hit.m_damage.m_poison *= affixes.ElementalTaken;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("reduce a rip creature's damage taken", ex);
                }
            }
        }

        /// <summary>
        ///     Thorns (corrupted-only, #97; Krogon's decisions 12-15 of 2026-11-28): a share of the damage a player's hit
        ///     really deals to a stamped creature comes back to that player. On the creature's owner, where the game applies
        ///     the damage: the prefix notes the creature's health, the postfix measures what the hit took off (after armour,
        ///     resistances, Ironskin and Warded; burning and poison are applied later as damage over time and don't count) and
        ///     sends the share to the player as a blunt hit (decision 14: armour and blocking reduce it). Every hit counts
        ///     (decision 13) except damage over time (<see cref="HitSources.IsDamageOverTime" />). The returned hit has no
        ///     attacker, so the creature's own hit affixes (<see cref="RipCreatureHits" />) and the game's per-player enemy
        ///     damage scaling leave it alone, and no stagger, so it can't stun-lock (Claude's choices). <c>Character.Damage</c>
        ///     on the player sends it to the player's own game. Players and unstamped creatures are untouched.
        ///     Game: Character.RPC_Damage, Character.cs:2242 (health set in ApplyDamage, Character.cs:2418, inside it).
        ///     Prefix and postfix at Normal priority; neither skips.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class Thorns
        {
            private sealed class Pending
            {
                public Player Attacker;
                public float Share;
                public float Health;
            }

            private static void Prefix(Character __instance, HitData hit, out Pending __state)
            {
                __state = null;
                if (hit == null || __instance is Player || hit.m_attacker.IsNone() || HitSources.IsDamageOverTime(hit))
                {
                    return;
                }
                try
                {
                    if (!RipCreatures.IsOwner(__instance) || __instance.IsDead())
                    {
                        return;
                    }
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes == null || affixes.Thorns <= 0f)
                    {
                        return;
                    }
                    if (!(hit.GetAttacker() is Player player) || !player)
                    {
                        return;
                    }
                    __state = new Pending { Attacker = player, Share = affixes.Thorns, Health = __instance.GetHealth() };
                }
                catch (System.Exception ex)
                {
                    Safe.Report("note a hit on a Thorns creature", ex);
                }
            }

            private static void Postfix(Character __instance, HitData hit, Pending __state)
            {
                if (__state == null)
                {
                    return;
                }
                try
                {
                    var player = __state.Attacker;
                    if (!player || player.IsDead())
                    {
                        return;
                    }
                    // A killing blow: the game may already have removed the creature, and GetHealth would then read its full
                    // health, so a dead or removed creature counts as 0 (the hit dealt all it had left).
                    bool gone = !__instance || !__instance.m_nview || !__instance.m_nview.IsValid() || __instance.IsDead();
                    float after = gone ? 0f : __instance.GetHealth();
                    float damage = (float)RipTierRules.ThornsDamage(__state.Share, __state.Health, after);
                    if (damage <= 0f)
                    {
                        return;
                    }
                    var back = new HitData();
                    back.m_damage.m_blunt = damage;
                    back.m_point = player.GetCenterPoint();
                    Vector3 from = __instance ? __instance.transform.position + Vector3.up : back.m_point - player.transform.forward;
                    Vector3 dir = back.m_point - from;
                    dir.y = 0f;
                    back.m_dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : -player.transform.forward;
                    back.m_pushForce = 0f;
                    back.m_staggerMultiplier = 0f;
                    back.m_blockable = true;
                    back.m_dodgeable = true;
                    back.m_hitType = HitData.HitType.EnemyHit;
                    player.Damage(back);
                    // A readable check for testing (Krogon, la-18): only with devcommands on, and only for this game's player.
                    if (Terminal.m_cheat && player == Player.m_localPlayer)
                    {
                        string line = $"Thorns: your hit took {__state.Health - after:0.#} health, {damage:0.#} comes back ({__state.Share * 100f:0}%, before your armour).";
                        Jotunn.Logger.LogInfo(line);
                        if (Console.instance)
                        {
                            Console.instance.Print(line);
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("return a Thorns hit", ex);
                }
            }
        }

        /// <summary>
        ///     Sturdy and Mighty: after the game works out a creature's maximum health (<c>Awake</c> when its owner sees it at
        ///     full health, and <c>SetLevel</c>), a stamped creature's maximum is base x level x the health factor (the map's health
        ///     affixes, the rank's extra health for a champion or elite, the rip tier's step: see <see cref="RipCreatures.Of" />). The maximum
        ///     is kept in the creature's ZDO, so it survives reloads; the <c>Awake</c> path recomputes only at full health
        ///     and gets the same number through this postfix. On the creature's owner only.
        ///     Game: Character.SetupMaxHealth, Character.cs:748 (called at 703 and 782). Postfix, can't skip.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.SetupMaxHealth))]
        private static class RaiseHealth
        {
            /// <summary>
            ///     Whether the creature was at full health before vanilla ran: vanilla first sets the unraised maximum, which
            ///     clamps a stored full (raised) health down, so the postfix puts it back (Opus review, 2026-11-27: a Mighty
            ///     creature that regenerated to full and was reloaded came back at 100/150).
            /// </summary>
            private static void Prefix(Character __instance, out bool __state)
            {
                __state = false;
                if (__instance is Player)
                {
                    return;
                }
                try
                {
                    __state = __instance.m_nview && __instance.m_nview.IsValid() && __instance.GetHealth() >= __instance.GetMaxHealth();
                }
                catch (System.Exception ex)
                {
                    Safe.Report("read a rip creature's health", ex);
                }
            }

            private static void Postfix(Character __instance, bool __state)
            {
                if (__instance is Player)
                {
                    return;
                }
                try
                {
                    if (!RipCreatures.IsOwner(__instance))
                    {
                        return;
                    }
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes == null || affixes.Health == 1f)
                    {
                        return;
                    }
                    float raised = __instance.GetMaxHealthBase() * __instance.GetLevel() * affixes.Health;
                    __instance.SetMaxHealth(raised);
                    if (__state)
                    {
                        __instance.SetHealth(raised);
                    }
                    // The game only writes a changed health to the creature's data when it differs from this remembered value
                    // (Character.cs:3026); after the maximum moved, it must start from the creature's real health.
                    __instance.m_lastHealth = __instance.GetHealth();
                }
                catch (System.Exception ex)
                {
                    Safe.Report("raise a rip creature's health", ex);
                }
            }
        }

        /// <summary>
        ///     Fleet: a stamped creature's walk, run, swim and turn speeds rise by the affix's share of the base speed. It is
        ///     added the way a speed status effect adds it (<c>SE_Stats.ModifySpeed</c>, SE_Stats.cs:436: speed += base x
        ///     modifier), so with the maddened effect's +15% the two add up (+40%), never multiply. Flying speed isn't
        ///     passed through here: <see cref="FleetFlying" />. The creature's owner moves it, so only it needs this.
        ///     Game: SEMan.ApplyStatusEffectSpeedMods, SEMan.cs:69 (called from Character.cs:1494, 1544, 1584, 1683, 1819, 3258).
        ///     Prefix remembers the base speed, postfix adds; neither skips.
        /// </summary>
        [HarmonyPatch(typeof(SEMan), nameof(SEMan.ApplyStatusEffectSpeedMods))]
        private static class Fleet
        {
            private static void Prefix(float speed, out float __state)
            {
                __state = speed;
            }

            private static void Postfix(SEMan __instance, ref float speed, float __state)
            {
                var character = __instance.m_character;
                if (character is Player)
                {
                    return;
                }
                try
                {
                    var affixes = RipCreatures.Of(character);
                    // Only while the creature can move at all: a freeze or stun (Orlog's Freezing Arrow, Shackle Shot, the
                    // game's own) brings speed to 0, and Fleet must not undo it (Opus review, 2026-11-27).
                    if (affixes != null && affixes.MoveBonus > 0f && speed > 0f)
                    {
                        speed += __state * affixes.MoveBonus;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("speed up a rip creature", ex);
                }
            }
        }

        /// <summary>Flying creatures' two speeds as the method started, put back after it.</summary>
        private struct FlySpeeds
        {
            public bool Changed;
            public float Slow;
            public float Fast;
        }

        /// <summary>
        ///     Fleet for flying creatures (deathsquitos, bats): their speed isn't passed through the status effects, so the
        ///     creature's own two flight speeds (per-creature fields, not the shared prefab's) are raised for the length of
        ///     <c>UpdateFlying</c> and put back in a finalizer.
        ///     Game: Character.UpdateFlying, Character.cs:1565 (m_flySlowSpeed, m_flyFastSpeed at 144 and 147).
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.UpdateFlying))]
        private static class FleetFlying
        {
            private static void Prefix(Character __instance, out FlySpeeds __state)
            {
                __state = new FlySpeeds();
                if (__instance is Player)
                {
                    return;
                }
                try
                {
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes != null && affixes.MoveBonus > 0f)
                    {
                        __state.Changed = true;
                        __state.Slow = __instance.m_flySlowSpeed;
                        __state.Fast = __instance.m_flyFastSpeed;
                        __instance.m_flySlowSpeed *= 1f + affixes.MoveBonus;
                        __instance.m_flyFastSpeed *= 1f + affixes.MoveBonus;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("speed up a flying rip creature", ex);
                }
            }

            private static void Finalizer(Character __instance, FlySpeeds __state)
            {
                if (__state.Changed)
                {
                    __instance.m_flySlowSpeed = __state.Slow;
                    __instance.m_flyFastSpeed = __state.Fast;
                }
            }
        }

        /// <summary>
        ///     Frenzied, the animation half: a stamped creature's attack animation plays faster. The game has no attack-speed
        ///     stat; clips set the animator's speed through <c>CharacterAnimEvent.Speed</c> and it rests at 1 otherwise, so
        ///     both are scaled while the creature is attacking, the way the player's Swift is (<see cref="LootGathering" />).
        ///     The owner simulates the attack and the animator's speed is synced to the other games (ZSyncAnimation.cs:106-145).
        ///     Game: CharacterAnimEvent.Speed (CharacterAnimEvent.cs:214) prefix and CustomFixedUpdate (:161) postfix, neither
        ///     skips; both run for every character, so they test the cheap things first (not a player, in an attack).
        /// </summary>
        [HarmonyPatch]
        private static class FasterAttacks
        {
            private static float Factor(CharacterAnimEvent anim)
            {
                var character = anim.m_character;
                if (character is Player || !character || !character.InAttack() || !RipCreatures.IsOwner(character))
                {
                    return 1f;
                }
                var affixes = RipCreatures.Of(character);
                return affixes != null ? affixes.AttackSpeed : 1f;
            }

            [HarmonyPrefix]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.Speed))]
            private static void ClipSpeed(CharacterAnimEvent __instance, ref float speedScale)
            {
                try
                {
                    speedScale *= Factor(__instance);
                }
                catch (System.Exception ex)
                {
                    Safe.Report("speed up a rip creature's attack clip", ex);
                }
            }

            [HarmonyPostfix]
            [HarmonyPatch(typeof(CharacterAnimEvent), nameof(CharacterAnimEvent.CustomFixedUpdate))]
            private static void RestingSpeed(CharacterAnimEvent __instance)
            {
                try
                {
                    if (__instance.m_animator && Mathf.Approximately(__instance.m_animator.speed, 1f))
                    {
                        float factor = Factor(__instance);
                        if (factor > 1f)
                        {
                            __instance.m_animator.speed = factor;
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("speed up a rip creature's attack", ex);
                }
            }
        }

        /// <summary>
        ///     Frenzied, the waiting half: the AI starts its next attack once <c>aiAttackInterval</c> seconds have passed since
        ///     the weapon's last attack (Humanoid.cs:706, MonsterAI.cs:461). The weapon's last-attack time is the creature's own
        ///     copy of the item (default items are instantiated per creature, Inventory.AddItem), never the shared
        ///     <c>m_shared</c>, so right after an attack starts it is set back by interval x (1 - 1/factor): the wait becomes
        ///     interval / factor, as the animation is factor times quicker. The creature's owner only.
        ///     Game: Attack.Start, Attack.cs:356 (sets m_lastAttackTime at :451). Postfix, can't skip.
        /// </summary>
        [HarmonyPatch(typeof(Attack), nameof(Attack.Start))]
        private static class ShorterWait
        {
            private static void Postfix(Humanoid character, ItemDrop.ItemData weapon, bool __result)
            {
                if (!__result || weapon == null || character is Player)
                {
                    return;
                }
                try
                {
                    if (!RipCreatures.IsOwner(character))
                    {
                        return;
                    }
                    var affixes = RipCreatures.Of(character);
                    if (affixes != null && affixes.AttackSpeed > 1f)
                    {
                        weapon.m_lastAttackTime = Time.time - weapon.m_shared.m_aiAttackInterval * (1f - 1f / affixes.AttackSpeed);
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("shorten a rip creature's wait between attacks", ex);
                }
            }
        }

        /// <summary>
        ///     Frenzied, the AI's minimum gap: <c>MonsterAI.m_minAttackInterval</c> (usually 0) is compared with the time since
        ///     the last attack (MonsterAI.cs:462); that time runs factor times faster for a stamped creature.
        ///     Game: Humanoid.GetTimeSinceLastAttack, Humanoid.cs:356. Postfix, can't skip.
        /// </summary>
        [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.GetTimeSinceLastAttack))]
        private static class ShorterGap
        {
            private static void Postfix(Humanoid __instance, ref float __result)
            {
                if (__instance is Player)
                {
                    return;
                }
                try
                {
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes != null && affixes.AttackSpeed > 1f)
                    {
                        __result *= affixes.AttackSpeed;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("shorten a rip creature's attack gap", ex);
                }
            }
        }

        /// <summary>
        ///     Unyielding: a stamped creature builds up no stagger. Anything that staggers it directly is stopped too: see
        ///     <see cref="NoStaggerNow" />. Priority Last (the original is skipped, so other prefixes should run first).
        ///     Game: Character.AddStaggerDamage, Character.cs:2614 (called from ApplyDamage, Character.cs:2470, and a blocking
        ///     Humanoid, Humanoid.cs:1794). Prefix, skips the original for a stamped creature with the affix.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.AddStaggerDamage))]
        private static class NoStaggerDamage
        {
            [HarmonyPriority(Priority.Last)]
            private static bool Prefix(Character __instance, ref bool __result)
            {
                if (__instance is Player)
                {
                    return true;
                }
                try
                {
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes != null && affixes.NoStagger)
                    {
                        __result = false;
                        return false;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("stop a rip creature's stagger build-up", ex);
                }
                return true;
            }
        }

        /// <summary>
        ///     Unyielding, direct staggers: the game staggers a creature outright from a hit with a stagger multiplier of 100 or
        ///     more (Character.cs:2264), a perfect parry (Humanoid.cs:1831, <c>attacker.Stagger</c>), a trap (Trap.cs:247) and
        ///     Orlog's Wind Lance (Orlog/Content/WindLance.cs:409). All end up here, so for a stamped creature with the affix
        ///     none of them works: the parry still blocks the hit but doesn't stagger the attacker.
        ///     Priority Last. Game: Character.Stagger, Character.cs:2664. Prefix, skips the original for such a creature
        ///     (runs on whichever game calls it, the stamp is on the creature's data everywhere).
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Stagger))]
        private static class NoStaggerNow
        {
            [HarmonyPriority(Priority.Last)]
            private static bool Prefix(Character __instance)
            {
                if (__instance is Player)
                {
                    return true;
                }
                try
                {
                    var affixes = RipCreatures.Of(__instance);
                    if (affixes != null && affixes.NoStagger)
                    {
                        return false;
                    }
                }
                catch (System.Exception ex)
                {
                    Safe.Report("stop a rip creature's stagger", ex);
                }
                return true;
            }
        }
    }
}
