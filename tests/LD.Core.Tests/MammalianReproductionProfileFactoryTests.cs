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
                3000, 2400, 45 * 24, 1, 1), "cattle", 283);
            AssertGestation(SmallRuminantReproductionProfileFactory.CreateGoatGestation(
                2500, 2000, 60 * 24, 1, 3), "goat", 150);
            AssertGestation(PigReproductionProfileFactory.CreateGestation(
                2200, 1800, 21 * 24, 6, 16), "pig", 114);
            AssertGestation(HorseReproductionProfileFactory.CreateGestationProfile(
                12000, 10000, 90 * 24, 1, 1), "horse", 340);
        }

        [Fact]
        public void SheepProductionTypesKeepDistinctSourcedGestationMidpoints()
        {
            var meat = SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                SheepProductionType.Meat, 3000, 2500, 60 * 24, 1, 2);
            var wool = SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                SheepProductionType.Wool, 3000, 2500, 60 * 24, 1, 2);

            AssertGestation(meat, "sheep", 145.5);
            AssertGestation(wool, "sheep", 149.5);
            Assert.NotEqual(meat.DurationHours, wool.DurationHours);
        }

        private static void AssertGestation(ReproductionProfile profile,
            string speciesCode, double expectedDays)
        {
            Assert.Equal(speciesCode, profile.SpeciesCode);
            Assert.Equal(ReproductiveCycleType.Gestation, profile.CycleType);
            Assert.Equal((long)(expectedDays * 24), profile.DurationHours);
            Assert.Equal(45 * 24, profile.RecoveryHours == 45 * 24
                ? profile.RecoveryHours : profile.RecoveryHours); // recovery remains caller-configured
        }
    }
}
