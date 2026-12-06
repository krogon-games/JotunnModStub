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
    ///         <item>whom to fight (decision 6, <see cref="ValkyrieRules.IsTarget" />): the nearest creature hostile to players
    ///         within 20 m of her owner, never harmless animals, tames, players or buildings;</item>
    ///         <item>following (decision 10): with nothing to fight she follows her owner like a tame told to follow;</item>
    ///         <item>fighting with her weapon's own attacks (decision 7): a spear's thrust in reach; a bow drawn to full as a
    ///         player draws it (the game draws bows only for players), shot on an arc that reaches the target; a crossbow
    ///         reloaded between shots with the player's reload, as long as her owner's reload would take;</item>
    ///         <item>her taunt (decision 5): every 15 s with an enemy near (<see cref="ValkyrieSummon.Taunt" />).</item>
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
            Reload(me, weapon, kind, dt);

            if (Time.time >= m_nextPick)
            {
                m_nextPick = Time.time + PickEvery;
                var picked = Pick(me, owner, ValkyrieSummon.EngageMetres);
                if (picked != m_targetCreature)
                {
                    StopDraw(me, weapon);
                }
                m_targetCreature = picked;
                m_targetStatic = null;
            }
            if (m_targetCreature && (m_targetCreature.IsDead() || !BaseAI.IsEnemy(owner, m_targetCreature)))
            {
                m_targetCreature = null;
            }

            if (ValkyrieRules.TauntDue(Time.time, m_lastTaunt, ValkyrieSummon.TauntEvery, AnyEnemyWithin(me, owner, ValkyrieSummon.TauntRadius)))
            {
                m_lastTaunt = Time.time;
                ValkyrieSummon.Taunt(me);
            }

            var target = m_targetCreature;
            if (!target || weapon == null)
            {
                StopDraw(me, weapon);
                if (IsAlerted())
                {
                    SetAlerted(false);
                }
                Follow(owner.gameObject, dt);
                return;
            }
            if (!IsAlerted())
            {
                SetAlerted(true);
            }

            float distance = Vector3.Distance(target.transform.position, transform.position) - target.GetRadius();
            bool ranged = ValkyrieRules.IsRanged(kind);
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
                    }
                }
            }
            else if (facing && me.StartAttack(target, false))
            {
                m_readyAt = Time.time + MeleePause;
            }
        }

        /// <summary>The nearest creature she should fight (decision 6); the one she fights stays while it is still valid.</summary>
        private Character Pick(ValkyrieCharacter me, Player owner, float engage)
        {
            Character best = null;
            float bestDistance = float.MaxValue;
            foreach (var c in Character.GetAllCharacters())
            {
                if (!IsFoe(c, me, owner, engage))
                {
                    continue;
                }
                float d = Vector3.Distance(c.transform.position, me.transform.position);
                // Stay on the current target unless another is clearly nearer: no flicking between two.
                if (c == m_targetCreature)
                {
                    d -= 3f;
                }
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = c;
                }
            }
            return best;
        }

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

        private static bool AnyEnemyWithin(ValkyrieCharacter me, Player owner, float radius)
        {
            foreach (var c in Character.GetAllCharacters())
            {
                if (IsFoe(c, me, owner, float.MaxValue) && Vector3.Distance(c.transform.position, me.transform.position) <= radius)
                {
                    return true;
                }
            }
            return false;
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
