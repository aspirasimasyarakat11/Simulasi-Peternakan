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
    public sealed class SqliteFarmOperationsDashboardIntegrationTests
    {
        private static readonly AnimalId MainCattle =
            new AnimalId(Guid.Parse("d1000000-0000-4000-8000-000000000001"));
        private static readonly AnimalId OtherCattle =
            new AnimalId(Guid.Parse("d2000000-0000-4000-8000-000000000002"));

        [Fact]
        public async Task DashboardScopesSalesAndFinanceToSelectedFarmAndReportingWindow()
        {
            string path = Path.GetTempFileName();
            try
            {
                var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
                Assert.Contains(files, file =>
                    Path.GetFileName(file) == "0037_treatment_finance_reference.sql");
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));

                await SeedFarmsAndAnimalsAsync(path);
                var finance = new SqliteFarmFinanceStore(database);
                await finance.AppendAsync("farm-main", new FarmFinanceLedger(
                    "IDR", 100000m, new SimulationTime(0)).Transactions[0]);
                await finance.AppendAsync("farm-other", new FarmFinanceLedger(
                    "IDR", 50000m, new SimulationTime(0)).Transactions[0]);
                var production = new SqliteAnimalProductionStore(database);
                await production.AppendAsync("farm-main", new AnimalProductionRecord(
                    MainCattle, new SimulationTime(2), ProductionOutputType.Milk,
                    10, "litre", 95, "main-milk-lot"));
                await production.AppendAsync("farm-other", new AnimalProductionRecord(
                    OtherCattle, new SimulationTime(2), ProductionOutputType.Milk,
                    10, "litre", 95, "other-milk-lot"));

                var inventory = new SqliteProductionInventoryStore(database);
                await inventory.SellLotAsync("farm-main", "main-milk-lot", 3m,
                    1000m, "IDR", new SimulationTime(4), "main-lot-sale");
                await inventory.SellLotAsync("farm-other", "other-milk-lot", 9m,
                    1000m, "IDR", new SimulationTime(4), "other-lot-sale");

                var dashboard = new SqliteFarmOperationsDashboardService(database);
                var main = await dashboard.GetSnapshotAsync("farm-main", 0, 8);
                var other = await dashboard.GetSnapshotAsync("farm-other", 0, 8);
                var mainSpecies = Assert.Single(main.SpeciesOperatingResults);
                var otherSpecies = Assert.Single(other.SpeciesOperatingResults);

                Assert.Equal("farm-main", main.FarmFinance.FarmId);
                Assert.Equal(103000m, main.FarmFinance.ClosingCashBalance);
                Assert.Equal(3000m, main.FarmFinance.Income);
                Assert.Equal("cattle", mainSpecies.SpeciesCode);
                Assert.Equal(3000m, mainSpecies.RealizedRevenue);
                Assert.Equal(1, mainSpecies.SaleCount);
                Assert.Equal("farm-other", other.FarmFinance.FarmId);
                Assert.Equal(59000m, other.FarmFinance.ClosingCashBalance);
                Assert.Equal(9000m, other.FarmFinance.Income);
                Assert.Equal(9000m, otherSpecies.RealizedRevenue);
                Assert.Equal(1, otherSpecies.SaleCount);
                Assert.True(main.SharedCostsRemainUnallocated);
                Assert.Contains("settled direct feed/veterinary costs",
                    main.AccountingCoverageNote, StringComparison.Ordinal);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task DashboardDoesNotIncludeSalesOutsideRequestedWindow()
        {
            string path = Path.GetTempFileName();
            try
            {
                var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));
                await SeedFarmsAndAnimalsAsync(path);

                var finance = new SqliteFarmFinanceStore(database);
                await finance.AppendAsync("farm-main", new FarmFinanceLedger(
                    "IDR", 100000m, new SimulationTime(0)).Transactions[0]);
                var production = new SqliteAnimalProductionStore(database);
                await production.AppendAsync("farm-main", new AnimalProductionRecord(
                    MainCattle, new SimulationTime(2), ProductionOutputType.Milk,
                    10, "litre", 95, "window-milk-lot"));
                await new SqliteProductionInventoryStore(database).SellLotAsync(
                    "farm-main", "window-milk-lot", 3m, 1000m, "IDR",
                    new SimulationTime(4), "window-lot-sale");

                var snapshot = await new SqliteFarmOperationsDashboardService(database)
                    .GetSnapshotAsync("farm-main", 5, 8);

                Assert.Empty(snapshot.SpeciesOperatingResults);
                Assert.Equal(103000m, snapshot.FarmFinance.OpeningCashBalance);
                Assert.Equal(103000m, snapshot.FarmFinance.ClosingCashBalance);
                Assert.Equal(0m, snapshot.FarmFinance.Income);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task DashboardIncludesExactSellerAnimalSaleProfitabilityWithinWindow()
        {
            string path = Path.GetTempFileName();
            try
            {
                var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));
                await SeedFarmsAndAnimalsAsync(path);

                var finance = new SqliteFarmFinanceStore(database);
                await finance.AppendAsync("farm-main", new FarmFinanceLedger(
                    "IDR", 100000m, new SimulationTime(0)).Transactions[0]);
                await finance.AppendAsync("farm-other", new FarmFinanceLedger(
                    "IDR", 100000m, new SimulationTime(0)).Transactions[0]);

                await new SqliteAnimalTradeSettlementStore(database).SettleSaleAsync(
                    MainCattle, "farm-main", "farm-other", new SimulationTime(4),
                    25000m, "IDR", "dashboard-animal-sale");

                var snapshot = await new SqliteFarmOperationsDashboardService(database)
                    .GetSnapshotAsync("farm-main", 0, 8);

                var report = Assert.Single(snapshot.AnimalRealizedProfitabilityResults);
                Assert.Equal(MainCattle.ToString(), report.AnimalId);
                Assert.Equal("farm-main", report.FarmId);
                Assert.Equal(0L, report.OwnershipStartHour);
                Assert.Equal(4L, report.SaleHour);
                Assert.Equal(25000m, report.RealizedSaleProceeds);
                Assert.Equal(0m, report.AcquisitionCost);
                Assert.Equal(25000m, report.NetRealizedMarginBeforeSharedCosts);
                Assert.Equal("IDR", report.CurrencyCode);
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task DashboardIncludesSoldAnimalsAcrossAllSevenPlayableSpecies()
        {
            string path = Path.GetTempFileName();
            try
            {
                var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));
                await SeedFarmsAndAnimalsAsync(path);

                var species = new[]
                {
                    ("chicken", "dashboard-chicken", "e1000000-0000-4000-8000-000000000001"),
                    ("goat", "dashboard-goat", "e2000000-0000-4000-8000-000000000002"),
                    ("sheep", "dashboard-sheep", "e3000000-0000-4000-8000-000000000003"),
                    ("pig", "dashboard-pig", "e4000000-0000-4000-8000-000000000004"),
                    ("duck", "dashboard-duck", "e5000000-0000-4000-8000-000000000005"),
                    ("horse", "dashboard-horse", "e6000000-0000-4000-8000-000000000006")
                };
                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = string.Join(Environment.NewLine, species.Select((item, index) =>
                        $"INSERT INTO breeds (breed_id, species_code, display_name) VALUES ('{item.Item2}', '{item.Item1}', '{item.Item1} breed');" +
                        $"INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc) VALUES ('{item.Item3}', '{item.Item1}', '{item.Item2}', 'farm-main', 1, 0, '2026-12-24T00:00:00Z');" +
                        $"INSERT INTO animal_current_ownership (animal_id, farm_id) VALUES ('{item.Item3}', 'farm-main');"));
                    await seed.ExecuteNonQueryAsync();
                }

                var finance = new SqliteFarmFinanceStore(database);
                await finance.AppendAsync("farm-main", new FarmFinanceLedger(
                    "IDR", 1000000m, new SimulationTime(0)).Transactions[0]);
                await finance.AppendAsync("farm-other", new FarmFinanceLedger(
                    "IDR", 1000000m, new SimulationTime(0)).Transactions[0]);
                var trades = new SqliteAnimalTradeSettlementStore(database);
                await trades.SettleSaleAsync(MainCattle, "farm-main", "farm-other",
                    new SimulationTime(4), 10000m, "IDR", "dashboard-cattle-sale");
                foreach (var item in species)
                    await trades.SettleSaleAsync(new AnimalId(Guid.Parse(item.Item3)),
                        "farm-main", "farm-other", new SimulationTime(4),
                        10000m, "IDR", "dashboard-" + item.Item1 + "-sale");

                var snapshot = await new SqliteFarmOperationsDashboardService(database)
                    .GetSnapshotAsync("farm-main", 0, 8);

                Assert.Equal(7, snapshot.AnimalRealizedProfitabilityResults.Count);
                Assert.Equal(7, snapshot.AnimalRealizedProfitabilityResults
                    .Select(report => report.AnimalId).Distinct(StringComparer.Ordinal).Count());
                Assert.All(snapshot.AnimalRealizedProfitabilityResults, report =>
                {
                    Assert.Equal("farm-main", report.FarmId);
                    Assert.Equal(10000m, report.RealizedSaleProceeds);
                    Assert.Equal(10000m, report.NetRealizedMarginBeforeSharedCosts);
                    Assert.Equal("IDR", report.CurrencyCode);
                });
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        private static async Task SeedFarmsAndAnimalsAsync(string path)
        {
            await using var connection = new SqliteConnection(
                "Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var seed = connection.CreateCommand();
            seed.CommandText = @"
                INSERT INTO farms (farm_id, farm_name, created_at_utc)
                    VALUES ('farm-main', 'Main Farm', '2026-12-24T00:00:00Z'),
                           ('farm-other', 'Other Farm', '2026-12-24T00:00:00Z');
                INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('main-cattle', 'cattle', 'Main Cattle'),
                           ('other-cattle', 'cattle', 'Other Cattle');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ('d1000000-0000-4000-8000-000000000001', 'cattle', 'main-cattle', 'farm-main', 1, 0, '2026-12-24T00:00:00Z'),
                           ('d2000000-0000-4000-8000-000000000002', 'cattle', 'other-cattle', 'farm-other', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ('d1000000-0000-4000-8000-000000000001', 'farm-main'),
                           ('d2000000-0000-4000-8000-000000000002', 'farm-other')";
            await seed.ExecuteNonQueryAsync();
        }
    }
}