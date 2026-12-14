using System;
using System.Collections.Generic;
using Corruption.Rules;
using Xunit;

namespace CraftingOverhaul.Tests
{
    /// <summary>The numbers behind the six borrowed elite modifiers (Jailer, Vortex, Plagued, Molten, Shielding, Vampiric).</summary>
    public class EliteModifierTests
    {
        [Fact]
        public void CooldownReadyOnlyAfterTheSecondsHavePassed()
        {
            Assert.True(EliteModifierRules.CooldownReady(5.0, double.NegativeInfinity, 20.0));
            Assert.False(EliteModifierRules.CooldownReady(25.0, 10.0, 20.0));
            Assert.True(EliteModifierRules.CooldownReady(30.0, 10.0, 20.0));
        }

        [Fact]
        public void ShareIsAPercentOfTheStrongestHit()
        {
            Assert.Equal(25.0, EliteModifierRules.Share(100.0, 25.0), 6);
            Assert.Equal(10.0, EliteModifierRules.Share(100.0, 10.0), 6);
            Assert.Equal(0.0, EliteModifierRules.Share(0.0, 25.0));
            Assert.Equal(0.0, EliteModifierRules.Share(100.0, 0.0));
        }

        [Fact]
        public void StrongestHitTakesTheBestWeaponTimesBothFactors()
        {
            // A ranked creature's stars count as its rank's damage_x (2), Brutal 1.5 on top.
            double hit = EliteModifierRules.StrongestHit(new List<double> { 30.0, 80.0, 50.0 }, EliteRules.CappedLevelDamageFactor(5, 2.0), 1.5);
            Assert.Equal(80.0 * 2.0 * 1.5, hit, 6);
            Assert.Equal(0.0, EliteModifierRules.StrongestHit(new List<double>(), 2.0, 1.0));
        }

        [Fact]
        public void AreasHitOncePerSecondOverTheirLife()
        {
            Assert.Equal(3, EliteModifierRules.AreaTicks(EliteModifierRules.CloudSeconds));
            Assert.Equal(4, EliteModifierRules.AreaTicks(EliteModifierRules.FireSeconds));
            Assert.Equal(0, EliteModifierRules.AreaTicks(0.0));
        }

        [Fact]
        public void ACloudSpreadsEvenlyToItsFullRadius()
        {
            Assert.Equal(0.0, EliteModifierRules.SpreadRadius(4.0, 0.0, 3.0), 6);
            Assert.Equal(2.0, EliteModifierRules.SpreadRadius(4.0, 1.5, 3.0), 6);
            Assert.Equal(4.0, EliteModifierRules.SpreadRadius(4.0, 9.0, 3.0), 6);
        }

        [Fact]
        public void ATrailPatchIsDueAfterThePatchRadiusOfTravel()
        {
            Assert.False(EliteModifierRules.TrailDue(2.9, EliteModifierRules.FireRadius));
            Assert.True(EliteModifierRules.TrailDue(3.0, EliteModifierRules.FireRadius));
        }

        [Fact]
        public void ThePullNeedsReachAndADistanceBeyondTheStop()
        {
            double stop = EliteModifierRules.PullStopDistance(EliteModifierRules.PullStopMetres, 0.5, 0.5);
            Assert.Equal(3.0, stop, 6);
            Assert.True(EliteModifierRules.PullInReach(10.0, 15.0, stop));
            Assert.False(EliteModifierRules.PullInReach(16.0, 15.0, stop));
            Assert.False(EliteModifierRules.PullInReach(2.5, 15.0, stop));
        }

        [Fact]
        public void ThePullGivesUpAfterTheTimeTheDistanceNeedsPlusAMargin()
        {
            Assert.Equal(1.75, EliteModifierRules.PullMaxSeconds(15.0, EliteModifierRules.PullSpeed), 6);
            Assert.True(EliteModifierRules.PullStuck(0.5, 0.25, EliteModifierRules.PullSpeed));
            Assert.False(EliteModifierRules.PullStuck(4.0, 0.25, EliteModifierRules.PullSpeed));
        }

