using HarmonyLib;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Rán's Hook (roadmap C6, #41; Krogon, 2026-11-28, <c>docs/handoffs/claude-friendly-feynman-wfriwf.md</c>, decisions
    ///     17-26), in Poison Javelin's place on the spear tab. A sea-green ghost javelin on the throw's arc
    ///     (<see cref="Javelins" />) hits for 75% → 200% of the throw; a creature it hits within the hook's reach (15 → 50 m)
    ///     is dragged to about 2 m in front of the thrower and stunned for 1.2 s (Shackle Shot's stun, doubled after the play-test of 2026-11-30); a boss pulls the
    ///     thrower to it instead.
    ///     <para>
    ///         The drag: the game's own knockback (<c>Character.AddPushbackForce</c>, Character.cs:1888) gives a character
    ///         at least 20 m/s along its push while its push force lasts, so the pull keeps the push pointed at the thrower
    ///         each physics step until the two are close, the creature is stuck (a wall, tree or rock: decision 23) or time
    ///         runs out. A creature moves on the game that runs it, so the thrower's game sends that game one message
    ///         (<see cref="Rpc" />: the creature, the thrower and the numbers), as Orlog's XP message does; there the
    ///         creature is held with Shackle Shot's stun while it is dragged and for 0.6 s after. A boss pulls the thrower on
    ///         the thrower's own game.
    ///     </para>
    ///     <para>
    ///         The look: the ghost (a networked prefab) shows sea-green on every game; the line back to the hand, the
    ///         spray and the stun swirls are drawn on the thrower's game only, like Shackle Shot's rope and swirls.
    ///     </para>
    /// </summary>
    internal static class RansHook
    {
        public const string Id = ActiveSkillRules.RansHookId;
        private const string Rpc = "Orlog_RansHook";

        [HarmonyPatch(typeof(Game), nameof(Game.Start))]
        private static class RegisterRpc
        {
            private static void Postfix()
            {
                Safe.Run("register Rán's Hook's message", () => ZRoutedRpc.instance.Register<ZPackage>(Rpc, RPC_Hook));
            }
        }

        /// <summary>The ghost hook has left the hand (thrower's game): its line follows it.</summary>
        public static void Thrown(Projectile projectile, BowSkills.ShotTag tag)
        {
            HookLook.Follow(projectile);
        }

        /// <summary>The ghost hook struck something (from <c>Projectile.OnHit</c>, on the thrower's game).</summary>
        public static void Hit(Character owner, BowSkills.ShotTag tag, Character struck, Vector3 point)
        {
            if (!owner || owner != Player.m_localPlayer)
            {
                return;
            }
            HookLook.Spray(point, 26);
            if (!struck || struck == owner || struck.IsPlayer() || struck.IsDead() || !BaseAI.IsEnemy(owner, struck))
            {
                Jotunn.Logger.LogInfo("Orlog: Rán's Hook hit no living enemy: no pull.");
                HookLook.Release();
                return;
            }
            var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
            if (v == null)
            {
                return;
            }
            float reach = v.Get(Id, "reach_m", tag.Level);
            float stop = v.Get(Id, "stop_m", tag.Level);
            float speed = v.Get(Id, "pull_mps", tag.Level);
            float stun = v.Get(Id, "stun_s", tag.Level);
            float distance = Vector3.Distance(owner.transform.position, struck.transform.position);
            if (!ActiveSkillRules.HookInReach(distance, reach))
            {
                Jotunn.Logger.LogInfo($"Orlog: Rán's Hook (rank {tag.Level}) hit {struck.m_name} {distance:0.#} m away, past its {reach:0} m reach: no pull.");
                HookLook.Release();
                return;
            }
            float seconds = ActiveSkillRules.HookMaxSeconds(distance, speed);
            if (struck.IsBoss())
            {
                // Decision 18: a boss pulls the thrower to it; no stun.
                HookPull.Begin(owner, struck, stop, speed, 0f);
                HookLook.Attach(struck, true, stop, 0f, seconds);
                Jotunn.Logger.LogInfo($"Orlog: Rán's Hook (rank {tag.Level}) caught {struck.m_name} (boss) {distance:0.#} m away: it pulls you to it.");
                return;
            }
            var zdo = struck.m_nview ? struck.m_nview.GetZDO() : null;
            if (zdo == null || ZRoutedRpc.instance == null)
            {
                return;
            }
            var package = new ZPackage();
            package.Write(struck.GetZDOID());
            package.Write(owner.GetZDOID());
            package.Write(stop);
            package.Write(speed);
            package.Write(stun);
            ZRoutedRpc.instance.InvokeRoutedRPC(zdo.GetOwner(), Rpc, package);
            HookLook.Attach(struck, false, stop, stun, seconds);
            Jotunn.Logger.LogInfo($"Orlog: Rán's Hook (rank {tag.Level}) caught {struck.m_name} {distance:0.#} m away (reach {reach:0} m): dragging it in, " +
                                  $"stun {stun:0.#} s.");
        }

        /// <summary>On the game that runs the creature: drag it to the thrower.</summary>
        private static void RPC_Hook(long sender, ZPackage package)
        {
            Safe.Run("drag a creature with Rán's Hook", () =>
            {
                var creatureId = package.ReadZDOID();
                var throwerId = package.ReadZDOID();
                float stop = package.ReadSingle();
                float speed = package.ReadSingle();
                float stun = package.ReadSingle();
                var creatureObject = ZNetScene.instance ? ZNetScene.instance.FindInstance(creatureId) : null;
                var throwerObject = ZNetScene.instance ? ZNetScene.instance.FindInstance(throwerId) : null;
                var creature = creatureObject ? creatureObject.GetComponent<Character>() : null;
                var thrower = throwerObject ? throwerObject.GetComponent<Character>() : null;
                if (!creature || !thrower || !creature.m_nview || !creature.m_nview.IsOwner() || creature.IsDead())
                {
                    Jotunn.Logger.LogInfo("Orlog: Rán's Hook's pull arrived for a creature or thrower this game doesn't run or see: no pull.");
                    return;
                }
                HookPull.Begin(creature, thrower, stop, speed, stun);
            });
        }
    }

    /// <summary>
    ///     A pull in progress, on the character being moved (on the game that runs it): its push points at the target
    ///     each physics step until it is close, stuck or out of time.
    /// </summary>
    internal sealed class HookPull : MonoBehaviour
    {
        /// <summary>The push force kept on the character: anything above zero gives the game's 20 m/s (Character.AddPushbackForce).</summary>
        private const float Push = 10f;
        private const float CheckEvery = 0.25f;

        private Character m_self;
        private Character m_target;
        private float m_stop;
        private float m_speed;
        private float m_stun;
        private float m_until;
        private float m_lastCheck;
        private float m_lastDistance;
        private bool m_holds;

        public static void Begin(Character self, Character target, float stop, float speed, float stun)
        {
            var old = self.GetComponent<HookPull>();
            if (old)
            {
                Destroy(old);
            }
            var pull = self.gameObject.AddComponent<HookPull>();
            pull.m_self = self;
            pull.m_target = target;
            pull.m_stop = stop;
            pull.m_speed = speed;
            pull.m_stun = stun;
            float distance = Flat(target.transform.position - self.transform.position).magnitude;
            float seconds = ActiveSkillRules.HookMaxSeconds(distance, speed);
            pull.m_until = Time.time + seconds;
            pull.m_lastCheck = Time.time;
            pull.m_lastDistance = distance;
            if (!(self is Player))
            {
                // Held while dragged (Shackle Shot's stun: no walking away, no attacks), then the arrival stun.
                pull.m_holds = true;
                self.GetSEMan()?.AddStatusEffect(ShackleShot.StunHash, true, 0, seconds + 0.5f);
            }
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private void FixedUpdate()
        {
            try
            {
                Step();
            }
            catch (System.Exception ex)
            {
                Safe.Report("pull with Rán's Hook", ex);
                End(false);
            }
        }

        private void Step()
        {
            if (!m_self || !m_target || m_self.IsDead() || !m_self.m_nview || !m_self.m_nview.IsValid() || !m_self.m_nview.IsOwner())
            {
                End(false);
                return;
            }
            Vector3 toTarget = Flat(m_target.transform.position - m_self.transform.position);
            float distance = toTarget.magnitude;
            if (distance <= ActiveSkillRules.HookStopDistance(m_stop, m_self.GetRadius(), m_target.GetRadius()) || Time.time > m_until)
            {
                End(true);
                return;
            }
            if (Time.time - m_lastCheck >= CheckEvery)
            {
                if (ActiveSkillRules.HookStuck(m_lastDistance - distance, Time.time - m_lastCheck, m_speed))
                {
                    Jotunn.Logger.LogInfo($"Orlog: Rán's Hook's pull of {m_self.m_name} stopped against something, {distance:0.#} m away.");
                    End(true);
                    return;
                }
                m_lastCheck = Time.time;
                m_lastDistance = distance;
            }
            m_self.m_pushForce = toTarget / distance * Push;
        }

        private void End(bool stun)
        {
            if (m_self)
            {
                m_self.m_pushForce = Vector3.zero;
                var seman = m_self.GetSEMan();
                if (m_holds && seman != null)
                {
                    if (stun && m_stun > 0f)
                    {
                        seman.AddStatusEffect(ShackleShot.StunHash, true, 0, m_stun);
                    }
                    else
                    {
                        seman.RemoveStatusEffect(ShackleShot.StunHash, true);
                    }
                }
            }
            m_holds = false;
            Destroy(this);
        }
    }

    /// <summary>Rán's Hook's line back to the hand, its spray and the arrival swirls, on the thrower's game.</summary>
    internal sealed class HookLook : MonoBehaviour
    {
        private const int Points = 14;
        private static readonly Color SprayColour = new Color(0.75f, 0.92f, 1f);
        private static HookLook s_current;

        private Player m_thrower;
        private Projectile m_spear;
        private Character m_struck;
        private bool m_pullsThrower;
        private float m_stop;
        private float m_stun;
        private float m_until;
        private float m_nextSpray;
        private float m_releaseAt = -1f;
        private LineRenderer m_line;

        public static void Follow(Projectile spear)
        {
            if (s_current)
            {
                Destroy(s_current.gameObject);
            }
            var go = new GameObject("Orlog_RansHookLine");
            s_current = go.AddComponent<HookLook>();
            s_current.m_thrower = Player.m_localPlayer;
            s_current.m_spear = spear;
            s_current.m_until = Time.time + 6f;
            var material = BowSkills.ForkLine.Material();
            if (material)
            {
                var line = go.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.useWorldSpace = true;
                line.positionCount = Points;
                line.widthMultiplier = 0.035f;
                Color sea = GhostSpearLook.SeaColour;
                line.startColor = new Color(sea.r, sea.g, sea.b, 0.9f);
                line.endColor = new Color(sea.r * 0.8f + 0.2f, sea.g * 0.8f + 0.2f, sea.b * 0.8f + 0.2f, 0.9f);
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                line.receiveShadows = false;
                s_current.m_line = line;
            }
        }

        /// <summary>The hook caught a creature: the line runs to it until the pull ends.</summary>
        public static void Attach(Character struck, bool pullsThrower, float stop, float stun, float seconds)
        {
            if (!s_current)
            {
                Follow(null);
            }
            s_current.m_spear = null;
            s_current.m_struck = struck;
            s_current.m_pullsThrower = pullsThrower;
            s_current.m_stop = stop;
            s_current.m_stun = stun;
            s_current.m_until = Time.time + seconds;
        }

        /// <summary>Nothing to pull: the line goes slack and vanishes.</summary>
        public static void Release()
        {
            if (s_current)
            {
                s_current.m_spear = null;
                s_current.m_releaseAt = Time.time;
            }
        }

        /// <summary>A little water spray (engine particles), where the hook hits and along the drag.</summary>
        public static void Spray(Vector3 point, int drops)
        {
            var soft = GhostSpearLook.SoftMaterial() ?? BowSkills.ForkLine.Material();
            if (!soft)
            {
                return;
            }
            var go = new GameObject("Orlog_HookSpray");
            go.transform.position = point;
            var spray = go.AddComponent<ParticleSystem>();
            spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = spray.main;
            main.loop = false;
            main.duration = 0.1f;
            main.startLifetime = 0.5f;
            main.startSpeed = 3f;
            main.startSize = 0.08f;
            main.gravityModifier = 1.2f;
            main.startColor = new Color(SprayColour.r, SprayColour.g, SprayColour.b, 0.85f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 60;
            var emission = spray.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)drops) });
            var shape = spray.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 0.15f;
            go.transform.rotation = Quaternion.LookRotation(Vector3.up);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = soft;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            spray.Play();
            Destroy(go, 1.2f);
        }

        private void LateUpdate()
        {
            try
            {
                Draw();
            }
            catch (System.Exception ex)
            {
                Safe.Report("draw Rán's Hook's line", ex);
                Destroy(gameObject);
            }
        }

        private void Draw()
        {
            bool released = m_releaseAt >= 0f && Time.time - m_releaseAt > 0.3f;
            if (!m_thrower || released || Time.time > m_until || (!m_spear && !m_struck && m_releaseAt < 0f) || (m_struck && m_struck.IsDead()))
            {
                Destroy(gameObject);
                return;
            }
            var vis = m_thrower.GetComponent<VisEquipment>();
            Vector3 hand = vis && vis.m_rightHand ? vis.m_rightHand.position : m_thrower.GetCenterPoint();
            Vector3 end = m_spear ? m_spear.transform.position : m_struck ? m_struck.GetCenterPoint() : hand;
            if (m_struck)
            {
                float stopAt = ActiveSkillRules.HookStopDistance(m_stop, m_thrower.GetRadius(), m_struck.GetRadius()) + 0.6f;
                Vector3 apart = m_struck.transform.position - m_thrower.transform.position;
                apart.y = 0f;
                if (apart.magnitude <= stopAt)
                {
                    // Arrived: the swirls of the 0.6 s stun (not on a boss), and the line goes.
                    if (!m_pullsThrower && m_stun > 0f)
                    {
                        ShackleShot.ShackleLook.Show(m_struck, null, null, m_stun);
                    }
                    Destroy(gameObject);
                    return;
                }
                if (Time.time >= m_nextSpray)
                {
                    m_nextSpray = Time.time + 0.12f;
                    var feet = m_pullsThrower ? m_thrower.transform.position : m_struck.transform.position;
                    Spray(feet + Vector3.up * 0.1f, 6);
                }
            }
            if (!m_line)
            {
                return;
            }
            // A slack line sags; a taut one (pulling) is nearly straight.
            float sag = m_struck ? 0.05f : m_spear ? 0.25f : 0.6f;
            for (int i = 0; i < Points; i++)
            {
                float t = i / (Points - 1f);
                m_line.SetPosition(i, Vector3.Lerp(hand, end, t) + Vector3.down * (sag * 4f * t * (1f - t) * Mathf.Min(1f, Vector3.Distance(hand, end) / 5f)));
            }
        }

        private void OnDestroy()
        {
            if (s_current == this)
            {
                s_current = null;
            }
        }
    }
}
