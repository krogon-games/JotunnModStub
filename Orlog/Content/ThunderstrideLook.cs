using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Thunderstride's look on every player's game (Krogon, 2026-12-05, decisions 8 and 9 of
    ///     <c>docs/handoffs/claude-lucid-dijkstra-5b9f7u.md</c>): the dasher vanishes for the dash; a blue-white bolt streaks
    ///     along the line (a light and a short jagged streak at its head) and leaves a crackling trail that fades over about
    ///     half a second; the dasher reappears in a lightning burst at the far end (the Dundr staff's impact, its flash and
    ///     thunder, without its camera shake, plus a flash of light). For show only; no camera shake.
    ///     <para>
    ///         The dasher's game sends the planned points and the time to everyone (<c>Orlog_Stride</c>, a routed message);
    ///         each game draws it along the same points at the same pace, so it looks smooth to others instead of a jumpy
    ///         slide (the game's own position sync still moves the player, hidden meanwhile). Engine parts only (lines and
    ///         lights), like the other looks.
    ///     </para>
    /// </summary>
    internal sealed class ThunderstrideLook : MonoBehaviour
    {
        private const string Rpc = "Orlog_Stride";
        private static readonly Color BoltBlue = new Color(0.6f, 0.8f, 1f);
        private const float TrailFade = 0.5f;
        private const float FlickerEvery = 0.04f;
        private const float Lift = 1f;
        private const int MaxPoints = 120;
        /// <summary>
        ///     On other players' games the dasher is shown again this much after the bolt arrives: the game's position sync
        ///     lags behind, and shown at once they'd flash into view partway along the line.
        /// </summary>
        private const float OthersShowDelay = 0.2f;

        private readonly List<Vector3> m_points = new List<Vector3>();
        private float m_duration;
        private float m_born;
        private Player m_player;
        private readonly List<Renderer> m_hidden = new List<Renderer>();
        private LineRenderer m_trail;
        private LineRenderer m_head;
        private Light m_light;
        private float m_nextFlicker;
        private bool m_arrived;

        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                Safe.Run("register Thunderstride's message", () => ZRoutedRpc.instance.Register<ZPackage>(Rpc, RPC_Stride));
            }
        }

        /// <summary>From the dasher's game: everyone (this game too) draws the dash along these points.</summary>
        public static void Send(Player player, List<Vector3> points, float duration)
        {
            if (ZRoutedRpc.instance == null || !player || points.Count < 2)
            {
                Make(player, points, duration);
                return;
            }
            var package = new ZPackage();
            package.Write(player.GetZDOID());
            package.Write(duration);
            // At most MaxPoints, evenly picked (a 12 m dash at 0.25 m has 49).
            int count = Mathf.Min(points.Count, MaxPoints);
            package.Write(count);
            for (int i = 0; i < count; i++)
            {
                int at = count == points.Count ? i : Mathf.RoundToInt(i * (points.Count - 1) / (float)(count - 1));
                package.Write(points[at]);
            }
            ZRoutedRpc.instance.InvokeRoutedRPC(ZRoutedRpc.Everybody, Rpc, package);
        }

        private static void RPC_Stride(long sender, ZPackage package)
        {
            Safe.Run("show Thunderstride", () =>
            {
                var id = package.ReadZDOID();
                float duration = package.ReadSingle();
                int count = package.ReadInt();
                var points = new List<Vector3>(count);
                for (int i = 0; i < count; i++)
                {
                    points.Add(package.ReadVector3());
                }
                var go = ZNetScene.instance ? ZNetScene.instance.FindInstance(id) : null;
                Make(go ? go.GetComponent<Player>() : null, points, duration);
            });
        }

        private static void Make(Player player, List<Vector3> points, float duration)
        {
            if (points == null || points.Count < 2)
            {
                return;
            }
            var go = new GameObject("Orlog_Thunderstride");
            go.transform.position = points[0];
            go.AddComponent<ThunderstrideLook>().Begin(player, points, duration);
        }

        private void Begin(Player player, List<Vector3> points, float duration)
        {
            m_points.AddRange(points);
            m_duration = Mathf.Max(0.02f, duration);
            m_born = Time.time;
            m_player = player;
            Hide(true);
            var material = BowSkills.ForkLine.Material();
            if (material)
            {
                m_trail = Line(material, 0.28f, 0.08f, "Orlog_StrideTrail");
                m_head = Line(material, 0.45f, 0.12f, "Orlog_StrideHead");
            }
            m_light = gameObject.AddComponent<Light>();
            m_light.type = LightType.Point;
            m_light.color = BoltBlue;
            m_light.range = 8f;
            m_light.intensity = 6f;
            // A crack where the bolt leaves.
            BowSkills.ForkLine.Flash(points[0] + Vector3.up * Lift);
            Draw(0f);
        }

        private LineRenderer Line(Material material, float start, float end, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.useWorldSpace = true;
            line.startWidth = start;
            line.endWidth = end;
            line.startColor = Color.white;
            line.endColor = BoltBlue;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        /// <summary>The dasher's own model and gear hidden for the dash (decision 8: "you vanish"), then shown again.</summary>
        private void Hide(bool hide)
        {
            if (hide)
            {
                if (!m_player || !m_player.m_visual)
                {
                    return;
                }
                foreach (var r in m_player.m_visual.GetComponentsInChildren<Renderer>())
                {
                    if (r && r.enabled)
                    {
                        r.enabled = false;
                        m_hidden.Add(r);
                    }
                }
                return;
            }
            foreach (var r in m_hidden)
            {
                if (r)
                {
                    r.enabled = true;
                }
            }
            m_hidden.Clear();
        }

        private Vector3 At(float t)
        {
            float f = Mathf.Clamp01(t) * (m_points.Count - 1);
            int i = Mathf.Min(m_points.Count - 2, Mathf.FloorToInt(f));
            return Vector3.Lerp(m_points[i], m_points[i + 1], f - i);
        }

        /// <summary>Redraws the trail up to the bolt's head (jagged anew each flicker) and the head's streak.</summary>
        private void Draw(float t)
        {
            Vector3 head = At(t) + Vector3.up * Lift;
            transform.position = head;
            if (m_trail)
            {
                int reached = Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(t) * (m_points.Count - 1)), 0, m_points.Count - 1);
                m_trail.positionCount = reached + 2;
                for (int i = 0; i <= reached; i++)
                {
                    Vector3 p = m_points[i] + Vector3.up * Lift;
                    if (i > 0)
                    {
                        p += Random.insideUnitSphere * 0.18f;
                    }
                    m_trail.SetPosition(i, p);
                }
                m_trail.SetPosition(reached + 1, head);
            }
            if (m_head)
            {
                if (m_arrived)
                {
                    m_head.positionCount = 0;
                }
                else
                {
                    Vector3 back = At(Mathf.Max(0f, t - 1.5f / Mathf.Max(0.5f, Length()))) + Vector3.up * Lift;
                    const int points = 6;
                    m_head.positionCount = points;
                    for (int i = 0; i < points; i++)
                    {
                        Vector3 p = Vector3.Lerp(head, back, i / (points - 1f));
                        if (i > 0)
                        {
                            p += Random.insideUnitSphere * 0.3f;
                        }
                        m_head.SetPosition(i, p);
                    }
                }
            }
            m_nextFlicker = Time.time + FlickerEvery;
        }

        private float Length()
        {
            float length = 0f;
            for (int i = 1; i < m_points.Count; i++)
            {
                length += Vector3.Distance(m_points[i - 1], m_points[i]);
            }
            return length;
        }

        private void Arrive()
        {
            m_arrived = true;
            if (m_player == Player.m_localPlayer)
            {
                Hide(false);
            }
            Vector3 end = m_points[m_points.Count - 1] + Vector3.up * Lift;
            // The burst: the Dundr staff's impact (flash and thunder, no shake), and a flash of our own.
            BowSkills.LightningEffect(end);
            LightningFury.BurstFlash.Make(end);
        }

        private void Update()
        {
            float t = (Time.time - m_born) / m_duration;
            if (!m_arrived && t >= 1f)
            {
                Arrive();
            }
            if (m_arrived)
            {
                float fade = (Time.time - m_born - m_duration) / TrailFade;
                if (fade >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
                if (m_hidden.Count > 0 && Time.time - m_born - m_duration >= OthersShowDelay)
                {
                    Hide(false);
                }
                float alpha = 1f - fade;
                if (m_trail)
                {
                    m_trail.startColor = new Color(1f, 1f, 1f, alpha);
                    m_trail.endColor = new Color(BoltBlue.r, BoltBlue.g, BoltBlue.b, alpha);
                }
                if (m_light)
                {
                    m_light.intensity = 6f * alpha;
                }
            }
            if (Time.time >= m_nextFlicker)
            {
                Draw(Mathf.Min(1f, t));
            }
        }

        private void OnDestroy()
        {
            // Never leave the dasher invisible.
            Hide(false);
        }
    }
}
