using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SpeciesOperatingResultProjectorTests
    {
        [Fact]
        public void EmptyWindowProducesNoInventedSpeciesResults()
        {
            Assert.Empty(SpeciesOperatingResultProjector.Project(
                new List<SpeciesProductionSalesSummary>(),
                new List<SpeciesDirectExpenseSummary>()));
        }

        [Fact]
        public void CombinesRealizedRevenueAndSettledDirectCostsForEachSpecies()
        {
            var sales = new[]
            {
                new SpeciesProductionSalesSummary("cattle", ProductionOutputType.Milk, "L", "IDR", 120, 180000m, 3, 2, 1, 8),
                new SpeciesProductionSalesSummary("goat", ProductionOutputType.Milk, "L", "IDR", 20, 50000m, 1, 1, 4, 4)
            };
            var expenses = new[]
            {
                new SpeciesDirectExpenseSummary("cattle", "feed", "IDR", 40000m, 2, 2, 7),
                new SpeciesDirectExpenseSummary("cattle", "veterinary", "IDR", 10000m, 1, 3, 3),
                new SpeciesDirectExpenseSummary("goat", "feed", "IDR", 15000m, 1, 4, 4)
            };

            var results = SpeciesOperatingResultProjector.Project(sales, expenses);
            var cattle = Assert.Single(results.Where(x => x.SpeciesCode == "cattle"));
            Assert.Equal(180000m, cattle.RealizedRevenue);
            Assert.Equal(40000m, cattle.FeedCost);
            Assert.Equal(10000m, cattle.VeterinaryCost);
            Assert.Equal(0m, cattle.OtherDirectCost);
            Assert.Equal(50000m, cattle.TotalDirectOperatingCost);
            Assert.Equal(130000m, cattle.NetOperatingResult);
            Assert.Equal(3, cattle.SaleCount);
            Assert.Equal(3, cattle.ExpenseEventCount);

            var goat = Assert.Single(results.Where(x => x.SpeciesCode == "goat"));
            Assert.Equal(35000m, goat.NetOperatingResult);
        }

        [Fact]
        public void SupportsRevenueOnlyAndExpenseOnlySpeciesWithoutInventingMissingValues()
        {
            var sales = new[]
            {
                new SpeciesProductionSalesSummary("chicken", ProductionOutputType.Eggs, "piece", "IDR", 30, 45000m, 2, 1, 1, 2)
            };
            var expenses = new[]
            {
                new SpeciesDirectExpenseSummary("pig", "feed", "IDR", 12000m, 1, 2, 2)
            };

            var results = SpeciesOperatingResultProjector.Project(sales, expenses);
            var chicken = Assert.Single(results.Where(x => x.SpeciesCode == "chicken"));
            Assert.Equal(45000m, chicken.NetOperatingResult);
            Assert.Equal(0m, chicken.TotalDirectOperatingCost);
            Assert.Equal(0, chicken.ExpenseEventCount);

            var pig = Assert.Single(results.Where(x => x.SpeciesCode == "pig"));
            Assert.Equal(0m, pig.RealizedRevenue);
            Assert.Equal(-12000m, pig.NetOperatingResult);
            Assert.Equal(0, pig.SaleCount);
        }

        [Fact]
        public void KeepsCurrenciesSeparateAndDoesNotAttributeUnresolvedSpecies()
        {
            var sales = new[]
            {
                new SpeciesProductionSalesSummary("cattle", ProductionOutputType.Milk, "L", "IDR", 1, 100m, 1, 1, 1, 1),
                new SpeciesProductionSalesSummary("cattle", ProductionOutputType.Milk, "L", "USD", 1, 2m, 1, 1, 1, 1),
                new SpeciesProductionSalesSummary(null, ProductionOutputType.Milk, "L", "IDR", 1, 999m, 1, 1, 1, 1)
            };
            var expenses = new[]
            {
                new SpeciesDirectExpenseSummary("cattle", "feed", "IDR", 20m, 1, 1, 1),
                new SpeciesDirectExpenseSummary("cattle", "feed", "USD", 1m, 1, 1, 1)
            };

            var results = SpeciesOperatingResultProjector.Project(sales, expenses);
            Assert.Equal(2, results.Count);
            var idr = Assert.Single(results.Where(x => x.CurrencyCode == "IDR"));
            var usd = Assert.Single(results.Where(x => x.CurrencyCode == "USD"));
            Assert.Equal(80m, idr.NetOperatingResult);
            Assert.Equal(1m, usd.NetOperatingResult);
        }

        [Fact]
        public void AggregatesUnknownDirectCostCategoriesWithoutLosingTheirValue()
        {
            var expenses = new[]
            {
                new SpeciesDirectExpenseSummary("horse", "medicine", "IDR", 2500m, 1, 1, 1),
                new SpeciesDirectExpenseSummary("horse", "bedding", "IDR", 1500m, 1, 2, 2)
            };
            var result = Assert.Single(SpeciesOperatingResultProjector.Project(
                new List<SpeciesProductionSalesSummary>(), expenses));
            Assert.Equal(4000m, result.OtherDirectCost);
            Assert.Equal(-4000m, result.NetOperatingResult);
            Assert.Equal(2, result.ExpenseEventCount);
        }
    }
}