        [Fact]
        public void TheWardAbsorbsAShareOfEachCreaturesOwnMaxHealth()
        {
            Assert.Equal(350.0, EliteModifierRules.WardAmount(1750.0, 20.0), 6);
            Assert.Equal(0.0, EliteModifierRules.WardAmount(0.0, 20.0));
        }

        [Fact]
        public void MoltenPatchesAreAtLeastASecondApart()
        {
            double spacing = EliteModifierRules.FireRadius;
            Assert.False(EliteModifierRules.TrailPatchDue(10.0, spacing, 0.5));
            Assert.True(EliteModifierRules.TrailPatchDue(10.0, spacing, 1.0));
            Assert.False(EliteModifierRules.TrailPatchDue(2.0, spacing, 5.0));
            // Burn 4 s, one patch a second: at most four alive.
            Assert.Equal(4, EliteModifierRules.AreaTicks(EliteModifierRules.FireSeconds, EliteModifierRules.AreaInterval));
        }

        [Fact]
        public void RoutedMessagesWithAbsurdNumbersAreIgnored()
        {
            Assert.True(EliteModifierRules.AreaMessageValid(4.0, 3.0, 12.0));
            Assert.True(EliteModifierRules.AreaMessageValid(3.0, 4.0, 0.0));
            Assert.False(EliteModifierRules.AreaMessageValid(double.NaN, 3.0, 1.0));
            Assert.False(EliteModifierRules.AreaMessageValid(4.5, 3.0, 1.0));
            Assert.False(EliteModifierRules.AreaMessageValid(4.0, 0.0, 1.0));
            Assert.False(EliteModifierRules.AreaMessageValid(4.0, 4.5, 1.0));
            Assert.False(EliteModifierRules.AreaMessageValid(4.0, 3.0, -1.0));
            Assert.False(EliteModifierRules.AreaMessageValid(4.0, 3.0, double.PositiveInfinity));
            Assert.True(EliteModifierRules.WardMessageValid(50.0));
            Assert.False(EliteModifierRules.WardMessageValid(0.0));
            Assert.False(EliteModifierRules.WardMessageValid(double.NaN));
            Assert.True(EliteModifierRules.PullMessageValid(2.5, 20.0));
            Assert.False(EliteModifierRules.PullMessageValid(0.0, 20.0));
            Assert.False(EliteModifierRules.PullMessageValid(2.5, double.PositiveInfinity));
            Assert.False(EliteModifierRules.PullMessageValid(double.NaN, 20.0));
        }

        [Fact]
        public void VampiricHealsAShareOfTheHealthReallyLost()
        {
            double lost = EliteModifierRules.HealthLost(100.0, 60.0);
            Assert.Equal(40.0, lost, 6);
            Assert.Equal(10.0, EliteModifierRules.LifeStolen(lost, 25.0), 6);
            Assert.Equal(0.0, EliteModifierRules.HealthLost(100.0, 120.0));
            Assert.Equal(100.0, EliteModifierRules.HealthLost(100.0, -5.0), 6);
        }

        [Fact]
        public void TheSixBorrowedModifiersAreTheOnesInTheTable()
        {
            string dir = AppContext.BaseDirectory;
            while (dir != null && !System.IO.File.Exists(System.IO.Path.Combine(dir, "Corruption", "Data", "elite_modifiers.csv")))
            {
                dir = System.IO.Path.GetDirectoryName(dir);
            }
            Assert.NotNull(dir);
            string csv = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "Corruption", "Data", "elite_modifiers.csv"));
            foreach (string id in new[] { "jailer", "vortex", "plagued", "molten", "shielding", "vampiric" })
            {
                Assert.True(EliteModifierRules.IsBorrowed(id));
                Assert.Contains("\n" + id + ",", csv);
            }
            Assert.False(EliteModifierRules.IsBorrowed("fleet"));
        }
    }
}
