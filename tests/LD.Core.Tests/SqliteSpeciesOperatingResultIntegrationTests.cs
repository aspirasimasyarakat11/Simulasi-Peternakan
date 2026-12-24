using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteSpeciesOperatingResultIntegrationTests
    {
        private static readonly AnimalId CattleId =
            new AnimalId(Guid.Parse("d1000000-0000-4000-8000-000000000001"));

        [Fact]
        public async Task ServiceCombinesRealizedSalesAndSettledFeedAndVetCostsForSelectedFarmAndWindow()
        {
            string path = Path.GetTempFileName();
            try
            {
                var migrations = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal)
                    .Select(File.ReadAllText);
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, migrations));

                await new SqliteFarmStore(database).EnsureExistsAsync(
                    "farm-operating", "Operating Farm", DateTimeOffset.UnixEpoch);
                await new SqliteFarmStore(database).EnsureExistsAsync(
                    "farm-isolated", "Other Farm", DateTimeOffset.UnixEpoch);

                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"
                        INSERT INTO breeds (breed_id, species_code, display_name)
                            VALUES ('operating-cattle', 'cattle', 'Operating Cattle');
                        INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                            VALUES ('d1000000-0000-4000-8000-000000000001', 'cattle',
                                    'operating-cattle', 'farm-operating', 1, 0, '2026-12-24T00:00:00Z');
                        INSERT INTO animal_current_ownership (animal_id, farm_id)
                            VALUES ('d1000000-0000-4000-8000-000000000001', 'farm-operating')";
                    await seed.ExecuteNonQueryAsync();
                }

                var finance = new SqliteFarmFinanceStore(database);
                var opening = new FarmFinanceLedger("IDR", 10000m, new SimulationTime(0));
                await finance.AppendAsync("farm-operating", opening.Transactions[0]);
                var otherOpening = new FarmFinanceLedger("IDR", 50000m, new SimulationTime(0));
                await finance.AppendAsync("farm-isolated", otherOpening.Transactions[0]);

                var feedInventory = new SqliteFeedInventoryStore(database);
                await feedInventory.ReceiveAsync("farm-operating", "hay", 10);
                var ingredient = new FeedIngredient("hay", 0.9, 8, 100, 300, 5, 2, 100m);
                await new SqliteFeedConsumptionSettlementStore(database).RecordFeedingAsync(
                    "farm-operating", CattleId.ToString(), new SimulationTime(1),
                    new[] { new RationLine(ingredient, 2) }, "IDR",
                    "operating-feed-001", DateTimeOffset.UtcNow);

                var treatment = new AnimalTreatmentRecord(CattleId, new SimulationTime(2),
                    "routine_check", "Routine veterinary examination", 125m, "IDR",
                    "Veterinary service", "Farm clinic");
                await new SqliteAnimalTreatmentStore(database).AppendAndSettleAsync(
                    "farm-operating", treatment, "operating-vet-001");

                await new SqliteAnimalProductionStore(database).AppendAsync("farm-operating",
                    new AnimalProductionRecord(CattleId, new SimulationTime(1),
                        ProductionOutputType.Milk, 5, "litre", 95, "operating-milk"));
                await new SqliteProductionInventoryStore(database).SellLotAsync(
                    "farm-operating", "operating-milk", 2m, 1000m, "IDR",
                    new SimulationTime(3), "operating-sale-001");

                var service = new SqliteSpeciesOperatingResultService(database);
                var result = await service.GetFarmSummaryAsync("farm-operating", 0, 3);

                var cattle = Assert.Single(result);
                Assert.Equal("cattle", cattle.SpeciesCode);
                Assert.Equal("IDR", cattle.CurrencyCode);
                Assert.Equal(2000m, cattle.RealizedRevenue);
                Assert.Equal(200m, cattle.FeedCost);
                Assert.Equal(125m, cattle.VeterinaryCost);
                Assert.Equal(0m, cattle.OtherDirectCost);
                Assert.Equal(325m, cattle.TotalDirectOperatingCost);
                Assert.Equal(1675m, cattle.NetOperatingResult);
                Assert.Equal(1, cattle.SaleCount);
                Assert.Equal(2, cattle.ExpenseEventCount);

                var beforeSale = await service.GetFarmSummaryAsync("farm-operating", 0, 2);
                var noSale = Assert.Single(beforeSale);
                Assert.Equal(0m, noSale.RealizedRevenue);
                Assert.Equal(-325m, noSale.NetOperatingResult);

                var otherFarm = await service.GetFarmSummaryAsync("farm-isolated", 0, 3);
                Assert.Empty(otherFarm);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}