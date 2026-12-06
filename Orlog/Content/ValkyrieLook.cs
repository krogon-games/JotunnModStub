using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace Orlog.Content
{
    /// <summary>
    ///     The Valkyrie's look (Krogon, 2026-12-06, <c>docs/handoffs/claude-great-newton-ikhpot.md</c>), on every player's
    ///     game (it is on her prefab):
    ///     <list type="bullet">
    ///         <item>decision 2: her body, hair and gear tinted pale gold with a soft glow, and a small gold light;</item>
    ///         <item>decision 12: her owner sees her solid; every other player sees her see-through (F7: about 40% visible), a
    ///         gold ghost that still glows, so each player tells their own Valkyrie apart;</item>
    ///         <item>decision 5: her taunt is a red burst of light from her body in all directions (a ring out to the taunt's
    ///         reach, red sparks, a red flash), with a war shout;</item>
    ///         <item>decisions 4, 10, 11: a pillar of gold light where she appears, a gold flash where she falls or leaves.</item>
    ///     </list>
    ///     Engine parts and the game's own sounds only; no new art. Her equipment's models appear after her own (the game
    ///     adds them as it shows her gear), so new parts are picked up as they come.
    /// </summary>
    internal sealed class ValkyrieLook : MonoBehaviour
    {
        public enum FlashKind
        {
            Arrive = 0,
            Death = 1,
            Leave = 2
        }

        internal static readonly Color Gold = new Color(1f, 0.8f, 0.38f);
        private static readonly Color TauntRed = new Color(1f, 0.16f, 0.1f);
        /// <summary>How visible another player's Valkyrie is (F7, recommended: "about 40% visible").</summary>
        private const float GhostAlpha = 0.4f;
        /// <summary>How far her own colours move toward gold (0 none, 1 all gold).</summary>
        private const float TintStrength = 0.55f;
        private const string FlashRpc = "Orlog_ValkyrieFlash";

        private static Shader s_ghostShader;
        private static bool s_ghostSearched;
        private static EffectList s_arriveSound;
        private static EffectList s_leaveSound;
        private static EffectList s_tauntSound;
        private static bool s_soundsSearched;
        private static bool s_logged;

        private ZNetView m_nview;
        private bool m_ghost;
        private readonly HashSet<Renderer> m_done = new HashSet<Renderer>();
        private readonly Dictionary<Material, Material> m_ghostCopies = new Dictionary<Material, Material>();
        private float m_nextScan;
        private int m_taunts = -1;

        private void Awake()
        {
            m_nview = GetComponent<ZNetView>();
        }

        private void Start()
        {
            Safe.Run("light the Valkyrie", () =>
            {
                m_ghost = m_nview && m_nview.IsValid() && !m_nview.IsOwner();
                var holder = new GameObject("Orlog_ValkyrieGlow");
                holder.transform.SetParent(transform, false);
                holder.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                var light = holder.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = Gold;
                light.range = 4f;
                light.intensity = m_ghost ? 0.8f : 1.1f;
                light.shadows = LightShadows.None;
            });
        }

        private void Update()
        {
            if (!m_nview || !m_nview.IsValid())
            {
                return;
            }
            if (Time.time >= m_nextScan)
            {
                m_nextScan = Time.time + 0.25f;
                Safe.Run("tint the Valkyrie", Scan);
            }
            int taunts = m_nview.GetZDO().GetInt(ValkyrieCharacter.TauntKey);
            if (m_taunts >= 0 && taunts > m_taunts)
            {
                float reach = m_nview.GetZDO().GetFloat(ValkyrieCharacter.TauntRadiusKey, ValkyrieSummon.TauntRadius);
                Safe.Run("show the Valkyrie's taunt", () => TauntBurst(transform.position + Vector3.up * 1f, reach));
            }
            m_taunts = taunts;
        }

        /// <summary>Tints (or turns to ghost) every model part not done yet: her body, hair and each piece of gear.</summary>
        private void Scan()
        {
            int added = 0;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (!r || m_done.Contains(r) || r is ParticleSystemRenderer || r is LineRenderer || r is TrailRenderer ||
                    !(r is MeshRenderer || r is SkinnedMeshRenderer))
                {
                    continue;
                }
                m_done.Add(r);
                added++;
                if (m_ghost)
                {
                    Ghost(r);
                }
                else
                {
                    Tint(r);
                }
            }
            if (added > 0 && !s_logged)
            {
                s_logged = true;
                Jotunn.Logger.LogInfo($"Orlog: Valkyrie's look: {added} model part(s) {(m_ghost ? "drawn see-through with " + (GhostShader() ? GhostShader().name : "nothing (no see-through shader found)") : "tinted gold")}.");
            }
        }

        /// <summary>Her own copies of the part's materials, each colour moved toward gold, with a soft gold glow.</summary>
        private static void Tint(Renderer r)
        {
            foreach (var m in r.materials)
            {
                if (!m)
                {
                    continue;
                }
                var shader = m.shader;
                int count = shader.GetPropertyCount();
                for (int p = 0; p < count; p++)
                {
                    if (shader.GetPropertyType(p) != ShaderPropertyType.Color)
                    {
                        continue;
                    }
                    string name = shader.GetPropertyName(p);
                    var c = m.GetColor(name);
                    if (name.ToLowerInvariant().Contains("emission"))
                    {
                        m.SetColor(name, Gold * 0.35f);
                        m.EnableKeyword("_EMISSION");
                        continue;
                    }
                    float brightness = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                    var gold = Gold * Mathf.Max(0.6f, brightness);
                    m.SetColor(name, new Color(Mathf.Lerp(c.r, gold.r, TintStrength), Mathf.Lerp(c.g, gold.g, TintStrength), Mathf.Lerp(c.b, gold.b, TintStrength), c.a));
                }
            }
        }

        /// <summary>Another player's Valkyrie: each material swapped for a see-through gold one with the same picture.</summary>
        private void Ghost(Renderer r)
        {
            var shader = GhostShader();
            if (!shader)
            {
                Tint(r);
                return;
            }
            var shared = r.sharedMaterials;
            var copies = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                var source = shared[i];
                if (!source)
                {
                    continue;
                }
                if (!m_ghostCopies.TryGetValue(source, out var copy))
                {
                    copy = new Material(shader) { name = "Orlog_ValkyrieGhost", color = new Color(Gold.r, Gold.g, Gold.b, GhostAlpha) };
                    if (source.HasProperty("_MainTex") && copy.HasProperty("_MainTex"))
                    {
                        copy.mainTexture = source.GetTexture("_MainTex");
                    }
                    m_ghostCopies[source] = copy;
                }
                copies[i] = copy;
            }
            r.sharedMaterials = copies;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A see-through shader that keeps a texture and light; the plainest fallback has no light.</summary>
        private static Shader GhostShader()
        {
            if (s_ghostShader || s_ghostSearched)
            {
                return s_ghostShader;
            }
            s_ghostSearched = true;
            foreach (var name in new[] { "Legacy Shaders/Transparent/Diffuse", "Particles/Standard Unlit", "Sprites/Default", "Legacy Shaders/Particles/Alpha Blended" })
            {
                var shader = Shader.Find(name);
                if (shader)
                {
                    s_ghostShader = shader;
                    return shader;
                }
            }
            return null;
        }

        // ------------------------------------------------------------ flashes, the pillar and the taunt

        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                Safe.Run("register the Valkyrie's flash", () => ZRoutedRpc.instance.Register<Vector3, int>(FlashRpc, RPC_Flash));
            }
        }

        /// <summary>From her owner's game: everyone (this game too) shows the flash.</summary>
        public static void SendFlash(Vector3 at, FlashKind kind)
        {
            if (ZRoutedRpc.instance == null)
            {
                Flash(at, kind);
                return;
            }
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, FlashRpc, at, (int)kind);
        }

        private static void RPC_Flash(long sender, Vector3 at, int kind)
        {
            Safe.Run("show the Valkyrie's flash", () => Flash(at, (FlashKind)kind));
        }

        private static void Flash(Vector3 at, FlashKind kind)
        {
            FindSounds();
            var go = new GameObject("Orlog_ValkyrieFlash");
            go.transform.position = at + Vector3.up;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = Gold;
            light.range = kind == FlashKind.Arrive ? 10f : 7f;
            light.intensity = 5f;
            go.AddComponent<FadeLight>().Begin(light, kind == FlashKind.Arrive ? 1.2f : 0.6f);
            Sparks(go, Gold, kind == FlashKind.Arrive ? 60 : 40, kind == FlashKind.Arrive ? 2.5f : 4f, kind == FlashKind.Arrive ? 1.2f : 0.7f,
                kind == FlashKind.Arrive);
            if (kind == FlashKind.Arrive)
            {
                Pillar(go, at);
                s_arriveSound?.Create(at, Quaternion.identity);
            }
            else
            {
                s_leaveSound?.Create(at, Quaternion.identity);
            }
            Destroy(go, 2f);
        }

        /// <summary>The pillar of gold light where she appears (decision 11).</summary>
        private static void Pillar(GameObject holder, Vector3 at)
        {
            var material = BowSkills.ForkLine.Material();
            if (!material)
            {
                return;
            }
            var go = new GameObject("Orlog_ValkyriePillar");
            go.transform.SetParent(holder.transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, at);
            line.SetPosition(1, at + Vector3.up * 14f);
            line.startWidth = 1.4f;
            line.endWidth = 0.3f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            go.AddComponent<FadeLine>().Begin(line, Gold, 1.2f);
        }

        /// <summary>Her taunt (decision 5): a red burst of light from her body in all directions.</summary>
        private void TauntBurst(Vector3 centre, float reach)
        {
            FindSounds();
            var go = new GameObject("Orlog_ValkyrieTaunt");
            go.transform.position = centre;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = TauntRed;
            light.range = Mathf.Max(6f, reach * 0.8f);
            light.intensity = 6f;
            go.AddComponent<FadeLight>().Begin(light, 0.7f);
            Sparks(go, TauntRed, 90, Mathf.Max(8f, reach * 1.6f), 0.55f, false);
            var material = BowSkills.ForkLine.Material();
            if (material)
            {
                var ringGo = new GameObject("Orlog_ValkyrieTauntRing");
                ringGo.transform.SetParent(go.transform, false);
                var ring = ringGo.AddComponent<LineRenderer>();
                ring.sharedMaterial = material;
                ring.useWorldSpace = false;
                ring.loop = true;
                ring.positionCount = 48;
                ring.startWidth = 0.25f;
                ring.endWidth = 0.25f;
                ring.shadowCastingMode = ShadowCastingMode.Off;
                ring.receiveShadows = false;
                ringGo.AddComponent<Ring>().Begin(ring, reach, 0.45f);
            }
            s_tauntSound?.Create(centre, Quaternion.identity);
            Destroy(go, 1.5f);
        }

        private static void Sparks(GameObject holder, Color colour, int count, float speed, float life, bool rising)
        {
            var soft = GhostSpearLook.SoftMaterial() ?? BowSkills.ForkLine.Material();
            if (!soft)
            {
                return;
            }
            var go = new GameObject("Orlog_ValkyrieSparks");
            go.transform.SetParent(holder.transform, false);
            var burst = go.AddComponent<ParticleSystem>();
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = burst.main;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = rising ? 0.3f : 0.25f;
            main.startColor = new Color(colour.r, colour.g, colour.b, 0.9f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 10;
            main.gravityModifier = rising ? -0.6f : 0f;
            var emission = burst.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = burst.shape;
            shape.shapeType = rising ? ParticleSystemShapeType.Circle : ParticleSystemShapeType.Sphere;
            shape.radius = rising ? 0.8f : 0.3f;
            if (rising)
            {
                shape.rotation = new Vector3(90f, 0f, 0f);
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = soft;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            burst.Play();
        }

        /// <summary>
        ///     The game's own sounds, found once: where she appears, the player's own arrival in the world (its sounds
        ///     only); where she falls or leaves, the player's own leaving; her taunt, a Dvergr's battle shout.
        /// </summary>
        private static void FindSounds()
        {
            if (s_soundsSearched || !ZNetScene.instance)
            {
                return;
            }
            s_soundsSearched = true;
            var player = ZNetScene.instance.GetPrefab("Player")?.GetComponent<Player>();
            s_arriveSound = SoundsOf(player ? player.m_spawnEffects : null);
            s_leaveSound = SoundsOf(player ? player.m_removeEffects : null);
            var shout = ZNetScene.instance.GetPrefab("Dverger")?.GetComponent<MonsterAI>();
            s_tauntSound = SoundsOf(shout ? shout.m_alertedEffects : null);
            Jotunn.Logger.LogInfo($"Orlog: Valkyrie's sounds: arrive {Count(s_arriveSound)}, leave {Count(s_leaveSound)}, taunt {Count(s_tauntSound)}.");
        }

        private static int Count(EffectList list)
        {
            return list?.m_effectPrefabs?.Length ?? 0;
        }

        private static EffectList SoundsOf(EffectList effects)
        {
            if (effects?.m_effectPrefabs == null)
            {
                return null;
            }
            var sounds = new List<EffectList.EffectData>();
            foreach (var e in effects.m_effectPrefabs)
            {
                if (e != null && e.m_prefab && e.m_prefab.GetComponentInChildren<ZSFX>(true))
                {
                    sounds.Add(e);
                }
            }
            return sounds.Count > 0 ? new EffectList { m_effectPrefabs = sounds.ToArray() } : null;
        }

        private sealed class FadeLight : MonoBehaviour
        {
            private Light m_light;
            private float m_start;
            private float m_from;
            private float m_seconds;

            public void Begin(Light light, float seconds)
            {
                m_light = light;
                m_from = light.intensity;
                m_seconds = seconds;
                m_start = Time.time;
            }

            private void Update()
            {
                if (m_light)
                {
                    m_light.intensity = Mathf.Lerp(m_from, 0f, (Time.time - m_start) / m_seconds);
                }
            }
        }

        private sealed class FadeLine : MonoBehaviour
        {
            private LineRenderer m_line;
            private Color m_colour;
            private float m_start;
            private float m_seconds;

            public void Begin(LineRenderer line, Color colour, float seconds)
            {
                m_line = line;
                m_colour = colour;
                m_seconds = seconds;
                m_start = Time.time;
                Update();
            }

            private void Update()
            {
                if (!m_line)
                {
                    return;
                }
                float a = Mathf.Clamp01(1f - (Time.time - m_start) / m_seconds);
                m_line.startColor = new Color(m_colour.r, m_colour.g, m_colour.b, 0.85f * a);
                m_line.endColor = new Color(m_colour.r, m_colour.g, m_colour.b, 0f);
            }
        }

        /// <summary>The taunt's ring, racing out to its reach and fading.</summary>
        private sealed class Ring : MonoBehaviour
        {
            private LineRenderer m_line;
            private float m_reach;
            private float m_seconds;
            private float m_start;

            public void Begin(LineRenderer line, float reach, float seconds)
            {
                m_line = line;
                m_reach = reach;
                m_seconds = seconds;
                m_start = Time.time;
                Update();
            }

            private void Update()
            {
                if (!m_line)
                {
                    return;
                }
                float t = Mathf.Clamp01((Time.time - m_start) / m_seconds);
                float radius = Mathf.Lerp(0.5f, m_reach, 1f - (1f - t) * (1f - t));
                for (int i = 0; i < m_line.positionCount; i++)
                {
                    float angle = i * Mathf.PI * 2f / m_line.positionCount;
                    m_line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, -0.9f, Mathf.Sin(angle) * radius));
                }
                var c = new Color(TauntRed.r, TauntRed.g, TauntRed.b, 0.9f * (1f - t));
                m_line.startColor = c;
                m_line.endColor = c;
            }
        }
    }
}
