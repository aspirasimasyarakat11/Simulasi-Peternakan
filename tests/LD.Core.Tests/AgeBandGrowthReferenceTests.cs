using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class AgeBandGrowthReferenceTests
    {
        [Theory]
        [InlineData(AnimalSex.Male, 1.81, 6.69)]
        [InlineData(AnimalSex.Female, 1.74, 6.41)]
        public void KacangGoatGrowthBenchmarksSeparateSexAtBirthAndWeaning(
            AnimalSex sex, double birthWeight, double weaningWeight)
        {
            var reference = KacangGoatGrowthReferenceFactory.Create(sex);

            Assert.Equal("goat", reference.SpeciesCode);
            Assert.Equal("kacang", reference.BreedId);
            Assert.Equal(sex == AnimalSex.Male ? "Male kids" : "Female kids", reference.SexScope);
            Assert.Equal(birthWeight, reference.FindBenchmark(0).MeanWeightKg);
            Assert.Equal(weaningWeight, reference.FindBenchmark(90).MeanWeightKg);
            Assert.Null(reference.FindBenchmark(180));
        }

        [Fact]
        public void PeranakanEtawahFemaleBenchmarksUseSourcedAgeBandsAndStandardDeviations()
        {
            var reference = PeranakanEtawahGrowthReferenceFactory.CreateFemale();

            Assert.Equal(22, reference.FindBenchmark(250).MeanWeightKg);
            Assert.Equal(5, reference.FindBenchmark(250).StandardDeviationKg);
            Assert.Equal(34, reference.FindBenchmark(500).MeanWeightKg);
            Assert.Equal(41, reference.FindBenchmark(1000).MeanWeightKg);
            Assert.Null(reference.FindBenchmark(170));
        }

        [Fact]
        public void GarutSheepBenchmarksRetainExactAgePointsWithoutInventedInterpolation()
        {
            var reference = GarutSheepGrowthReferenceFactory.Create();

            Assert.Equal(17.21, reference.FindBenchmark(180).MeanWeightKg);
            Assert.Equal(24.41, reference.FindBenchmark(270).MeanWeightKg);
            Assert.Equal(29.20, reference.FindBenchmark(365).MeanWeightKg);
            Assert.Null(reference.FindBenchmark(220));
        }
    }
}