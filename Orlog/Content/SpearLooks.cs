using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Jab's and Impale's look on the spear (Krogon, 2026-11-28, decisions 7, 15 and 26; <c>docs/images/spear_skills_preview.png</c>),
    ///     on every player's game: each player publishes which spear skill it is thrusting with (<see cref="SpearSkills.Tick" />),
    ///     and this, on that player's object in every game, dresses the spear: a thin, short gold streak off the tip for Jab,
    ///     and for Impale the whole spear glowing red (Krogon's play-test, 2026-11-30, step imp-1: "the red glow is a sphere at
    ///     the end of the spear. it honestly looks bad. lets change that completely to turning the entire spear to glowing
    ///     red"): a see-through red copy of the spear's own model laid over it, and a red light along it. Engine parts only (no
    ///     new art), like the ghost javelin's look.
    /// </summary>
    internal sealed class SpearLook : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.35f);
        private static readonly Color Red = new Color(0.9f, 0.18f, 0.12f);
        /// <summary>Odin's Dance's streak: amber at the tip fading to red (Krogon's design, 2026-11-29: "a short amber-and-red streak from the spear tip").</summary>
        private static readonly Color Amber = new Color(1f, 0.62f, 0.12f);

        /// <summary>Odin's Dance on the player's network object (<see cref="SpearSkills.LookKey" />).</summary>
        public const int DanceLook = 4;

        /// <summary>0 none, 1 Jab, 2 Impale, 3 Jab held, 4 Odin's Dance, 5 Odin's Dance held (set every frame).</summary>
        public int Look;
        private int m_trailLook = -1;

        private VisEquipment m_vis;
        private GameObject m_item;
        private GameObject m_tip;
        private TrailRenderer m_trail;
        private Light m_light;
        private Material m_shellMaterial;
        private readonly System.Collections.Generic.List<Renderer> m_shell = new System.Collections.Generic.List<Renderer>();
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
                Clear();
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
                bool dance = Look == DanceLook || Look == DanceLoop.HeldLook;
                if (m_trailLook != (dance ? 1 : 0))
                {
                    // Odin's Dance: a longer, wider amber-to-red streak that draws the spin's arc; Jab: the thin gold one.
                    m_trailLook = dance ? 1 : 0;
                    m_trail.time = dance ? 0.3f : 0.15f;
                    m_trail.startWidth = dance ? 0.12f : 0.05f;
                    m_trail.startColor = dance ? new Color(Amber.r, Amber.g, Amber.b, 0.85f) : new Color(Gold.r, Gold.g, Gold.b, 0.6f);
                    m_trail.endColor = dance ? new Color(Red.r, Red.g, Red.b, 0f) : new Color(Gold.r, Gold.g, Gold.b, 0f);
                }
                m_trail.emitting = Look == 1 || Look == JabLoop.HeldLook || dance;
            }
            // Impale's glow comes up over the slow wind-up and fades after it.
            m_glowLevel = Mathf.MoveTowards(m_glowLevel, Look == 2 ? 1f : 0f, Time.deltaTime * (Look == 2 ? 2.5f : 4f));
            if (m_light)
            {
                m_light.intensity = 2.2f * m_glowLevel;
                m_light.enabled = m_glowLevel > 0.01f;
            }
            if (m_shellMaterial)
            {
                m_shellMaterial.color = new Color(Red.r, Red.g, Red.b, 0.6f * m_glowLevel);
                bool show = m_glowLevel > 0.01f;
                foreach (var r in m_shell)
                {
                    if (r && r.enabled != show)
                    {
                        r.enabled = show;
                    }
                }
            }
        }

        private void Clear()
        {
            if (m_tip)
            {
                Destroy(m_tip);
            }
            m_tip = null;
            foreach (var r in m_shell)
            {
                if (r)
                {
                    Destroy(r.gameObject);
                }
            }
            m_shell.Clear();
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
                m_trailLook = -1;
            }
            // The light sits at the spear's middle and reaches along all of it.
            var lightHolder = new GameObject("Orlog_SpearGlow");
            lightHolder.transform.SetParent(m_tip.transform, false);
            lightHolder.transform.position = bounds.center;
            m_light = lightHolder.AddComponent<Light>();
            m_light.type = LightType.Point;
            m_light.color = Red;
            m_light.range = Mathf.Clamp(bounds.size.magnitude, 1.6f, 3.5f);
            m_light.intensity = 0f;
            m_light.enabled = false;
            Shell(item, line);
        }

        /// <summary>
        ///     Impale's red: each part of the spear's model drawn again over itself, see-through red and a touch larger, hidden
        ///     until the glow comes up.
        /// </summary>
        private void Shell(GameObject item, Material plain)
        {
            if (!plain)
            {
                return;
            }
            if (!m_shellMaterial)
            {
                m_shellMaterial = new Material(plain) { name = "Orlog_ImpaleShell", color = new Color(Red.r, Red.g, Red.b, 0f) };
            }
            foreach (var filter in item.GetComponentsInChildren<MeshFilter>())
            {
                var source = filter.GetComponent<MeshRenderer>();
                if (!source || !filter.sharedMesh || filter.gameObject.name.StartsWith("Orlog_"))
                {
                    continue;
                }
                var go = new GameObject("Orlog_ImpaleShell");
                go.transform.SetParent(filter.transform, false);
                go.transform.localScale = Vector3.one * 1.04f;
                go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                var materials = new Material[Mathf.Max(1, filter.sharedMesh.subMeshCount)];
                for (int i = 0; i < materials.Length; i++)
                {
                    materials[i] = m_shellMaterial;
                }
                r.sharedMaterials = materials;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.enabled = false;
                m_shell.Add(r);
            }
            foreach (var skinned in item.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!skinned.sharedMesh || skinned.gameObject.name.StartsWith("Orlog_"))
                {
                    continue;
                }
                // A skinned spear (rare): a static copy of its mesh, enough for a glow.
                var go = new GameObject("Orlog_ImpaleShell");
                go.transform.SetParent(skinned.transform, false);
                go.transform.localScale = Vector3.one * 1.04f;
                go.AddComponent<MeshFilter>().sharedMesh = skinned.sharedMesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = m_shellMaterial;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.enabled = false;
                m_shell.Add(r);
            }

        }

        private void OnDestroy()
        {
            Clear();
            if (m_shellMaterial)
            {
                Destroy(m_shellMaterial);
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
