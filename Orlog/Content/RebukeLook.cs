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
        private Material m_shellMaterial;
        private readonly System.Collections.Generic.List<Renderer> m_shell = new System.Collections.Generic.List<Renderer>();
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
            if (m_shellMaterial)
            {
                m_shellMaterial.color = new Color(Gold.r, Gold.g, Gold.b, Mathf.Clamp01(0.45f * glow));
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
            if (!m_shellMaterial)
            {
                m_shellMaterial = new Material(plain) { name = "Orlog_RebukeShell", color = new Color(Gold.r, Gold.g, Gold.b, 0f) };
            }
            foreach (var filter in item.GetComponentsInChildren<MeshFilter>())
            {
                var source = filter.GetComponent<MeshRenderer>();
                if (!source || !filter.sharedMesh || filter.gameObject.name.StartsWith("Orlog_"))
                {
                    continue;
                }
                var go = new GameObject("Orlog_RebukeShell");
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
        }

        private void OnDestroy()
        {
            Clear();
        }
    }
}
