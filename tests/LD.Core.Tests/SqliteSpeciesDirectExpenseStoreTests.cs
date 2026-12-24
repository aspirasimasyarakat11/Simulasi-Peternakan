using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Persistence;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteSpeciesDirectExpenseStoreTests
    {
        [Fact]
        public async Task ReportsOnlySettledDirectCostsBySpeciesAndKeepsSharedCostsOut()
        {
            string path = Path.GetTempFileName();
            try
            {
                var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                    .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
                Assert.Contains(files, file => Path.GetFileName(file) == "0037_treatment_finance_reference.sql");
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(string.Join(Environment.NewLine, files.Select(File.ReadAllText)));

                await using (var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"
                        INSERT INTO farms (farm_id, farm_name, created_at_utc)
                            VALUES ('farm-costs', 'Cost Farm', '2026-12-24T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                            VALUES ('cost-cattle', 'cattle', 'Cattle'), ('cost-goat', 'goat', 'Goat');
                        INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                            VALUES ('animal-cattle', 'cattle', 'cost-cattle', 'farm-costs', 1, 0, '2026-12-24T00:00:00Z'),
                                   ('animal-goat', 'goat', 'cost-goat', 'farm-costs', 1, 0, '2026-12-24T00:00:00Z');
                        INSERT INTO animal_current_ownership (animal_id, farm_id)
                            VALUES ('animal-cattle', 'farm-costs'), ('animal-goat', 'farm-costs');
                        INSERT INTO farm_finance_transactions
                            (farm_id, entry_sequence, transaction_id, simulation_hour, transaction_type,
                             amount_decimal, currency_code, description, reference_code, balance_after_decimal)
                            VALUES
                            ('farm-costs', 1, '00000000-0000-4000-8000-000000000001', 0, 0, '100000', 'IDR', 'Opening', NULL, '100000'),
                            ('farm-costs', 2, '00000000-0000-4000-8000-000000000002', 4, 3, '12000', 'IDR', 'Feed consumed', 'feed-settled-1', '88000'),
                            ('farm-costs', 3, '00000000-0000-4000-8000-000000000003', 6, 8, '5000', 'IDR', 'Vet care', 'vet-settled-1', '83000'),
                            ('farm-costs', 4, '00000000-0000-4000-8000-000000000004', 7, 7, '2000', 'IDR', 'Staff wages', 'payroll-1', '81000');
                        INSERT INTO animal_feed_consumption_events
                            (feeding_event_id, farm_id, animal_id, simulation_hour, total_quantity_kg_as_fed,
                             total_cost_decimal, currency_code, reference_code, recorded_at_utc)
                            VALUES ('feed-1', 'farm-costs', 'animal-cattle', 4, 5, '12000', 'IDR', 'feed-settled-1', '2026-12-24T00:00:00Z'),
                                   ('feed-unsettled', 'farm-costs', 'animal-goat', 5, 2, '700', 'IDR', 'feed-unsettled-1', '2026-12-24T00:00:00Z');
                        INSERT INTO animal_treatment_events
                            (treatment_id, farm_id, animal_id, simulation_hour, treatment_code, description,
                             cost, currency_code, recorded_at_utc, finance_reference_code)
                            VALUES ('treat-1', 'farm-costs', 'animal-goat', 6, 'check', 'Vet care',
                                    '5000', 'IDR', '2026-12-24T00:00:00Z', 'vet-settled-1'),
                                   ('treat-unsettled', 'farm-costs', 'animal-cattle', 8, 'check', 'Not settled',
                                    '900', 'IDR', '2026-12-24T00:00:00Z', NULL)";
                    await seed.ExecuteNonQueryAsync();
                }

                var store = new SqliteSpeciesDirectExpenseStore(database);
                var report = await store.GetFarmSummaryAsync("farm-costs", 0, 10);
                Assert.Equal(2, report.Count);
                var feed = Assert.Single(report.Where(x => x.SpeciesCode == "cattle"));
                Assert.Equal("feed", feed.CostCategory);
                Assert.Equal(12000m, feed.ActualCost);
                Assert.Equal(1, feed.EventCount);
                var veterinary = Assert.Single(report.Where(x => x.SpeciesCode == "goat"));
                Assert.Equal("veterinary", veterinary.CostCategory);
                Assert.Equal(5000m, veterinary.ActualCost);
                Assert.Equal(1, veterinary.EventCount);

                var narrow = await store.GetFarmSummaryAsync("farm-costs", 5, 6);
                var onlyVet = Assert.Single(narrow);
                Assert.Equal("goat", onlyVet.SpeciesCode);
                Assert.Equal(5000m, onlyVet.ActualCost);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }
    }
}