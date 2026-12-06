using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Casting the Valkyrie and keeping her (Krogon, 2026-12-06, <c>docs/handoffs/claude-great-newton-ikhpot.md</c>):
    ///     <list type="bullet">
    ///         <item>the cast (decision 11): quick cast from her slot key, the game's Forsaken-power raise, 10 eitr + 1 per skill level (decision 15), a 60 s
    ///         cooldown that survives logging out; she appears 2 m in front of you in a pillar of gold light;</item>
    ///         <item>her weapon (decision 7, F2-F3): a copy of the bow, crossbow or spear in your hands, else your strongest
    ///         of those in your bag (its affixes come with it: they are on the item); copies of your arrows or bolts, never
    ///         yours;</item>
    ///         <item>one at a time (decision 3): casting again replaces her at full health; she leaves when you die or log
    ///         out;</item>
    ///         <item>her leash (decision 17, replacing decision 10's 40 m): outside 40 m she runs back (<see cref="ValkyrieAI" />);
    ///         stuck outside it for 8 s, or more than 60 m away (a portal, a boat), she reappears at your side in a gold flash
    ///         with the health she had;</item>
    ///         <item>her taunt (decision 5, F1): a red burst; creatures within 16.5 m attack only her for 3 s, bosses too;</item>
    ///         <item>her hits (decisions 6-8): never players, tames or buildings; the game's creature scaling taken back so
    ///         her hit is her owner's hit times her share; players never hurt her.</item>
    ///     </list>
    ///     Everything here runs on her owner's game, except the taunt's message (to each creature's owner) and the damage
    ///     rules (on whichever game a hit lands).
    /// </summary>
    internal static class ValkyrieSummon
    {
        private const string ReadyAtKey = "orlog_valkyrie_ready";
        private const string TauntRpc = "Orlog_ValkyrieTaunt";
        /// <summary>Where she appears (decision 11: "about 2 m in front of you").</summary>
        private const float SpawnAhead = 2f;
        /// <summary>The long braid (decision 2: "Long Braid", the game's Hair11).</summary>
        private const string Hair = "Hair11";
        /// <summary>The female body (the game's model index 1).</summary>
        private const int FemaleModel = 1;
        /// <summary>Pale gold skin and golden hair (decision 2: "tinted pale gold"); the game sets these colours itself every frame, so the tint can't.</summary>
        private static readonly Vector3 SkinColour = new Vector3(1f, 0.88f, 0.62f);
        private static readonly Vector3 HairColour = new Vector3(1f, 0.82f, 0.42f);
        /// <summary>How many arrows or bolts she carries; topped up before each shot, so she never runs out.</summary>
        private const int AmmoStack = 50;

        // Her owner's game only: the one they cast, and what brings her back after a portal or a boat.
        private static ValkyrieCharacter s_current;
        private static ItemDrop.ItemData s_weapon;
        private static ItemDrop.ItemData s_ammo;
        private static float s_health;
        private static float s_maxHealth;
        private static bool s_active;
        private static long s_ownerId;
        private static float s_outsideLeash;

        /// <summary>Her share of the weapon's hit, with the admin's skill damage multiplier (decision 8).</summary>
        public static float DamageFactor { get; private set; } = 1f;
        public static float TauntEvery { get; private set; } = 15f;
        public static float TauntRadius { get; private set; } = 16.5f;
        public static float TauntSeconds { get; private set; } = 3f;
        public static float EngageMetres { get; private set; } = 20f;
        /// <summary>Her leash round her owner (decision 17: "a leash of say 40 meters or so").</summary>
        public static float LeashMetres { get; private set; } = 40f;
        /// <summary>She reappears beside her owner past this, or after <see cref="StuckSeconds" /> outside the leash.</summary>
        public static float TeleportMetres { get; private set; } = 60f;
        public static float StuckSeconds { get; private set; } = 8f;
        /// <summary>Idle: she roams this far round her owner, and follows once they are <see cref="FollowStartMetres" /> off.</summary>
        public static float RoamMetres { get; private set; } = 8f;
        public static float FollowStartMetres { get; private set; } = 12f;
        /// <summary>A creature that hasn't noticed anyone is taken on only this close to her owner.</summary>
        public static float IdleEngageMetres { get; private set; } = 8f;
        /// <summary>How long a creature that hit her owner or her counts as attacking them.</summary>
        public static float ThreatSeconds { get; private set; } = 6f;
        /// <summary>With a bow or crossbow, a creature this close at her makes her back off.</summary>
        public static float BackoffMetres { get; private set; } = 4f;

        public static ValkyrieCharacter Current => s_current;

        // ------------------------------------------------------------ the cast

        /// <summary>Seconds left on the 60 s cooldown (decision 11), and its whole length.</summary>
        public static float CooldownLeft
        {
            get
            {
                var player = Player.m_localPlayer;
                if (!player || ZNet.instance == null || !player.m_customData.TryGetValue(ReadyAtKey, out var raw) ||
                    !double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double readyAt))
                {
                    return 0f;
                }
                return (float)ValkyrieRules.SecondsLeft(ZNet.instance.GetTimeSeconds(), readyAt);
            }
        }

        public static float CooldownTotal { get; private set; } = 60f;

        public static ValkyrieRules.WeaponKind KindOf(ItemDrop.ItemData item)
        {
            if (item == null)
            {
                return ValkyrieRules.WeaponKind.Other;
            }
            switch (item.m_shared.m_skillType)
            {
                case Skills.SkillType.Spears:
                    return ValkyrieRules.WeaponKind.Spear;
                case Skills.SkillType.Crossbows:
                    return ValkyrieRules.WeaponKind.Crossbow;
                case Skills.SkillType.Bows:
                    return item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow ? ValkyrieRules.WeaponKind.Bow : ValkyrieRules.WeaponKind.Other;
                default:
                    return ValkyrieRules.WeaponKind.Other;
            }
        }

        /// <summary>Reads her numbers at <paramref name="level" /> from the skill table.</summary>
        private static void ReadValues(Player player, int level)
        {
            var v = SkillBar.ValuesFor(Attributes.ClassOf(player));
            if (v == null)
            {
                return;
            }
            float Get(string key, float fallback)
            {
                float value = v.Get(ValkyrieRules.SkillId, key, level);
                return value > 0f ? value : fallback;
            }
            DamageFactor = ValkyrieRules.DamageFactor(Get("weapon_damage_pct", 100f)) * SkillBar.DamageMultiplier();
            TauntEvery = Get("taunt_every_s", 15f);
            TauntRadius = Get("taunt_radius_m", 16.5f);
            TauntSeconds = Get("taunt_s", 3f);
            EngageMetres = Get("engage_m", 20f);
            LeashMetres = Get("leash_m", 40f);
            TeleportMetres = Get("teleport_m", 60f);
            StuckSeconds = Get("stuck_s", 8f);
            RoamMetres = Get("roam_m", 8f);
            FollowStartMetres = Get("follow_start_m", 12f);
            IdleEngageMetres = Get("idle_engage_m", 8f);
            ThreatSeconds = Get("threat_s", 6f);
            BackoffMetres = Get("backoff_m", 4f);
            CooldownTotal = Get("cooldown_s", 60f);
            s_healthPercent = Get("health_pct", 100f);
        }

        private static float s_healthPercent = 100f;

        public static void Cast(Player player, Rules.SkillTable.Skill skill, int level, float cost)
        {
            if (!ValkyriePrefab.Prefab)
            {
                player.Message(MessageHud.MessageType.Center, "Valkyrie isn't available (see the log)");
                return;
            }
            if (CooldownLeft > 0f)
            {
                player.Message(MessageHud.MessageType.Center, $"Valkyrie: {Mathf.CeilToInt(CooldownLeft)} s");
                return;
            }
            var weapon = PickWeapon(player);
            if (weapon == null)
            {
                player.Message(MessageHud.MessageType.Center, "Valkyrie needs a bow, crossbow or spear");
                return;
            }
            if (cost > 0f && !player.HaveEitr(cost))
            {
                player.Message(MessageHud.MessageType.Center, "Not enough eitr");
                return;
            }
            player.UseEitr(cost);
            CastSkills.PlayGesture(player);
            ReadValues(player, level);
            player.m_customData[ReadyAtKey] = (ZNet.instance.GetTimeSeconds() + CooldownTotal).ToString("R", CultureInfo.InvariantCulture);
            Summon(player, level, weapon);
        }

        /// <summary>
        ///     Brings her out with <paramref name="weapon" /> copied (the cast after its checks; <c>orlog_valkyrie</c> too,
        ///     with no cost or cooldown). False when she can't be made.
        /// </summary>
        public static bool Summon(Player player, int level, ItemDrop.ItemData weapon = null)
        {
            weapon = weapon ?? PickWeapon(player);
            if (!ValkyriePrefab.Prefab || weapon == null)
            {
                return false;
            }
            ReadValues(player, level);
            Dismiss(false);
            s_weapon = weapon.Clone();
            s_weapon.m_equipped = false;
            s_ammo = PickAmmo(player, s_weapon);
            s_maxHealth = ValkyrieRules.MaxHealth(player.GetMaxHealth(), s_healthPercent);
            s_health = s_maxHealth;
            s_ownerId = player.GetPlayerID();
            s_active = true;
            var at = player.transform.position + player.transform.forward * SpawnAhead;
            Spawn(player, at, s_health, ValkyrieLook.FlashKind.Arrive);
            Jotunn.Logger.LogInfo($"Orlog: Valkyrie at skill level {level}: {s_weapon.m_shared.m_name} ({KindOf(s_weapon)}), " +
                                  $"ammo {(s_ammo != null ? s_ammo.m_shared.m_name : "none")}, {s_maxHealth:0} health, {DamageFactor * 100f:0}% of the weapon's hit.");
            return true;
        }

        /// <summary>The bow, crossbow or spear in the hands, else the strongest of those in the bag (F2).</summary>
        internal static ItemDrop.ItemData PickWeapon(Player player)
        {
            var items = new List<ItemDrop.ItemData>();
            var candidates = new List<ValkyrieRules.Candidate>();
            foreach (var item in player.GetInventory().GetAllItems())
            {
                var kind = KindOf(item);
                if (kind == ValkyrieRules.WeaponKind.Other)
                {
                    continue;
                }
                items.Add(item);
                candidates.Add(new ValkyrieRules.Candidate(kind, item.m_equipped && player.IsItemEquiped(item), item.GetDamage().GetTotalDamage()));
            }
            int index = ValkyrieRules.PickWeapon(candidates.ToArray());
            return index < 0 ? null : items[index];
        }

        /// <summary>
        ///     Copies of the arrows or bolts her owner would shoot (F3): the ones they have ready, else the first that fits in
        ///     their bag, else wood arrows or bone bolts. Never theirs.
        /// </summary>
        private static ItemDrop.ItemData PickAmmo(Player player, ItemDrop.ItemData weapon)
        {
            string ammoType = weapon.m_shared.m_ammoType;
            if (string.IsNullOrEmpty(ammoType))
            {
                return null;
            }
            var ready = player.GetAmmoItem();
            ItemDrop.ItemData found = ready != null && ready.m_shared.m_ammoType == ammoType ? ready : player.GetInventory().GetAmmoItem(ammoType);
            if (found == null)
            {
                var fallback = ObjectDB.instance.GetItemPrefab(KindOf(weapon) == ValkyrieRules.WeaponKind.Crossbow ? "BoltBone" : "ArrowWood");
                found = fallback ? fallback.GetComponent<ItemDrop>()?.m_itemData : null;
            }
            if (found == null)
            {
                return null;
            }
            var copy = found.Clone();
            copy.m_equipped = false;
            copy.m_stack = AmmoStack;
            return copy;
        }

        private static void Spawn(Player owner, Vector3 at, float health, ValkyrieLook.FlashKind flash)
        {
            if (ZoneSystem.instance && ZoneSystem.instance.FindFloor(at + Vector3.up * 2f, out float floor) && Mathf.Abs(floor - at.y) < 4f)
            {
                at.y = floor;
            }
            var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(owner.transform.position - at, Vector3.up).sqrMagnitude > 0.01f
                ? Vector3.ProjectOnPlane(owner.transform.forward, Vector3.up)
                : Vector3.forward);
            var go = Object.Instantiate(ValkyriePrefab.Prefab, at, rotation);
            var me = go.GetComponent<ValkyrieCharacter>();
            var zdo = me.m_nview.GetZDO();
            zdo.Set(ValkyrieCharacter.OwnerKey, owner.GetPlayerID());
            zdo.Set(ValkyrieCharacter.OwnerNameKey, owner.GetPlayerName());
            zdo.Set(ValkyrieCharacter.ArmourKey, owner.GetBodyArmor());
            zdo.Set(ValkyrieCharacter.MaxHealthKey, s_maxHealth);

            var vis = go.GetComponent<VisEquipment>();
            if (vis)
            {
                vis.SetModel(FemaleModel);
                vis.SetHairItem(Hair.GetStableHashCode());
                vis.SetBeardItem(0);
                vis.SetSkinColor(SkinColour);
                vis.SetHairColor(HairColour);
            }
            me.SetMaxHealth(s_maxHealth);
            me.SetHealth(Mathf.Clamp(health, 1f, s_maxHealth));

            var inventory = me.GetInventory();
            var weapon = s_weapon.Clone();
            if (inventory.AddItem(weapon))
            {
                me.EquipItem(weapon, false);
            }
            if (s_ammo != null)
            {
                var ammo = s_ammo.Clone();
                if (inventory.AddItem(ammo))
                {
                    me.EquipItem(ammo, false);
                }
            }
            me.Loaded = KindOf(weapon) != ValkyrieRules.WeaponKind.Crossbow;
            go.GetComponent<ValkyrieAI>()?.SetFollowTarget(owner.gameObject);
            s_current = me;
            ValkyrieLook.SendFlash(at, flash);
        }

        /// <summary>Keeps her arrows or bolts topped up before a shot (F3: she never uses up yours, and never runs out).</summary>
        public static void TopUpAmmo(ValkyrieCharacter me)
        {
            var ammo = me.GetAmmoItem();
            if (ammo != null && ammo.m_stack < AmmoStack)
            {
                ammo.m_stack = AmmoStack;
            }
        }

        /// <summary>Sends her away (a new cast, her owner's death): no flash for a replacement, a gold one otherwise.</summary>
        public static void Dismiss(bool flash)
        {
            var me = s_current;
            s_current = null;
            s_active = false;
            if (me && me.m_nview && me.m_nview.IsValid() && me.m_nview.IsOwner())
            {
                if (flash)
                {
                    ValkyrieLook.SendFlash(me.transform.position, ValkyrieLook.FlashKind.Death);
                }
                ZNetScene.instance.Destroy(me.gameObject);
            }
        }

        /// <summary>She fell (decision 4): nothing brings her back but a new cast.</summary>
        public static void OnDied()
        {
            s_current = null;
            s_active = false;
        }

        /// <summary>Each frame on her owner's game: her health, her owner's death, coming back to their side.</summary>
        public static void Tick()
        {
            if (!s_active)
            {
                return;
            }
            var owner = Player.m_localPlayer;
            if (!owner || owner.GetPlayerID() != s_ownerId)
            {
                // Logged out or another character: she went with them (her object isn't saved).
                s_current = null;
                s_active = false;
                return;
            }
            if (owner.IsDead())
            {
                Dismiss(true);
                return;
            }
            var me = s_current;
            if (me && me.m_nview && me.m_nview.IsValid())
            {
                if (me.IsDead())
                {
                    return;
                }
                s_health = me.GetHealth();
                float far = Vector3.Distance(me.transform.position, owner.transform.position);
                // Outside her leash she runs back (ValkyrieAI); stuck there (a boat, a cliff) or far off, she reappears.
                s_outsideLeash = far > LeashMetres ? s_outsideLeash + Time.deltaTime : 0f;
                if (ValkyrieRules.ShouldReappear(far, TeleportMetres, s_outsideLeash, StuckSeconds) && !owner.IsTeleporting())
                {
                    ValkyrieLook.SendFlash(me.transform.position, ValkyrieLook.FlashKind.Leave);
                    s_current = null;
                    s_outsideLeash = 0f;
                    ZNetScene.instance.Destroy(me.gameObject);
                    Return(owner);
                }
                return;
            }
            // The game unloaded her (a portal took her owner away): back at their side once they have arrived.
            if (!owner.IsTeleporting() && ZNetScene.instance && ZNetScene.instance.IsAreaReady(owner.transform.position))
            {
                Return(owner);
            }
        }

        private static void Return(Player owner)
        {
            var side = owner.transform.position - owner.transform.right * 1.5f - owner.transform.forward * 0.5f;
            Spawn(owner, side, s_health, ValkyrieLook.FlashKind.Arrive);
        }

        // ------------------------------------------------------------ the taunt

        /// <summary>
        ///     Her taunt (decision 5, F1): every game shows the red burst (her taunt count goes up on her network object), and
        ///     each creature in reach is told, on the game that runs it, to attack only her for <see cref="TauntSeconds" />.
        /// </summary>
        public static void Taunt(ValkyrieCharacter me)
        {
            var zdo = me.m_nview.GetZDO();
            zdo.Set(ValkyrieCharacter.TauntRadiusKey, TauntRadius);
            zdo.Set(ValkyrieCharacter.TauntKey, zdo.GetInt(ValkyrieCharacter.TauntKey) + 1);
            var owner = Player.m_localPlayer;
            int count = 0;
            foreach (var c in Character.GetAllCharacters())
            {
                if (!ValkyrieAI.IsFoe(c, me, owner, float.MaxValue) || Vector3.Distance(c.transform.position, me.transform.position) > TauntRadius ||
                    !c.m_nview || !c.m_nview.IsValid() || !(c.GetBaseAI() is MonsterAI))
                {
                    continue;
                }
                ZRoutedRpc.instance.InvokeRoutedRPC(c.m_nview.GetZDO().GetOwner(), TauntRpc, c.GetZDOID(), me.GetZDOID(), TauntSeconds);
                count++;
            }
            Jotunn.Logger.LogInfo($"Orlog: Valkyrie's taunt: {count} creature(s) within {TauntRadius:0.#} m for {TauntSeconds:0.#} s.");
        }

        private sealed class Taunted
        {
            public ZDOID Valkyrie;
            public float Until;
        }

        private static readonly ConditionalWeakTable<Character, Taunted> s_taunted = new ConditionalWeakTable<Character, Taunted>();

        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                Safe.Run("register the Valkyrie's taunt", () => ZRoutedRpc.instance.Register<ZDOID, ZDOID, float>(TauntRpc, RPC_Taunt));
            }
        }

        private static void RPC_Taunt(long sender, ZDOID creature, ZDOID valkyrie, float seconds)
        {
            Safe.Run("taunt a creature", () =>
            {
                var go = ZNetScene.instance ? ZNetScene.instance.FindInstance(creature) : null;
                var c = go ? go.GetComponent<Character>() : null;
                if (!c || !c.m_nview.IsOwner())
                {
                    return;
                }
                s_taunted.Remove(c);
                s_taunted.Add(c, new Taunted { Valkyrie = valkyrie, Until = Time.time + seconds });
                var ai = c.GetBaseAI() as MonsterAI;
                var her = ZNetScene.instance.FindInstance(valkyrie);
                var target = her ? her.GetComponent<Character>() : null;
                if (ai && target)
                {
                    ai.SetTarget(target);
                    ai.SetAlerted(true);
                }
            });
        }

        /// <summary>A taunted creature keeps her as its target until the taunt runs out (the game re-picks every 2 s).</summary>
        [HarmonyPatch(typeof(MonsterAI), nameof(MonsterAI.UpdateTarget))]
        private static class KeepTaunt
        {
            private static void Postfix(MonsterAI __instance, ref bool canHearTarget)
            {
                var c = __instance.m_character;
                if (!c || !s_taunted.TryGetValue(c, out var taunt))
                {
                    return;
                }
                if (Time.time > taunt.Until)
                {
                    s_taunted.Remove(c);
                    return;
                }
                var go = ZNetScene.instance ? ZNetScene.instance.FindInstance(taunt.Valkyrie) : null;
                var her = go ? go.GetComponent<Character>() : null;
                if (!her || her.IsDead() || !BaseAI.IsEnemy(c, her))
                {
                    s_taunted.Remove(c);
                    return;
                }
                __instance.m_targetCreature = her;
                __instance.m_targetStatic = null;
                canHearTarget = true;
            }
        }

        // ------------------------------------------------------------ her hits and hits on her

        /// <summary>
        ///     On the game where a hit lands: players never hurt her and she never hurts players, tames or another Valkyrie
        ///     (decisions 6 and 12); her hit loses the game's extra scaling for creature hits (its "enemy damage" setting
        ///     and the boost near several players), so it stays her owner's hit times her share.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class Hits
        {
            [HarmonyPriority(Priority.First)]
            private static bool Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !__instance)
                {
                    return true;
                }
                bool keep = true;
                Safe.Run("check a Valkyrie hit", () =>
                {
                    var attacker = hit.GetAttacker();
                    if (__instance is ValkyrieCharacter && attacker && attacker.IsPlayer())
                    {
                        keep = false;
                        return;
                    }
                    if (!(attacker is ValkyrieCharacter))
                    {
                        return;
                    }
                    if (__instance.IsPlayer() || __instance.IsTamed() || __instance is ValkyrieCharacter)
                    {
                        keep = false;
                        return;
                    }
                    // Her kills count as her owner's (decision 9): the game credits the players who hit a creature.
                    string owner = attacker.m_nview && attacker.m_nview.IsValid() ? attacker.m_nview.GetZDO().GetString(ValkyrieCharacter.OwnerNameKey) : "";
                    var zdo = __instance.m_nview ? __instance.m_nview.GetZDO() : null;
                    if (owner.Length > 0 && zdo != null && __instance.m_nview.IsOwner())
                    {
                        string key = ZDOVars.s_attackers + owner;
                        if (!zdo.GetBool(key))
                        {
                            zdo.Set(key, true);
                            zdo.Set(ZDOVars.s_attackers, zdo.GetInt(ZDOVars.s_attackers) + 1);
                        }
                    }
                    if (Game.instance)
                    {
                        hit.ApplyModifier(ValkyrieRules.UndoCreatureScaling(
                            Game.instance.GetDifficultyDamageScalePlayer(__instance.transform.position), Game.m_enemyDamageRate));
                    }
                });
                return keep;
            }
        }

        private static HitData s_armourHit;
        private static float s_armour;

        /// <summary>
        ///     Her armour is her owner's (decision 4), but the game lets armour soften only a player's hits. Where a hit on
        ///     her lands, armour comes in right after her resistances, as it does for a player.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class Armour
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (__instance is ValkyrieCharacter valkyrie && hit != null)
                {
                    s_armourHit = hit;
                    s_armour = valkyrie.GetBodyArmor();
                }
            }

            private static void Finalizer()
            {
                s_armourHit = null;
            }
        }

        [HarmonyPatch(typeof(HitData), nameof(HitData.ApplyResistance))]
        private static class ArmourAfterResistance
        {
            private static void Postfix(HitData __instance)
            {
                if (s_armourHit == null || __instance != s_armourHit)
                {
                    return;
                }
                s_armourHit = null;
                if (s_armour > 0f)
                {
                    __instance.ApplyArmor(s_armour);
                }
            }
        }

        /// <summary>Never buildings (decision 6).</summary>
        [HarmonyPatch(typeof(WearNTear), nameof(WearNTear.RPC_Damage))]
        private static class NoBuildings
        {
            private static bool Prefix(HitData hit)
            {
                bool keep = true;
                Safe.Run("check a Valkyrie hit on a building", () => keep = !(hit?.GetAttacker() is ValkyrieCharacter));
                return keep;
            }
        }

        /// <summary>
        ///     Hits on her: the game shrinks damage to creatures near several players (and by its "player damage" setting);
        ///     she is on the players' side, so that is taken back.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.ApplyDamage))]
        private static class HitsOnHer
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (!(__instance is ValkyrieCharacter) || hit == null || !Game.instance)
                {
                    return;
                }
                Safe.Run("scale a hit on a Valkyrie", () => hit.ApplyModifier(ValkyrieRules.UndoCreatureScaling(
                    Game.instance.GetDifficultyDamageScaleEnemy(__instance.transform.position), Game.m_playerDamageRate)));
            }
        }

        /// <summary>Her max health stays hers when the game sets a creature's health up (it would use the prefab's).</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.SetupMaxHealth))]
        private static class KeepHealth
        {
            private static bool Prefix(Character __instance)
            {
                if (!(__instance is ValkyrieCharacter) || !__instance.m_nview || !__instance.m_nview.IsValid())
                {
                    return true;
                }
                float max = __instance.m_nview.GetZDO().GetFloat(ValkyrieCharacter.MaxHealthKey);
                if (max > 0f)
                {
                    __instance.SetMaxHealth(max);
                }
                return false;
            }
        }
    }
}
