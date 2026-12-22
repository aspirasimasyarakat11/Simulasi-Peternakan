using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalRegistrationServiceTests
    {
        [Fact]
        public void RegistersIndividualUsingSpeciesScopedBreedCatalog()
        {
            var service = new AnimalRegistrationService(DefaultLivestockBreedCatalog.Create());
            var animal = service.Register("horse", "thoroughbred", "farm-1",
                AnimalSex.Female, new SimulationTime(24L * 365L * 2L));

            Assert.Equal("horse", animal.SpeciesCode);
            Assert.Equal("thoroughbred", animal.BreedId);
            Assert.Equal("farm-1", animal.FarmId);
            Assert.Equal(AnimalSex.Female, animal.Sex);
            Assert.NotEqual(Guid.Empty, animal.Id.Value);
        }

        [Fact]
        public void RejectsBreedThatBelongsToAnotherSpeciesOrIsUnknown()
        {
            var service = new AnimalRegistrationService(DefaultLivestockBreedCatalog.Create());
            Assert.Throws<InvalidOperationException>(() => service.Register(
                "cattle", "thoroughbred", "farm-1", AnimalSex.Male, default));
            Assert.Throws<InvalidOperationException>(() => service.Register(
                "horse", "unknown-breed", "farm-1", AnimalSex.Male, default));
        }
    }
}