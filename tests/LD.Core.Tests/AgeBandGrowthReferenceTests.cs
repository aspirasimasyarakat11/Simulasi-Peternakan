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

        [Theory]
        [InlineData(AnimalSex.Male, 53.8, 243.8, 337.2, 432.7, 102.2, 154.2)]
        [InlineData(AnimalSex.Female, 56.6, 248.2, 343.6, 445.5, 103.6, 155.5)]
        public void ThoroughbredGrowthBenchmarksKeepSexSpecificWeightAndHeight(
            AnimalSex sex, double birthWeight, double sixMonthWeight, double twelveMonthWeight,
            double eighteenMonthWeight, double birthHeight, double eighteenMonthHeight)
        {
            var reference = ThoroughbredGrowthReferenceFactory.Create(sex);

            Assert.Equal("horse", reference.SpeciesCode);
            Assert.Equal("thoroughbred", reference.BreedId);
            Assert.Equal(birthWeight, reference.FindBenchmark(0).MeanWeightKg);
            Assert.Equal(sixMonthWeight, reference.FindBenchmark(183).MeanWeightKg);
            Assert.Equal(twelveMonthWeight, reference.FindBenchmark(365).MeanWeightKg);
            Assert.Equal(eighteenMonthWeight, reference.FindBenchmark(548).MeanWeightKg);
            Assert.Equal(birthHeight, reference.FindBenchmark(0).MeanWithersHeightCm);
            Assert.Equal(eighteenMonthHeight, reference.FindBenchmark(548).MeanWithersHeightCm);
            Assert.Equal(BiologicalEvidenceGrade.PeerReviewed, reference.EvidenceGrade);
            Assert.Null(reference.FindBenchmark(90));
        }

        [Fact]
        public void ThoroughbredGrowthReferenceRejectsUnknownSex()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() =>
                ThoroughbredGrowthReferenceFactory.Create(AnimalSex.Unknown));
        }

        [Fact]
        public void Ross308AsHatchedReferenceRetainsAllDailyWeightsThroughDay56()
        {
            var reference = Ross308GrowthReferenceFactory.CreateAsHatched();

            Assert.Equal("chicken", reference.SpeciesCode);
            Assert.Equal("ross-308", reference.BreedId);
            Assert.Equal("As-hatched; mixed-sex reference", reference.SexScope);
            Assert.Equal(57, reference.Points.Count);
            Assert.Equal(0.044, reference.FindBenchmark(0).MeanWeightKg);
            Assert.Equal(1.616, reference.FindBenchmark(28).MeanWeightKg);
            Assert.Equal(4.318, reference.FindBenchmark(56).MeanWeightKg);
            Assert.Null(reference.FindBenchmark(57));
            Assert.Equal(BiologicalEvidenceGrade.IndustryReference, reference.EvidenceGrade);
            Assert.Contains("not a local-breed target", reference.PopulationScope.ToLowerInvariant());
        }

        [Theory]
        [InlineData("Spring", 0.246, 3.216)]
        [InlineData("Summer", 0.264, 3.082)]
        [InlineData("Autumn", 0.238, 3.241)]
        [InlineData("Winter", 0.245, 3.331)]
        public void PekinDuckGrowthReferencesRetainSeasonSpecificExactTargets(
            string season, double daySevenWeightKg, double dayFortyTwoWeightKg)
        {
            var reference = season switch
            {
                "Spring" => PekinDuckGrowthReferenceFactory.CreateSpring(),
                "Summer" => PekinDuckGrowthReferenceFactory.CreateSummer(),
                "Autumn" => PekinDuckGrowthReferenceFactory.CreateAutumn(),
                _ => PekinDuckGrowthReferenceFactory.CreateWinter()
            };

            Assert.Equal("duck", reference.SpeciesCode);
            Assert.Equal("pekin", reference.BreedId);
            Assert.Contains(season + " seasonal mean", reference.SexScope);
            Assert.Equal(daySevenWeightKg, reference.FindBenchmark(7).MeanWeightKg);
            Assert.Equal(dayFortyTwoWeightKg, reference.FindBenchmark(42).MeanWeightKg);
            Assert.Null(reference.FindBenchmark(6));
            Assert.Null(reference.FindBenchmark(40));
            Assert.Equal(BiologicalEvidenceGrade.IndustryReference, reference.EvidenceGrade);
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