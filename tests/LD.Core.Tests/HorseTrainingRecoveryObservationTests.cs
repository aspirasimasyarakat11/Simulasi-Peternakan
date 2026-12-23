using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class HorseTrainingRecoveryObservationTests
    {
        private static AnimalIdentity Horse() =>
            new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred", "farm-1",
                AnimalSex.Male, new SimulationTime(0));

        [Fact]
        public void RecordsMeasuredRecoveryValuesAgainstCompletedHorseSession()
        {
            var horse = Horse();
            var session = HorseTrainingSessionRecord.Create(horse.Id,
                new SimulationTime(10), new SimulationTime(11),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Moderate,
                4.5, 132);
            var observation = new HorseTrainingRecoveryObservationService().Record(
                horse, session, 5, 96, 18, "standard_1_5_15",
                "Indoor arena; same footing", "Horse calm after cool-down");

            Assert.Equal(horse.Id, observation.HorseId);
            Assert.Equal(session.RecordId, observation.TrainingRecordId);
            Assert.Equal(5, observation.MinutesAfterEnd);
            Assert.Equal(96, observation.HeartRateBpm.Value);
            Assert.Equal(18, observation.RespirationRateBpm.Value);
            Assert.Equal("standard_1_5_15", observation.ProtocolCode);
            Assert.Equal("Indoor arena; same footing", observation.EnvironmentNotes);
        }

        [Fact]
        public void AllowsOnePhysiologicalMeasureButRequiresAtLeastOne()
        {
            var horse = Horse();
            var session = HorseTrainingSessionRecord.Create(horse.Id,
                new SimulationTime(10), new SimulationTime(11),
                HorseTrainingDiscipline.Trail, HorseTrainingIntensity.Light);
            var service = new HorseTrainingRecoveryObservationService();

            Assert.NotNull(service.Record(horse, session, 10, 72, null, "field-test"));
            Assert.NotNull(service.Record(horse, session, 15, null, 14, "field-test"));
            Assert.Throws<ArgumentException>(() => service.Record(
                horse, session, 20, null, null, "field-test"));
        }

        [Fact]
        public void RejectsInvalidIdentityTimingMeasurementsAndProtocol()
        {
            var horse = Horse();
            var session = HorseTrainingSessionRecord.Create(horse.Id,
                new SimulationTime(10), new SimulationTime(11),
                HorseTrainingDiscipline.Groundwork, HorseTrainingIntensity.Light);
            var service = new HorseTrainingRecoveryObservationService();

            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Record(horse, session, 0, 80, null, "test"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Record(horse, session, 5, double.NaN, null, "test"));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Record(horse, session, 5, null, double.PositiveInfinity, "test"));
            Assert.Throws<ArgumentException>(() =>
                service.Record(horse, session, 5, 80, null, " "));
            Assert.Throws<ArgumentException>(() =>
                service.Record(horse, session, 5, 80, null, new string('x', 81)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                service.Record(horse, session, 5, 80, null, "test", new string('x', 501)));
            Assert.Throws<InvalidOperationException>(() =>
                service.Record(new AnimalIdentity(AnimalId.NewId(), "goat", "local", "farm-1",
                    AnimalSex.Female, new SimulationTime(0)), session, 5, 80, null, "test"));
            Assert.Throws<InvalidOperationException>(() =>
                service.Record(Horse(), session, 5, 80, null, "test"));
        }
    }
}
