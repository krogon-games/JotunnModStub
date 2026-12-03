using System;
using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using Orlog.Rules;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Orlog.Content
{
    /// <summary>
    ///     Lightning Fury (Krogon's design, 2026-11-29, <c>docs/class-design.md</c> §5b; decisions 9-18 of
    ///     <c>docs/handoffs/claude-trusting-tesla-f8nozb.md</c>): the ghost javelin flies straight as a blue-white bolt at
    ///     twice a throw's speed (<see cref="Javelins" />), up to 50 m. Every impact, on a creature or on solid ground, and
    ///     the end of its range, is a burst: a flash and a crack, then one bolt at each enemy within 9 m, closest first, up to
    ///     rank + 1. Each bolt is aimed where its target stands, flies straight 9 m through creatures (hitting each once)
    ///     and stops at solid ground, for 25% → 60% of the throw as lightning. With Pierce the javelin passes through and
    ///     bursts again (<see cref="Pierce" />).
    ///     <para>
    ///         On the thrower's game, which runs the javelin: damage goes to each creature's owner through the game's own
    ///         <c>Character.Damage</c>. The bolts are copies of the Dundr staff's projectile, with the projectile's own
    ///         flight and hit switched off and moved from here, so every player sees them; their flash on each creature is
    ///         the staff's own hit effect.
    ///     </para>
    /// </summary>
    internal static class LightningFury
    {
        public const string Id = ActiveSkillRules.LightningFuryId;
        private const string BoltPrefabName = "Orlog_FuryBolt";
        /// <summary>Speed of a bolt where the Dundr staff's own isn't found (m/s).</summary>
        private const float FallbackBoltSpeed = 40f;
        /// <summary>
        ///     Half the width of a bolt: it strikes any creature this close to its line. 1 m since Krogon's play-test of
        ///     2026-12-03 (ls-1: ten dummies like bowling pins, "some of the dummies wouldnt get hit at all over the course of 10
        ///     shots or so. Needs better detection or wider arc to hit more nearby enemies"); it was 0.35 m, an arrow's width.
        ///     A bolt now sweeps a 2 m wide path, so bolts through a pack catch the creatures beside their line too.
        /// </summary>
        private const float BoltRadius = 1f;

        private static GameObject s_boltPrefab;
        private static float s_boltSpeed = FallbackBoltSpeed;
        private static bool s_searched;
        private static readonly List<Character> s_candidates = new List<Character>();
        private static readonly List<float> s_distances = new List<float>();

        // ------------------------------------------------------------ the bolt prefab

        /// <summary>
        ///     The bolt: a copy of the Dundr staff's flying projectile (decision 10), registered as a networked prefab so
        ///     every player sees it. Made once the game's prefabs are loaded (<see cref="Javelins.Build" />).
        /// </summary>
        public static void Build()
        {
            if (s_boltPrefab || s_searched)
            {
                return;
            }
            var staff = PrefabManager.Cache.GetPrefab<GameObject>("StaffLightning") ?? (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab("StaffLightning") : null);
            var attack = staff ? staff.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_attack : null;
            var source = attack?.m_attackProjectile;
            if (!source)
            {
                return;
            }
            s_searched = true;
            if (attack.m_projectileVel > 1f)
            {
                s_boltSpeed = attack.m_projectileVel;
            }
            var prefab = PrefabManager.Instance.CreateClonedPrefab(BoltPrefabName, source);
            var projectile = prefab.GetComponent<Projectile>();
            if (projectile)
            {
                // Flown from here: the game's own flight, hit and damage stay off.
                projectile.m_spawnOnHit = null;
                projectile.m_randomSpawnOnHit?.Clear();
                projectile.m_aoe = 0f;
                projectile.enabled = false;
            }
            PrefabManager.Instance.AddPrefab(new CustomPrefab(prefab, true));
            if (ZNetScene.instance)
            {
                PrefabManager.Instance.RegisterToZNetScene(prefab);
            }
            s_boltPrefab = prefab;
            Jotunn.Logger.LogInfo($"Orlog: Lightning Fury's bolts copy {source.name} ({s_boltSpeed:0} m/s).");
        }

        // ------------------------------------------------------------ the javelin

        /// <summary>The javelin has been thrown (its damage set, <see cref="Javelins" />): it ends at its range.</summary>
        public static void Thrown(Projectile projectile, BowSkills.ShotTag tag, float range)
        {
            var flight = projectile.gameObject.AddComponent<FuryFlight>();
            flight.Projectile = projectile;
            flight.Tag = tag;
            flight.Range = range > 0f ? range : 50f;
            flight.Start = projectile.transform.position;
        }

        /// <summary>
        ///     Ends the javelin at its range (decision 17: "50 m"), with a final burst if it is still flying (Krogon's design:
        ///     "at natural range expiry, a final burst if the javelin is still in flight").
        /// </summary>
        internal sealed class FuryFlight : MonoBehaviour
        {
            public Projectile Projectile;
            public BowSkills.ShotTag Tag;
            public float Range;
            public Vector3 Start;
            private bool m_done;

            private void FixedUpdate()
            {
                if (m_done || !Projectile || Projectile.m_didHit)
                {
                    return;
                }
                var view = Projectile.m_nview;
                if (!view || !view.IsValid() || !view.IsOwner())
                {
                    return;
                }
                if ((transform.position - Start).sqrMagnitude < Range * Range)
                {
                    return;
                }
                m_done = true;
                Safe.Run("end Lightning Fury at its range", () =>
                {
                    Jotunn.Logger.LogInfo($"Orlog: Lightning Fury reached its {Range:0} m: a final burst.");
                    Burst(Projectile.m_owner, Tag, transform.position, null);
                    if (ZNetScene.instance)
                    {
                        ZNetScene.instance.Destroy(gameObject);
                    }
                });
            }
        }

        // ------------------------------------------------------------ the burst

        /// <summary>
        ///     A burst where the javelin hit (or ended): a flash and a crack (decision 11), then one bolt at each enemy within
        ///     reach, closest first, up to the skill's bolts. <paramref name="struck" /> is the creature the javelin hit, if
        ///     any: it can take one of the bolts, but no other bolt can strike it for free (Krogon's design).
        /// </summary>
        public static void Burst(Character owner, BowSkills.ShotTag tag, Vector3 point, Character struck)
        {
            if (!owner || owner != Player.m_localPlayer || tag == null)
            {
                return;
            }
            var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
            if (v == null)
            {
                return;
            }
            Build();
            int bolts = Mathf.RoundToInt(v.Get(Id, "bolts", tag.Level));
            float radius = v.Get(Id, "burst_radius_m", tag.Level);
            float range = v.Get(Id, "bolt_range_m", tag.Level);
            float lightning = ActiveSkillRules.ShareOfShot(tag.ShotDamage, v.Get(Id, "bolt_damage_pct", tag.Level), SkillBar.DamageMultiplier());

            // The flash and the crack: the Dundr staff's impact (shows for everyone) and a flash of light.
            BowSkills.LightningEffect(point);
            BurstFlash.Make(point);

            s_candidates.Clear();
            s_distances.Clear();
            foreach (var c in Character.GetAllCharacters())
            {
                if (!c || c == owner || c.IsPlayer() || c.IsDead() || !BaseAI.IsEnemy(owner, c))
                {
                    continue;
                }
                Vector3 nearest = c.m_collider ? c.m_collider.ClosestPoint(point) : c.transform.position;
                s_candidates.Add(c);
                s_distances.Add(c == struck ? 0f : Vector3.Distance(nearest, point));
            }
            var targets = ActiveSkillRules.FuryTargets(s_distances, radius, bolts);
            foreach (int i in targets)
            {
                Fire(owner, point, s_candidates[i], struck, lightning, range);
            }
            Jotunn.Logger.LogInfo($"Orlog: Lightning Fury burst (rank {tag.Level}){(struck ? " on " + struck.m_name : "")}: {targets.Count} bolt(s) at " +
                                  $"{targets.Count} of {s_candidates.Count} enemies near, " +
                                  $"(up to {bolts}, enemies within {radius:0} m), each {v.Get(Id, "bolt_damage_pct", tag.Level):0}% of the throw " +
                                  $"{tag.ShotDamage:0.#} = {lightning:0.#} lightning.");
        }

        private static void Fire(Character owner, Vector3 from, Character target, Character impact, float lightning, float range)
        {
            Vector3 to = target.GetCenterPoint();
            Vector3 direction = to - from;
            if (direction.sqrMagnitude < 0.0001f)
            {
                direction = owner.transform.forward;
            }
            direction.Normalize();
            GameObject go;
            if (s_boltPrefab)
            {
                go = Object.Instantiate(s_boltPrefab, from, Quaternion.LookRotation(direction));
                var projectile = go.GetComponent<Projectile>();
                if (projectile)
                {
                    projectile.enabled = false;
                }
            }
            else
            {
                go = new GameObject("Orlog_FuryBoltLocal");
                go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(direction));
            }
            var bolt = go.AddComponent<FuryBolt>();
            bolt.Owner = owner;
            bolt.Target = target;
            bolt.Impact = impact;
            bolt.Direction = direction;
            bolt.Lightning = lightning;
            bolt.Range = range;
            bolt.Speed = s_boltSpeed;
            bolt.Networked = s_boltPrefab;
            if (!s_boltPrefab)
            {
                BowSkills.ForkLine.Draw(from, from + direction * Mathf.Min(range, Vector3.Distance(from, to) + 1f));
            }
        }

        /// <summary>One bolt: straight through creatures (each struck once), stopped by solid ground, gone after its range.</summary>
        internal sealed class FuryBolt : MonoBehaviour
        {
            public Character Owner;
            public Character Target;
            public Character Impact;
            public Vector3 Direction;
            public float Lightning;
            public float Range;
            public float Speed;
            public bool Networked;
            private float m_travelled;
            private bool m_done;
            private readonly HashSet<Character> m_hit = new HashSet<Character>();
            private static readonly List<RaycastHit> s_hits = new List<RaycastHit>();

            private void FixedUpdate()
            {
                if (m_done)
                {
                    return;
                }
                try
                {
                    Step(Time.fixedDeltaTime);
                }
                catch (Exception ex)
                {
                    Safe.Report("fly a Lightning Fury bolt", ex);
                    End();
                }
            }

            private void Step(float dt)
            {
                Vector3 position = transform.position;
                float step = Mathf.Min(Speed * dt, Range - m_travelled);
                if (step <= 0.0001f)
                {
                    End();
                    return;
                }
                // Solid ground, rock, trees and buildings stop it; creatures never do.
                float sweep = step;
                bool stopped = false;
                Sorted(Physics.RaycastAll(position, Direction, step, Projectile.s_rayMaskSolids));
                foreach (var hit in s_hits)
                {
                    if (!hit.collider || CharacterOf(hit.collider) || hit.collider.GetComponentInParent<Ragdoll>())
                    {
                        continue;
                    }
                    stopped = true;
                    sweep = hit.distance;
                    break;
                }
                Sorted(Physics.SphereCastAll(position, BoltRadius, Direction, sweep, Projectile.s_rayMaskSolids));
                foreach (var hit in s_hits)
                {
                    var c = hit.collider ? CharacterOf(hit.collider) : null;
                    if (!c || c == Owner || c.IsPlayer() || c.IsDead() || !Owner || !BaseAI.IsEnemy(Owner, c))
                    {
                        continue;
                    }
                    if (!ActiveSkillRules.FuryBoltMayHit(c == Impact, c == Target, m_hit.Contains(c)))
                    {
                        continue;
                    }
                    m_hit.Add(c);
                    Strike(c, hit.distance <= 0f ? c.GetCenterPoint() : hit.point);
                }
                // A target the line misses by a hair (it moved, or a small one) still takes its own bolt when the bolt
                // reaches it.
                if (Target && !m_hit.Contains(Target) && !Target.IsDead())
                {
                    Vector3 centre = Target.GetCenterPoint();
                    float along = Vector3.Dot(centre - position, Direction);
                    if (along >= 0f && along <= sweep && Vector3.Distance(position + Direction * along, centre) <= BoltRadius + 0.6f)
                    {
                        m_hit.Add(Target);
                        Strike(Target, centre);
                    }
                }
                transform.position = position + Direction * sweep;
                m_travelled += sweep;
                if (stopped || m_travelled >= Range - 0.001f)
                {
                    End();
                }
            }

            private void Strike(Character c, Vector3 point)
            {
                var hit = new HitData();
                hit.m_damage.m_lightning = Lightning;
                hit.m_point = point;
                hit.m_dir = Direction;
                hit.m_ranged = true;
                hit.m_skill = Skills.SkillType.Spears;
                hit.m_hitType = HitData.HitType.PlayerHit;
                hit.SetAttacker(Owner);
                c.Damage(hit);
                BowSkills.LightningEffect(point);
            }

            private void End()
            {
                if (m_done)
                {
                    return;
                }
                m_done = true;
                Jotunn.Logger.LogInfo($"Orlog: Lightning Fury bolt at {(Target ? Target.m_name : "?")}: flew {m_travelled:0.#} m, struck {m_hit.Count}.");
                var view = GetComponent<ZNetView>();
                if (Networked && view && view.IsValid() && view.IsOwner() && ZNetScene.instance)
                {
                    ZNetScene.instance.Destroy(gameObject);
                }
                else
                {
                    Destroy(gameObject);
                }
            }

            private static Character CharacterOf(Collider collider)
            {
                var hitObject = Projectile.FindHitObject(collider);
                return hitObject ? hitObject.GetComponent<Character>() : null;
            }

            private static void Sorted(RaycastHit[] hits)
            {
                s_hits.Clear();
                s_hits.AddRange(hits);
                s_hits.Sort((a, b) => a.distance.CompareTo(b.distance));
            }
        }

        /// <summary>The burst's blue-white flash of light (on the thrower's game; the staff's impact shows for everyone).</summary>
        internal sealed class BurstFlash : MonoBehaviour
        {
            private const float Seconds = 0.3f;
            private Light m_light;
            private float m_born;

            public static void Make(Vector3 point)
            {
                var go = new GameObject("Orlog_FuryFlash");
                go.transform.position = point;
                var flash = go.AddComponent<BurstFlash>();
                flash.m_light = go.AddComponent<Light>();
                flash.m_light.type = LightType.Point;
                flash.m_light.color = new Color(0.8f, 0.9f, 1f);
                flash.m_light.range = 9f;
                flash.m_light.intensity = 6f;
                flash.m_born = Time.time;
            }

            private void Update()
            {
                float t = (Time.time - m_born) / Seconds;
                if (t >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
                m_light.intensity = 6f * (1f - t);
            }
        }
    }
}
