using System.Collections.Generic;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AnimalWeightHistoryProjectorTests
    {
        [Fact]
        public void JoinsBirthWeightToLaterMeasuredConditionWeightsWithoutInventingConditionScores()
        {
            var piglet = AnimalId.NewId();
            var birth = Neonatal(piglet, 0, 12, 1.35);
            var condition = new PersistedAnimalConditionSnapshot("farm-a", piglet,
                new SimulationTime(168), 5.2, 2.5, 91, 94, 8);
            var history = new AnimalWeightHistoryProjector().Build(piglet, "farm-a",
                new[] { birth }, new[] { condition });
            Assert.Equal(2, history.Count);
            Assert.Equal(1.35, history[0].WeightKg, 6);
            Assert.Equal("piglet_birth_weight", history[0].SourceCode);
            Assert.Equal(0, history[0].ObservedAt.TotalHours);
            Assert.Equal(5.2, history[1].WeightKg, 6);
            Assert.Equal("condition_snapshot", history[1].SourceCode);
            Assert.Equal(168, history[1].ObservedAt.TotalHours);
        }

        [Fact]
        public void UsesLatestRecordedBirthWeightCorrectionWithoutDuplicatingBirthPoint()
        {
            var piglet = AnimalId.NewId();
            var first = Neonatal(piglet, 0, 12, 1.2);
            var correction = Neonatal(piglet, 0, 36, 1.28);
            var history = new AnimalWeightHistoryProjector().Build(piglet, "farm-a",
                new[] { first, correction }, new PersistedAnimalConditionSnapshot[0]);
            var point = Assert.Single(history);
            Assert.Equal(1.28, point.WeightKg, 6);
            Assert.Equal(0, point.ObservedAt.TotalHours);
        }

        [Fact]
        public void ExcludesOtherAnimalsAndFarmsAndDoesNotInventMissingBirthWeight()
        {
            var piglet = AnimalId.NewId();
            var other = AnimalId.NewId();
            var neonatal = new[] { Neonatal(piglet, 0, 12, null), Neonatal(other, 0, 12, 1.1) };
            var conditions = new[]
            {
                new PersistedAnimalConditionSnapshot("farm-a", piglet, new SimulationTime(48), 2.1, 3, 90, 90, 5),
                new PersistedAnimalConditionSnapshot("farm-b", piglet, new SimulationTime(72), 2.4, 3, 90, 90, 5)
            };
            var history = new AnimalWeightHistoryProjector().Build(piglet, "farm-a", neonatal, conditions);
            var point = Assert.Single(history);
            Assert.Equal(2.1, point.WeightKg, 6);
            Assert.Equal("condition_snapshot", point.SourceCode);
            Assert.All(history, x => Assert.Equal("farm-a", x.FarmId));
        }

        [Fact]
        public void BuildsAverageDailyGainFromBirthWeightAndSubsequentMeasuredWeights()
        {
            var piglet = AnimalId.NewId();
            var identity = new AnimalIdentity(piglet, "pig", "landrace", "farm-a",
                AnimalSex.Female, new SimulationTime(0));
            var history = new[]
            {
                new AnimalWeightHistoryEntry(piglet, "farm-a", new SimulationTime(0),
                    1.4, "piglet_birth_weight", "birth"),
                new AnimalWeightHistoryEntry(piglet, "farm-a", new SimulationTime(168),
                    5.6, "condition_snapshot", "week-1"),
                new AnimalWeightHistoryEntry(piglet, "farm-a", new SimulationTime(336),
                    10.5, "condition_snapshot", "week-2")
            };
            var trends = new AnimalWeightHistoryProjector().BuildTrends(identity, history);
            Assert.Equal(2, trends.Count);
            Assert.Equal(0.6, trends[0].AverageDailyGainKg, 6);
            Assert.Equal(0.7, trends[1].AverageDailyGainKg, 6);
        }

        [Fact]
        public void RejectsDuplicateObservationTimesWhenBuildingGrowthTrends()
        {
            var piglet = AnimalId.NewId();
            var identity = new AnimalIdentity(piglet, "pig", "landrace", "farm-a",
                AnimalSex.Female, new SimulationTime(0));
            var history = new[]
            {
                new AnimalWeightHistoryEntry(piglet, "farm-a", new SimulationTime(0), 1.4, "birth", "a"),
                new AnimalWeightHistoryEntry(piglet, "farm-a", new SimulationTime(0), 1.5, "correction", "b")
            };
            Assert.Throws<System.InvalidOperationException>(() =>
                new AnimalWeightHistoryProjector().BuildTrends(identity, history));
        }

        private static PigletNeonatalObservation Neonatal(AnimalId piglet, long birthHour,
            long recordedHour, double? birthWeight) =>
            new PigletNeonatalObservation(piglet, null, "farm-a",
                new SimulationTime(birthHour), new SimulationTime(recordedHour), birthWeight,
                "not_assessed", null, null, null, "unknown");
    }
}