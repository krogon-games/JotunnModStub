using System.Collections.Generic;
using HarmonyLib;
using Jotunn.Entities;
using Jotunn.Managers;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The ghost javelin (roadmap C6, #41; Krogon 2026-11-13 and 2026-11-28, <c>docs/handoffs/claude-optimistic-ramanujan-acdyf8.md</c>):
    ///     Gungnir's Throw, Lightning Bolt and Plague Javelin fire from the skill button as the spear's own throw (the
    ///     game's secondary attack, <see cref="SkillButton" />), but the projectile is a gold ghost copy of the spear and the
    ///     spear stays in hand.
    ///     <list type="bullet">
    ///         <item>
    ///             For every spear whose throw has a projectile, three copies of that projectile are registered (ghost, bolt,
    ///             plague): they glow gold and see-through (<see cref="GhostSpearLook" />), never turn back into the spear,
    ///             stick where they land and fade over a second (decision 8), and the harpoon's rope is gone (decision 4).
    ///             They are networked prefabs, so every player sees the ghost.
    ///         </item>
    ///         <item>The attack the skill button starts is changed (it is the game's own copy for this throw only): the ghost
    ///         projectile, no spear used up, and for Lightning Bolt twice the speed (decision 11).</item>
    ///         <item>Damage: Gungnir's Throw is the throw's own (2026-11-13); Lightning Bolt 75% → 200% of it, all lightning
    ///         (decision 10); Plague Javelin 100% of it, then a spreading poison cloud (decisions 13-14, <see cref="GroundArea" />).</item>
    ///         <item>Stamina and the Spears skill: the game's throw's own (decisions 7 and 9); eitr: the skill's (SkillButton).</item>
    ///     </list>
    ///     Like the bow skills, the hit and the cloud are handled on the thrower's game, which runs the projectile.
    /// </summary>
    internal static class Javelins
    {
        /// <summary>The ghost projectile kinds; the index into each spear's copies.</summary>
        internal enum Variant
        {
            Ghost = 0,
            Bolt = 1,
            Plague = 2,
            /// <summary>Rán's Hook (Krogon, 2026-11-28, decision 25): sea-green.</summary>
            Hook = 3,
            /// <summary>Lightning Fury (Krogon, 2026-11-29, decisions 15-18): a straight blue-white bolt.</summary>
            Fury = 4
        }

        private static readonly string[] Prefixes = { "Orlog_GhostSpear_", "Orlog_BoltSpear_", "Orlog_PlagueSpear_", "Orlog_HookSpear_", "Orlog_FurySpear_" };

        /// <summary>
        ///     A stuck Lightning Bolt ghost stays this long: the sky strike's half second (decision 7), then the fade. The
        ///     others stay <see cref="ActiveSkillRules.GhostFadeSeconds" />.
        /// </summary>
        private const float BoltStaySeconds = ActiveSkillRules.SkyStrikeDelay + ActiveSkillRules.GhostFadeSeconds + 0.3f;
        /// <summary>The ghost copies of each spear projectile, by the game projectile's name.</summary>
        private static readonly Dictionary<string, GameObject[]> Ghosts = new Dictionary<string, GameObject[]>();
        private static readonly HashSet<string> s_loggedMissing = new HashSet<string>();

        public static Variant VariantOf(string skillId)
        {
            return skillId == ActiveSkillRules.LightningBoltId ? Variant.Bolt : skillId == ActiveSkillRules.PlagueJavelinId ? Variant.Plague :
                skillId == ActiveSkillRules.RansHookId ? Variant.Hook : skillId == ActiveSkillRules.LightningFuryId ? Variant.Fury : Variant.Ghost;
        }

        // ------------------------------------------------------------ the ghost projectiles

        /// <summary>
        ///     Registers the ghost copies of every spear's throw projectile. Read from the game's loaded prefabs, not from
        ///     <c>ObjectDB</c>: when the game's prefabs first become available <c>ObjectDB</c> holds no items yet, so the
        ///     first build found no spears and every throw flew as the game's own spear (Krogon's play-test, 2026-11-28).
        ///     Called again when the game's prefabs are registered; a spear done once isn't done again.
        /// </summary>
        public static void Build()
        {
            int added = 0;
            foreach (var obj in PrefabManager.Cache.GetPrefabs(typeof(ItemDrop)).Values)
            {
                var drop = obj as ItemDrop;
                var shared = drop ? drop.m_itemData?.m_shared : null;
                if (shared == null || shared.m_skillType != Skills.SkillType.Spears)
                {
                    continue;
                }
                // Jab's hits play without the camera shake (Krogon, 2026-12-04): make those copies now, while loading,
                // not in the middle of a hit.
                WithoutShake(shared.m_hitEffect);
                WithoutShake(shared.m_attack?.m_hitEffect);
                // The throw is the secondary attack, or for the Abyssal Harpoon the main one (it has no other throw).
                foreach (var attack in new[] { shared.m_secondaryAttack, shared.m_attack })
                {
                    if (attack != null && Ensure(attack.m_attackProjectile))
                    {
                        added++;
                    }
                }
            }
            LightningFury.Build();
            Jotunn.Logger.LogInfo($"Orlog: made the ghost javelins for {added} more spear throw{(added == 1 ? "" : "s")} ({Ghosts.Count} in all).");
        }

        /// <summary>Makes the ghost copies of one throw projectile if it has none yet; true when it made them.</summary>
        private static bool Ensure(GameObject source)
        {
            if (!source || Ghosts.ContainsKey(source.name) || !source.GetComponent<Projectile>())
            {
                return false;
            }
            var copies = new GameObject[Prefixes.Length];
            for (int i = 0; i < Prefixes.Length; i++)
            {
                copies[i] = MakeGhost(source, (Variant)i);
            }
            Ghosts[source.name] = copies;
            return true;
        }

        private static GameObject MakeGhost(GameObject source, Variant variant)
        {
            var prefab = PrefabManager.Instance.CreateClonedPrefab(Prefixes[(int)variant] + source.name, source);
            var projectile = prefab.GetComponent<Projectile>();
            // Never the spear again (no pick-up), nothing else spawned where it lands.
            projectile.m_respawnItemOnHit = false;
            projectile.m_spawnItem = null;
            projectile.m_spawnOnHit = null;
            projectile.m_randomSpawnOnHit?.Clear();
            // Sticks where it lands, in the ground or the enemy, then fades (decision 8). The game hides a thrown spear's
            // model on impact (it is replaced by the spear to pick up); the ghost keeps its model to fade it.
            projectile.m_stayAfterHitStatic = true;
            projectile.m_stayAfterHitDynamic = true;
            projectile.m_stayTTL = ActiveSkillRules.GhostFadeSeconds;
            projectile.m_hideOnHit = null;
            // The harpoon's rope back to the thrower (decision 4: no pull).
            foreach (var rope in prefab.GetComponentsInChildren<LineConnect>(true))
            {
                Object.DestroyImmediate(rope);
            }
            if (variant == Variant.Bolt)
            {
                // Bursts with the game's lightning on impact (decision 12): the lightning staff's hit, as Forked Lightning's.
                // Without the impact's camera shake: the sky strike shakes, not the hit before it (Krogon's play-test,
                // 2026-12-03, sky-6: "it triggers when the javelin gets thrown, not when the bolt hits").
                AddHitEffects(projectile, "StaffLightning", true);
                // It waits there for the sky strike (Krogon, 2026-11-29, decision 7), then fades.
                projectile.m_stayTTL = BoltStaySeconds;
            }
            else if (variant == Variant.Fury)
            {
                // Straight, with no drop (decision 15); long enough to fly its 50 m (FuryFlight ends it there).
                projectile.m_gravity = 0f;
                projectile.m_ttl = Mathf.Max(projectile.m_ttl, 10f);
                AddHitEffects(projectile, "StaffLightning", true);
            }
            prefab.AddComponent<GhostSpearLook>().Kind = (int)variant;
            PrefabManager.Instance.AddPrefab(new CustomPrefab(prefab, true));
            if (ZNetScene.instance)
            {
                PrefabManager.Instance.RegisterToZNetScene(prefab);
            }
            return prefab;
        }

        private static void AddHitEffects(Projectile projectile, string item, bool withoutShake = false)
        {
            var prefab = PrefabManager.Cache.GetPrefab<GameObject>(item) ?? (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(item) : null);
            var other = prefab ? prefab.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_attack.m_attackProjectile : null;
            var effects = other ? other.GetComponent<Projectile>()?.m_hitEffects : null;
            if (effects == null || !effects.HasEffects())
            {
                Jotunn.Logger.LogInfo($"Orlog: no {item} hit effect found for {projectile.name}; it bursts with the spear's own.");
                return;
            }
            var list = new List<EffectList.EffectData>(projectile.m_hitEffects?.m_effectPrefabs ?? new EffectList.EffectData[0]);
            foreach (var e in effects.m_effectPrefabs)
            {
                list.Add(withoutShake ? WithoutShake(e) : e);
            }
            projectile.m_hitEffects = new EffectList { m_effectPrefabs = list.ToArray() };
        }

        private static readonly Dictionary<string, GameObject> s_calm = new Dictionary<string, GameObject>();

        /// <summary>
        ///     An effect without its camera shake (the game's <c>CamShaker</c>): a copy of its prefab with the shaker taken off,
        ///     made once per prefab. Effects with no shaker are used as they are.
        /// </summary>
        internal static EffectList.EffectData WithoutShake(EffectList.EffectData data)
        {
            var prefab = data?.m_prefab;
            if (!prefab || !prefab.GetComponentInChildren<CamShaker>(true))
            {
                return data;
            }
            if (!s_calm.TryGetValue(prefab.name, out var calm) || !calm)
            {
                calm = PrefabManager.Instance.CreateClonedPrefab("Orlog_Calm_" + prefab.name, prefab);
                // Switched off rather than removed: removing a component isn't allowed while the game is inside a hit's
                // animation event, and a copy can be first needed there (Krogon's log, 2026-12-04: "Destroying components
                // immediately is not permitted during … animation event callbacks", and Jab kept shaking). A switched-off
                // shaker never starts, so it never shakes; its strength is 0 as well.
                foreach (var shaker in calm.GetComponentsInChildren<CamShaker>(true))
                {
                    shaker.m_strength = 0f;
                    shaker.enabled = false;
                }
                if (calm.GetComponent<ZNetView>())
                {
                    PrefabManager.Instance.AddPrefab(new CustomPrefab(calm, true));
                    if (ZNetScene.instance)
                    {
                        PrefabManager.Instance.RegisterToZNetScene(calm);
                    }
                }
                s_calm[prefab.name] = calm;
                Jotunn.Logger.LogInfo($"Orlog: {prefab.name}: a copy without its camera shake made.");
            }
            return new EffectList.EffectData
            {
                m_prefab = calm,
                m_enabled = data.m_enabled,
                m_variant = data.m_variant,
                m_attach = data.m_attach,
                m_follow = data.m_follow,
                m_inheritParentRotation = data.m_inheritParentRotation,
                m_inheritParentScale = data.m_inheritParentScale,
                m_multiplyParentVisualScale = data.m_multiplyParentVisualScale,
                m_randomRotation = data.m_randomRotation,
                m_scale = data.m_scale,
                m_childTransform = data.m_childTransform
            };
        }

        private static readonly Dictionary<EffectList, EffectList> s_calmLists = new Dictionary<EffectList, EffectList>();

        /// <summary>An effect list with every effect's camera shake taken off (made once per list; the list itself if none shakes).</summary>
        internal static EffectList WithoutShake(EffectList list)
        {
            if (list?.m_effectPrefabs == null)
            {
                return list;
            }
            if (s_calmLists.TryGetValue(list, out var calm))
            {
                return calm;
            }
            bool any = false;
            var effects = new EffectList.EffectData[list.m_effectPrefabs.Length];
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i] = WithoutShake(list.m_effectPrefabs[i]);
                any |= effects[i] != list.m_effectPrefabs[i];
            }
            calm = any ? new EffectList { m_effectPrefabs = effects } : list;
            s_calmLists[list] = calm;
            return calm;
        }

        /// <summary>The ghost copy of a spear's throw projectile for a skill (made now if it is missing), or null.</summary>
        private static GameObject GhostFor(GameObject projectile, Variant variant)
        {
            if (!projectile)
            {
                return null;
            }
            if (!Ghosts.ContainsKey(projectile.name))
            {
                Safe.Run("make a ghost javelin when first thrown", () => Ensure(projectile));
            }
            if (Ghosts.TryGetValue(projectile.name, out var copies) && copies[(int)variant])
            {
                return copies[(int)variant];
            }
            if (s_loggedMissing.Add(projectile.name))
            {
                Jotunn.Logger.LogWarning($"Orlog: no ghost javelin for {projectile.name}; this throw flies as the game's own projectile (no spear is dropped).");
            }
            return null;
        }

        /// <summary>
        ///     Which of a spear's attacks is its throw: the secondary attack when it fires a projectile (every spear but
        ///     one), else the main attack when that does (the Abyssal Harpoon: its left click is the throw; Krogon's
        ///     play-test, 2026-11-28). Null when the weapon has no throw.
        /// </summary>
        public static bool? ThrowIsSecondary(ItemDrop.ItemData weapon)
        {
            var shared = weapon?.m_shared;
            if (shared?.m_secondaryAttack != null && shared.m_secondaryAttack.m_attackProjectile)
            {
                return true;
            }
            if (shared?.m_attack != null && shared.m_attack.m_attackProjectile)
            {
                return false;
            }
            return null;
        }

        // ------------------------------------------------------------ the throw

        /// <summary>
        ///     A skill throw has started (<see cref="SkillButton" />): the attack is the game's own copy of the spear's
        ///     throw for this throw only. It becomes the ghost: its projectile, no spear used up, Lightning Bolt faster.
        /// </summary>
        public static void Prepare(Attack attack, string skillId, int level)
        {
            if (attack == null)
            {
                return;
            }
            // First, so the spear can never leave the hand, whatever happens below.
            attack.m_consumeItem = false;
            var variant = VariantOf(skillId);
            var ghost = GhostFor(attack.m_attackProjectile, variant);
            if (ghost)
            {
                attack.m_attackProjectile = ghost;
            }
            if (variant == Variant.Fury)
            {
                // Straight where the camera points (decision 15): no upward launch angle.
                attack.m_launchAngle = 0f;
            }
            if (variant == Variant.Bolt || variant == Variant.Fury)
            {
                var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
                float speed = (v?.Get(skillId, "speed_pct", level) ?? 100f) / 100f;
                if (speed > 0f)
                {
                    attack.m_projectileVel *= speed;
                    attack.m_projectileVelMin *= speed;
                }
            }
        }

        /// <summary>The ghost projectile's damage for its skill, after the game set it up from the throw.</summary>
        [HarmonyPatch(typeof(Projectile), nameof(Projectile.Setup))]
        private static class GhostDamage
        {
            private static void Postfix(Projectile __instance, Character owner, HitData hitData)
            {
                var tag = __instance ? __instance.GetComponent<BowSkills.ShotTag>() : null;
                bool ghost = __instance && __instance.GetComponent<GhostSpearLook>();
                if (!ghost && (tag == null || !ActiveSkillRules.Throws(tag.SkillId)))
                {
                    return;
                }
                // Whatever else happens, a skill throw never drops a spear.
                __instance.m_spawnItem = null;
                __instance.m_respawnItemOnHit = false;
                if (tag == null || owner != Player.m_localPlayer)
                {
                    return;
                }
                Safe.Run("set a ghost javelin's damage", () => Apply(__instance, tag, hitData));
            }

            private static void Apply(Projectile projectile, BowSkills.ShotTag tag, HitData hitData)
            {
                // The Abyssal Harpoon's pull stays on the game's own throw (decision 4).
                if (projectile.m_statusEffectHash != 0)
                {
                    var effect = ObjectDB.instance ? ObjectDB.instance.GetStatusEffect(projectile.m_statusEffectHash) : null;
                    if (effect && effect.name.IndexOf("Harpoon", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        projectile.m_statusEffectHash = 0;
                        projectile.m_statusEffect = "";
                    }
                }
                var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
                if (v == null)
                {
                    return;
                }
                var damage = projectile.m_damage;
                switch (tag.SkillId)
                {
                    case ActiveSkillRules.LightningBoltId:
                    {
                        // All of it lightning: the share of the throw's damage (decision 10); tool damage kept as it was.
                        float pct = v.Get(tag.SkillId, "weapon_damage_pct", tag.Level);
                        var lightning = new HitData.DamageTypes
                        {
                            m_lightning = ActiveSkillRules.ShareOfShot(tag.ShotDamage, pct),
                            m_chop = damage.m_chop,
                            m_pickaxe = damage.m_pickaxe
                        };
                        Set(projectile, hitData, lightning);
                        Jotunn.Logger.LogInfo($"Orlog: Lightning Bolt thrown (rank {tag.Level}): {pct:0}% of the throw's damage {tag.ShotDamage:0.#} = {lightning.m_lightning:0.#} lightning.");
                        break;
                    }
                    case ActiveSkillRules.PlagueJavelinId:
                    {
                        float pct = v.Get(tag.SkillId, "weapon_damage_pct", tag.Level);
                        damage.Modify(pct / 100f);
                        Set(projectile, hitData, damage);
                        Jotunn.Logger.LogInfo($"Orlog: Plague Javelin thrown (rank {tag.Level}): the throw's damage {tag.ShotDamage:0.#}, {pct:0}% on the hit.");
                        break;
                    }
                    case ActiveSkillRules.RansHookId:
                    {
                        // Decision 19: 75% -> 200% of the throw. No push away: the hook pulls (RansHook).
                        float pct = v.Get(tag.SkillId, "weapon_damage_pct", tag.Level);
                        damage.Modify(pct / 100f);
                        Set(projectile, hitData, damage);
                        projectile.m_attackForce = 0f;
                        if (hitData != null)
                        {
                            hitData.m_pushForce = 0f;
                        }
                        RansHook.Thrown(projectile, tag);
                        Jotunn.Logger.LogInfo($"Orlog: Rán's Hook thrown (rank {tag.Level}): the throw's damage {tag.ShotDamage:0.#}, {pct:0}% on the hit.");
                        break;
                    }
                    case ActiveSkillRules.LightningFuryId:
                    {
                        // Krogon's design: 100% of the throw on the creature it hits, the spear's own damage types.
                        float pct = v.Get(tag.SkillId, "weapon_damage_pct", tag.Level);
                        damage.Modify(pct / 100f);
                        Set(projectile, hitData, damage);
                        LightningFury.Thrown(projectile, tag, v.Get(tag.SkillId, "range_m", tag.Level));
                        Jotunn.Logger.LogInfo($"Orlog: Lightning Fury thrown (rank {tag.Level}): the throw's damage {tag.ShotDamage:0.#}, {pct:0}% on the hit, " +
                                              $"{projectile.m_vel.magnitude:0} m/s, straight.");
                        break;
                    }
                    default:
                        Jotunn.Logger.LogInfo($"Orlog: Gungnir's Throw: the throw's own damage {tag.ShotDamage:0.#}.");
                        break;
                }
            }

            private static void Set(Projectile projectile, HitData hitData, HitData.DamageTypes damage)
            {
                projectile.m_damage = damage;
                if (hitData != null)
                {
                    hitData.m_damage = damage;
                }
            }
        }

        /// <summary>
        ///     Plague Javelin's cloud where the ghost lands (decisions 13-14), Rán's Hook's pull, Lightning Bolt's sky strike
        ///     and Lightning Fury's bursts (Krogon, 2026-11-29), on the thrower's game.
        /// </summary>
        [HarmonyPatch(typeof(Projectile), nameof(Projectile.OnHit))]
        private static class GhostImpact
        {
            private static void Postfix(Projectile __instance, Collider collider, Vector3 hitPoint)
            {
                var tag = __instance ? __instance.GetComponent<BowSkills.ShotTag>() : null;
                if (tag == null || Pierce.Skipping)
                {
                    return;
                }
                if (tag.SkillId == ActiveSkillRules.LightningFuryId)
                {
                    // Every impact bursts, a creature or the ground (a pierced javelin flies on and bursts again).
                    Safe.Run("burst Lightning Fury", () =>
                    {
                        var hitObject = collider ? Projectile.FindHitObject(collider) : null;
                        LightningFury.Burst(__instance.m_owner, tag, hitPoint, hitObject ? hitObject.GetComponent<Character>() : null);
                    });
                    return;
                }
                if (!tag.Exploded && tag.SkillId == ActiveSkillRules.LightningBoltId)
                {
                    tag.Exploded = true;
                    Safe.Run("call Lightning Bolt's sky strike", () =>
                    {
                        var hitObject = collider ? Projectile.FindHitObject(collider) : null;
                        SkyStrike.Begin(__instance, tag, hitObject ? hitObject.GetComponent<Character>() : null);
                    });
                    return;
                }
                if (tag != null && !tag.Exploded && tag.SkillId == ActiveSkillRules.RansHookId)
                {
                    // Rán's Hook (decisions 17-24): the creature it struck is dragged in, or a boss pulls the thrower.
                    tag.Exploded = true;
                    Safe.Run("pull with Rán's Hook", () =>
                    {
                        var hitObject = collider ? Projectile.FindHitObject(collider) : null;
                        RansHook.Hit(__instance.m_owner, tag, hitObject ? hitObject.GetComponent<Character>() : null, hitPoint);
                    });
                    return;
                }
                if (tag == null || tag.Exploded || tag.SkillId != ActiveSkillRules.PlagueJavelinId)
                {
                    return;
                }
                tag.Exploded = true;
                Safe.Run("start Plague Javelin's cloud", () => StartCloud(__instance.m_owner, tag, hitPoint));
            }

            private static void StartCloud(Character owner, BowSkills.ShotTag tag, Vector3 point)
            {
                if (!owner || owner != Player.m_localPlayer)
                {
                    return;
                }
                var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
                if (v == null)
                {
                    return;
                }
                string id = tag.SkillId;
                float pct = v.Get(id, "cloud_damage_pct", tag.Level);
                GroundArea.Begin(owner, "Plague Javelin", tag.Level, point, v.Get(id, "radius_m", tag.Level), v.Get(id, "poison_duration_s", tag.Level),
                    ActiveSkillRules.ShareOfShot(tag.ShotDamage, pct, SkillBar.DamageMultiplier()), true, false, tag.ShotDamage, pct,
                    true, Skills.SkillType.Spears);
            }
        }
    }
}
