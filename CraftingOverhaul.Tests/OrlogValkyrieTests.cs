using Orlog.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>Valkyrie's rules (Krogon, 2026-12-06, docs/handoffs/claude-great-newton-ikhpot.md).</summary>
    public class OrlogValkyrieTests
    {
        private static ValkyrieRules.Candidate C(ValkyrieRules.WeaponKind kind, bool inHand, float damage)
        {
            return new ValkyrieRules.Candidate(kind, inHand, damage);
        }

        [Fact]
        public void TheWeaponInHandWinsWhenSheCanWieldIt()
        {
            var list = new[]
            {
                C(ValkyrieRules.WeaponKind.Spear, false, 90f),
                C(ValkyrieRules.WeaponKind.Bow, true, 40f)
            };
            Assert.Equal(1, ValkyrieRules.PickWeapon(list));
        }

        [Fact]
        public void OtherwiseTheStrongestBowCrossbowOrSpearInTheBag()
        {
            var list = new[]
            {
                C(ValkyrieRules.WeaponKind.Other, true, 200f),
                C(ValkyrieRules.WeaponKind.Spear, false, 60f),
                C(ValkyrieRules.WeaponKind.Crossbow, false, 110f),
                C(ValkyrieRules.WeaponKind.Bow, false, 80f)
            };
            Assert.Equal(2, ValkyrieRules.PickWeapon(list));
        }

        [Fact]
        public void NoBowCrossbowOrSpearRefusesTheCast()
        {
            Assert.Equal(-1, ValkyrieRules.PickWeapon(new[] { C(ValkyrieRules.WeaponKind.Other, true, 50f) }));
            Assert.Equal(-1, ValkyrieRules.PickWeapon(new ValkyrieRules.Candidate[0]));
            Assert.Equal(-1, ValkyrieRules.PickWeapon(null));
        }

        [Fact]
        public void TheTableHoldsKrogonsNumbers()
        {
            var v = Values();
            // Decision 15: "10 Eitr for now and scaling +1 Eitr per level"; decision 11: a 1 minute cooldown.
            Assert.Equal(10f, v.Get("Valkyrie", "mana_cost", 1));
            Assert.Equal(29f, v.Get("Valkyrie", "mana_cost", 20));
            Assert.Equal(60f, v.Get("Valkyrie", "cooldown_s", 20));
            // Decision 4: 100% -> 400% of your health; decision 8: 60% -> 150% of the weapon's hit.
            Assert.Equal(100f, v.Get("Valkyrie", "health_pct", 1));
            Assert.Equal(400f, v.Get("Valkyrie", "health_pct", 20));
            Assert.Equal(60f, v.Get("Valkyrie", "weapon_damage_pct", 1));
            Assert.Equal(150f, v.Get("Valkyrie", "weapon_damage_pct", 20));
            // Decision 5: her taunt every 15 s.
            Assert.Equal(15f, v.Get("Valkyrie", "taunt_every_s", 1));
            Assert.Equal(20f, v.Get("Valkyrie", "engage_m", 1));
            // Decision 17: "a leash of say 40 meters".
            Assert.Equal(40f, v.Get("Valkyrie", "leash_m", 1));
        }

        private static SkillValueTable Values()
        {
            string dir = System.AppContext.BaseDirectory;
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir, "Orlog", "Data", "amazon_skill_values.csv")))
            {
                dir = System.IO.Path.GetDirectoryName(dir);
            }
            Assert.NotNull(dir);
            var errors = new System.Collections.Generic.List<string>();
            var t = SkillValueTable.Parse(System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "Orlog", "Data", "amazon_skill_values.csv")), "amazon_skill_values.csv", errors);
            Assert.True(errors.Count == 0, string.Join("\n", errors));
            return t;
        }

        [Fact]
        public void HealthAndDamageAreSharesOfHers()
        {
            Assert.Equal(400f, ValkyrieRules.MaxHealth(100f, 400f), 3);
            Assert.Equal(1f, ValkyrieRules.MaxHealth(0f, 100f), 3);
            Assert.Equal(0.6f, ValkyrieRules.DamageFactor(60f), 3);
            Assert.Equal(0f, ValkyrieRules.DamageFactor(-5f), 3);
        }

        [Fact]
        public void TheCreatureScalingIsTakenBack()
        {
            Assert.Equal(1f, ValkyrieRules.UndoCreatureScaling(1f, 1f), 3);
            Assert.Equal(0.5f, ValkyrieRules.UndoCreatureScaling(2f, 1f), 3);
            Assert.Equal(1f / 1.5f / 0.8f, ValkyrieRules.UndoCreatureScaling(1.5f, 0.8f), 3);
            Assert.Equal(1f, ValkyrieRules.UndoCreatureScaling(0f, 1f), 3);
        }

        [Fact]
        public void SheFightsOnlyCreaturesHostileToPlayersNearHerOwner()
        {
            Assert.True(ValkyrieRules.IsTarget(true, false, false, false, true, false, 10f, 20f));
            Assert.False(ValkyrieRules.IsTarget(false, false, false, false, true, false, 10f, 20f)); // dead
            Assert.False(ValkyrieRules.IsTarget(true, true, false, false, true, false, 10f, 20f)); // a player
            Assert.False(ValkyrieRules.IsTarget(true, false, true, false, true, false, 10f, 20f)); // a tame
            Assert.False(ValkyrieRules.IsTarget(true, false, false, true, true, false, 10f, 20f)); // a deer
            Assert.False(ValkyrieRules.IsTarget(true, false, false, false, false, false, 10f, 20f)); // peaceful
            Assert.False(ValkyrieRules.IsTarget(true, false, false, false, true, false, 25f, 20f)); // too far from you
            Assert.True(ValkyrieRules.IsTarget(true, false, false, false, false, true, 10f, 20f)); // the training dummy
        }

        [Fact]
        public void HerModes()
        {
            // Outside the 40 m leash she runs back, even mid-fight.
            Assert.Equal(ValkyrieRules.Mode.Return, ValkyrieRules.Decide(true, 41f, 40f, 12f, false, true, 5f));
            Assert.Equal(ValkyrieRules.Mode.Fight, ValkyrieRules.Decide(true, 30f, 40f, 12f, false, true, 5f));
            // Idle near her owner: roams; once they are 12 m off: follows, until close and they have stopped.
            Assert.Equal(ValkyrieRules.Mode.Roam, ValkyrieRules.Decide(false, 6f, 40f, 12f, false, true, 5f));
            Assert.Equal(ValkyrieRules.Mode.Follow, ValkyrieRules.Decide(false, 13f, 40f, 12f, false, true, 5f));
            Assert.Equal(ValkyrieRules.Mode.Follow, ValkyrieRules.Decide(false, 4f, 40f, 12f, true, false, 5f));
            Assert.Equal(ValkyrieRules.Mode.Follow, ValkyrieRules.Decide(false, 8f, 40f, 12f, true, true, 5f));
            Assert.Equal(ValkyrieRules.Mode.Roam, ValkyrieRules.Decide(false, 4f, 40f, 12f, true, true, 5f));
        }

        [Fact]
        public void WhomSheTakesOn()
        {
            // An attacker of her owner or her: anywhere inside the leash.
            Assert.True(ValkyrieRules.Engages(true, false, true, false, 35f, 20f, 8f, 40f));
            Assert.False(ValkyrieRules.Engages(true, false, true, false, 41f, 20f, 8f, 40f));
            // An alert creature or the dummy: within 20 m of her owner.
            Assert.True(ValkyrieRules.Engages(false, false, true, false, 19f, 20f, 8f, 40f));
            Assert.False(ValkyrieRules.Engages(false, false, true, false, 21f, 20f, 8f, 40f));
            Assert.True(ValkyrieRules.Engages(false, false, false, true, 15f, 20f, 8f, 40f));
            // Wildlife that hasn't noticed anyone: only close to her owner.
            Assert.False(ValkyrieRules.Engages(false, false, false, false, 12f, 20f, 8f, 40f));
            Assert.True(ValkyrieRules.Engages(false, false, false, false, 7f, 20f, 8f, 40f));
        }

        [Fact]
        public void AnAttackerOfHerOwnerComesFirst()
        {
            float onOwnerFar = ValkyrieRules.TargetScore(18f, true, false, false);
            float onHerNear = ValkyrieRules.TargetScore(3f, false, true, false);
            float idleNearest = ValkyrieRules.TargetScore(2f, false, false, false);
            Assert.True(onOwnerFar < onHerNear);
            Assert.True(onHerNear < idleNearest);
            Assert.True(ValkyrieRules.TargetScore(5f, false, false, true) < ValkyrieRules.TargetScore(6f, false, false, false));
        }

        [Fact]
        public void SheSavesHerTauntForWhenItMatters()
        {
            Assert.True(ValkyrieRules.ShouldTaunt(true, 1, 1, false)); // something on her owner
            Assert.True(ValkyrieRules.ShouldTaunt(true, 0, 3, false)); // a crowd
            Assert.True(ValkyrieRules.ShouldTaunt(true, 0, 1, true)); // a boss
            Assert.False(ValkyrieRules.ShouldTaunt(true, 0, 2, false)); // two already on her
            Assert.False(ValkyrieRules.ShouldTaunt(false, 2, 5, true)); // not ready
        }

        [Fact]
        public void SheReappearsOnlyWhenStuckOrFarAway()
        {
            Assert.False(ValkyrieRules.ShouldReappear(45f, 60f, 3f, 8f));
            Assert.True(ValkyrieRules.ShouldReappear(45f, 60f, 8f, 8f));
            Assert.True(ValkyrieRules.ShouldReappear(61f, 60f, 0f, 8f));
        }

        [Fact]
        public void HerTauntIsReadyEveryFifteenSeconds()
        {
            Assert.True(ValkyrieRules.TauntDue(0f, float.MinValue, 15f, true)); // as she appears
            Assert.False(ValkyrieRules.TauntDue(0f, float.MinValue, 15f, false));
            Assert.False(ValkyrieRules.TauntDue(14.9f, 0f, 15f, true));
            Assert.True(ValkyrieRules.TauntDue(15f, 0f, 15f, true));
        }

        [Fact]
        public void TheArcLandsTheShot()
        {
            // No gravity: straight at it.
            Assert.Equal(0f, ValkyrieRules.LaunchPitch(20f, 0f, 50f, 0f), 4);
            // Flat ground, 20 m, 50 m/s, gravity 5: the low arc, whose range formula gives back 20 m.
            float pitch = ValkyrieRules.LaunchPitch(20f, 0f, 50f, 5f);
            Assert.InRange(pitch, 0.01f, 0.1f);
            float range = 50f * 50f * (float)System.Math.Sin(2 * pitch) / 5f;
            Assert.Equal(20f, range, 1);
            // Out of reach: straight at it.
            Assert.Equal((float)System.Math.Atan2(0, 500), ValkyrieRules.LaunchPitch(500f, 0f, 10f, 9.8f), 4);
            Assert.Equal(0.4f, ValkyrieRules.FlightTime(20f, 50f, 0f), 3);
        }

        [Fact]
        public void TheCooldownNeverGoesBelowZero()
        {
            Assert.Equal(0.0, ValkyrieRules.SecondsLeft(100.0, 50.0));
            Assert.Equal(30.0, ValkyrieRules.SecondsLeft(30.0, 60.0));
        }
    }
}
