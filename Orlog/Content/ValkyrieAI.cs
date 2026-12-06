using System.Collections.Generic;
using HarmonyLib;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     The Valkyrie's brain (Krogon, 2026-12-06, <c>docs/handoffs/claude-great-newton-ikhpot.md</c>), on her owner's game
    ///     only (the game's rule: a creature's owner runs it). It keeps the game's creature movement (paths, running,
    ///     swimming) from <see cref="MonsterAI" /> but decides for itself:
    ///     <list type="bullet">
    ///         <item>whom to fight (decisions 6 and 17, <see cref="ValkyrieRules.Engages" />, <see cref="ValkyrieRules.TargetScore" />):
    ///         creatures hostile to players, never harmless animals, tames, players or buildings; an attacker of her owner
    ///         first, then one attacking her, then the nearest; alert creatures within 20 m of her owner, unaware ones only
    ///         within 8 m; one she can't reach is left for 10 s;</item>
    ///         <item>her leash (decision 17): never past 40 m from her owner; outside it she drops the fight and runs back;</item>
    ///         <item>idle (decision 17): she roams within 8 m of her owner, walking to a spot and waiting; once they are 12 m
    ///         off she follows, running when far, until she is close and they have stopped;</item>
    ///         <item>fighting with her weapon's own attacks (decision 7): a spear's thrust in reach; a bow drawn to full as a
    ///         player draws it (the game draws bows only for players), shot on an arc that reaches the target; a crossbow
    ///         reloaded between shots with the player's reload, as long as her owner's reload would take; with a bow or
    ///         crossbow she backs off from a creature at her within 4 m;</item>
    ///         <item>her taunt (decisions 5 and 17): ready every 15 s, used to pull a creature off her owner, into a crowd of
    ///         three or more, or at a boss (<see cref="ValkyrieSummon.Taunt" />).</item>
    ///     </list>
    /// </summary>
    internal sealed class ValkyrieAI : MonsterAI
    {
        /// <summary>A short breath between melee attacks, so she fights at a person's pace rather than a machine's.</summary>
        private const float MeleePause = 0.25f;
        /// <summary>And between shots, after the draw or the reload.</summary>
        private const float ShotPause = 0.2f;
        /// <summary>Farthest she shoots from: the edge of her fighting area (decision 6's 20 m around her owner, either side).</summary>
        private const float ShootReach = 30f;
        /// <summary>How often she looks for a new target.</summary>
        private const float PickEvery = 0.5f;
        /// <summary>How far (degrees) she may face away from her target and still strike.</summary>
        private const float StrikeAngle = 25f;

        /// <summary>Close enough to her owner to stop following (decision 17).</summary>
        private const float CloseEnough = 5f;
        /// <summary>Farther than this from her owner, she runs rather than walks to catch up.</summary>
        private const float RunFrom = 10f;
        /// <summary>Her owner has stood this long before she starts roaming again after a follow.</summary>
        private const float OwnerStillSeconds = 2f;
        /// <summary>A roaming pause at each spot, and the most time she gives a walk to a spot.</summary>
        private const float RoamPauseMin = 2f;
        private const float RoamPauseMax = 6f;
        private const float RoamWalkAllowance = 6f;
        /// <summary>A spear can't reach a creature this far above her feet.</summary>
        private const float MeleeHeight = 2.5f;
        /// <summary>No hit or shot on her target for this long: she gives up on it for <see cref="GiveUpSeconds" />.</summary>
        private const float StuckMelee = 8f;
        private const float StuckRanged = 10f;
        private const float GiveUpSeconds = 10f;

        private readonly Dictionary<Character, float> m_givenUp = new Dictionary<Character, float>();
        private bool m_following;
        private float m_ownerStillFor;
        private Vector3 m_roamPoint;
        private bool m_roamArrived;
        private float m_roamUntil;
        private float m_lastProgress;
        private float m_nextPick;
        private float m_readyAt;
        private float m_lastTaunt = float.MinValue;
        private bool m_drawing;
        private float m_reloadLeft = -1f;
        private string m_reloadAnimation;

        public override bool UpdateAI(float dt)
        {
            if (!m_nview.IsValid())
            {
                return false;
            }
            if (!m_nview.IsOwner())
            {
                m_alerted = m_nview.GetZDO().GetBool(ZDOVars.s_alert);
                return false;
            }
            m_timeSinceHurt += dt;
            var me = m_character as ValkyrieCharacter;
            var owner = Player.m_localPlayer;
            if (!me || !owner || !me.IsLocalPlayers() || me.IsDead())
            {
                return true;
            }
            Safe.Run("run the Valkyrie", () => Think(me, owner, dt));
            return true;
        }

        private void Think(ValkyrieCharacter me, Player owner, float dt)
        {
            var weapon = me.GetCurrentWeapon();
            var kind = ValkyrieSummon.KindOf(weapon);
            bool ranged = ValkyrieRules.IsRanged(kind);
            Reload(me, weapon, kind, dt);
            float fromOwner = Vector3.Distance(transform.position, owner.transform.position);
            TrackOwnerStill(owner, dt);

            if (Time.time >= m_nextPick)
            {
                m_nextPick = Time.time + PickEvery;
                var picked = Pick(me, owner, ranged);
                if (picked != m_targetCreature)
                {
                    StopDraw(me, weapon);
                    m_lastProgress = Time.time;
                }
                m_targetCreature = picked;
                m_targetStatic = null;
                TryTaunt(me, owner);
            }
            if (m_targetCreature && (m_targetCreature.IsDead() || !BaseAI.IsEnemy(owner, m_targetCreature)))
            {
                m_targetCreature = null;
            }

            var mode = ValkyrieRules.Decide(m_targetCreature && weapon != null, fromOwner, ValkyrieSummon.LeashMetres, ValkyrieSummon.FollowStartMetres,
                m_following, m_ownerStillFor >= OwnerStillSeconds, CloseEnough);
            if (mode != ValkyrieRules.Mode.Fight)
            {
                StopDraw(me, weapon);
                if (IsAlerted())
                {
                    SetAlerted(false);
                }
            }
            switch (mode)
            {
                case ValkyrieRules.Mode.Return:
                    // Outside her leash (decision 17): drop the fight and run back.
                    m_targetCreature = null;
                    m_following = true;
                    MoveTo(dt, owner.transform.position, CloseEnough, true);
                    return;
                case ValkyrieRules.Mode.Follow:
                    m_following = true;
                    m_roamUntil = 0f;
                    MoveTo(dt, owner.transform.position, CloseEnough - 1f, fromOwner > RunFrom);
                    return;
                case ValkyrieRules.Mode.Roam:
                    m_following = false;
                    Roam(owner, dt);
                    return;
            }
            m_following = false;
            Fight(me, owner, weapon, kind, ranged, dt);
        }

        /// <summary>
        ///     Idle (decision 17: "let her roam around a little instead of standing right next to me"): she walks to a spot
        ///     near her owner, waits a few seconds, then picks another.
        /// </summary>
        private void Roam(Player owner, float dt)
        {
            if (Time.time >= m_roamUntil)
            {
                float radius = ValkyrieSummon.RoamMetres;
                var offset = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * Random.Range(Mathf.Min(2f, radius), radius);
                m_roamPoint = owner.transform.position + offset;
                m_roamArrived = false;
                m_roamUntil = Time.time + Random.Range(RoamPauseMin, RoamPauseMax) + RoamWalkAllowance;
            }
            if (!m_roamArrived)
            {
                m_roamArrived = MoveTo(dt, m_roamPoint, 0.5f, false);
                if (m_roamArrived)
                {
                    // Now the pause before the next spot.
                    m_roamUntil = Mathf.Min(m_roamUntil, Time.time + Random.Range(RoamPauseMin, RoamPauseMax));
                }
                return;
            }
            StopMoving();
        }

        private void TrackOwnerStill(Player owner, float dt)
        {
            float speed = owner.GetVelocity().magnitude;
            m_ownerStillFor = speed < 0.5f ? m_ownerStillFor + dt : 0f;
        }

        private void Fight(ValkyrieCharacter me, Player owner, ItemDrop.ItemData weapon, ValkyrieRules.WeaponKind kind, bool ranged, float dt)
        {
            var target = m_targetCreature;
            if (!IsAlerted())
            {
                SetAlerted(true);
            }
            float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
            // A bow or crossbow keeps her distance (decision 17): a creature at her, she backs off before shooting again.
            if (ranged && distance < ValkyrieSummon.BackoffMetres && Threat.OnHer(target))
            {
                StopDraw(me, weapon);
                Flee(dt, target.transform.position);
                return;
            }
            float reach = ranged ? ShootReach : Mathf.Max(1.2f, weapon.m_shared.m_attack.m_attackRange * 0.9f);
            bool see = CanSeeTarget(target);
            if (distance > reach || !see)
            {
                if (!m_drawing)
                {
                    MoveTo(dt, target.transform.position, 0f, true);
                }
                else
                {
                    StopDraw(me, weapon);
                }
                GiveUpIfStuck(target, ranged);
                return;
            }
            StopMoving();
            LookAt(target.GetCenterPoint());
            if (me.InAttack() || Time.time < m_readyAt)
            {
                return;
            }
            bool facing = IsLookingAt(target.transform.position, StrikeAngle);
            if (kind == ValkyrieRules.WeaponKind.Bow)
            {
                Draw(me, weapon, target, facing, dt);
            }
            else if (kind == ValkyrieRules.WeaponKind.Crossbow)
            {
                if (me.Loaded && m_reloadLeft < 0f && facing)
                {
                    ValkyrieSummon.TopUpAmmo(me);
                    if (me.StartAttack(target, false))
                    {
                        m_readyAt = Time.time + ShotPause;
                        m_lastProgress = Time.time;
                    }
                }
            }
            else if (facing)
            {
                // A spear can't reach a creature flying or standing well above her: it isn't hers to fight for a while.
                if (target.transform.position.y - transform.position.y > MeleeHeight)
                {
                    GiveUp(target);
                    return;
                }
                if (me.StartAttack(target, false))
                {
                    m_readyAt = Time.time + MeleePause;
                    m_lastProgress = Time.time;
                }
            }
            GiveUpIfStuck(target, ranged);
        }

        /// <summary>No hit or shot on it for a while (no path, out of reach): she leaves it for <see cref="GiveUpSeconds" />.</summary>
        private void GiveUpIfStuck(Character target, bool ranged)
        {
            if (Time.time - m_lastProgress > (ranged ? StuckRanged : StuckMelee))
            {
                GiveUp(target);
            }
        }

        private void GiveUp(Character target)
        {
            m_givenUp[target] = Time.time + GiveUpSeconds;
            m_targetCreature = null;
            m_nextPick = 0f;
            m_lastProgress = Time.time;
        }

        /// <summary>
        ///     Her taunt when it's ready and worth it (decisions 5 and 17): something on her owner within reach (the first
        ///     thing she does about it), a crowd, or a boss.
        /// </summary>
        private void TryTaunt(ValkyrieCharacter me, Player owner)
        {
            if (!ValkyrieRules.TauntDue(Time.time, m_lastTaunt, ValkyrieSummon.TauntEvery, true))
            {
                return;
            }
            int onOwner = 0, foes = 0;
            bool boss = false;
            foreach (var c in Character.GetAllCharacters())
            {
                if (!IsFoe(c, me, owner, ValkyrieSummon.LeashMetres) || Vector3.Distance(c.transform.position, me.transform.position) > ValkyrieSummon.TauntRadius)
                {
                    continue;
                }
                foes++;
                boss |= c.IsBoss();
                if (Threat.OnOwner(c, owner))
                {
                    onOwner++;
                }
            }
            if (ValkyrieRules.ShouldTaunt(true, onOwner, foes, boss))
            {
                m_lastTaunt = Time.time;
                ValkyrieSummon.Taunt(me);
            }
        }

        /// <summary>
        ///     Her target (decisions 6 and 17): among the creatures she engages, the one attacking her owner first, then one
        ///     attacking her, then the nearest; never one she has given up on for now.
        /// </summary>
        private Character Pick(ValkyrieCharacter me, Player owner, bool ranged)
        {
            Character best = null;
            float bestScore = float.MaxValue;
            foreach (var c in Character.GetAllCharacters())
            {
                if (!IsFoe(c, me, owner, float.MaxValue) || (m_givenUp.TryGetValue(c, out float until) && Time.time < until))
                {
                    continue;
                }
                bool onOwner = Threat.OnOwner(c, owner);
                bool onHer = Threat.OnHer(c);
                bool current = c == m_targetCreature;
                var ai = c.GetBaseAI();
                if (!ValkyrieRules.Engages(onOwner || onHer, current, ai && ai.IsAlerted(), c.GetFaction() == Character.Faction.TrainingDummy,
                        Vector3.Distance(c.transform.position, owner.transform.position), ValkyrieSummon.EngageMetres, ValkyrieSummon.IdleEngageMetres,
                        ValkyrieSummon.LeashMetres))
                {
                    continue;
                }
                float score = ValkyrieRules.TargetScore(Vector3.Distance(c.transform.position, me.transform.position), onOwner, onHer, current);
                if (score < bestScore)
                {
                    bestScore = score;
                    best = c;
                }
            }
            // A spear needs a way there; with none she leaves it for now.
            if (best && !ranged && best != m_targetCreature && !HavePath(best.transform.position))
            {
                m_givenUp[best] = Time.time + GiveUpSeconds;
                return m_targetCreature && !m_targetCreature.IsDead() ? m_targetCreature : null;
            }
            return best;
        }

        /// <summary>A creature she may fight at all (decision 6): alive, hostile to players, not harmless, not a tame or a player.</summary>
        internal static bool IsFoe(Character c, ValkyrieCharacter me, Player owner, float engage)
        {
            if (!c || c == me || c is ValkyrieCharacter)
            {
                return false;
            }
            var ai = c.GetBaseAI();
            return ValkyrieRules.IsTarget(!c.IsDead(), c.IsPlayer(), c.IsTamed(), ai is AnimalAI, BaseAI.IsEnemy(owner, c),
                c.GetFaction() == Character.Faction.TrainingDummy, Vector3.Distance(c.transform.position, owner.transform.position), engage);
        }

        /// <summary>
        ///     Who is attacking whom, on her owner's game: the creatures that hit her owner or her lately (every hit on them
        ///     lands here, whichever game runs the creature), and those this game runs whose target is her owner.
        /// </summary>
        internal static class Threat
        {
            private static readonly Dictionary<Character, float> s_onOwner = new Dictionary<Character, float>();
            private static readonly Dictionary<Character, float> s_onHer = new Dictionary<Character, float>();
            private static readonly List<Character> s_dead = new List<Character>();

            public static void Hit(Character victim, Character attacker)
            {
                if (!attacker || attacker.IsPlayer() || attacker is ValkyrieCharacter)
                {
                    return;
                }
                if (victim == Player.m_localPlayer)
                {
                    s_onOwner[attacker] = Time.time;
                }
                else if (victim is ValkyrieCharacter valkyrie && valkyrie.IsLocalPlayers())
                {
                    s_onHer[attacker] = Time.time;
                }
                Prune(s_onOwner);
                Prune(s_onHer);
            }

            public static bool OnOwner(Character c, Player owner)
            {
                if (Recent(s_onOwner, c))
                {
                    return true;
                }
                return c.GetBaseAI() is MonsterAI ai && c.m_nview && c.m_nview.IsOwner() && ai.GetTargetCreature() == owner;
            }

            public static bool OnHer(Character c)
            {
                if (Recent(s_onHer, c))
                {
                    return true;
                }
                return c.GetBaseAI() is MonsterAI ai && c.m_nview && c.m_nview.IsOwner() && ai.GetTargetCreature() is ValkyrieCharacter;
            }

            private static bool Recent(Dictionary<Character, float> map, Character c)
            {
                return c && map.TryGetValue(c, out float at) && Time.time - at <= ValkyrieSummon.ThreatSeconds;
            }

            private static void Prune(Dictionary<Character, float> map)
            {
                if (map.Count < 32)
                {
                    return;
                }
                s_dead.Clear();
                foreach (var pair in map)
                {
                    if (!pair.Key || Time.time - pair.Value > ValkyrieSummon.ThreatSeconds)
                    {
                        s_dead.Add(pair.Key);
                    }
                }
                foreach (var c in s_dead)
                {
                    map.Remove(c);
                }
            }
        }

        /// <summary>Records who hits her owner or her, on the game that applies the hit (theirs, for both).</summary>
        [HarmonyPatch(typeof(Character), nameof(Character.RPC_Damage))]
        private static class RecordThreat
        {
            private static void Prefix(Character __instance, HitData hit)
            {
                if (hit == null || !__instance || !Player.m_localPlayer)
                {
                    return;
                }
                Safe.Run("note who attacks the Valkyrie's owner", () => Threat.Hit(__instance, hit.GetAttacker()));
            }
        }

        /// <summary>A bow, drawn as a player draws it (the game's own draw runs only for players): full draw, then the shot.</summary>
        private void Draw(ValkyrieCharacter me, ItemDrop.ItemData weapon, Character target, bool facing, float dt)
        {
            var attack = weapon.m_shared.m_attack;
            if (!m_drawing)
            {
                ValkyrieSummon.TopUpAmmo(me);
                if (!facing || !attack.StartDraw(me, weapon))
                {
                    return;
                }
                m_drawing = true;
                me.m_attackDrawTime = 0.0001f;
                weapon.m_shared.m_holdStartEffect.Create(transform.position, Quaternion.identity, transform);
            }
            me.m_attackDrawTime += dt;
            if (!string.IsNullOrEmpty(attack.m_drawAnimationState))
            {
                me.m_zanim.SetBool(attack.m_drawAnimationState, true);
                me.m_zanim.SetFloat("drawpercent", me.GetAttackDrawPercentage());
            }
            if (me.GetAttackDrawPercentage() >= 1f && facing)
            {
                me.StartAttack(target, false);
                m_lastProgress = Time.time;
                StopDraw(me, weapon);
                m_readyAt = Time.time + ShotPause;
            }
        }

        private void StopDraw(ValkyrieCharacter me, ItemDrop.ItemData weapon)
        {
            if (!m_drawing)
            {
                return;
            }
            m_drawing = false;
            me.m_attackDrawTime = 0f;
            string state = weapon?.m_shared.m_attack.m_drawAnimationState;
            if (!string.IsNullOrEmpty(state))
            {
                me.m_zanim.SetBool(state, false);
            }
        }

        /// <summary>A crossbow's reload (the game reloads only players'): its own animation, as long as her owner's would take.</summary>
        private void Reload(ValkyrieCharacter me, ItemDrop.ItemData weapon, ValkyrieRules.WeaponKind kind, float dt)
        {
            if (kind != ValkyrieRules.WeaponKind.Crossbow || weapon == null)
            {
                return;
            }
            var attack = weapon.m_shared.m_attack;
            if (m_reloadLeft < 0f)
            {
                if (me.Loaded || me.InAttack())
                {
                    return;
                }
                m_reloadLeft = Mathf.Lerp(attack.m_reloadTime, attack.m_reloadTime * 0.5f, me.GetSkillFactor(weapon.m_shared.m_skillType));
                m_reloadAnimation = attack.m_reloadAnimation;
                if (!string.IsNullOrEmpty(m_reloadAnimation))
                {
                    me.m_zanim.SetBool(m_reloadAnimation, true);
                }
                return;
            }
            m_reloadLeft -= dt;
            if (m_reloadLeft > 0f)
            {
                return;
            }
            m_reloadLeft = -1f;
            me.Loaded = true;
            if (!string.IsNullOrEmpty(m_reloadAnimation))
            {
                me.m_zanim.SetBool(m_reloadAnimation, false);
                me.m_zanim.SetTrigger(m_reloadAnimation + "_done");
            }
        }
    }

    /// <summary>
    ///     Her arrows and bolts fly on an arc that lands on the target, leading it as it moves. The game aims a creature's
    ///     shot straight at its target, which suits creatures' own projectiles but drops a player's arrow short.
    /// </summary>
    [HarmonyPatch(typeof(Attack), nameof(Attack.GetProjectileSpawnPoint))]
    internal static class ValkyrieAim
    {
        private static void Postfix(Attack __instance, ref Vector3 spawnPoint, ref Vector3 aimDir)
        {
            if (!(__instance.m_character is ValkyrieCharacter) || !__instance.m_baseAI)
            {
                return;
            }
            var target = __instance.m_baseAI.GetTargetCreature();
            var ammo = __instance.m_ammoItem ?? __instance.m_lastUsedAmmo;
            if (!target || ammo == null)
            {
                return;
            }
            Vector3 dir = aimDir;
            Vector3 from = spawnPoint;
            Safe.Run("aim the Valkyrie's shot", () =>
            {
                float speed = __instance.m_projectileVel + ammo.m_shared.m_attack.m_projectileVel;
                var projectile = ammo.m_shared.m_attack.m_attackProjectile ? ammo.m_shared.m_attack.m_attackProjectile.GetComponent<Projectile>() : null;
                float gravity = projectile ? projectile.m_gravity : 0f;
                Vector3 point = target.GetCenterPoint();
                for (int i = 0; i < 2; i++)
                {
                    Vector3 flat = Vector3.ProjectOnPlane(point - from, Vector3.up);
                    float pitch = ValkyrieRules.LaunchPitch(flat.magnitude, point.y - from.y, speed, gravity);
                    float time = ValkyrieRules.FlightTime(flat.magnitude, speed, pitch);
                    if (i == 0)
                    {
                        point = target.GetCenterPoint() + target.GetVelocity() * time;
                        continue;
                    }
                    if (flat.sqrMagnitude > 0.0001f)
                    {
                        Vector3 h = flat.normalized;
                        dir = (h * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch)).normalized;
                    }
                }
            });
            aimDir = dir;
        }
    }
}
