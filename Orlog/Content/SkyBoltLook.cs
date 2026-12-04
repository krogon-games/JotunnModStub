using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The bolt from the sky onto Lightning Bolt's stuck ghost (Krogon, 2026-11-29, decisions 7-8 of
    ///     <c>docs/handoffs/claude-trusting-tesla-f8nozb.md</c>; <c>docs/images/lightning_skills_preview.png</c>), drawn on every
    ///     player's game by <see cref="GhostSpearLook" />: a thick, jagged white-and-blue bolt from high above with side
    ///     branches, flickering for a moment; a bright flash of light; a dark scorch on the ground that fades over a few
    ///     seconds; and a short camera shake for players within <see cref="ActiveSkillRules.SkyStrikeShakeRange" /> (the only skill effect of ours that shakes, decision 28). Engine
    ///     parts only (lines, a light, one particle), like the other looks; the thunder is the game's own staff impact
    ///     (<see cref="SkyStrike" />).
    /// </summary>
    internal sealed class SkyBoltLook : MonoBehaviour
    {
        private static readonly Color BoltBlue = new Color(0.6f, 0.78f, 1f);
        private const float BoltSeconds = 0.35f;
        private const float FlashSeconds = 0.6f;
        private const float ScorchSeconds = 4f;
        private const float Height = 60f;
        private const int Points = 22;
        private const int Branches = 4;
        /// <summary>
        ///     The shake's strength. The game fades a shake by 1 a second and turns the camera by strength³ degrees, scaled down with
        ///     distance (GameCamera.AddShake/UpdateCameraShake). 1.5 was about a 1° wobble a few metres away, "super weak" (Krogon,
        ///     2026-12-04); 2.5 is about 6°, fading over about 2 s. <c>orlog_strikeshake</c> tries others this session.
        /// </summary>
        public static float ShakeStrength = ActiveSkillRules.SkyStrikeShakeStrength;

        private LineRenderer m_main;
        private LineRenderer[] m_branches;
        private Light m_light;
        private Vector3 m_point;
        private float m_born;
        private float m_nextFlicker;

        public static void Make(Vector3 point)
        {
            var go = new GameObject("Orlog_SkyBolt");
            go.transform.position = point;
            go.AddComponent<SkyBoltLook>().Begin(point);
        }

        private void Begin(Vector3 point)
        {
            m_point = point;
            m_born = Time.time;
            var material = BowSkills.ForkLine.Material();
            if (material)
            {
                m_main = Line(material, 0.7f, 0.3f);
                m_branches = new LineRenderer[Branches];
                for (int i = 0; i < Branches; i++)
                {
                    m_branches[i] = Line(material, 0.15f, 0.04f);
                }
                Flicker();
                Scorch(GhostSpearLook.SoftMaterial() ?? material);
            }
            m_light = gameObject.AddComponent<Light>();
            m_light.type = LightType.Point;
            m_light.color = BoltBlue;
            m_light.range = 25f;
            m_light.intensity = 10f;
            // The strike shakes the camera of players close to it (decision 8). Removed with every other skill shake on
            // 2026-12-04, then put back for the strike alone the same day (decision 28: "it deminishes the feeling of weigh of
            // the skill").
            if (GameCamera.instance)
            {
                GameCamera.instance.AddShake(point, ActiveSkillRules.SkyStrikeShakeRange, ShakeStrength, false);
                Jotunn.Logger.LogInfo($"Orlog: sky strike shake: strength {ShakeStrength:0.##} within {ActiveSkillRules.SkyStrikeShakeRange:0} m.");
            }
        }

        private LineRenderer Line(Material material, float start, float end)
        {
            var go = new GameObject("Orlog_SkyBoltLine");
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.startWidth = start;
            line.endWidth = end;
            line.startColor = BoltBlue;
            line.endColor = Color.white;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        /// <summary>Redraws the bolt's jagged path and branches (a few times while it lasts, so it flickers).</summary>
        private void Flicker()
        {
            if (!m_main)
            {
                return;
            }
            Vector3 top = m_point + Vector3.up * Height + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
            m_main.positionCount = Points;
            var path = new Vector3[Points];
            for (int i = 0; i < Points; i++)
            {
                float f = i / (Points - 1f);
                Vector3 p = Vector3.Lerp(top, m_point, f);
                if (i > 0 && i < Points - 1)
                {
                    p += new Vector3(Random.Range(-1.2f, 1.2f), 0f, Random.Range(-1.2f, 1.2f)) * (1f - f * 0.6f);
                }
                path[i] = p;
                m_main.SetPosition(i, p);
            }
            for (int b = 0; m_branches != null && b < m_branches.Length; b++)
            {
                var line = m_branches[b];
                if (!line)
                {
                    continue;
                }
                Vector3 from = path[Random.Range(2, Points - 4)];
                Vector3 dir = new Vector3(Random.Range(-1f, 1f), -Random.Range(0.6f, 1.2f), Random.Range(-1f, 1f)).normalized;
                line.positionCount = 5;
                for (int k = 0; k < 5; k++)
                {
                    line.SetPosition(k, from + dir * (k * 1.6f) + Random.insideUnitSphere * 0.3f);
                }
            }
            m_nextFlicker = Time.time + 0.06f;
        }

        /// <summary>A dark, soft scorch on the ground under the strike, fading out (decision 7).</summary>
        private void Scorch(Material material)
        {
            Vector3 ground = m_point;
            if (Physics.Raycast(m_point + Vector3.up * 0.5f, Vector3.down, out var hit, 30f, LayerMask.GetMask("terrain", "static_solid", "Default", "piece")))
            {
                ground = hit.point;
            }
            var go = new GameObject("Orlog_Scorch");
            go.transform.SetParent(transform, false);
            go.transform.position = ground + Vector3.up * 0.05f;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = ScorchSeconds;
            main.startSpeed = 0f;
            main.startSize = 3.5f;
            main.startColor = new Color(0.05f, 0.04f, 0.03f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 1;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colour.color = fade;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        private void Update()
        {
            float age = Time.time - m_born;
            if (age >= ScorchSeconds)
            {
                Destroy(gameObject);
                return;
            }
            if (age < BoltSeconds)
            {
                if (Time.time >= m_nextFlicker)
                {
                    Flicker();
                }
            }
            else if (m_main && m_main.enabled)
            {
                m_main.enabled = false;
                foreach (var line in m_branches)
                {
                    if (line)
                    {
                        line.enabled = false;
                    }
                }
            }
            if (m_light)
            {
                m_light.intensity = age < FlashSeconds ? 10f * (1f - age / FlashSeconds) : 0f;
                if (age >= FlashSeconds)
                {
                    Destroy(m_light);
                }
            }
        }
    }
}
