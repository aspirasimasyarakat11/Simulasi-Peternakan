using System;
using LivestockDynasty.Core;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class FeedIngredientAsFedContributionTests
    {
        [Fact]
        public void ConvertsDryMatterCompositionIntoMeasuredAsFedNutrientContribution()
        {
            var ingredient = new FeedIngredient("silage", 0.32, 10.5, 85, 220, 3.2, 2.1, 1250m);

            Assert.Equal(0.8, ingredient.GetDryMatterKg(2.5), 6);
            Assert.Equal(8.4, ingredient.GetMetabolizableEnergyMj(2.5), 6);
            Assert.Equal(68, ingredient.GetCrudeProteinGrams(2.5), 6);
            Assert.Equal(176, ingredient.GetCrudeFiberGrams(2.5), 6);
            Assert.Equal(2.56, ingredient.GetCalciumGrams(2.5), 6);
            Assert.Equal(1.68, ingredient.GetPhosphorusGrams(2.5), 6);
        }

        [Fact]
        public void ZeroQuantityHasZeroContributionAndInvalidQuantitiesAreRejected()
        {
            var ingredient = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 2m);
            Assert.Equal(0, ingredient.GetCrudeProteinGrams(0), 6);
            Assert.Throws<ArgumentOutOfRangeException>(() => ingredient.GetDryMatterKg(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => ingredient.GetDryMatterKg(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => ingredient.GetDryMatterKg(double.PositiveInfinity));
        }
    }
}