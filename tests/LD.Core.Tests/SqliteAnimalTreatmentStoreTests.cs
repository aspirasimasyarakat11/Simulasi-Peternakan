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
    public sealed class SqliteAnimalTreatmentStoreTests
    {
        [Fact]
        public async Task CostedTreatmentAndVeterinaryDebitAreCommittedTogether()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, 100000m);
                AnimalId animalId = await SeedAnimalAsync(path);
                var treatment = new AnimalTreatmentRecord(animalId, new SimulationTime(12),
                    "routine_check", "Routine veterinary examination", 12500m, "IDR",
                    "Veterinary service", "Farm clinic");

                await new SqliteAnimalTreatmentStore(database).AppendAndSettleAsync(
                    "farm-treatment", treatment, "vet-routine-001");

                Assert.Equal(87500m, await finance.GetBalanceAsync("farm-treatment"));
                var ledger = await finance.ReadAsync("farm-treatment");
                Assert.Equal(2, ledger.Count);
                Assert.Equal(FinanceTransactionType.Veterinary, ledger[1].Type);
                Assert.Equal(12500m, ledger[1].Amount);
                Assert.Equal("vet-routine-001", ledger[1].ReferenceCode);
                var history = await new SqliteAnimalTreatmentStore(database).ReadByAnimalAsync(animalId);
                Assert.Single(history);
                Assert.Equal(treatment.TreatmentId, history[0].TreatmentId);
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task InsufficientFundsRollBackTreatmentAndFinanceRows()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, 100m);
                AnimalId animalId = await SeedAnimalAsync(path);
                var treatment = new AnimalTreatmentRecord(animalId, new SimulationTime(12),
                    "emergency_service", "Emergency veterinary service", 250m, "IDR");

                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new SqliteAnimalTreatmentStore(database).AppendAndSettleAsync(
                        "farm-treatment", treatment, "vet-emergency-001"));

                Assert.Equal(100m, await finance.GetBalanceAsync("farm-treatment"));
                Assert.Single(await finance.ReadAsync("farm-treatment"));
                Assert.Empty(await new SqliteAnimalTreatmentStore(database).ReadByAnimalAsync(animalId));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task ZeroCostCareIsRecordedWithoutInventingFinanceExpense()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, 100m);
                AnimalId animalId = await SeedAnimalAsync(path);
                var treatment = new AnimalTreatmentRecord(animalId, new SimulationTime(12),
                    "visual_check", "No-cost visual check", 0m, "IDR");

                await new SqliteAnimalTreatmentStore(database).AppendAndSettleAsync(
                    "farm-treatment", treatment, null);

                Assert.Equal(100m, await finance.GetBalanceAsync("farm-treatment"));
                Assert.Single(await finance.ReadAsync("farm-treatment"));
                Assert.Single(await new SqliteAnimalTreatmentStore(database).ReadByAnimalAsync(animalId));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Fact]
        public async Task TreatmentCurrencyAndLedgerChronologyAreValidatedBeforeInsert()
        {
            string path = Path.GetTempFileName();
            try
            {
                var database = await CreateDatabaseAsync(path);
                var finance = new SqliteFarmFinanceStore(database);
                await OpenLedgerAsync(finance, 100000m);
                AnimalId animalId = await SeedAnimalAsync(path);
                var store = new SqliteAnimalTreatmentStore(database);
                var wrongCurrency = new AnimalTreatmentRecord(animalId, new SimulationTime(12),
                    "check", "Currency mismatch", 100m, "USD");
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    store.AppendAndSettleAsync("farm-treatment", wrongCurrency, "vet-currency-001"));
                var oldEvent = new AnimalTreatmentRecord(animalId, new SimulationTime(9),
                    "check", "Earlier than opening ledger", 100m, "IDR");
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    store.AppendAndSettleAsync("farm-treatment", oldEvent, "vet-chronology-001"));
                Assert.Empty(await store.ReadByAnimalAsync(animalId));
                Assert.Single(await finance.ReadAsync("farm-treatment"));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        private static async Task<SqliteDatabase> CreateDatabaseAsync(string path)
        {
            var files = Directory.GetFiles(AppContext.BaseDirectory, "00*.sql")
                .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal).ToArray();
            Assert.Contains(files, file => Path.GetFileName(file) == "0035_treatment_current_ownership.sql");
            string schema = string.Join(Environment.NewLine, files.Select(File.ReadAllText));
            var database = new SqliteDatabase("Data Source=" + path);
            await database.InitializeAsync(schema);
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var farm = connection.CreateCommand();
            farm.CommandText = "INSERT INTO farms (farm_id, farm_name, created_at_utc) VALUES ('farm-treatment', 'Treatment Farm', '2026-12-24T00:00:00Z')";
            await farm.ExecuteNonQueryAsync();
            return database;
        }

        private static async Task OpenLedgerAsync(SqliteFarmFinanceStore finance, decimal balance)
        {
            var ledger = new FarmFinanceLedger("IDR", balance, new SimulationTime(10));
            await finance.AppendAsync("farm-treatment", ledger.Transactions[0]);
        }

        private static async Task<AnimalId> SeedAnimalAsync(string path)
        {
            AnimalId id = AnimalId.NewId();
            await using var connection = new SqliteConnection("Data Source=" + path + ";Foreign Keys=True");
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO breeds (breed_id, species_code, display_name)
                    VALUES ('treatment-bali', 'cattle', 'Treatment Bali Cattle');
                INSERT INTO animals (animal_id, species_code, breed_id, farm_id, sex, birth_hour, created_at_utc)
                    VALUES ($animal, 'cattle', 'treatment-bali', 'farm-treatment', 1, 0, '2026-12-24T00:00:00Z');
                INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, 'farm-treatment')";
            command.Parameters.AddWithValue("$animal", id.ToString());
            await command.ExecuteNonQueryAsync();
            return id;
        }
    }
}
