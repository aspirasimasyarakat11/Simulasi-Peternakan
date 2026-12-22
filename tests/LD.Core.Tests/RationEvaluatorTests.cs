using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class RationEvaluatorTests
    {
        [Fact]
        public void CalculatesDryMatterNutrientsAndCost()
        {
            var hay = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 2m);
            var requirements = new NutrientRequirements("adult-maintenance", 1.5, 3.0, 10, 100, 200, 4, 2);
            var result = new RationEvaluator().Evaluate(new[] { new RationLine(hay, 2) }, requirements);

            Assert.Equal(1.8, result.DryMatterKg, 6);
            Assert.Equal(14.4, result.EnergyMj, 6);
            Assert.Equal(180, result.CrudeProteinGrams, 6);
            Assert.Equal(4m, result.TotalCost);
            Assert.True(result.MeetsRequirements);
        }

        [Fact]
        public void ReportsNutrientDeficitsAndDryMatterExcess()
        {
            var grain = new FeedIngredient("grain", 0.88, 12, 80, 40, 1, 1, 3m);
            var requirements = new NutrientRequirements("example", 1, 2, 30, 500, 100, 10, 8);
            var result = new RationEvaluator().Evaluate(new[] { new RationLine(grain, 3) }, requirements);

            Assert.False(result.MeetsRequirements);
            Assert.Contains("dry_matter_above_maximum", result.Issues);
            Assert.Contains("protein_below_minimum", result.Issues);
        }

        [Fact]
        public void EmptyRationNeverPassesEvenWhenTargetsAreZero()
        {
            var requirements = new NutrientRequirements("zero-target-test", 0, 1, 0, 0, 0, 0, 0);
            var result = new RationEvaluator().Evaluate(Array.Empty<RationLine>(), requirements);

            Assert.False(result.MeetsRequirements);
            Assert.Contains("ration_empty", result.Issues);
        }

        [Fact]
        public void RejectsNonFiniteDryMatterBounds()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new NutrientRequirements("nan-min", double.NaN, 1, 0, 0, 0, 0, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new NutrientRequirements("infinite-max", 0, double.PositiveInfinity, 0, 0, 0, 0, 0));
        }
    }
}
