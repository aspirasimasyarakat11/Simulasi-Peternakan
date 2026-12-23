using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalIdentityTests
    {
        [Fact]
        public void CreatesStableIdentityAndNormalizesSpeciesCode()
        {
            var id = AnimalId.NewId();
            var animal = new AnimalIdentity(id, " CATTLE ", "holstein", "farm-01",
                AnimalSex.Female, new SimulationTime(100));

            Assert.Equal(id, animal.Id);
            Assert.Equal("cattle", animal.SpeciesCode);
            Assert.Equal("holstein", animal.BreedId);
            Assert.True(animal.BirthTimeKnown);
            Assert.True(animal.TryGetAgeHours(new SimulationTime(150), out long ageHours));
            Assert.Equal(50, ageHours);
        }

        [Fact]
        public void UnknownBirthTimeIsExplicitAndUsesZeroSentinel()
        {
            var animal = new AnimalIdentity(AnimalId.NewId(), "cattle", "unassigned",
                "farm", AnimalSex.Unknown, new SimulationTime(0), birthTimeKnown: false);

            Assert.False(animal.BirthTimeKnown);
            Assert.Equal(0, animal.BirthTime.TotalHours);
            Assert.False(animal.TryGetAgeHours(new SimulationTime(500), out long unknownAge));
            Assert.Equal(0, unknownAge);
        }

        [Fact]
        public void UnknownBirthTimeRejectsNonZeroSentinel()
        {
            Assert.Throws<ArgumentException>(() => new AnimalIdentity(AnimalId.NewId(),
                "cattle", "unassigned", "farm", AnimalSex.Unknown,
                new SimulationTime(12), birthTimeKnown: false));
        }

        [Fact]
        public void RejectsSelfParent()
        {
            var id = AnimalId.NewId();
            Assert.Throws<ArgumentException>(() => new AnimalIdentity(id, "cattle", "breed",
                "farm", AnimalSex.Female, new SimulationTime(0), damId: id));
        }

        [Fact]
        public void RejectsSameDamAndSire()
        {
            var parent = AnimalId.NewId();
            Assert.Throws<ArgumentException>(() => new AnimalIdentity(AnimalId.NewId(), "cattle",
                "breed", "farm", AnimalSex.Female, new SimulationTime(0), parent, parent));
        }

        [Fact]
        public void AnimalIdsAreNeverEmpty()
        {
            Assert.Throws<ArgumentException>(() => new AnimalId(Guid.Empty));
        }
    }
}
