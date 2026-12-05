using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     God's Rebuke's bash: a golden shockwave that radiates out from the shield across the bash's reach (Krogon,
    ///     2026-12-05, decision 27: "the golden shockwave blast as well that radiates out from the shield bash at the end of
    ///     the skill"). Two arcs of the bash's width (120° in front), one at the shield's height and one low along the ground,
    ///     sweep out from the shield to twice the bash's 3 m (gr-10, 2026-12-05) in about a third of a second, a bright edge leading a wider glowing band,
    ///     fading as they go; a gold light travels with them. Engine parts only (lines and a light, as the forks and the ground
    ///     rings), on every game that draws the player (<see cref="RebukeLook" /> starts it from the bash count).
    /// </summary>
    internal sealed class RebukeShockwave : MonoBehaviour
    {
        private static readonly Color Gold = new Color(1f, 0.78f, 0.3f);
        private static readonly Color Bright = new Color(1f, 0.95f, 0.75f);

        /// <summary>The bash's arc and reach (the table's <c>bash_arc_deg</c> and <c>bash_range_m</c>, the same at every rank).</summary>
        public const float ArcDeg = 120f;
        public const float Range = 3f;
        /// <summary>The shockwave is drawn twice the bash's size (Krogon's play-test, 2026-12-05, gr-10: "Too small. scale both shockwaves and double them in size").</summary>
        public const float Scale = 2f;
        private const float Seconds = 0.35f;
        private const float Start = 0.4f;
        private const int Points = 25;

        private Vector3 m_centre;
        private Vector3 m_forward;
        private float m_shieldHeight;
        private float m_born;
        private LineRenderer m_band;
        private LineRenderer m_edge;
        private LineRenderer m_low;
        private Light m_light;

        /// <summary>A shockwave from this player's shield, out along its facing.</summary>
        public static void Spawn(Character player, GameObject shield)
        {
            var material = BowSkills.ForkLine.Material();
            if (!player || !material)
            {
                return;
            }
            var go = new GameObject("Orlog_RebukeShockwave");
            var wave = go.AddComponent<RebukeShockwave>();
            var body = player.transform;
            wave.m_centre = body.position;
            var forward = Vector3.ProjectOnPlane(body.forward, Vector3.up);
            wave.m_forward = forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward;
            float height = shield ? shield.transform.position.y - body.position.y : 1.1f;
            wave.m_shieldHeight = Mathf.Clamp(height, 0.6f, 1.6f);
            wave.m_born = Time.time;
            wave.m_band = wave.Line(material, "band");
            wave.m_edge = wave.Line(material, "edge");
            wave.m_low = wave.Line(material, "low");
            var lightHolder = new GameObject("light");
            lightHolder.transform.SetParent(go.transform, false);
            wave.m_light = lightHolder.AddComponent<Light>();
            wave.m_light.type = LightType.Point;
            wave.m_light.color = Gold;
            wave.m_light.range = 4f * Scale;
            wave.Draw(0f);
        }

        private LineRenderer Line(Material material, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.positionCount = Points;
            line.numCapVertices = 2;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        private void Update()
        {
            float t = (Time.time - m_born) / Seconds;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            try
            {
                Draw(t);
            }
            catch (System.Exception ex)
            {
                Safe.Report("draw God's Rebuke's shockwave", ex);
                Destroy(gameObject);
            }
        }

        private void Draw(float t)
        {
            // Out fast, slowing at the edge; fading as it goes.
            float eased = 1f - (1f - t) * (1f - t);
            float radius = Mathf.Lerp(Start, Range * Scale, eased);
            float fade = Mathf.Pow(1f - t, 1.5f);
            Arc(m_band, radius - 0.24f, m_shieldHeight, Scale * 0.45f * (1f - 0.5f * t), new Color(Gold.r, Gold.g, Gold.b, 0.55f * fade));
            Arc(m_edge, radius, m_shieldHeight, Scale * 0.1f, new Color(Bright.r, Bright.g, Bright.b, 0.95f * fade));
            Arc(m_low, radius * 0.92f, 0.15f, Scale * 0.3f * (1f - 0.5f * t), new Color(Gold.r, Gold.g, Gold.b, 0.4f * fade));
            if (m_light)
            {
                m_light.transform.position = m_centre + m_forward * radius + Vector3.up * m_shieldHeight;
                m_light.intensity = 3f * fade;
            }
        }

        private void Arc(LineRenderer line, float radius, float height, float width, Color colour)
        {
            if (!line)
            {
                return;
            }
            line.startWidth = width;
            line.endWidth = width;
            // Brightest in the middle of the arc, fading at its ends.
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(colour, 0f), new GradientColorKey(colour, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(colour.a, 0.3f), new GradientAlphaKey(colour.a, 0.7f), new GradientAlphaKey(0f, 1f) });
            line.colorGradient = gradient;
            for (int i = 0; i < Points; i++)
            {
                float angle = Mathf.Lerp(-ArcDeg / 2f, ArcDeg / 2f, i / (float)(Points - 1));
                var dir = Quaternion.AngleAxis(angle, Vector3.up) * m_forward;
                line.SetPosition(i, m_centre + dir * Mathf.Max(0.05f, radius) + Vector3.up * height);
            }
        }
    }
}
