using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class ChickenBroilerReadinessTests
    {
        [Fact]
        public void CommercialBroilerIsInMarketWindowWhenAgeAndWeightMatchBenchmarks()
        {
            var bird = new AnimalIdentity(AnimalId.NewId(), "chicken", "CornishCross", "farm-1",
                AnimalSex.Female, default);
            var now = new SimulationTime(24L * 56);
            var condition = new AnimalConditionSnapshot(bird.Id, now, 1.8, 3, 95, 95, 5);
            var assessment = new ChickenBroilerReadinessEngine().Assess(
                bird, condition, now, ChickenBiologyProfileFactory.Create());

            Assert.Equal(56, assessment.AgeDays);
            Assert.Equal(ChickenBroilerReadinessStatus.MarketWindow, assessment.Status);
            Assert.True(assessment.IsWithinReferenceWeightRange);
        }

        [Fact]
        public void BroilerAssessmentSeparatesLowWeightFromOverdueAge()
        {
            var bird = new AnimalIdentity(AnimalId.NewId(), "chicken", "CornishCross", "farm-1",
                AnimalSex.Male, default);
            var profile = ChickenBiologyProfileFactory.Create();
            var engine = new ChickenBroilerReadinessEngine();

            var early = new SimulationTime(24L * 42);
            var lowWeight = new AnimalConditionSnapshot(bird.Id, early, 1.0, 3, 95, 95, 5);
            Assert.Equal(ChickenBroilerReadinessStatus.BelowTarget,
                engine.Assess(bird, lowWeight, early, profile).Status);

            var late = new SimulationTime(24L * 70);
            var heavier = new AnimalConditionSnapshot(bird.Id, late, 2.5, 3, 95, 95, 5);
            Assert.Equal(ChickenBroilerReadinessStatus.BeyondReferenceWindow,
                engine.Assess(bird, heavier, late, profile).Status);
        }
    }
}