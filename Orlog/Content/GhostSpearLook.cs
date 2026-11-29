using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The ghost javelin's look (Krogon, 2026-11-28, decisions 3, 8, 12, 15 and 16; <c>docs/images/javelins_preview.png</c>),
    ///     on the ghost projectile prefabs (<see cref="Javelins" />), so it shows on every player's game: the spear's own
    ///     model, see-through warm gold, with a soft gold light and a faint trail. Lightning Bolt's crackles with
    ///     blue-white lightning along it; Plague Javelin's drips green and trails green. Once it stops (stuck in the
    ///     ground or an enemy) it fades out over <see cref="ActiveSkillRules.GhostFadeSeconds" />. No new art: engine parts
    ///     only, like Wind Lance's look.
    ///     <para>
    ///         Since 2026-11-29 (<c>docs/handoffs/claude-trusting-tesla-f8nozb.md</c>, <c>docs/images/lightning_skills_preview.png</c>):
    ///         Lightning Bolt's ghost, once stuck, is the sky strike's conductor (decision 7): static crackles round it and
    ///         it glows brighter for <see cref="ActiveSkillRules.SkyStrikeDelay" />, then a bolt from the sky strikes it
    ///         with a flash, a scorch on the ground and a camera shake nearby (decision 8), and only then it fades.
    ///         Lightning Fury's ghost (decisions 15-18) is Diablo 2's blue-white bolt: no gold, more and wider strands, a
    ///         brighter light and a long bright trail.
    ///     </para>
    /// </summary>
    internal sealed class GhostSpearLook : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.35f);
        private static readonly Color BoltColour = new Color(0.75f, 0.88f, 1f);
        private static readonly Color PlagueColour = new Color(0.47f, 0.82f, 0.35f);
        /// <summary>Lightning Fury's blue-white (decision 18).</summary>
        private static readonly Color FuryColour = new Color(0.72f, 0.86f, 1f);
        private const int FuryStrands = 6;
        private const int StaticSparks = 10;
        /// <summary>Rán's Hook's sea-green (Krogon, 2026-11-28, decision 25).</summary>
        internal static readonly Color SeaColour = new Color(0.27f, 0.78f, 0.69f);
        private const float GhostAlpha = 0.55f;
        private const int BoltStrands = 3;
        private const int BoltPoints = 9;
        private static Material s_ghostMaterial;
        private static bool s_searched;
        private static Material s_seaMaterial;
        private static Material s_furyMaterial;
        private static Material s_softMaterial;
        private static bool s_softSearched;
        private static bool s_logged;

        /// <summary><see cref="Javelins.Variant" /> as a number (serialised on the prefab).</summary>
        public int Kind;

        private Projectile m_projectile;
        private Renderer[] m_renderers;
        private Material m_fadeMaterial;
        private Light m_light;
        private float m_lightIntensity;
        private TrailRenderer m_trail;
        private LineRenderer[] m_bolts;
        private ParticleSystem m_drips;
        private float m_length = 2f;
        private float m_nextJag;
        private Vector3 m_lastPosition;
        private float m_stillSince = -1f;
        private float m_stuckAt = -1f;
        private float m_born;
        /// <summary>When the stuck ghost starts to fade: at once, or for Lightning Bolt after its sky strike.</summary>
        private float m_fadeFrom = -1f;
        private LineRenderer[] m_static;
        private bool m_struck;

        private Javelins.Variant Variant => (Javelins.Variant)Kind;

        private bool Fury => Variant == Javelins.Variant.Fury;

        /// <summary>The ghost's own colour: gold, Rán's Hook's sea-green or Lightning Fury's blue-white.</summary>
        private Color Tone => Variant == Javelins.Variant.Hook ? SeaColour : Fury ? FuryColour : Gold;

        private void Awake()
        {
            m_born = Time.time;
            m_projectile = GetComponent<Projectile>();
            m_lastPosition = transform.position;
            Safe.Run("tint a ghost javelin", Tint);
            Safe.Run("light a ghost javelin", Dress);
            if (!s_logged)
            {
                s_logged = true;
                Jotunn.Logger.LogInfo($"Orlog: ghost javelin {name}: {m_renderers?.Length ?? 0} model part(s) tinted, light {(m_light ? "on" : "missing")}, trail {(m_trail ? "on" : "missing")}.");
            }
        }

        /// <summary>The spear's model drawn see-through gold.</summary>
        private void Tint()
        {
            var material = Variant == Javelins.Variant.Hook ? SeaMaterial() : Fury ? FuryMaterial() : GhostMaterial();
            var bounds = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            var renderers = GetComponentsInChildren<Renderer>(true);
            var meshes = new System.Collections.Generic.List<Renderer>();
            foreach (var r in renderers)
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
                {
                    continue;
                }
                meshes.Add(r);
                if (material)
                {
                    var shared = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < shared.Length; i++)
                    {
                        shared[i] = material;
                    }
                    r.sharedMaterials = shared;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                bounds = any ? Encapsulate(bounds, r.bounds) : r.bounds;
                any = true;
            }
            m_renderers = meshes.ToArray();
            if (any)
            {
                m_length = Mathf.Clamp(bounds.size.magnitude, 0.8f, 3f);
            }
        }

        /// <summary>
        ///     The light, the trail, Lightning Bolt's strands and Plague Javelin's drips, on a child object of their own (a
        ///     spear's projectile may already carry a light or a trail, and an object holds only one of each).
        /// </summary>
        private void Dress()
        {
            var holder = new GameObject("Orlog_GhostGlow");
            holder.transform.SetParent(transform, false);
            Color tint = Variant == Javelins.Variant.Bolt ? Color.Lerp(Gold, BoltColour, 0.5f) : Tone;
            m_light = holder.AddComponent<Light>();
            m_light.type = LightType.Point;
            m_light.color = tint;
            m_light.range = Fury ? 7f : Variant == Javelins.Variant.Bolt ? 4f : 3f;
            m_light.intensity = Fury ? 3.5f : Variant == Javelins.Variant.Bolt ? 2f : 1.4f;
            m_lightIntensity = m_light.intensity;

            var lineMaterial = BowSkills.ForkLine.Material();
            if (!lineMaterial)
            {
                return;
            }
            m_trail = holder.AddComponent<TrailRenderer>();
            m_trail.sharedMaterial = lineMaterial;
            m_trail.time = Fury ? 0.5f : 0.3f;
            m_trail.startWidth = Fury ? 0.35f : 0.12f;
            m_trail.endWidth = 0f;
            m_trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            m_trail.receiveShadows = false;
            Color trail = Variant == Javelins.Variant.Bolt ? BoltColour : Variant == Javelins.Variant.Plague ? PlagueColour : Tone;
            m_trail.startColor = new Color(trail.r, trail.g, trail.b, Fury ? 0.85f : 0.55f);
            m_trail.endColor = new Color(trail.r, trail.g, trail.b, 0f);

            if (Variant == Javelins.Variant.Bolt || Fury)
            {
                int strands = Fury ? FuryStrands : BoltStrands;
                m_bolts = new LineRenderer[strands];
                for (int i = 0; i < strands; i++)
                {
                    var go = new GameObject("Orlog_BoltStrand");
                    go.transform.SetParent(transform, false);
                    var line = go.AddComponent<LineRenderer>();
                    line.sharedMaterial = lineMaterial;
                    line.useWorldSpace = false;
                    line.positionCount = BoltPoints;
                    line.startWidth = Fury ? 0.1f : 0.05f;
                    line.endWidth = Fury ? 0.06f : 0.03f;
                    line.startColor = Color.white;
                    line.endColor = BoltColour;
                    line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    line.receiveShadows = false;
                    m_bolts[i] = line;
                }
                if (Variant == Javelins.Variant.Bolt)
                {
                    m_static = new LineRenderer[StaticSparks];
                    for (int i = 0; i < StaticSparks; i++)
                    {
                        var go = new GameObject("Orlog_StaticSpark");
                        go.transform.SetParent(transform, false);
                        var line = go.AddComponent<LineRenderer>();
                        line.sharedMaterial = lineMaterial;
                        line.useWorldSpace = true;
                        line.positionCount = 4;
                        line.startWidth = 0.03f;
                        line.endWidth = 0.015f;
                        line.startColor = Color.white;
                        line.endColor = BoltColour;
                        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        line.receiveShadows = false;
                        line.enabled = false;
                        m_static[i] = line;
                    }
                }
                Jag();
            }
            else if (Variant == Javelins.Variant.Plague)
            {
                m_drips = Drips(SoftMaterial() ?? lineMaterial);
            }
        }

        private static Bounds Encapsulate(Bounds a, Bounds b)
        {
            a.Encapsulate(b);
            return a;
        }

        /// <summary>The see-through gold the ghost is drawn in (one material for every ghost; per ghost only while it fades).</summary>
        private static Material GhostMaterial()
        {
            if (s_ghostMaterial || s_searched)
            {
                return s_ghostMaterial;
            }
            s_searched = true;
            foreach (var name in new[] { "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended", "UI/Default" })
            {
                var shader = Shader.Find(name);
                if (shader)
                {
                    s_ghostMaterial = new Material(shader) { name = "Orlog_GhostSpear", color = new Color(Gold.r, Gold.g, Gold.b, GhostAlpha) };
                    Jotunn.Logger.LogInfo("Orlog: the ghost javelin is drawn with " + shader.name + ".");
                    return s_ghostMaterial;
                }
            }
            Jotunn.Logger.LogInfo("Orlog: no see-through material found for the ghost javelin; it keeps the spear's look with its gold light and trail.");
            return null;
        }

        /// <summary>Rán's Hook's see-through sea-green: the gold material's copy, recoloured.</summary>
        private static Material SeaMaterial()
        {
            if (s_seaMaterial)
            {
                return s_seaMaterial;
            }
            var gold = GhostMaterial();
            if (gold)
            {
                s_seaMaterial = new Material(gold) { name = "Orlog_HookSpear", color = new Color(SeaColour.r, SeaColour.g, SeaColour.b, GhostAlpha) };
            }
            return s_seaMaterial;
        }

        /// <summary>Lightning Fury's see-through blue-white: the gold material's copy, recoloured.</summary>
        private static Material FuryMaterial()
        {
            if (s_furyMaterial)
            {
                return s_furyMaterial;
            }
            var gold = GhostMaterial();
            if (gold)
            {
                s_furyMaterial = new Material(gold) { name = "Orlog_FurySpear", color = new Color(FuryColour.r, FuryColour.g, FuryColour.b, 0.7f) };
            }
            return s_furyMaterial;
        }

        /// <summary>
        ///     A soft round blob for particles (a white disc fading out to its edge, made here), so drips and clouds aren't
        ///     square: the engine's plain shader shows a particle as a square without a texture. Shared by the ghost's
        ///     drips and Plague Javelin's cloud (<see cref="GroundArea" />).
        /// </summary>
        internal static Material SoftMaterial()
        {
            if (s_softMaterial || s_softSearched)
            {
                return s_softMaterial;
            }
            s_softSearched = true;
            var plain = BowSkills.ForkLine.Material();
            if (!plain)
            {
                return null;
            }
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Orlog_SoftDisc", wrapMode = TextureWrapMode.Clamp };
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
            s_softMaterial = new Material(plain) { name = "Orlog_Soft", mainTexture = texture };
            return s_softMaterial;
        }

        /// <summary>Plague Javelin's green drips: small drops falling from the spear in flight (engine particles).</summary>
        private ParticleSystem Drips(Material material)
        {
            var go = new GameObject("Orlog_PlagueDrips");
            go.transform.SetParent(transform, false);
            var drips = go.AddComponent<ParticleSystem>();
            drips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = drips.main;
            main.loop = true;
            main.startLifetime = 0.6f;
            main.startSpeed = 0f;
            main.startSize = 0.07f;
            main.startColor = new Color(PlagueColour.r, PlagueColour.g, PlagueColour.b, 0.9f);
            main.gravityModifier = 1.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var emission = drips.emission;
            emission.rateOverTime = 30f;
            var shape = drips.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.05f, 0.05f, m_length * 0.6f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            drips.Play();
            return drips;
        }

        /// <summary>Lightning Bolt's strands: jagged lines along the spear, redrawn a few times a second.</summary>
        private void Jag(float widen = 1f)
        {
            if (m_bolts == null)
            {
                return;
            }
            float half = m_length * 0.5f;
            float jag = (Fury ? 0.26f : 0.14f) * widen;
            foreach (var line in m_bolts)
            {
                if (!line)
                {
                    continue;
                }
                for (int i = 0; i < BoltPoints; i++)
                {
                    float z = Mathf.Lerp(-half, half * 0.8f, i / (BoltPoints - 1f));
                    Vector2 off = i == 0 || i == BoltPoints - 1 ? Vector2.zero : Random.insideUnitCircle * jag;
                    line.SetPosition(i, new Vector3(off.x, off.y, z));
                }
            }
            m_nextJag = Time.time + 0.05f;
        }

        private void Update()
        {
            if (m_stuckAt < 0f)
            {
                if (m_bolts != null && Time.time >= m_nextJag)
                {
                    Jag();
                }
                if (Stopped())
                {
                    m_stuckAt = Time.time;
                    bool conductor = Variant == Javelins.Variant.Bolt;
                    m_fadeFrom = conductor ? m_stuckAt + ActiveSkillRules.SkyStrikeDelay : m_stuckAt;
                    Stick(conductor);
                }
                return;
            }
            if (!m_struck && Variant == Javelins.Variant.Bolt)
            {
                if (Time.time < m_fadeFrom)
                {
                    Safe.Run("charge the sky strike's look", () => Charge(ActiveSkillRules.StrikeCharge(Time.time - m_stuckAt, ActiveSkillRules.SkyStrikeDelay)));
                    return;
                }
                m_struck = true;
                Safe.Run("draw the sky strike", StruckBySky);
            }
            Fade(ActiveSkillRules.GhostAlpha(Time.time - m_fadeFrom));
        }

        /// <summary>
        ///     The sky strike gathering on the stuck ghost (decision 7): its strands crackle wider, static sparks round it
        ///     reach further, and its light grows brighter, faster towards the end (<paramref name="charge" /> 0 → 1).
        /// </summary>
        private void Charge(float charge)
        {
            if (Time.time >= m_nextJag)
            {
                Jag(1f + 1.5f * charge);
                Vector3 centre = transform.position;
                float reach = 0.4f + 1.2f * charge;
                int shown = Mathf.Clamp(Mathf.CeilToInt(StaticSparks * (0.3f + 0.7f * charge)), 1, StaticSparks);
                for (int i = 0; m_static != null && i < m_static.Length; i++)
                {
                    var line = m_static[i];
                    if (!line)
                    {
                        continue;
                    }
                    line.enabled = i < shown;
                    if (!line.enabled)
                    {
                        continue;
                    }
                    Vector3 p = centre + Random.insideUnitSphere * reach;
                    Vector3 dir = Random.onUnitSphere * Random.Range(0.15f, 0.35f);
                    for (int k = 0; k < 4; k++)
                    {
                        line.SetPosition(k, p + dir * (k / 3f) + Random.insideUnitSphere * 0.05f);
                    }
                }
            }
            if (m_light)
            {
                m_light.intensity = m_lightIntensity * (1f + 5f * charge);
                m_light.range = 4f + 4f * charge;
                m_light.color = Color.Lerp(m_light.color, BoltColour, charge);
            }
        }

        /// <summary>The bolt from the sky hits the ghost: the bolt, a flash, a scorch on the ground, a camera shake nearby.</summary>
        private void StruckBySky()
        {
            if (m_static != null)
            {
                foreach (var line in m_static)
                {
                    if (line)
                    {
                        line.enabled = false;
                    }
                }
            }
            if (m_bolts != null)
            {
                foreach (var line in m_bolts)
                {
                    if (line)
                    {
                        line.enabled = false;
                    }
                }
            }
            SkyBoltLook.Make(transform.position);
            if (m_light)
            {
                m_light.color = BoltColour;
            }
        }

        /// <summary>
        ///     Whether the ghost has stopped: the thrower's game knows (the projectile hit); on the others' games it is the
        ///     synced position standing still.
        /// </summary>
        private bool Stopped()
        {
            if (m_projectile && m_projectile.m_didHit)
            {
                return true;
            }
            Vector3 position = transform.position;
            bool moved = (position - m_lastPosition).sqrMagnitude > 0.0004f;
            m_lastPosition = position;
            if (moved || Time.time - m_born < 0.3f)
            {
                m_stillSince = -1f;
                return false;
            }
            if (m_stillSince < 0f)
            {
                m_stillSince = Time.time;
            }
            return Time.time - m_stillSince > 0.15f;
        }

        private void Stick(bool conductor)
        {
            if (m_trail)
            {
                m_trail.emitting = false;
            }
            if (m_drips)
            {
                m_drips.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            if (m_bolts != null && !conductor)
            {
                foreach (var line in m_bolts)
                {
                    if (line)
                    {
                        line.enabled = false;
                    }
                }
            }
            var own = Variant == Javelins.Variant.Hook ? s_seaMaterial : Fury ? s_furyMaterial : s_ghostMaterial;
            if (own && m_renderers != null)
            {
                m_fadeMaterial = new Material(own) { name = "Orlog_GhostSpearFading" };
                foreach (var r in m_renderers)
                {
                    if (!r)
                    {
                        continue;
                    }
                    var shared = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < shared.Length; i++)
                    {
                        shared[i] = m_fadeMaterial;
                    }
                    r.sharedMaterials = shared;
                }
            }
        }

        private void Fade(float alpha)
        {
            if (m_fadeMaterial)
            {
                m_fadeMaterial.color = new Color(Tone.r, Tone.g, Tone.b, (Fury ? 0.7f : GhostAlpha) * alpha);
            }
            else if (alpha <= 0f && m_renderers != null)
            {
                foreach (var r in m_renderers)
                {
                    if (r)
                    {
                        r.enabled = false;
                    }
                }
            }
            if (m_light)
            {
                m_light.intensity = m_lightIntensity * alpha;
            }
        }

        private void OnDestroy()
        {
            if (m_fadeMaterial)
            {
                Destroy(m_fadeMaterial);
            }
        }
    }
}
