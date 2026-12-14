using System;
using System.Collections.Generic;
using Corruption.Rules;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     The elite modifiers that leave something on the ground or around the creature: Plagued's poison clouds, Molten's
    ///     burning ground and Shielding's ward (elite_modifiers.csv; decisions 6, 36, 37).
    ///     <para>
    ///         Plagued and Molten adapt Orlog's <c>GroundArea</c> (Plague Javelin's spreading cloud, Immolation Arrow's burning
    ///         ground) with two changes: they hurt <b>players</b> only (never creatures), and they are <b>shown on every game</b>.
    ///         The creature's owner sends one routed message to everybody (<see cref="RpcArea" />: where, how big, how long, the
    ///         damage a second, which kind); every game draws the area (a light, a ring, soft puffs, the vanilla arrow's hit
    ///         effect each second), and only the game that sent it (the creature's owner) hurts players, sending each hit
    ///         with <c>Character.Damage</c>, which the game routes to the player's own game. The damage is typed as the
    ///         game's own burning and poison (<c>HitData.HitType</c>), so on-hit affixes skip it.
    ///     </para>
    ///     <para>
    ///         Shielding casts the Fuling Shaman's ward: the game's own <c>GoblinShaman_shield</c> status effect
    ///         (<c>SE_Shield</c>, 40 s) on the creature and the creatures near it on its side, with its absorb set to the
    ///         share of that creature's max health. A creature this game doesn't own is warded by a routed message to its
    ///         owner (<see cref="RpcWard" />).
    ///     </para>
    /// </summary>
    internal static class EliteAreas
    {
        private const string RpcArea = "Corruption_EliteArea";
        private const string RpcWard = "Corruption_EliteWard";
        private const string WardEffect = "GoblinShaman_shield";
        private const string WardAoePrefab = "GoblinShaman_protect_aoe";

        /// <summary>
        ///     Plagued works while the creature has a player target within this reach. Claude's choice: Vortex's 15 m
        ///     (<c>elite_modifiers.csv</c> vortex row), the only reach the table gives.
        /// </summary>
        private const float PlagueReach = 15f;

        private static readonly int WardHash = WardEffect.GetStableHashCode();
        private static float s_wardRadius = -1f;
        private static EffectList s_wardHitEffects;
        private static bool s_warnedNoWard;

        public static void Register()
        {
            if (ZRoutedRpc.instance == null)
            {
                return;
            }
            ZRoutedRpc.instance.Register<Vector3, float, float, float, int, ZDOID>(RpcArea, RPC_Area);
            ZRoutedRpc.instance.Register<ZDOID, float>(RpcWard, RPC_Ward);
        }

        // ------------------------------------------------------------ Plagued and Molten

        /// <summary>
        ///     Plagued (<c>poison_cloud</c>, value 25 = % of its strongest hit a second): while the creature has a player
        ///     target within 15 m, a cloud at the target's feet every <c>cooldown_s</c> (10 s). Radius and lifetime are
        ///     Plague Javelin's (<c>amazon_skill_values.csv</c> <c>radius_m</c> 4, <c>poison_duration_s</c> 3).
        /// </summary>
        public static void TickPlagued(Character creature, EliteTracker tracker, double percent, Character target, double now)
        {
            if (!(target is Player player) || !player || player.IsDead())
            {
                return;
            }
            if (Vector3.Distance(creature.transform.position, player.transform.position) > PlagueReach)
            {
                return;
            }
            if (!EliteModifierRules.CooldownReady(now, tracker.LastCloud, EliteModifiers.CooldownOf(EliteModifierRules.Plagued)))
            {
                return;
            }
            tracker.LastCloud = now;
            Send(creature, player.transform.position, (float)EliteModifierRules.CloudRadius, (float)EliteModifierRules.CloudSeconds,
                (float)EliteModifierRules.Share(EliteModifiers.StrongestHitOf(creature), percent), Kind.Poison);
        }

        /// <summary>
        ///     Molten (<c>burn_trail</c>, value 10 = % of its strongest hit a second): while the creature's target is a player
        ///     within 15 m (Plagued's reach), a burning patch where it stands, then another each time it has moved the patch
        ///     radius since the last one and at least a second has passed (so at most four alive). Radius and lifetime are
        ///     Immolation Arrow's (<c>radius_m</c> 3, <c>burn_duration_s</c> 4). Claude's choice: the reach and the
        ///     spacing, to keep the fire down.
        /// </summary>
        public static void TickMolten(Character creature, EliteTracker tracker, double percent, Character target, double now)
        {
            if (!(target is Player player) || !player || player.IsDead() ||
                Vector3.Distance(creature.transform.position, player.transform.position) > PlagueReach)
            {
                tracker.HasTrail = false;
                return;
            }
            Vector3 here = creature.transform.position;
            if (tracker.HasTrail)
            {
                Vector3 moved = here - tracker.LastTrail;
                moved.y = 0f;
                if (!EliteModifierRules.TrailPatchDue(moved.magnitude, EliteModifierRules.FireRadius, now - tracker.LastTrailTime))
                {
                    return;
                }
            }
            tracker.HasTrail = true;
            tracker.LastTrail = here;
            tracker.LastTrailTime = now;
            Send(creature, here, (float)EliteModifierRules.FireRadius, (float)EliteModifierRules.FireSeconds,
                (float)EliteModifierRules.Share(EliteModifiers.StrongestHitOf(creature), percent), Kind.Fire);
        }

        private enum Kind
        {
            Poison = 0,
            Fire = 1
        }

        /// <summary>Tells every game (this one included: a routed message to everybody is also handled here) to show an area.</summary>
        private static void Send(Character creature, Vector3 point, float radius, float seconds, float damagePerSecond, Kind kind)
        {
            if (ZRoutedRpc.instance == null || damagePerSecond <= 0f)
            {
                return;
            }
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, RpcArea, point, radius, seconds, damagePerSecond, (int)kind, creature.GetZDOID());
        }

        private static void RPC_Area(long sender, Vector3 point, float radius, float seconds, float damagePerSecond, int kind, ZDOID creature)
        {
            Safe.Run("show an elite's ground area", () =>
            {
                if (!EliteModifierRules.AreaMessageValid(radius, seconds, damagePerSecond))
                {
                    return;
                }
                bool maker = ZRoutedRpc.instance != null && sender == ZRoutedRpc.instance.m_id;
                var local = Player.m_localPlayer;
                // Too far to see it, and this game isn't the one hurting players.
                if (!maker && (!local || Vector3.Distance(local.transform.position, point) > 100f))
                {
                    return;
                }
                var go = new GameObject(kind == (int)Kind.Poison ? "Corruption_PoisonCloud" : "Corruption_BurningGround");
                go.transform.position = point;
                go.AddComponent<Area>().Begin(point, radius, seconds, damagePerSecond, kind == (int)Kind.Poison, maker, creature, local != null);
            });
        }

        /// <summary>
        ///     One area on one game. Hits once a second for its life, the first a second after it starts (as Orlog's cloud and
        ///     burning ground); the poison cloud spreads from nothing to its full radius over its life, the burning ground
        ///     doesn't.
        /// </summary>
        private sealed class Area : MonoBehaviour
        {
            private static readonly Color FireColour = new Color(1f, 0.5f, 0.1f);
            private static readonly Color PoisonColour = new Color(0.35f, 0.9f, 0.2f);
            private static Material s_material;
            private static Material s_soft;
            private static bool s_noMaterial;
            private static bool s_loggedLook;

            private Vector3 m_point;
            private float m_radius;
            private float m_seconds;
            private float m_damage;
            private bool m_poison;
            private bool m_maker;
            private ZDOID m_creature;
            private float m_start;
            private int m_hits;
            private int m_hitsDone;
            private Light m_light;
            private float m_lightIntensity;
            private LineRenderer m_ring;
            private float m_ringRadius = -1f;
            private ParticleSystem m_puffs;

            public void Begin(Vector3 point, float radius, float seconds, float damage, bool poison, bool maker, ZDOID creature, bool visible)
            {
                m_point = point;
                m_radius = radius;
                m_seconds = seconds;
                m_damage = damage;
                m_poison = poison;
                m_maker = maker;
                m_creature = creature;
                m_start = Time.time;
                m_hits = EliteModifierRules.AreaTicks(seconds);
                if (visible)
                {
                    Safe.Run("dress an elite's ground area", Dress);
                }
            }

            private Color AreaColour => m_poison ? PoisonColour : FireColour;

            private float CurrentRadius()
            {
                return m_poison ? (float)EliteModifierRules.SpreadRadius(m_radius, Time.time - m_start, m_seconds) : m_radius;
            }

            /// <summary>The look (adapted from Orlog's <c>GroundArea.Dress</c>): a light, a ring at the radius, soft puffs.</summary>
            private void Dress()
            {
                // Plagued's cloud keeps its light; Molten's trail patches get none (many patches, so no point lights).
                if (m_poison)
                {
                    var light = gameObject.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = AreaColour;
                    light.range = m_radius * 2f;
                    light.intensity = 1.2f;
                    m_light = light;
                    m_lightIntensity = light.intensity;
                }

                var material = LineMaterial();
                if (material)
                {
                    var line = gameObject.AddComponent<LineRenderer>();
                    line.sharedMaterial = material;
                    line.useWorldSpace = true;
                    line.loop = true;
                    float width = m_poison ? 0.05f : 0.1f;
                    var colour = m_poison ? new Color(AreaColour.r, AreaColour.g, AreaColour.b, 0.35f) : AreaColour;
                    line.startWidth = width;
                    line.endWidth = width;
                    line.startColor = colour;
                    line.endColor = colour;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    m_ring = line;
                    SetRing(CurrentRadius());
                }
                m_puffs = Puffs();
                Effect(m_poison ? "ArrowPoison" : "ArrowFire");
                if (!s_loggedLook)
                {
                    s_loggedLook = true;
                    Jotunn.Logger.LogInfo($"Elite modifiers: ground areas are drawn with {(material ? material.shader.name : "no material (light only)")}.");
                }
            }

            private static Material LineMaterial()
            {
                if (s_material || s_noMaterial)
                {
                    return s_material;
                }
                foreach (string name in new[] { "Sprites/Default", "UI/Default", "Legacy Shaders/Particles/Additive" })
                {
                    var shader = Shader.Find(name);
                    if (shader)
                    {
                        s_material = new Material(shader);
                        return s_material;
                    }
                }
                s_noMaterial = true;
                return null;
            }

            /// <summary>A soft white disc for the puffs (adapted from Orlog's <c>GhostSpearLook.SoftMaterial</c>).</summary>
            private static Material SoftMaterial()
            {
                if (s_soft)
                {
                    return s_soft;
                }
                var plain = LineMaterial();
                if (!plain)
                {
                    return null;
                }
                const int size = 64;
                var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Corruption_SoftDisc", wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * a * 255f));
                    }
                }
                texture.SetPixels32(pixels);
                texture.Apply();
                s_soft = new Material(plain) { name = "Corruption_Soft", mainTexture = texture };
                return s_soft;
            }

            /// <summary>The body: green puffs rolling low (the cloud, growing with it) or orange ones rising (the fire).</summary>
            private ParticleSystem Puffs()
            {
                var material = SoftMaterial();
                if (!material)
                {
                    return null;
                }
                var go = new GameObject(m_poison ? "Corruption_PoisonPuffs" : "Corruption_FirePuffs");
                go.transform.SetParent(transform, false);
                go.transform.position = m_point + Vector3.up * 0.4f;
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var puffs = go.AddComponent<ParticleSystem>();
                puffs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = puffs.main;
                main.loop = true;
                main.startLifetime = m_poison ? new ParticleSystem.MinMaxCurve(1.2f, 2f) : new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
                main.startSpeed = m_poison ? new ParticleSystem.MinMaxCurve(0.05f, 0.3f) : new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
                main.startSize = m_poison ? new ParticleSystem.MinMaxCurve(1.2f, 2.2f) : new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.startColor = m_poison
                    ? new Color(PoisonColour.r * 0.8f, PoisonColour.g * 0.8f, PoisonColour.b * 0.6f, 0.22f)
                    : new Color(FireColour.r, FireColour.g, FireColour.b, 0.3f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 300;
                // The fire's puffs rise: the system faces up (rotated 90 degrees, so its forward is the world's up).
                var emission = puffs.emission;
                emission.rateOverTime = m_poison ? 20f : 14f;
                var shape = puffs.shape;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = m_poison ? 0.3f : Mathf.Max(0.3f, m_radius * 0.8f);
                var fade = puffs.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                puffs.Play();
                return puffs;
            }

            private void GrowPuffs(float radius)
            {
                if (!m_puffs || !m_poison)
                {
                    return;
                }
                var shape = m_puffs.shape;
                shape.radius = Mathf.Max(0.3f, radius);
                var emission = m_puffs.emission;
                emission.rateOverTime = 20f + radius * radius * 6f;
            }

            private void SetRing(float radius)
            {
                if (!m_ring || Mathf.Abs(radius - m_ringRadius) < 0.02f)
                {
                    return;
                }
                m_ringRadius = radius;
                const int points = 32;
                m_ring.positionCount = points;
                for (int i = 0; i < points; i++)
                {
                    float angle = i * Mathf.PI * 2f / points;
                    m_ring.SetPosition(i, m_point + new Vector3(Mathf.Cos(angle) * radius, 0.1f, Mathf.Sin(angle) * radius));
                }
            }

            /// <summary>The small hit effect of a vanilla arrow at the area (as Orlog's areas and Rimeburst play theirs).</summary>
            private void Effect(string item)
            {
                var prefab = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab(item) : null;
                var projectile = prefab ? prefab.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_attack?.m_attackProjectile : null;
                var effects = projectile ? projectile.GetComponent<Projectile>()?.m_hitEffects : null;
                if (effects != null && effects.HasEffects())
                {
                    effects.Create(m_point, Quaternion.identity);
                }
            }

            private void Update()
            {
                try
                {
                    float elapsed = Time.time - m_start;
                    if (m_poison)
                    {
                        float now = CurrentRadius();
                        SetRing(now);
                        GrowPuffs(now);
                    }
                    while (m_hitsDone < m_hits && elapsed >= (m_hitsDone + 1) * (float)EliteModifierRules.AreaInterval)
                    {
                        m_hitsDone++;
                        if (m_maker)
                        {
                            Safe.Run("hurt players in an elite's ground area", Hit);
                        }
                        if (m_light)
                        {
                            Safe.Run("show an elite's ground area hit", () => Effect(m_poison ? "ArrowPoison" : "ArrowFire"));
                        }
                    }
                    if (m_light)
                    {
                        m_light.intensity = m_lightIntensity * Mathf.Clamp01(m_seconds - elapsed);
                    }
                    if (m_hitsDone >= m_hits && elapsed >= m_seconds)
                    {
                        End();
                    }
                }
                catch (Exception ex)
                {
                    Safe.Report("update an elite's ground area", ex);
                    End();
                }
            }

            /// <summary>Hurts every player standing in the area: players only, never creatures.</summary>
            private void Hit()
            {
                float radius = CurrentRadius();
                if (radius <= 0f)
                {
                    return;
                }
                var attacker = ZNetScene.instance ? ZNetScene.instance.FindInstance(m_creature) : null;
                var source = attacker ? attacker.GetComponent<Character>() : null;
                var players = Player.GetAllPlayers();
                for (int i = 0; i < players.Count; i++)
                {
                    var player = players[i];
                    if (!player || player.IsDead())
                    {
                        continue;
                    }
                    Vector3 nearest = player.m_collider ? player.m_collider.ClosestPoint(m_point) : player.transform.position;
                    if ((nearest - m_point).sqrMagnitude > radius * radius)
                    {
                        continue;
                    }
                    var hit = new HitData();
                    if (m_poison)
                    {
                        hit.m_damage.m_poison = m_damage;
                    }
                    else
                    {
                        hit.m_damage.m_fire = m_damage;
                    }
                    hit.m_point = player.GetCenterPoint();
                    hit.m_dir = Vector3.up;
                    hit.m_radius = radius;
                    hit.m_pushForce = 0f;
                    hit.m_staggerMultiplier = 0f;
                    // Standing in it can't be blocked or dodged, like the game's own burning and poison.
                    hit.m_blockable = false;
                    hit.m_dodgeable = false;
                    // Typed as the game's own burning and poison: Corruption's on-hit affixes and the map affixes' hit changes skip it.
                    hit.m_hitType = m_poison ? HitData.HitType.Poisoned : HitData.HitType.Burning;
                    // The creature gets the credit while it lives; a hit naming a creature the game can't find is dropped
                    // (Character.RPC_Damage: HaveAttacker and no attacker), so after its death the hit has none.
                    if (source && !source.IsDead())
                    {
                        hit.SetAttacker(source);
                    }
                    player.Damage(hit);
                }
            }

            private void End()
            {
                if (m_puffs)
                {
                    // The puffs already out drift and fade instead of vanishing with the area.
                    m_puffs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    m_puffs.transform.SetParent(null, true);
                    Destroy(m_puffs.gameObject, 2.2f);
                }
                Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------ Shielding

        /// <summary>
        ///     Shielding (<c>shield</c>, value 20 = % of max health): every <c>cooldown_s</c> (40 s) while the creature has a
        ///     target (Claude's choice: it casts to fight, not while idle), the game's own Fuling Shaman ward on the creature
        ///     and on every non-player, non-tamed creature on its side within the ward's radius. Each absorbs the value's share
        ///     of its own max health (decision 37); the world-level part of <c>SE_Shield.SetLevel</c> is not added.
        /// </summary>
        public static void TickShielding(Character creature, EliteTracker tracker, double percent, Character target, double now)
        {
            if (target == null || !EliteModifierRules.CooldownReady(now, tracker.LastWard, EliteModifiers.CooldownOf(EliteModifierRules.Shielding)))
            {
                return;
            }
            FindWard();
            if (ObjectDB.instance == null || ObjectDB.instance.GetStatusEffect(WardHash) == null)
            {
                if (!s_warnedNoWard)
                {
                    s_warnedNoWard = true;
                    Jotunn.Logger.LogWarning("Elite modifiers: the game has no " + WardEffect + " status effect, so Shielding does nothing.");
                }
                return;
            }
            tracker.LastWard = now;
            float radius = s_wardRadius;
            var all = Character.GetAllCharacters();
            int warded = 0;
            for (int i = 0; i < all.Count; i++)
            {
                var other = all[i];
                if (!other || other is Player || other.IsDead() || other.IsTamed())
                {
                    continue;
                }
                if (other != creature && (BaseAI.IsEnemy(creature, other) || Vector3.Distance(creature.transform.position, other.transform.position) > radius))
                {
                    continue;
                }
                float absorb = (float)EliteModifierRules.WardAmount(other.GetMaxHealth(), percent);
                if (absorb <= 0f)
                {
                    continue;
                }
                if (EliteModifiers.IsOwner(other))
                {
                    Ward(other, absorb);
                    warded++;
                }
                else if (other.m_nview && other.m_nview.IsValid() && ZRoutedRpc.instance != null)
                {
                    // Not ours: its owner puts the ward on it.
                    ZRoutedRpc.instance.InvokeRoutedRPC(other.m_nview.GetZDO().GetOwner(), RpcWard, other.GetZDOID(), absorb);
                    warded++;
                }
            }
            Jotunn.Logger.LogInfo($"Shielding: {Utils.GetPrefabName(creature.gameObject)} wards {warded} creature{(warded == 1 ? "" : "s")} within {radius:0.#} m " +
                                  $"({percent:0.#}% of each one's max health).");
        }

        /// <summary>The ward's radius and visual effects, read once from the game's own shaman ward prefab.</summary>
        private static void FindWard()
        {
            if (s_wardRadius > 0f)
            {
                return;
            }
            var prefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(WardAoePrefab) : null;
            var aoe = prefab ? prefab.GetComponent<Aoe>() : null;
            // Claude's choice: the fallback when the prefab is missing, or sizes its area with a collider, not a radius.
            s_wardRadius = aoe && aoe.m_useCollider == null && aoe.m_radius > 0f ? aoe.m_radius : (float)EliteModifierRules.WardRadiusFallback;
            s_wardHitEffects = aoe ? aoe.m_hitEffects : null;
            Jotunn.Logger.LogInfo(aoe
                ? $"Elite modifiers: Shielding's ward reaches {s_wardRadius:0.#} m (the {WardAoePrefab} area's radius{(aoe.m_useCollider != null ? ", but it uses a collider, so the 10 m fallback" : "")})."
                : $"Elite modifiers: no {WardAoePrefab} prefab found; Shielding's ward reaches the {s_wardRadius:0.#} m fallback.");
        }

        /// <summary>
        ///     Puts the ward on a creature this game owns and sets its absorb. The vanilla effect's own start effects play on
        ///     adding it, and the shaman's ward area's hit effects here: effects with a networked prefab show on every game,
        ///     as the shaman's own ward does (the game makes both on the owner's game).
        /// </summary>
        private static void Ward(Character creature, float absorb)
        {
            var seman = creature.GetSEMan();
            if (seman == null)
            {
                return;
            }
            // Reset the time when it is already warded (a recast at the end of the last ward), and the level resets its absorb.
            seman.AddStatusEffect(WardHash, true, 0, 0f);
            if (!(seman.GetStatusEffect(WardHash) is SE_Shield shield))
            {
                return;
            }
            shield.m_totalAbsorbDamage = absorb;
            shield.m_damage = 0f;
            if (s_wardHitEffects != null && s_wardHitEffects.HasEffects())
            {
                s_wardHitEffects.Create(creature.GetCenterPoint(), Quaternion.identity, creature.transform);
            }
        }

        private static void RPC_Ward(long sender, ZDOID creatureId, float absorb)
        {
            Safe.Run("ward a creature for an elite", () =>
            {
                if (!EliteModifierRules.WardMessageValid(absorb))
                {
                    return;
                }
                var go = ZNetScene.instance ? ZNetScene.instance.FindInstance(creatureId) : null;
                var creature = go ? go.GetComponent<Character>() : null;
                if (!creature || creature is Player || creature.IsDead() || !EliteModifiers.IsOwner(creature))
                {
                    return;
                }
                FindWard();
                Ward(creature, absorb);
            });
        }
    }
}
