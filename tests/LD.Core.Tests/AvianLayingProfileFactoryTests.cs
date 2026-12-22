using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AvianLayingProfileFactoryTests
    {
        [Fact]
        public void ChickenLayingAgeReferencesAreScopedToCommercialAndBackyardManagement()
        {
            var commercial = AvianLayingProfileFactory.CreateCommercialChickenLayer(
                26, 2.5, 4.5, 70, 70, 30, 48);
            var backyard = AvianLayingProfileFactory.CreateBackyardChickenLayer(
                26, 2.5, 4.5, 70, 70, 30, 48);

            Assert.Equal("chicken", commercial.SpeciesCode);
            Assert.Equal(140, commercial.MinimumLayingAgeDays);
            Assert.Equal(180, backyard.MinimumLayingAgeDays);
            Assert.Equal(26, commercial.LayingIntervalHours);
        }

        [Fact]
        public void DuckLayingAgeAndIntervalMustBeExplicitlySupplied()
        {
            var duck = AvianLayingProfileFactory.CreateDuckLayer(
                200, 28, 2.5, 4.5, 70, 70, 30, 48);
            Assert.Equal("duck", duck.SpeciesCode);
            Assert.Equal(200, duck.MinimumLayingAgeDays);
            Assert.Equal(28, duck.LayingIntervalHours);
        }
    }
}