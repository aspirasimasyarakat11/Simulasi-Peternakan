using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalVisualDescriptorResolverTests
    {
        [Fact]
        public void ResolvesSourceBackedBreedAppearanceForRegisteredAnimal()
        {
            var breeds = DefaultLivestockBreedCatalog.Create();
            var visuals = DefaultBreedVisualCatalog.Create();
            var service = new AnimalRegistrationService(breeds);
            var animal = service.Register("goat", "peranakan-etawah", "farm-1",
                AnimalSex.Female, default);

            var visual = new AnimalVisualDescriptorResolver(breeds, visuals).Resolve(animal);

            Assert.NotNull(visual);
            Assert.Equal("peranakan-etawah", visual.BreedId);
            Assert.Contains("pendulous ears", visual.DistinctiveFeatures);
        }

        [Fact]
        public void ReturnsNoInventedVisualProfileForBreedWithoutAppearanceEvidence()
        {
            var breeds = DefaultLivestockBreedCatalog.Create();
            var visuals = DefaultBreedVisualCatalog.Create();
            var service = new AnimalRegistrationService(breeds);
            var animal = service.Register("horse", "quarter-horse", "farm-1",
                AnimalSex.Male, default);

            Assert.Null(new AnimalVisualDescriptorResolver(breeds, visuals).Resolve(animal));
        }
    }
}