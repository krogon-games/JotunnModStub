using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Jab's and Impale's look on the spear (Krogon, 2026-11-28, decisions 7, 15 and 26; <c>docs/images/spear_skills_preview.png</c>),
    ///     on every player's game: each player publishes which spear skill it is thrusting with (<see cref="SpearSkills.Tick" />),
    ///     and this, on that player's object in every game, dresses the spear's tip: a thin, short gold streak for Jab, a red
    ///     glow for Impale. Engine parts only (no new art), like the ghost javelin's look.
    /// </summary>
    internal sealed class SpearLook : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.35f);
        private static readonly Color Red = new Color(0.9f, 0.18f, 0.12f);

        /// <summary>0 none, 1 Jab, 2 Impale (set every frame).</summary>
        public int Look;

        private VisEquipment m_vis;
        private GameObject m_item;
        private GameObject m_tip;
        private TrailRenderer m_trail;
        private Light m_light;
        private ParticleSystem m_glow;
        private float m_glowLevel;

        private void Awake()
        {
            m_vis = GetComponent<VisEquipment>();
        }

        private void LateUpdate()
        {
            try
            {
                Dress();
            }
            catch (System.Exception ex)
            {
                Safe.Report("dress a spear skill's look", ex);
                enabled = false;
            }
        }

        private void Dress()
        {
            var item = m_vis ? m_vis.m_rightItemInstance : null;
            if (item != m_item)
            {
                m_item = item;
                if (m_tip)
                {
                    Destroy(m_tip);
                }
                m_tip = null;
                if (item && Look != 0)
                {
                    Build(item);
                }
            }
            else if (!m_tip && item && Look != 0)
            {
                Build(item);
            }
            if (!m_tip)
            {
                return;
            }
            if (m_trail)
            {
                m_trail.emitting = Look == 1;
            }
            // Impale's glow comes up over the slow wind-up and fades after it.
            m_glowLevel = Mathf.MoveTowards(m_glowLevel, Look == 2 ? 1f : 0f, Time.deltaTime * (Look == 2 ? 2.5f : 4f));
            if (m_light)
            {
                m_light.intensity = 2.2f * m_glowLevel;
                m_light.enabled = m_glowLevel > 0.01f;
            }
            if (m_glow)
            {
                var emission = m_glow.emission;
                emission.enabled = m_glowLevel > 0.05f;
                var main = m_glow.main;
                main.startColor = new Color(Red.r, Red.g, Red.b, 0.55f * m_glowLevel);
            }
        }

        /// <summary>The tip: the corner of the spear's drawn bounds farthest from the hand.</summary>
        private void Build(GameObject item)
        {
            var renderers = item.GetComponentsInChildren<Renderer>();
            Bounds bounds = default;
            bool any = false;
            foreach (var r in renderers)
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
                {
                    continue;
                }
                if (any)
                {
                    bounds.Encapsulate(r.bounds);
                }
                else
                {
                    bounds = r.bounds;
                    any = true;
                }
            }
            if (!any)
            {
                return;
            }
            Vector3 hand = m_vis.m_rightHand ? m_vis.m_rightHand.position : item.transform.position;
            Vector3 tip = bounds.center;
            float best = -1f;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(i % 2 == 0 ? bounds.min.x : bounds.max.x, (i / 2) % 2 == 0 ? bounds.min.y : bounds.max.y,
                    i / 4 == 0 ? bounds.min.z : bounds.max.z);
                // Pull the corner in toward the shaft's line so the streak runs along the spear, not beside it.
                corner = Vector3.Lerp(corner, bounds.center + Vector3.Project(corner - bounds.center, (bounds.center - hand).normalized), 0.8f);
                float d = (corner - hand).sqrMagnitude;
                if (d > best)
                {
                    best = d;
                    tip = corner;
                }
            }
            m_tip = new GameObject("Orlog_SpearTip");
            m_tip.transform.SetParent(item.transform, false);
            m_tip.transform.position = tip;

            var line = BowSkills.ForkLine.Material();
            if (line)
            {
                m_trail = m_tip.AddComponent<TrailRenderer>();
                m_trail.sharedMaterial = line;
                m_trail.time = 0.15f;
                m_trail.startWidth = 0.05f;
                m_trail.endWidth = 0f;
                m_trail.startColor = new Color(Gold.r, Gold.g, Gold.b, 0.6f);
                m_trail.endColor = new Color(Gold.r, Gold.g, Gold.b, 0f);
                m_trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_trail.receiveShadows = false;
                m_trail.emitting = false;
            }
            var lightHolder = new GameObject("Orlog_SpearGlow");
            lightHolder.transform.SetParent(m_tip.transform, false);
            m_light = lightHolder.AddComponent<Light>();
            m_light.type = LightType.Point;
            m_light.color = Red;
            m_light.range = 1.6f;
            m_light.intensity = 0f;
            m_light.enabled = false;

            var soft = GhostSpearLook.SoftMaterial() ?? line;
            if (soft)
            {
                var go = new GameObject("Orlog_SpearGlowParticles");
                go.transform.SetParent(m_tip.transform, false);
                m_glow = go.AddComponent<ParticleSystem>();
                m_glow.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = m_glow.main;
                main.loop = true;
                main.startLifetime = 0.25f;
                main.startSpeed = 0f;
                main.startSize = 0.35f;
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = 20;
                var emission = m_glow.emission;
                emission.rateOverTime = 40f;
                emission.enabled = false;
                var shape = m_glow.shape;
                shape.enabled = false;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = soft;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                m_glow.Play();
            }
        }

        private void OnDestroy()
        {
            if (m_tip)
            {
                Destroy(m_tip);
            }
        }
    }

    /// <summary>Impale's hit flash and the slowed creature's haze, on the thrower's game (like Shackle Shot's rope and swirls).</summary>
    internal static class ImpaleLook
    {
        private static readonly Color Red = new Color(0.95f, 0.2f, 0.12f);
        private static readonly Color HazeColour = new Color(0.45f, 0.06f, 0.06f);
        private static EffectList s_heavyHit;
        private static bool s_searched;

        /// <summary>The red flash and the game's heavy hit sound (the iron sledge's hit sounds) where Impale struck.</summary>
        public static void Flash(Vector3 point)
        {
            var go = new GameObject("Orlog_ImpaleFlash");
            go.transform.position = point;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Red;
            light.range = 4f;
            light.intensity = 5f;
            go.AddComponent<Fader>().Light = light;
            var soft = GhostSpearLook.SoftMaterial() ?? BowSkills.ForkLine.Material();
            if (soft)
            {
                var burst = go.AddComponent<ParticleSystem>();
                burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = burst.main;
                main.loop = false;
                main.duration = 0.1f;
                main.startLifetime = 0.3f;
                main.startSpeed = 5f;
                main.startSize = 0.18f;
                main.startColor = new Color(Red.r, Red.g, Red.b, 0.9f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 40;
                var emission = burst.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
                var shape = burst.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.1f;
                var renderer = go.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = soft;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                burst.Play();
            }
            Object.Destroy(go, 1f);
            HeavyHit()?.Create(point, Quaternion.identity);
        }

        /// <summary>The iron sledge's hit sounds (only its sound effects, not its sparks), found once.</summary>
        private static EffectList HeavyHit()
        {
            if (s_searched)
            {
                return s_heavyHit;
            }
            s_searched = true;
            var sledge = ObjectDB.instance ? ObjectDB.instance.GetItemPrefab("SledgeIron") : null;
            var effects = sledge ? sledge.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_hitEffect : null;
            if (effects?.m_effectPrefabs == null)
            {
                Jotunn.Logger.LogInfo("Orlog: the iron sledge's hit sound wasn't found; Impale flashes without it.");
                return null;
            }
            var sounds = new System.Collections.Generic.List<EffectList.EffectData>();
            foreach (var e in effects.m_effectPrefabs)
            {
                if (e != null && e.m_prefab && e.m_prefab.GetComponentInChildren<ZSFX>(true))
                {
                    sounds.Add(e);
                }
            }
            s_heavyHit = new EffectList { m_effectPrefabs = sounds.ToArray() };
            Jotunn.Logger.LogInfo($"Orlog: Impale's hit plays the iron sledge's {sounds.Count} hit sound(s).");
            return s_heavyHit;
        }

        /// <summary>A faint dark-red haze around a slowed creature for as long as the slow lasts.</summary>
        public static void Haze(Character creature, float seconds)
        {
            var old = creature.GetComponentInChildren<HazeLook>();
            if (old)
            {
                old.Until = Time.time + seconds;
                return;
            }
            var soft = GhostSpearLook.SoftMaterial() ?? BowSkills.ForkLine.Material();
            if (!soft)
            {
                return;
            }
            var go = new GameObject("Orlog_ImpaleHaze");
            go.transform.SetParent(creature.transform, false);
            go.transform.position = creature.GetCenterPoint();
            var haze = go.AddComponent<ParticleSystem>();
            haze.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = haze.main;
            main.loop = true;
            main.startLifetime = 1.2f;
            main.startSpeed = 0.15f;
            float size = Mathf.Clamp(creature.GetRadius() * 1.6f, 0.6f, 3f);
            main.startSize = size;
            main.startColor = new Color(HazeColour.r, HazeColour.g, HazeColour.b, 0.22f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 30;
            var emission = haze.emission;
            emission.rateOverTime = 12f;
            var shape = haze.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(0.3f, creature.GetRadius());
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = soft;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            haze.Play();
            var look = go.AddComponent<HazeLook>();
            look.Creature = creature;
            look.Until = Time.time + seconds;
        }

        internal sealed class HazeLook : MonoBehaviour
        {
            public Character Creature;
            public float Until;

            private void Update()
            {
                if (!Creature || Creature.IsDead() || Time.time > Until)
                {
                    Destroy(gameObject);
                }
            }
        }

        /// <summary>Fades a flash's light out over a third of a second.</summary>
        internal sealed class Fader : MonoBehaviour
        {
            public Light Light;
            private float m_start;

            private void Start()
            {
                m_start = Time.time;
            }

            private void Update()
            {
                if (Light)
                {
                    Light.intensity = Mathf.Lerp(5f, 0f, (Time.time - m_start) / 0.35f);
                }
            }
        }
    }
}
