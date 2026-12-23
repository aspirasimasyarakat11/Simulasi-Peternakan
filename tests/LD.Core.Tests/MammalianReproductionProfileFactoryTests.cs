using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class MammalianReproductionProfileFactoryTests
    {
        [Fact]
        public void CattleGoatPigAndHorseProfilesUseTheirSourcedGestationDurations()
        {
            AssertGestation(CattleBeefReproductionProfileFactory.CreateGestationProfile(
                3000, 2400, 45 * 24, 1, 1), "cattle", 283, 45 * 24);
            AssertGestation(SmallRuminantReproductionProfileFactory.CreateGoatGestation(
                2500, 2000, 60 * 24, 1, 3), "goat", 150, 60 * 24);
            AssertGestation(PigReproductionProfileFactory.CreateGestation(
                2200, 1800, 21 * 24, 6, 16), "pig", 114, 21 * 24);
            AssertGestation(HorseReproductionProfileFactory.CreateGestationProfile(
                12000, 10000, 90 * 24, 1, 1), "horse", 340, 90 * 24);
        }

        [Fact]
        public void SheepProductionTypesKeepDistinctSourcedGestationMidpoints()
        {
            var meat = SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                SheepProductionType.Meat, 3000, 2500, 60 * 24, 1, 2);
            var wool = SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                SheepProductionType.Wool, 3000, 2500, 60 * 24, 1, 2);

            AssertGestation(meat, "sheep", 145.5, 60 * 24);
            AssertGestation(wool, "sheep", 149.5, 60 * 24);
            Assert.NotEqual(meat.DurationHours, wool.DurationHours);
        }

        private static void AssertGestation(ReproductionProfile profile,
            string speciesCode, double expectedDays, long expectedRecoveryHours)
        {
            Assert.Equal(speciesCode, profile.SpeciesCode);
            Assert.Equal(ReproductiveCycleType.Gestation, profile.CycleType);
            Assert.Equal((long)(expectedDays * 24), profile.DurationHours);
            Assert.Equal(expectedRecoveryHours, profile.RecoveryHours);
        }
    }
}
