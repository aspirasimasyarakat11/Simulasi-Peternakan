using System;
using System.Collections.Generic;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class PigLitterManagementTests
    {
        [Fact]
        public void CreatesTraceableLitterAndIndividualPigletCareRecords()
        {
            var sow = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", "farm-1",
                AnimalSex.Female, default);
            var boar = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc", "farm-1",
                AnimalSex.Male, default);
            var farrowedAt = new SimulationTime(24L * 200);
            var pigletA = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace-duroc", "farm-1",
                AnimalSex.Female, farrowedAt, sow.Id, boar.Id);
            var pigletB = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace-duroc", "farm-1",
                AnimalSex.Male, farrowedAt, sow.Id, boar.Id);
            var weights = new Dictionary<AnimalId, double>
            {
                [pigletA.Id] = 1.35,
                [pigletB.Id] = 1.42
            };

            var litter = new PigLitterManagementService().CreateLitter(
                Guid.NewGuid(), sow, boar, farrowedAt, weights, new[] { pigletA, pigletB });

            Assert.Equal(sow.Id, litter.SowId);
            Assert.Equal(boar.Id, litter.SireId);
            Assert.Equal(2, litter.BornAliveCount);
            Assert.Equal(2, litter.CurrentlyAliveCount);
            Assert.Equal(1.35, litter.GetPiglet(pigletA.Id).BirthWeightKg);
            Assert.Equal(sow.Id, litter.GetPiglet(pigletA.Id).GeneticDamId);
            Assert.Equal(sow.Id, litter.GetPiglet(pigletA.Id).NursingDamId);
        }

        [Fact]
        public void SupportsColostrumFosteringAndIndividualSurvivalEvents()
        {
            var sow = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", "farm-1",
                AnimalSex.Female, default);
            var boar = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc", "farm-1",
                AnimalSex.Male, default);
            var fosterSow = new AnimalIdentity(AnimalId.NewId(), "pig", "yorkshire", "farm-1",
                AnimalSex.Female, default);
            var bornAt = new SimulationTime(24L * 200);
            var piglet = new AnimalIdentity(AnimalId.NewId(), "pig", "cross", "farm-1",
                AnimalSex.Female, bornAt, sow.Id, boar.Id);
            var litter = new PigLitterManagementService().CreateLitter(
                Guid.NewGuid(), sow, boar, bornAt,
                new Dictionary<AnimalId, double> { [piglet.Id] = 1.3 },
                new[] { piglet });
            var record = litter.GetPiglet(piglet.Id);

            record.RecordColostrum(bornAt.AddHours(1));
            litter.CrossFoster(piglet.Id, fosterSow, true, bornAt.AddHours(2));
            record.MarkDeceased(bornAt.AddHours(48), "recorded neonatal loss");

            Assert.True(record.ColostrumRecorded);
            Assert.Equal(sow.Id, record.GeneticDamId);
            Assert.Equal(fosterSow.Id, record.NursingDamId);
            Assert.False(record.IsAlive);
            Assert.Equal(0, litter.CurrentlyAliveCount);
            Assert.Equal(1, litter.BornAliveCount);
        }

        [Fact]
        public void RejectsUnlinkedPigletsMissingWeightsAndInvalidFosterSow()
        {
            var sow = new AnimalIdentity(AnimalId.NewId(), "pig", "landrace", "farm-1",
                AnimalSex.Female, default);
            var boar = new AnimalIdentity(AnimalId.NewId(), "pig", "duroc", "farm-1",
                AnimalSex.Male, default);
            var at = new SimulationTime(24L * 200);
            var unrelated = new AnimalIdentity(AnimalId.NewId(), "pig", "cross", "farm-1",
                AnimalSex.Female, at, AnimalId.NewId(), boar.Id);
            var service = new PigLitterManagementService();

            Assert.Throws<InvalidOperationException>(() => service.CreateLitter(
                Guid.NewGuid(), sow, boar, at,
                new Dictionary<AnimalId, double> { [unrelated.Id] = 1.2 },
                new[] { unrelated }));
            Assert.Throws<ArgumentException>(() => service.CreateLitter(
                Guid.NewGuid(), sow, boar, at,
                new Dictionary<AnimalId, double>(),
                new[] { new AnimalIdentity(AnimalId.NewId(), "pig", "cross", "farm-1",
                    AnimalSex.Male, at, sow.Id, boar.Id) }));

            var valid = new AnimalIdentity(AnimalId.NewId(), "pig", "cross", "farm-1",
                AnimalSex.Male, at, sow.Id, boar.Id);
            var litter = service.CreateLitter(Guid.NewGuid(), sow, boar, at,
                new Dictionary<AnimalId, double> { [valid.Id] = 1.2 }, new[] { valid });
            var deadSow = new AnimalIdentity(AnimalId.NewId(), "pig", "yorkshire", "farm-1",
                AnimalSex.Female, default);
            Assert.Throws<InvalidOperationException>(() =>
                litter.CrossFoster(valid.Id, deadSow, false, at.AddHours(1)));
            Assert.Throws<InvalidOperationException>(() =>
                litter.CrossFoster(valid.Id, valid, true, at.AddHours(1)));
        }
    }
}