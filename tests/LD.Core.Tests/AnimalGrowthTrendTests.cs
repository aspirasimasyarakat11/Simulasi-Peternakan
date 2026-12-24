using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalGrowthTrendTests
    {
        [Fact]
        public void CalculatesObservedWeightChangeAndAverageDailyGain()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "cattle", "breed", "farm", AnimalSex.Female, new SimulationTime(0));
            var previous = Snapshot(id, 24, 100);
            var current = Snapshot(id, 24 + 72, 109);
            var trend = new AnimalGrowthTrendEngine().Assess(identity, previous, current);
            Assert.Equal(id, trend.AnimalId);
            Assert.Equal(72, trend.ElapsedHours);
            Assert.Equal(9, trend.WeightChangeKg, 6);
            Assert.Equal(9, trend.WeightChangePercent, 6);
            Assert.Equal(3, trend.AverageDailyGainKg, 6);
        }

        [Fact]
        public void PreservesNegativeWeightChangeInsteadOfClampingIt()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "goat", "breed", "farm", AnimalSex.Male, new SimulationTime(0));
            var trend = new AnimalGrowthTrendEngine().Assess(identity,
                Snapshot(id, 0, 40), Snapshot(id, 48, 38));
            Assert.Equal(-2, trend.WeightChangeKg, 6);
            Assert.Equal(-1, trend.AverageDailyGainKg, 6);
        }

        [Fact]
        public void RejectsSnapshotsFromDifferentAnimals()
        {
            var id = AnimalId.NewId();
            var otherId = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "sheep", "breed", "farm", AnimalSex.Female, new SimulationTime(0));
            Assert.Throws<InvalidOperationException>(() => new AnimalGrowthTrendEngine().Assess(
                identity, Snapshot(id, 0, 20), Snapshot(otherId, 24, 21)));
        }

        [Fact]
        public void RejectsNonChronologicalObservations()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "pig", "breed", "farm", AnimalSex.Female, new SimulationTime(0));
            Assert.Throws<InvalidOperationException>(() => new AnimalGrowthTrendEngine().Assess(
                identity, Snapshot(id, 48, 30), Snapshot(id, 24, 31)));
        }

        [Fact]
        public void RejectsObservationBeforeBirth()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "horse", "thoroughbred", "farm", AnimalSex.Female, new SimulationTime(48));
            Assert.Throws<InvalidOperationException>(() => new AnimalGrowthTrendEngine().Assess(
                identity, Snapshot(id, 24, 50), Snapshot(id, 72, 55)));
        }

        [Fact]
        public void RejectsZeroElapsedTime()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "duck", "breed", "farm", AnimalSex.Female, new SimulationTime(0));
            Assert.Throws<InvalidOperationException>(() => new AnimalGrowthTrendEngine().Assess(
                identity, Snapshot(id, 24, 2), Snapshot(id, 24, 2.1)));
        }

        [Fact]
        public void CalculatesGrowthDirectlyFromWeightOnlyObservations()
        {
            var id = AnimalId.NewId();
            var identity = new AnimalIdentity(id, "pig", "landrace", "farm", AnimalSex.Female, new SimulationTime(0));
            var previous = new AnimalWeightObservation(id, new SimulationTime(0), 1.4);
            var current = new AnimalWeightObservation(id, new SimulationTime(168), 5.6);
            var trend = new AnimalGrowthTrendEngine().Assess(identity, previous, current);
            Assert.Equal(4.2, trend.WeightChangeKg, 6);
            Assert.Equal(0.6, trend.AverageDailyGainKg, 6);
        }

        [Fact]
        public void RejectsInvalidWeightOnlyObservations()
        {
            var id = AnimalId.NewId();
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AnimalWeightObservation(id, new SimulationTime(0), 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new AnimalWeightObservation(id, new SimulationTime(0), double.NaN));
        }

        private static AnimalConditionSnapshot Snapshot(AnimalId id, long hour, double weight) =>
            new AnimalConditionSnapshot(id, new SimulationTime(hour), weight, 3, 90, 95, 5);
    }
}