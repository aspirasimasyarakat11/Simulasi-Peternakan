using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GrowthAssessmentTests
    {
        [Fact]
        public void InterpolatesTargetWeightBetweenReferencePoints()
        {
            var curve = new GrowthCurve("cattle-test", new[] {
                new GrowthCurvePoint(0, 40),
                new GrowthCurvePoint(100, 80),
                new GrowthCurvePoint(200, 120)
            });
            Assert.Equal(100, curve.GetTargetWeightKg(150), 6);
        }

        [Fact]
        public void CalculatesDeviationFromTargetWeight()
        {
            var id = AnimalId.NewId();
            var animal = new AnimalIdentity(id, "cattle", "breed", "farm", AnimalSex.Female, new SimulationTime(0));
            var condition = new AnimalConditionSnapshot(id, new SimulationTime(100), 88, 3, 90, 95, 5);
            var curve = new GrowthCurve("curve", new[] {
                new GrowthCurvePoint(0, 40),
                new GrowthCurvePoint(100, 80)
            });

            var result = new GrowthAssessmentEngine().Assess(animal, condition, curve);
            Assert.Equal(10, result.DeviationPercent, 6);
        }
        [Fact]
        public void RefusesGrowthAssessmentWhenBirthTimeIsUnknown()
        {
            var id = AnimalId.NewId();
            var animal = new AnimalIdentity(id, "cattle", "breed", "farm",
                AnimalSex.Female, new SimulationTime(0), birthTimeKnown: false);
            var condition = new AnimalConditionSnapshot(id, new SimulationTime(100), 88, 3, 90, 95, 5);
            var curve = new GrowthCurve("curve", new[] {
                new GrowthCurvePoint(0, 40),
                new GrowthCurvePoint(100, 80)
            });

            Assert.Throws<System.InvalidOperationException>(() =>
                new GrowthAssessmentEngine().Assess(animal, condition, curve));
        }
    }
}
