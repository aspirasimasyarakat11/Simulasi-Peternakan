using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class ReproductionCycleTests
    {
        private static AnimalIdentity Parent(AnimalSex sex)
        {
            return new AnimalIdentity(AnimalId.NewId(), "cattle", "breed", "farm", sex, new SimulationTime(0));
        }

        private static BreedingCandidate Candidate(AnimalIdentity animal)
        {
            return new BreedingCandidate(animal, AnimalLifecycleStatus.Alive, 90, false, new SimulationTime(0));
        }

        [Fact]
        public void GestationCannotCompleteBeforeDueTime()
        {
            var cycle = new ReproductiveCycle(Guid.NewGuid(), AnimalId.NewId(), "cattle",
                ReproductiveCycleType.Gestation, new SimulationTime(100), 10, 1, 1);
            Assert.False(cycle.IsDue(new SimulationTime(109)));
            Assert.Throws<InvalidOperationException>(() => cycle.Complete(new SimulationTime(109), 1));
            Assert.True(cycle.IsDue(new SimulationTime(110)));
            cycle.Complete(new SimulationTime(110), 1);
            Assert.Equal(ReproductiveCycleStatus.Completed, cycle.Status);
        }

        [Fact]
        public void AbortedCycleCannotBeCompleted()
        {
            var cycle = new ReproductiveCycle(Guid.NewGuid(), AnimalId.NewId(), "cattle",
                ReproductiveCycleType.Gestation, new SimulationTime(0), 5, 1, 1);
            cycle.Abort("incubator_failure");
            Assert.Equal(ReproductiveCycleStatus.Aborted, cycle.Status);
            Assert.Throws<InvalidOperationException>(() => cycle.Complete(new SimulationTime(10), 4));
        }

        [Fact]
        public void MammalianServiceRejectsAvianIncubationCycles()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "chicken", "breed", "farm", AnimalSex.Female, new SimulationTime(0));
            var sire = new AnimalIdentity(AnimalId.NewId(), "chicken", "breed", "farm", AnimalSex.Male, new SimulationTime(0));
            var candidateDam = new BreedingCandidate(dam, AnimalLifecycleStatus.Alive, 90, false, new SimulationTime(0));
            var candidateSire = new BreedingCandidate(sire, AnimalLifecycleStatus.Alive, 90, false, new SimulationTime(0));
            var profile = new ReproductionProfile("chicken", ReproductiveCycleType.EggIncubation,
                100, 100, 900, 200, 1, 12);

            Assert.Throws<InvalidOperationException>(() => new ReproductionService().Begin(
                candidateDam, candidateSire, profile, new SimulationTime(500), Guid.NewGuid()));
        }

        [Fact]
        public void ServiceUsesProfileInsteadOfHardCodedSpeciesDuration()
        {
            var dam = Parent(AnimalSex.Female);
            var sire = Parent(AnimalSex.Male);
            var profile = new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                100, 100, 900, 200, 1, 1);

            var cycle = new ReproductionService().Begin(Candidate(dam), Candidate(sire),
                profile, new SimulationTime(500), Guid.NewGuid());

            Assert.Equal(1400L, cycle.DueAt.TotalHours);
            Assert.Equal("cattle", cycle.SpeciesCode);
        }
        [Fact]
        public void MammalianServiceRejectsParentsWithUnknownBirthTime()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "cattle", "breed", "farm",
                AnimalSex.Female, new SimulationTime(0), birthTimeKnown: false);
            var sire = Parent(AnimalSex.Male);
            var profile = new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                100, 100, 900, 200, 1, 1);

            Assert.Throws<InvalidOperationException>(() => new ReproductionService().Begin(
                Candidate(dam), Candidate(sire), profile, new SimulationTime(500), Guid.NewGuid()));
        }
    }
}
