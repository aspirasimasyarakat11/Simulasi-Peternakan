using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class ReproductiveRecoveryTests
    {
        private static GenotypeProfile Genotype(AnimalIdentity animal) =>
            new GenotypeProfile(animal.Id, animal.SpeciesCode,
                new[] { new LocusGenotype("coat", "black", "red") });

        [Fact]
        public void SuccessfulMammalianBirthRecordsPostpartumRecovery()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-1",
                AnimalSex.Female, default);
            var sire = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-1",
                AnimalSex.Male, default);
            var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "cattle",
                ReproductiveCycleType.Gestation, default, 283L * 24, 1, 1, sire.Id);
            var birthAt = new SimulationTime(283L * 24);
            var recovery = new ReproductiveRecoveryLedger();

            new MammalianBirthService().Deliver(cycle, dam, Genotype(dam), sire,
                Genotype(sire), "bali-cross", new[] { AnimalSex.Female },
                birthAt, new SeededAlleleRandomSource(10), recovery, 45L * 24L);

            Assert.False(recovery.IsEligible(dam.Id, birthAt));
            Assert.True(recovery.IsEligible(dam.Id, birthAt.AddHours(45L * 24L)));
            Assert.True(recovery.TryGetNextEligibleAt(dam.Id, out var next));
            Assert.Equal(birthAt.AddHours(45L * 24L), next);
        }

        [Fact]
        public void InvalidRecoveryConfigurationDoesNotCompleteBirthOrCreateRecovery()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "goat", "boer", "farm-1",
                AnimalSex.Female, default);
            var sire = new AnimalIdentity(AnimalId.NewId(), "goat", "boer", "farm-1",
                AnimalSex.Male, default);
            var cycle = new ReproductiveCycle(Guid.NewGuid(), dam.Id, "goat",
                ReproductiveCycleType.Gestation, default, 150L * 24, 1, 3, sire.Id);
            var recovery = new ReproductiveRecoveryLedger();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new MammalianBirthService().Deliver(cycle, dam, Genotype(dam), sire,
                    Genotype(sire), "boer-cross", new[] { AnimalSex.Female },
                    new SimulationTime(150L * 24), new SeededAlleleRandomSource(11),
                    recovery, -1));

            Assert.Equal(ReproductiveCycleStatus.InProgress, cycle.Status);
            Assert.False(recovery.TryGetNextEligibleAt(dam.Id, out _));
        }

        [Fact]
        public void ReproductionServiceBlocksDamDuringRecordedPostpartumRecovery()
        {
            var dam = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-1",
                AnimalSex.Female, default);
            var sire = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali", "farm-1",
                AnimalSex.Male, default);
            var damCandidate = new BreedingCandidate(dam, AnimalLifecycleStatus.Alive, 90, false, default);
            var sireCandidate = new BreedingCandidate(sire, AnimalLifecycleStatus.Alive, 90, false, default);
            var profile = new ReproductionProfile("cattle", ReproductiveCycleType.Gestation,
                0, 0, 283L * 24, 0, 1, 1);
            var recovery = new ReproductiveRecoveryLedger();
            recovery.RecordBirth(dam.Id, default, 45L * 24L);

            Assert.Throws<InvalidOperationException>(() =>
                new ReproductionService().Begin(damCandidate, sireCandidate,
                    profile, new SimulationTime(100), Guid.NewGuid(), recovery));

            var cycle = new ReproductionService().Begin(damCandidate, sireCandidate,
                profile, new SimulationTime(45L * 24L), Guid.NewGuid(), recovery);
            Assert.Equal(dam.Id, cycle.DamId);
        }

        [Fact]
        public void CannotRecordAnotherBirthBeforePreviousRecoveryCompletes()
        {
            var damId = AnimalId.NewId();
            var recovery = new ReproductiveRecoveryLedger();
            recovery.RecordBirth(damId, default, 30L * 24L);

            Assert.Throws<InvalidOperationException>(() =>
                recovery.RecordBirth(damId, new SimulationTime(20L * 24L), 30L * 24L));
            recovery.RecordBirth(damId, new SimulationTime(30L * 24L), 30L * 24L);
            Assert.True(recovery.IsEligible(damId, new SimulationTime(60L * 24L)));
        }
    }
}