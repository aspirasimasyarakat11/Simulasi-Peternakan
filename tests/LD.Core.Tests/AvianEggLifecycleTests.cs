using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AvianEggLifecycleTests
    {
        private static AnimalId Id(int value) => new AnimalId(Guid.Parse($"00000000-0000-0000-0000-{value:000000000000}"));

        [Fact]
        public void EggTracksFertilityIncubationCandlingAndHatchIndividually()
        {
            var dam = Id(1);
            var sire = Id(2);
            var chick = Id(3);
            var egg = new AvianEgg(Guid.NewGuid(), dam, "chicken", new SimulationTime(100));
            egg.MarkFertilized(sire);
            egg.BeginIncubation(new SimulationTime(120), 21 * 24);
            egg.RecordCandling(new SimulationTime(200), true);
            egg.Hatch(new SimulationTime(120 + 21 * 24), chick);

            Assert.Equal(AvianEggStatus.Hatched, egg.Status);
            Assert.Equal(sire, egg.SireId.Value);
            Assert.Equal(chick, egg.HatchlingId.Value);
            Assert.True(egg.LastEmbryoViability);
        }

        [Fact]
        public void RestoresValidatedFertilizedAndIncubatingEggStates()
        {
            var egg = new AvianEgg(Guid.NewGuid(), Id(1), "duck", new SimulationTime(100));
            egg.MarkFertilized(Id(2));
            egg.BeginIncubation(new SimulationTime(120), 28 * 24);
            egg.RecordCandling(new SimulationTime(200), true);

            var restored = AvianEgg.Restore(egg.EggId, egg.DamId, egg.SpeciesCode,
                egg.LaidAt, egg.Status, egg.SireId, egg.IncubationStartedAt,
                egg.DueAt, egg.LastCandledAt, egg.LastEmbryoViability,
                egg.HatchlingId, egg.OutcomeReason, new SimulationTime(200));

            Assert.Equal(AvianEggStatus.Incubating, restored.Status);
            Assert.Equal(Id(2), restored.SireId.Value);
            Assert.Equal(new SimulationTime(120), restored.IncubationStartedAt.Value);
            Assert.Equal(new SimulationTime(792), restored.DueAt.Value);
            Assert.True(restored.LastEmbryoViability);
        }

        [Fact]
        public void RestoreRejectsInconsistentLifecycleFields()
        {
            Assert.Throws<ArgumentException>(() => AvianEgg.Restore(Guid.NewGuid(),
                Id(1), "chicken", new SimulationTime(10), AvianEggStatus.Hatched,
                null, null, null, null, null, null, null, new SimulationTime(10)));
        }

        [Fact]
        public void InfertileEggCannotEnterIncubation()
        {
            var egg = new AvianEgg(Guid.NewGuid(), Id(1), "duck", new SimulationTime(10));
            egg.MarkInfertile();
            Assert.Equal(AvianEggStatus.Infertile, egg.Status);
            Assert.Throws<InvalidOperationException>(() => egg.BeginIncubation(new SimulationTime(10), 28 * 24));
        }

        [Fact]
        public void NonViableEmbryoFailsAndCannotHatch()
        {
            var egg = new AvianEgg(Guid.NewGuid(), Id(1), "chicken", new SimulationTime(10));
            egg.MarkFertilized(Id(2));
            egg.BeginIncubation(new SimulationTime(10), 21 * 24);
            egg.RecordCandling(new SimulationTime(100), false);
            Assert.Equal(AvianEggStatus.Failed, egg.Status);
            Assert.Throws<InvalidOperationException>(() => egg.Hatch(new SimulationTime(514), Id(3)));
        }

        [Fact]
        public void ClutchKeepsEggOutcomesSeparateAndRejectsWrongDam()
        {
            var dam = Id(1);
            var clutch = new AvianEggClutch(Guid.NewGuid(), dam, "duck", new SimulationTime(10));
            var first = new AvianEgg(Guid.NewGuid(), dam, "duck", new SimulationTime(11));
            var second = new AvianEgg(Guid.NewGuid(), dam, "duck", new SimulationTime(12));
            clutch.AddEgg(first);
            clutch.AddEgg(second);
            first.MarkInfertile();
            Assert.Equal(2, clutch.Eggs.Count);
            Assert.Equal(1, clutch.InfertileCount);
            Assert.Throws<InvalidOperationException>(() =>
                clutch.AddEgg(new AvianEgg(Guid.NewGuid(), Id(9), "duck", new SimulationTime(13))));
        }
    }
}
