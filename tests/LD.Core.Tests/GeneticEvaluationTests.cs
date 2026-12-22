using System.Collections.Generic;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class GeneticEvaluationTests
    {
        [Fact]
        public void CalculatesAlleleEffectsAndDominanceSeparatelyFromPhenotype()
        {
            var animalId = AnimalId.NewId();
            var genotype = new GenotypeProfile(animalId, "cattle",
                new[] { new LocusGenotype("coat", "black", "red") });
            var rule = new GeneticLocusRule("cattle", "coat", "coat_colour_score",
                new Dictionary<string, double> { ["black"] = 1.5, ["red"] = 0.5 },
                new Dictionary<string, double> { ["black|red"] = 0.25 });

            var evaluation = new GeneticEvaluationEngine().Evaluate(genotype, new[] { rule });

            Assert.Equal(animalId, evaluation.AnimalId);
            Assert.Equal(2.25, evaluation.TraitValues["coat_colour_score"], 6);
        }

        [Fact]
        public void RejectsRulesFromAnotherSpecies()
        {
            var genotype = new GenotypeProfile(AnimalId.NewId(), "duck",
                new[] { new LocusGenotype("plumage", "A", "a") });
            var rule = new GeneticLocusRule("chicken", "plumage", "colour",
                new Dictionary<string, double> { ["A"] = 1, ["a"] = 0 });

            Assert.Throws<System.InvalidOperationException>(() =>
                new GeneticEvaluationEngine().Evaluate(genotype, new[] { rule }));
        }
    }
}
