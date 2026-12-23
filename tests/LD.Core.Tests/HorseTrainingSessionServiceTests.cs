using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class HorseTrainingSessionServiceTests
    {
        private static AnimalIdentity Horse() =>
            new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred", "farm-1",
                AnimalSex.Male, new SimulationTime(0));

        [Fact]
        public void RecordsCompletedTrainingSessionWithMeasuredWorkload()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            var trainerId = Guid.NewGuid();
            var record = new HorseTrainingSessionService().Record(horse, ledger,
                new SimulationTime(10), new SimulationTime(11),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Moderate,
                5.5, 128, trainerId, "Morning schooling");

            Assert.Same(record, ledger.Records[0]);
            Assert.Equal(60, record.DurationMinutes);
            Assert.Equal(5.5, record.DistanceKm.Value);
            Assert.Equal(128d, record.AverageHeartRateBpm.Value);
            Assert.Equal(trainerId, record.TrainerStaffId.Value);
            Assert.Equal("Morning schooling", record.Notes);
        }

        [Fact]
        public void SummarizesIntensityDurationDistanceAndMeasuredHeartRate()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            var service = new HorseTrainingSessionService();
            service.Record(horse, ledger, new SimulationTime(0), new SimulationTime(1),
                HorseTrainingDiscipline.Groundwork, HorseTrainingIntensity.Light);
            service.Record(horse, ledger, new SimulationTime(2), new SimulationTime(3),
                HorseTrainingDiscipline.Jumping, HorseTrainingIntensity.Moderate,
                5, 120);
            service.Record(horse, ledger, new SimulationTime(4), new SimulationTime(6),
                HorseTrainingDiscipline.Endurance, HorseTrainingIntensity.Heavy,
                12, 150);
            service.Record(horse, ledger, new SimulationTime(10), new SimulationTime(11),
                HorseTrainingDiscipline.Trail, HorseTrainingIntensity.Light);

            var summary = new HorseTrainingLoadAssessmentEngine().Summarize(
                ledger, new SimulationTime(0), new SimulationTime(8));

            Assert.Equal(3, summary.SessionCount);
            Assert.Equal(240, summary.TotalMinutes);
            Assert.Equal(60, summary.LightMinutes);
            Assert.Equal(60, summary.ModerateMinutes);
            Assert.Equal(120, summary.HeavyMinutes);
            Assert.Equal(17, summary.RecordedDistanceKm);
            Assert.Equal(2, summary.DistanceSessionCount);
            Assert.Equal(140, summary.DurationWeightedAverageHeartRateBpm.Value);
        }

        [Fact]
        public void ReturnsEmptySummaryForWindowWithoutSessions()
        {
            var horse = Horse();
            var summary = new HorseTrainingLoadAssessmentEngine().Summarize(
                new HorseTrainingLedger(horse.Id), new SimulationTime(0), new SimulationTime(24));
            Assert.Equal(0, summary.SessionCount);
            Assert.Equal(0, summary.TotalMinutes);
            Assert.Null(summary.DurationWeightedAverageHeartRateBpm);
        }

        [Fact]
        public void RejectsWrongAnimalLedgerChronologyAndInvalidMeasurements()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            var service = new HorseTrainingSessionService();
            Assert.Throws<InvalidOperationException>(() => service.Record(
                new AnimalIdentity(AnimalId.NewId(), "goat", "local", "farm-1",
                    AnimalSex.Male, new SimulationTime(0)), ledger,
                new SimulationTime(0), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light));
            Assert.Throws<InvalidOperationException>(() => service.Record(
                horse, new HorseTrainingLedger(AnimalId.NewId()),
                new SimulationTime(0), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light));
            Assert.Throws<ArgumentException>(() => service.Record(horse, ledger,
                new SimulationTime(60), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.Record(horse, ledger,
                new SimulationTime(0), new SimulationTime(60),
                (HorseTrainingDiscipline)99, HorseTrainingIntensity.Light));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.Record(horse, ledger,
                new SimulationTime(0), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, (HorseTrainingIntensity)99));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.Record(horse, ledger,
                new SimulationTime(0), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => service.Record(horse, ledger,
                new SimulationTime(0), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light,
                null, double.NaN));
            Assert.Empty(ledger.Records);
        }

        [Fact]
        public void LedgerRejectsForeignRecordAndDuplicateAppend()
        {
            var horse = Horse();
            var other = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            var record = new HorseTrainingSessionService().Record(horse, ledger,
                new SimulationTime(0), new SimulationTime(60),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light);
            Assert.Throws<InvalidOperationException>(() => new HorseTrainingLedger(other.Id).Append(record));
            Assert.Throws<InvalidOperationException>(() => ledger.Append(record));
        }
    }
}
