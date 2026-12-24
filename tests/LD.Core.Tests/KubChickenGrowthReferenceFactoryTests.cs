using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class KubChickenGrowthReferenceFactoryTests
    {
        [Theory]
        [InlineData(AnimalSex.Male, 0.03150, 0.500, 0.650, 0.750, 0.900, 1.650, 1.800)]
        [InlineData(AnimalSex.Female, 0.03012, 0.475, 0.555, 0.675, 0.825, 1.600, 1.750)]
        public void PreservesSexSpecificTelukCatiPopulationMeans(
            AnimalSex sex, double dayOne, double monthOne, double monthTwo,
            double monthThree, double monthFour, double monthFive, double monthSix)
        {
            var reference = KubChickenGrowthReferenceFactory.Create(sex);

            Assert.Equal("chicken", reference.SpeciesCode);
            Assert.Equal("kub", reference.BreedId);
            Assert.Equal(sex.ToString(), reference.SexScope);
            Assert.Equal(dayOne, reference.FindBenchmark(1).MeanWeightKg);
            Assert.Equal(monthOne, reference.FindBenchmark(30).MeanWeightKg);
            Assert.Equal(monthTwo, reference.FindBenchmark(60).MeanWeightKg);
            Assert.Equal(monthThree, reference.FindBenchmark(90).MeanWeightKg);
            Assert.Equal(monthFour, reference.FindBenchmark(120).MeanWeightKg);
            Assert.Equal(monthFive, reference.FindBenchmark(150).MeanWeightKg);
            Assert.Equal(monthSix, reference.FindBenchmark(180).MeanWeightKg);
            Assert.Null(reference.FindBenchmark(45));
            Assert.Null(reference.FindBenchmark(200));
            Assert.Null(reference.FindBenchmark(1).StandardDeviationKg);
            Assert.Contains("Teluk Cati", reference.PopulationScope);
            Assert.Contains("not a universal KUB target", reference.PopulationScope);
        }

        [Fact]
        public void RejectsUnknownSexRatherThanBlendingMaleAndFemaleMeans()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                KubChickenGrowthReferenceFactory.Create(AnimalSex.Unknown));
        }
    }
}
