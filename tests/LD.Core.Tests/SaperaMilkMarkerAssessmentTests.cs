using System;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SaperaMilkMarkerAssessmentTests
    {
        private static AnimalIdentity Sapera(AnimalSex sex = AnimalSex.Female) =>
            new AnimalIdentity(AnimalId.NewId(), "goat", "sapera", "farm-1",
                sex, new SimulationTime(100));

        private static GenotypeProfile Genotype(AnimalId animalId, string locus1, string locus2,
            string species = "goat") =>
            new GenotypeProfile(animalId, species, new[]
            {
                new LocusGenotype("CSN1S1_g10098", locus1.Substring(0, 1), locus1.Substring(1, 1)),
                new LocusGenotype("CSN1S1_g10181", locus2.Substring(0, 1), locus2.Substring(1, 1))
            });

        [Fact]
        public void ReportsStudyAssociatedGenotypesWithoutPredictingMilkLitres()
        {
            var animal = Sapera();
            var genotype = Genotype(animal.Id, "CC", "AT");
            var result = new SaperaMilkMarkerAssessmentEngine().Assess(animal, genotype);

            Assert.Equal(animal.Id, result.AnimalId);
            Assert.Equal(2, result.Markers.Count);
            Assert.Equal("CSN1S1_g10098", result.Markers[0].LocusId);
            Assert.Equal("CC", result.Markers[0].ObservedGenotype);
            Assert.Equal(SaperaMilkMarkerStatus.AssociatedHigherMilkComponentYield, result.Markers[0].Status);
            Assert.Equal(0.77, result.Markers[0].ObservedGenotypeFrequency);
            Assert.Equal(65, result.Markers[0].ReferenceSampleSize);
            Assert.Contains("36.2%", result.Markers[0].EffectSummary);

            Assert.Equal("AT", result.Markers[1].ObservedGenotype);
            Assert.Equal(SaperaMilkMarkerStatus.AssociatedHigherMilkComponentYield, result.Markers[1].Status);
            Assert.Equal(0.03, result.Markers[1].ObservedGenotypeFrequency);
            Assert.Contains("13.07%", result.Markers[1].EffectSummary);
        }

        [Theory]
        [InlineData("CG", "AA", SaperaMilkMarkerStatus.OtherObservedGenotype, SaperaMilkMarkerStatus.OtherObservedGenotype)]
        [InlineData("GG", "TT", SaperaMilkMarkerStatus.NotObservedInStudy, SaperaMilkMarkerStatus.OtherObservedGenotype)]
        public void DistinguishesComparatorAndUnobservedGenotypes(string locus1, string locus2,
            SaperaMilkMarkerStatus expectedFirst, SaperaMilkMarkerStatus expectedSecond)
        {
            var animal = Sapera();
            var result = new SaperaMilkMarkerAssessmentEngine().Assess(animal,
                Genotype(animal.Id, locus1, locus2));

            Assert.Equal(expectedFirst, result.Markers[0].Status);
            Assert.Equal(expectedSecond, result.Markers[1].Status);
        }

        [Fact]
        public void RejectsWrongBreedSexAndGenotypeOwner()
        {
            var engine = new SaperaMilkMarkerAssessmentEngine();
            var female = Sapera();
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                new AnimalIdentity(AnimalId.NewId(), "goat", "peranakan-etawah", "farm-1",
                    AnimalSex.Female, new SimulationTime(100)),
                Genotype(AnimalId.NewId(), "CC", "AT")));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                Sapera(AnimalSex.Male), Genotype(Sapera().Id, "CC", "AT")));
            Assert.Throws<InvalidOperationException>(() => engine.Assess(
                female, Genotype(AnimalId.NewId(), "CC", "AT")));
        }

        [Fact]
        public void RejectsGenotypeMissingRequiredMarkers()
        {
            var animal = Sapera();
            var incomplete = new GenotypeProfile(animal.Id, "goat",
                new[] { new LocusGenotype("CSN1S1_g10098", "C", "C") });
            Assert.Throws<InvalidOperationException>(() =>
                new SaperaMilkMarkerAssessmentEngine().Assess(animal, incomplete));
        }
    }
}
