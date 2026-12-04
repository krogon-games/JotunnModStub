using System.Collections.Generic;
using Jotunn.Managers;
using Orlog.Rules;
using UnityEngine;

namespace Orlog.Content
{
    /// <summary>
    ///     Lightning Bolt's sky strike (Krogon, 2026-11-29, <c>docs/class-design.md</c> §5b; decisions 3-8 of
    ///     <c>docs/handoffs/claude-trusting-tesla-f8nozb.md</c>): wherever the ghost javelin hits, an enemy or the ground, it
    ///     sticks and becomes the lightning's conductor; <see cref="ActiveSkillRules.SkyStrikeDelay" /> later a bolt from the
    ///     sky strikes it, dealing 25% → 100% of the throw as lightning to every enemy within 4 m, the one it struck
    ///     included.
    ///     <para>
    ///         The damage is dealt here, on the thrower's game, which runs the javelin; each creature's owner applies it
    ///         (<c>Character.Damage</c>). The look (the gathering static, the brightening glow, the bolt from the sky, the
    ///         flash, the scorch and the camera shake) is drawn by <see cref="GhostSpearLook" /> on every player's game, from
    ///         the ghost itself. The game's own lightning-strike staff's impact (its flash and thunder) plays here and, being
    ///         the game's networked effect, shows for everyone; sparks run to each enemy hit.
    ///     </para>
    /// </summary>
    internal static class SkyStrike
    {
        private static readonly List<Character> s_inRange = new List<Character>();
        private static bool s_loggedEffects;

        /// <summary>The ghost has stuck: the strike falls on it after the delay.</summary>
        public static void Begin(Projectile projectile, BowSkills.ShotTag tag, Character struck)
        {
            if (!projectile || projectile.m_owner != Player.m_localPlayer)
            {
                return;
            }
            var timer = projectile.gameObject.AddComponent<Timer>();
            timer.Owner = projectile.m_owner;
            timer.Tag = tag;
            timer.Struck = struck;
            timer.At = Time.time + ActiveSkillRules.SkyStrikeDelay;
        }

        internal sealed class Timer : MonoBehaviour
        {
            public Character Owner;
            public BowSkills.ShotTag Tag;
            public Character Struck;
            public float At;
            private bool m_done;

            private void Update()
            {
                if (m_done || Time.time < At)
                {
                    return;
                }
                m_done = true;
                Vector3 point = transform.position;
                Safe.Run("strike with Lightning Bolt's sky strike", () => Strike(Owner, Tag, point, Struck));
            }
        }

        private static void Strike(Character owner, BowSkills.ShotTag tag, Vector3 point, Character struck)
        {
            if (!owner || owner != Player.m_localPlayer || tag == null)
            {
                return;
            }
            var v = SkillBar.ValuesFor(Attributes.ClassOf(Player.m_localPlayer));
            if (v == null)
            {
                return;
            }
            string id = ActiveSkillRules.LightningBoltId;
            float radius = v.Get(id, "strike_radius_m", tag.Level);
            float pct = v.Get(id, "strike_damage_pct", tag.Level);
            float lightning = ActiveSkillRules.ShareOfShot(tag.ShotDamage, pct, SkillBar.DamageMultiplier());
            PlayThunder(point);
            BowSkills.CharactersInBlast(point, radius, struck && !struck.IsDead() ? struck : null, s_inRange);
            int caught = 0;
            foreach (var target in s_inRange)
            {
                if (!target || target == owner || target.IsPlayer() || target.IsDead() || !BaseAI.IsEnemy(owner, target))
                {
                    continue;
                }
                Vector3 to = target.GetCenterPoint();
                var hit = new HitData();
                hit.m_damage.m_lightning = lightning;
                hit.m_point = to;
                hit.m_dir = (to - point).sqrMagnitude > 0.01f ? (to - point).normalized : Vector3.down;
                hit.m_radius = radius;
                hit.m_ranged = true;
                hit.m_skill = Skills.SkillType.Spears;
                hit.m_hitType = HitData.HitType.PlayerHit;
                hit.SetAttacker(owner);
                target.Damage(hit);
                BowSkills.ForkLine.Draw(point, to);
                BowSkills.LightningEffect(to);
                caught++;
            }
            Jotunn.Logger.LogInfo($"Orlog: Lightning Bolt's sky strike (rank {tag.Level}): {pct:0}% of the throw {tag.ShotDamage:0.#} = {lightning:0.#} lightning " +
                                  $"on {caught} enem{(caught == 1 ? "y" : "ies")} within {radius:0.#} m.");
        }

        /// <summary>
        ///     The game's own lightning-strike staff's impact where the bolt lands (its flash and thunder), else the Dundr
        ///     staff's. Only the impact's effects play: the staff's own area damage never runs.
        /// </summary>
        private static void PlayThunder(Vector3 point)
        {
            var prefab = PrefabManager.Cache.GetPrefab<GameObject>("StaffThunderBlood") ?? (ObjectDB.instance ? ObjectDB.instance.GetItemPrefab("StaffThunderBlood") : null);
            var source = prefab ? prefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_attack?.m_attackProjectile : null;
            var projectile = source ? source.GetComponent<Projectile>() : null;
            if (!s_loggedEffects)
            {
                s_loggedEffects = true;
                Jotunn.Logger.LogInfo($"Orlog: sky strike: the lightning-strike staff's projectile is {(source ? source.name : "not found")}" +
                                      (projectile ? $", its impact spawns {(projectile.m_spawnOnHit ? projectile.m_spawnOnHit.name : "nothing")}" : "") + ".");
            }
            if (projectile && projectile.m_hitEffects != null && projectile.m_hitEffects.HasEffects())
            {
                // With its own camera shake: the strike's weight (Krogon, 2026-12-04: "lightning bolt has no screen shake now
                // when bolt lands. it deminishes the feeling of weigh of the skill"); every other skill effect stays calm.
                projectile.m_hitEffects.Create(point, Quaternion.identity);
                return;
            }
            BowSkills.ImpactEffect("StaffLightning", null, point);
        }
    }
}
