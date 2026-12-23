using System;
using System.Linq;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class IndonesianDuckFirstLayReferenceTests
    {
        [Fact]
        public void ReferenceCatalogContainsFourDirectionSpecificGenotypes()
        {
            var refs = IndonesianDuckFirstLayReferenceFactory.CreateAll();
            Assert.Equal(4, refs.Count);
            Assert.Equal(24.27, refs.Single(x => x.GenotypeCode == "AA").MeanAgeAtFirstLayWeeks);
            Assert.Equal(24.53, refs.Single(x => x.GenotypeCode == "MM").MeanAgeAtFirstLayWeeks);
            Assert.Equal(23.07, refs.Single(x => x.GenotypeCode == "AM").MeanAgeAtFirstLayWeeks);
            Assert.Equal(21.87, refs.Single(x => x.GenotypeCode == "MA").MeanAgeAtFirstLayWeeks);
            Assert.Equal("alabio", refs.Single(x => x.GenotypeCode == "AM").SireBreedId);
            Assert.Equal("mojosari", refs.Single(x => x.GenotypeCode == "AM").DamBreedId);
            Assert.Equal("mojosari", refs.Single(x => x.GenotypeCode == "MA").SireBreedId);
            Assert.Equal("alabio", refs.Single(x => x.GenotypeCode == "MA").DamBreedId);
        }

        [Fact]
        public void ComparesMeasuredFirstLayEventToItsExactGenotypeReference()
        {
            var reference = IndonesianDuckFirstLayReferenceFactory.FindByBreedId("mojosari-alabio-ma");
            var duck = new AnimalIdentity(AnimalId.NewId(), "duck", "mojosari-alabio-ma",
                "farm-1", AnimalSex.Female, new SimulationTime(0));
            var firstEggAt = new SimulationTime(21L * 7L * 24L);
            var result = new DuckFirstLayBenchmarkAssessmentEngine().Assess(
                duck, firstEggAt, 1.82, 57.0, reference);

            Assert.Equal("MA", result.GenotypeCode);
            Assert.Equal(21, result.ObservedAgeWeeks);
            Assert.Equal(21.87, result.ReferenceMeanAgeWeeks);
            Assert.Equal(-0.87, result.AgeDifferenceWeeks, 2);
            Assert.Equal(1820, result.ObservedBodyWeightGrams);
            Assert.Equal(1803, result.ReferenceMeanBodyWeightGrams);
            Assert.Equal(17, result.BodyWeightDifferenceGrams);
            Assert.Equal(57, result.ObservedFirstEggWeightGrams);
            Assert.Equal(56.66, result.ReferenceMeanFirstEggWeightGrams);
            Assert.Equal(74.22, result.ReferenceMeanEggsInFirstThreeMonths);
            Assert.Equal(50, result.ReferenceSampleSize);
        }

        [Fact]
        public void RejectsWrongBreedUnknownBirthAndInvalidMeasurements()
        {
            var reference = IndonesianDuckFirstLayReferenceFactory.FindByBreedId("alabio");
            var engine = new DuckFirstLayBenchmarkAssessmentEngine();
            var time = new SimulationTime(24L * 180);
            var duck = new AnimalIdentity(AnimalId.NewId(), "duck", "mojosari",
                "farm-1", AnimalSex.Female, new SimulationTime(0));

            Assert.Throws<InvalidOperationException>(() => engine.Assess(duck, time, 1.8, 56, reference));
            var unknownBirth = new AnimalIdentity(AnimalId.NewId(), "duck", "alabio",
                "farm-1", AnimalSex.Female, default, birthTimeKnown: false);
            Assert.Throws<ArgumentException>(() => engine.Assess(unknownBirth, time, 1.8, 56, reference));
            Assert.Throws<ArgumentOutOfRangeException>(() => engine.Assess(
                new AnimalIdentity(AnimalId.NewId(), "duck", "alabio", "farm-1",
                    AnimalSex.Female, default), time, 0, 56, reference));
        }
    }
}
