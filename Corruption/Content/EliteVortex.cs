using System;
using Corruption.Rules;
using UnityEngine;

namespace Corruption.Content
{
    /// <summary>
    ///     Vortex (<c>pull</c>, value 15 = reach in metres; decisions 6, 36): once a second, a ranked creature whose target is
    ///     a player within its reach, farther than Rán's Hook's stop distance and in line of sight pulls that player towards
    ///     itself at Rán's Hook's pull speed, at most once every <c>cooldown_s</c> (20 s). Numbers: Orlog's
    ///     <c>amazon_skill_values.csv</c> rows <c>RansHook</c> <c>stop_m</c> 2 and <c>pull_mps</c> 20.
    ///     <para>
    ///         Adapted from Orlog's <c>RansHook.cs</c>, which drags a creature a player hooked; here the player is dragged.
    ///         A player moves on their own game, so the creature's owner sends that game one routed message
    ///         (<see cref="Rpc" />: the player, the creature, where it stands, the stop distance, the speed), and there
    ///         <see cref="Pull" /> keeps the game's own knockback (<c>Character.m_pushForce</c>, which gives at least 20 m/s
    ///         along its push) pointed at the creature each physics step until the two are close, something is in the way,
    ///         the player is stuck against a wall, or the time the distance needs at that speed (plus a second) is up.
    ///         Rán's Hook has no sound (only a spray of engine particles), so there is no sound to copy.
    ///     </para>
    /// </summary>
    internal static class EliteVortex
    {
        private const string Rpc = "Corruption_EliteVortex";
        private const float CheckEverySeconds = 1f;

        /// <summary>What blocks the pull's line: the world, not creatures (the same layers Orlog's Shackle Shot reads for trees, plus pieces and terrain).</summary>
        private static int s_blockMask;

        public static void Register()
        {
            if (ZRoutedRpc.instance == null)
            {
                return;
            }
            ZRoutedRpc.instance.Register<ZDOID, ZDOID, Vector3, float, float>(Rpc, RPC_Pull);
        }

        private static int BlockMask()
        {
            if (s_blockMask == 0)
            {
                s_blockMask = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain");
            }
            return s_blockMask;
        }

        /// <summary>Whether nothing of the world stands between the two centres.</summary>
        internal static bool Clear(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from, to, BlockMask());
        }

        /// <summary>On the creature's owner, called by the driver: checks once a second and sends the pull.</summary>
        public static void Tick(Character creature, EliteTracker tracker, double reach, Character target, double now)
        {
            if (now < tracker.NextVortexCheck)
            {
                return;
            }
            tracker.NextVortexCheck = now + CheckEverySeconds;
            if (!(target is Player player) || !player || player.IsDead() || player.IsTeleporting() || !player.m_nview || !player.m_nview.IsValid())
            {
                return;
            }
            if (!EliteModifierRules.CooldownReady(now, tracker.LastVortex, EliteModifiers.CooldownOf(EliteModifierRules.Vortex)))
            {
                return;
            }
            double stop = EliteModifierRules.PullStopDistance(EliteModifierRules.PullStopMetres, creature.GetRadius(), player.GetRadius());
            double distance = Vector3.Distance(creature.transform.position, player.transform.position);
            if (!EliteModifierRules.PullInReach(distance, reach, stop) || !Clear(creature.GetCenterPoint(), player.GetCenterPoint()))
            {
                return;
            }
            tracker.LastVortex = now;
            long owner = player.m_nview.GetZDO().GetOwner();
            Jotunn.Logger.LogInfo($"Vortex: {Utils.GetPrefabName(creature.gameObject)} pulls a player {distance:0.#} m away (reach {reach:0.#} m).");
            ZRoutedRpc.instance.InvokeRoutedRPC(owner, Rpc, player.GetZDOID(), creature.GetZDOID(), creature.transform.position,
                (float)stop, (float)EliteModifierRules.PullSpeed);
        }

        /// <summary>On the pulled player's game: start the pull.</summary>
        private static void RPC_Pull(long sender, ZDOID playerId, ZDOID creatureId, Vector3 at, float stop, float speed)
        {
            Safe.Run("start a Vortex pull", () =>
            {
                if (!EliteModifierRules.PullMessageValid(stop, speed))
                {
                    return;
                }
                var player = Player.m_localPlayer;
                if (!player || player.GetZDOID() != playerId || player.IsDead() || player.IsTeleporting() || player.InCutscene())
                {
                    return;
                }
                Pull.Begin(player, creatureId, at, stop, speed);
            });
        }

        /// <summary>
        ///     A pull in progress on the local player (adapted from Orlog's <c>HookPull</c>): its push points at the creature
        ///     each physics step until it is close, stuck, blocked or out of time.
        /// </summary>
        internal sealed class Pull : MonoBehaviour
        {
            /// <summary>The push force kept on the player: anything above zero gives the game's 20 m/s (Character.AddPushbackForce).</summary>
            private const float Push = 10f;

            private const float CheckEvery = 0.25f;

            private Player m_self;
            private ZDOID m_creatureId;
            private Vector3 m_at;
            private float m_stopDistance;
            private float m_speed;
            private float m_until;
            private float m_lastCheck;
            private float m_lastDistance;

            public static void Begin(Player self, ZDOID creatureId, Vector3 at, float stopDistance, float speed)
            {
                var old = self.GetComponent<Pull>();
                if (old)
                {
                    Destroy(old);
                }
                var pull = self.gameObject.AddComponent<Pull>();
                pull.m_self = self;
                pull.m_creatureId = creatureId;
                pull.m_at = at;
                pull.m_stopDistance = stopDistance;
                pull.m_speed = speed;
                float distance = Flat(at - self.transform.position).magnitude;
                pull.m_until = Time.time + (float)EliteModifierRules.PullMaxSeconds(distance, speed);
                pull.m_lastCheck = Time.time;
                pull.m_lastDistance = distance;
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
                catch (Exception ex)
                {
                    Safe.Report("pull a player with Vortex", ex);
                    End();
                }
            }

            private void Step()
            {
                if (!m_self || m_self.IsDead() || !m_self.m_nview || !m_self.m_nview.IsValid() || !m_self.m_nview.IsOwner())
                {
                    End();
                    return;
                }
                // The creature may have moved or died: follow it while this game can see it, else pull to where it was.
                var go = ZNetScene.instance ? ZNetScene.instance.FindInstance(m_creatureId) : null;
                var creature = go ? go.GetComponent<Character>() : null;
                if (creature && creature.IsDead())
                {
                    End();
                    return;
                }
                Vector3 to = creature ? creature.transform.position : m_at;
                Vector3 toTarget = Flat(to - m_self.transform.position);
                float distance = toTarget.magnitude;
                if (distance <= m_stopDistance || Time.time > m_until)
                {
                    End();
                    return;
                }
                if (Time.time - m_lastCheck >= CheckEvery)
                {
                    bool stuck = EliteModifierRules.PullStuck(m_lastDistance - distance, Time.time - m_lastCheck, m_speed);
                    // No pull through walls: something between the two ends it.
                    bool blocked = creature && !EliteVortex.Clear(creature.GetCenterPoint(), m_self.GetCenterPoint());
                    if (stuck || blocked)
                    {
                        End();
                        return;
                    }
                    m_lastCheck = Time.time;
                    m_lastDistance = distance;
                }
                m_self.m_pushForce = toTarget / distance * Push;
            }

            private void End()
            {
                if (m_self)
                {
                    m_self.m_pushForce = Vector3.zero;
                }
                Destroy(this);
            }
        }
    }
}
