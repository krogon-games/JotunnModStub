using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     God's Rebuke's look (Krogon, 2026-12-04, decision 8: "B: gold glow"; the design: "Each absorbed hit flashes warm
    ///     gold on the shield; a brighter impact when the bash fires"), on every player's game: each braced player publishes
    ///     its charge and counts its guarded hits and bashes on its network object (<see cref="GodsRebuke" />), and this, on
    ///     that player's object in every game, lays a see-through gold copy of the shield's own model over it with a gold
    ///     light: soft while braced, brighter as the bash charges, a flash per guarded hit, a burst and a golden shockwave
    ///     (<see cref="RebukeShockwave" />) on the bash. Engine parts
    ///     only (no new art), as Impale's red glow (<see cref="SpearLook" />).
    /// </summary>
    internal sealed class RebukeLook : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.8f, 0.35f);

        private VisEquipment m_vis;
        private ZNetView m_nview;
        private GameObject m_item;
        private Light m_light;
        /// <summary>
        ///     Two see-through gold layers over the shield (Krogon's play-test, 2026-12-05: "the shield glow flickers ... maybe
        ///     make it more thick and consistent"): each a copy of the shield's model grown out from its middle, so it sits
        ///     clear of the shield's surface (a copy laid on the surface fought it for which shows, and flickered); the outer
        ///     one wider and fainter, for a thicker halo.
        /// </summary>
        private static readonly float[] LayerScale = { 1.06f, 1.14f };
        private static readonly float[] LayerAlpha = { 0.45f, 0.22f };
        private readonly Material[] m_layerMaterials = new Material[2];
        private readonly System.Collections.Generic.List<Renderer> m_shell = new System.Collections.Generic.List<Renderer>();
        /// <summary>Gold sparks drifting up off the shield while braced, more as the bash charges (Krogon, 2026-12-05: "light particles coming off it").</summary>
        private ParticleSystem m_sparks;
        private static Material s_sparkMaterial;
        private int m_hits = -1;
        private int m_bashes = -1;
        private float m_flash;
        private float m_level;

        /// <summary>Each frame: every player whose network object says it is (or was) braced gets the look.</summary>
        public static void Tick()
        {
            foreach (var player in Player.GetAllPlayers())
            {
                if (!player || !player.m_nview || !player.m_nview.IsValid())
                {
                    continue;
                }
                if (player.m_nview.GetZDO().GetInt(GodsRebuke.ChargeKey) > 0 && !player.GetComponent<RebukeLook>())
                {
                    player.gameObject.AddComponent<RebukeLook>();
                }
            }
        }

        private void Awake()
        {
            m_vis = GetComponent<VisEquipment>();
            m_nview = GetComponent<ZNetView>();
        }

        private void LateUpdate()
        {
            try
            {
                Dress();
            }
            catch (System.Exception ex)
            {
                Safe.Report("dress God's Rebuke's look", ex);
                enabled = false;
            }
        }

        private void Dress()
        {
            var zdo = m_nview && m_nview.IsValid() ? m_nview.GetZDO() : null;
            if (zdo == null)
            {
                return;
            }
            int charge = zdo.GetInt(GodsRebuke.ChargeKey);
            int hits = zdo.GetInt(GodsRebuke.HitsKey);
            int bashes = zdo.GetInt(GodsRebuke.BashKey);
            // A guarded hit flashes; the bash bursts (the counters only ever go up; the first look sets the baseline).
            if (m_hits >= 0 && hits > m_hits)
            {
                m_flash = Mathf.Max(m_flash, 1f);
            }
            if (m_bashes >= 0 && bashes > m_bashes)
            {
                m_flash = Mathf.Max(m_flash, 2.5f);
                // The golden shockwave out from the shield (decision 27).
                RebukeShockwave.Spawn(GetComponent<Character>(), m_vis ? m_vis.m_leftItemInstance : null);
            }
            m_hits = hits;
            m_bashes = bashes;
            m_flash = Mathf.MoveTowards(m_flash, 0f, Time.deltaTime * 4f);
            // Braced: soft, brighter as the bash charges (charge is 1 + percent).
            float target = charge > 0 ? 0.35f + 0.65f * Mathf.Clamp01((charge - 1) / 100f) : 0f;
            m_level = Mathf.MoveTowards(m_level, target, Time.deltaTime * 3f);
            float glow = m_level + m_flash;

            var item = m_vis ? m_vis.m_leftItemInstance : null;
            if (item != m_item)
            {
                m_item = item;
                Clear();
                if (item)
                {
                    Build(item);
                }
            }
            if (m_light)
            {
                m_light.intensity = 1.8f * glow;
                m_light.enabled = glow > 0.01f;
            }
            for (int i = 0; i < m_layerMaterials.Length; i++)
            {
                if (m_layerMaterials[i])
                {
                    m_layerMaterials[i].color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Clamp01(LayerAlpha[i] * glow));
                }
            }
            if (m_sparks)
            {
                var emission = m_sparks.emission;
                emission.rateOverTime = charge > 0 ? 12f + 40f * m_level : 0f;
                if (m_flash > 0.5f && charge > 0)
                {
                    // A guarded hit or the bash throws a puff of sparks.
                    m_sparks.Emit(Mathf.RoundToInt(6f * m_flash));
                }
            }
            if (m_shell.Count > 0)
            {
                bool show = glow > 0.01f;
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
            if (m_light)
            {
                Destroy(m_light.gameObject);
            }
            m_light = null;
            if (m_sparks)
            {
                Destroy(m_sparks.gameObject);
            }
            m_sparks = null;
            foreach (var r in m_shell)
            {
                if (r)
                {
                    Destroy(r.gameObject);
                }
            }
            m_shell.Clear();
        }

        private void Build(GameObject item)
        {
            Bounds bounds = default;
            bool any = false;
            foreach (var r in item.GetComponentsInChildren<Renderer>())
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
            var holder = new GameObject("Orlog_RebukeGlow");
            holder.transform.SetParent(item.transform, false);
            holder.transform.position = any ? bounds.center : item.transform.position;
            m_light = holder.AddComponent<Light>();
            m_light.type = LightType.Point;
            m_light.color = Gold;
            m_light.range = any ? Mathf.Clamp(bounds.size.magnitude * 1.5f, 1.5f, 3.5f) : 2f;
            m_light.intensity = 0f;
            m_light.enabled = false;

            var plain = BowSkills.ForkLine.Material();
            if (!plain)
            {
                return;
            }
            // Only the shield's close-up model (an item can carry the same model at several levels of detail, of which the
            // game draws one: a gold copy of each overlapped the others and flickered; Krogon, 2026-12-05, gr-11).
            var drawn = new System.Collections.Generic.HashSet<Renderer>();
            var lod = item.GetComponentInChildren<LODGroup>();
            var lods = lod ? lod.GetLODs() : null;
            if (lods != null && lods.Length > 0)
            {
                foreach (var r in lods[0].renderers)
                {
                    if (r)
                    {
                        drawn.Add(r);
                    }
                }
            }
            for (int layer = 0; layer < LayerScale.Length; layer++)
            {
                if (!m_layerMaterials[layer])
                {
                    m_layerMaterials[layer] = new Material(plain) { name = "Orlog_RebukeShell" + layer, color = new Color(Gold.r, Gold.g, Gold.b, 0f), renderQueue = 3000 + layer };
                }
                foreach (var filter in item.GetComponentsInChildren<MeshFilter>())
                {
                    var source = filter.GetComponent<MeshRenderer>();
                    if (!source || !source.enabled || !filter.gameObject.activeInHierarchy || !filter.sharedMesh || filter.gameObject.name.StartsWith("Orlog_") ||
                        (drawn.Count > 0 && !drawn.Contains(source)))
                    {
                        continue;
                    }
                    var go = new GameObject("Orlog_RebukeShell");
                    go.transform.SetParent(filter.transform, false);
                    // Grown out from the mesh's own middle, so the layer sits clear of the shield all round.
                    float scale = LayerScale[layer];
                    go.transform.localScale = Vector3.one * scale;
                    go.transform.localPosition = filter.sharedMesh.bounds.center * (1f - scale);
                    go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                    var r = go.AddComponent<MeshRenderer>();
                    var materials = new Material[Mathf.Max(1, filter.sharedMesh.subMeshCount)];
                    for (int k = 0; k < materials.Length; k++)
                    {
                        materials[k] = m_layerMaterials[layer];
                    }
                    r.sharedMaterials = materials;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    r.receiveShadows = false;
                    r.enabled = false;
                    m_shell.Add(r);
                }
            }
            Sparks(holder.transform, any ? bounds.extents.magnitude : 0.4f);
        }

        /// <summary>The sparks: small soft gold dots rising and fading off the shield, in the world (they trail as she moves).</summary>
        private void Sparks(Transform at, float radius)
        {
            if (!s_sparkMaterial)
            {
                var shader = Shader.Find("Sprites/Default");
                if (!shader)
                {
                    return;
                }
                s_sparkMaterial = new Material(shader) { name = "Orlog_RebukeSpark", mainTexture = SoftDot() };
            }
            var go = new GameObject("Orlog_RebukeSparks");
            go.transform.SetParent(at, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
            main.startColor = new ParticleSystem.MinMaxGradient(Gold, new Color(1f, 0.95f, 0.7f));
            main.gravityModifier = -0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Clamp(radius * 0.7f, 0.15f, 0.6f);
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = s_sparkMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            m_sparks = ps;
        }

        /// <summary>A small round soft-edged white dot (the sparks' texture).</summary>
        private static Texture2D SoftDot()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Orlog_SoftDot", wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            tex.Apply();
            return tex;
        }

        private void OnDestroy()
        {
            Clear();
        }
    }
}
