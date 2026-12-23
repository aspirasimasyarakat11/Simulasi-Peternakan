using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class HorseTrainingWorkloadTrendTests
    {
        private static AnimalIdentity Horse() =>
            new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred", "farm-1",
                AnimalSex.Male, new SimulationTime(0));

        [Fact]
        public void ComparesTwoEqualSevenDayWindowsWithoutTreatingTheDeltaAsDiagnosis()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            var service = new HorseTrainingSessionService();
            service.Record(horse, ledger, new SimulationTime(10), new SimulationTime(11),
                HorseTrainingDiscipline.Groundwork, HorseTrainingIntensity.Light, null, 100);
            service.Record(horse, ledger, new SimulationTime(100), new SimulationTime(102),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Moderate, 4, 120);
            service.Record(horse, ledger, new SimulationTime(167), new SimulationTime(169),
                HorseTrainingDiscipline.Trail, HorseTrainingIntensity.Heavy, 8, 180);
            service.Record(horse, ledger, new SimulationTime(200), new SimulationTime(201),
                HorseTrainingDiscipline.Endurance, HorseTrainingIntensity.Heavy, 6, 140);
            service.Record(horse, ledger, new SimulationTime(335), new SimulationTime(336),
                HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Light, null, 160);

            var trend = new HorseTrainingWorkloadTrendAssessmentEngine().Compare(
                ledger, new SimulationTime(336));

            Assert.True(trend.HasFullCurrentPeriod);
            Assert.True(trend.HasFullPreviousPeriod);
            Assert.Equal(168, trend.PeriodHours);
            Assert.Equal(2, trend.CurrentPeriod.SessionCount);
            Assert.Equal(120d, trend.CurrentPeriod.TotalMinutes);
            Assert.Equal(60d, trend.CurrentPeriod.LightMinutes);
            Assert.Equal(60d, trend.CurrentPeriod.HeavyMinutes);
            Assert.Equal(150d, trend.CurrentPeriod.DurationWeightedAverageHeartRateBpm.Value);
            Assert.Equal(2, trend.PreviousPeriod.SessionCount);
            Assert.Equal(180d, trend.PreviousPeriod.TotalMinutes);
            Assert.Equal(-60d, trend.TotalMinutesChange.Value);
            Assert.InRange(trend.TotalMinutesChangePercent.Value, -33.334, -33.333);
        }

        [Fact]
        public void DoesNotCompareAnIncompletePreviousWindow()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            new HorseTrainingSessionService().Record(horse, ledger,
                new SimulationTime(100), new SimulationTime(101),
                HorseTrainingDiscipline.Trail, HorseTrainingIntensity.Light);

            var trend = new HorseTrainingWorkloadTrendAssessmentEngine().Compare(
                ledger, new SimulationTime(200));

            Assert.False(trend.HasFullCurrentPeriod);
            Assert.False(trend.HasFullPreviousPeriod);
            Assert.Equal(60d, trend.CurrentPeriod.TotalMinutes);
            Assert.Equal(0, trend.PreviousPeriod.SessionCount);
            Assert.Null(trend.TotalMinutesChange);
            Assert.Null(trend.TotalMinutesChangePercent);
        }

        [Fact]
        public void KeepsPercentageUndefinedWhenPreviousWindowHasNoRecordedWork()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            new HorseTrainingSessionService().Record(horse, ledger,
                new SimulationTime(200), new SimulationTime(201),
                HorseTrainingDiscipline.Groundwork, HorseTrainingIntensity.Moderate);

            var trend = new HorseTrainingWorkloadTrendAssessmentEngine().Compare(
                ledger, new SimulationTime(336));

            Assert.True(trend.HasFullCurrentPeriod);
            Assert.True(trend.HasFullPreviousPeriod);
            Assert.Equal(60d, trend.TotalMinutesChange.Value);
            Assert.Null(trend.TotalMinutesChangePercent);
        }

        [Fact]
        public void RejectsInvalidWindowLength()
        {
            var horse = Horse();
            var ledger = new HorseTrainingLedger(horse.Id);
            var engine = new HorseTrainingWorkloadTrendAssessmentEngine();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                engine.Compare(ledger, new SimulationTime(336), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                engine.Compare(ledger, new SimulationTime(336), -1));
            Assert.Throws<ArgumentNullException>(() =>
                engine.Compare(null, new SimulationTime(336)));
            var zeroHourTrend = engine.Compare(ledger, new SimulationTime(0));
            Assert.False(zeroHourTrend.HasFullCurrentPeriod);
            Assert.Equal(0, zeroHourTrend.CurrentPeriod.SessionCount);
        }
    }
}
