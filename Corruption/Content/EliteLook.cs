using System.Collections.Generic;
using Corruption.Rules;
using HarmonyLib;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     How champions and elites look in the world (Krogon approved the preview, decision 9 and the round's decision 2):
    ///     bigger (the rank's <c>size_x</c>, on every game) and a soft glow and light around the body in the rank's colour.
    ///     The body's own materials are never touched (a rip's red stays). Applied on every game from the rank on the
    ///     creature's ZDO: when the creature loads (<see cref="ApplyOnLoad" />), when the owner stamps it (B calls
    ///     <see cref="Refresh" />), and by the health bar as a fallback (<see cref="EliteHud" />). Removed when the rank is cleared.
    /// </summary>
    internal static class EliteLook
    {
        private const string GlowName = "CorruptionEliteGlow";

        // Claude's choice (look approved from the preview): light intensity, particle numbers.
        private const float LightIntensity = 1.5f;
        private const float ParticleRate = 10f;
        private const float ParticleLifetime = 2.5f;
        private const float ParticleSize = 0.3f;
        private const int ParticleMax = 40;

        /// <summary>What was applied to one creature, kept on the creature so it goes with it.</summary>
        private sealed class State : MonoBehaviour
        {
            public Vector3 OriginalScale = Vector3.one;
            public bool ScaleKnown;
            public string Rank = "";
            public GameObject Glow;
            public float Height = 2f;
            public float Radius = 0.8f;
            public bool SizeKnown;
        }

        private static Material s_particleMaterial;
        private static bool s_noParticleMaterial;
        private static Texture2D s_softTexture;

        /// <summary>The rank the look on this creature was made for ("" when none); used by the health bar to spot a stale look.</summary>
        public static string AppliedRank(Character c)
        {
            var state = c ? c.GetComponent<State>() : null;
            return state ? state.Rank : "";
        }

        /// <summary>
        ///     Makes the creature's size and glow match its current rank. Idempotent: it remembers the original scale and
        ///     only changes what differs, so the stamping code can call it right after writing the stamp and the health bar
        ///     can call it again. A creature without a rank gets its original size back and loses the glow.
        /// </summary>
        public static void Refresh(Character c)
        {
            if (!c || c is Player)
            {
                return;
            }
            string rankId = EliteStamp.RankOf(c);
            var state = c.GetComponent<State>();
            if (rankId.Length == 0 && !state)
            {
                return;
            }
            var rank = rankId.Length > 0 && Elites.Loaded ? Elites.Rank(rankId) : null;
            if (rankId.Length > 0 && rank == null)
            {
                return; // unknown rank or tables not loaded: leave it as it is
            }
            if (!state)
            {
                state = c.gameObject.AddComponent<State>();
            }
            if (!state.ScaleKnown)
            {
                state.OriginalScale = c.transform.localScale;
                state.ScaleKnown = true;
            }
            if (!state.SizeKnown)
            {
                Measure(c, state);
            }
            if (state.Rank == rankId)
            {
                return;
            }
            state.Rank = rankId;
            c.transform.localScale = rank == null ? state.OriginalScale : state.OriginalScale * (float)rank.SizeX;
            if (state.Glow)
            {
                Object.Destroy(state.Glow);
                state.Glow = null;
            }
            if (rank != null)
            {
                state.Glow = BuildGlow(c, state, EliteLookRules.GlowHex(rankId, rank.Colour));
            }
        }

        /// <summary>The creature's height and radius from its renderers (before our own look is on it), at its original scale.</summary>
        private static void Measure(Character c, State state)
        {
            state.SizeKnown = true;
            bool any = false;
            var bounds = new Bounds(c.transform.position, Vector3.zero);
            foreach (var renderer in c.GetComponentsInChildren<Renderer>(false))
            {
                if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                {
                    continue;
                }
                if (!any)
                {
                    bounds = renderer.bounds;
                    any = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            if (any && bounds.size.y > 0.1f)
            {
                state.Height = bounds.size.y;
                state.Radius = Mathf.Max(0.3f, Mathf.Max(bounds.extents.x, bounds.extents.z));
            }
        }

        private static GameObject BuildGlow(Character c, State state, string hex)
        {
            Color color = Color.white;
            if (EliteLookRules.TryParseHex(hex, out int r, out int g, out int b, out int a))
            {
                color = new Color(r / 255f, g / 255f, b / 255f, 1f);
            }
            var glow = new GameObject(GlowName);
            glow.SetActive(false);
            glow.transform.SetParent(c.transform, false);
            // The glow keeps its measured world size whatever the creature's own scale is (the sizes were measured before the rank's scale).
            float inverse = 1f / Mathf.Max(0.01f, Mathf.Abs(c.transform.lossyScale.y));
            glow.transform.localScale = Vector3.one * inverse;
            glow.transform.localPosition = new Vector3(0f, state.Height * 0.5f * inverse, 0f);

            var light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = (float)EliteLookRules.LightRange(state.Height);
            light.intensity = LightIntensity;
            light.shadows = LightShadows.None;

            var material = ParticleMaterial();
            if (material)
            {
                var particles = glow.AddComponent<ParticleSystem>();
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = particles.main;
                main.loop = true;
                main.playOnAwake = true;
                main.startLifetime = ParticleLifetime;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(ParticleSize * 0.6f, ParticleSize * Mathf.Clamp(state.Height * 0.5f, 0.6f, 2f));
                main.startColor = new Color(color.r, color.g, color.b, 0.6f);
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.maxParticles = ParticleMax;
                main.gravityModifier = 0f;
                var emission = particles.emission;
                emission.rateOverTime = ParticleRate;
                var shape = particles.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = state.Radius * 0.9f;
                var velocity = particles.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.Local;
                velocity.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                velocity.y = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                var fade = particles.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0f, 1f) });
                fade.color = gradient;
                var particleRenderer = glow.GetComponent<ParticleSystemRenderer>();
                particleRenderer.sharedMaterial = material;
                particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
                particleRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                particleRenderer.receiveShadows = false;
            }
            glow.SetActive(true);
            return glow;
        }

        /// <summary>An additive material with a soft round dot, made once; null when no particle shader exists (the light alone remains).</summary>
        private static Material ParticleMaterial()
        {
            if (s_particleMaterial || s_noParticleMaterial)
            {
                return s_particleMaterial;
            }
            foreach (string name in new[] { "Legacy Shaders/Particles/Additive", "Particles/Standard Unlit", "Sprites/Default" })
            {
                var shader = Shader.Find(name);
                if (!shader)
                {
                    continue;
                }
                var material = new Material(shader);
                material.mainTexture = SoftTexture();
                if (material.HasProperty("_TintColor"))
                {
                    material.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f));
                }
                s_particleMaterial = material;
                return material;
            }
            s_noParticleMaterial = true;
            return null;
        }

        /// <summary>A 32 x 32 white dot fading to nothing at its edge.</summary>
        private static Texture2D SoftTexture()
        {
            if (s_softTexture)
            {
                return s_softTexture;
            }
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    float a = d * d;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            texture.SetPixels(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply();
            s_softTexture = texture;
            return texture;
        }

        /// <summary>
        ///     Gives a creature that loads with a rank on its ZDO (another player's stamp, or a reload) its look. Does
        ///     nothing for creatures without a rank, so it costs one ZDO read per creature.
        ///     Game: <c>Character.Awake</c>, Character.cs; postfix, cannot skip the original, default priority.
        /// </summary>
        [HarmonyPatch(typeof(Character), nameof(Character.Awake))]
        private static class ApplyOnLoad
        {
            private static void Postfix(Character __instance)
            {
                Safe.Run("show a champion or elite's size and glow", () =>
                {
                    if (__instance && EliteStamp.IsRanked(__instance))
                    {
                        Refresh(__instance);
                    }
                });
            }
        }
    }
}
