using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Initializes the durable single-player SQLite database in persistentDataPath.
    /// Prototype gameplay buttons are not switched to this database until their
    /// individual UI flows are migrated to the durable stores.
    /// </summary>
    public sealed class UnityFarmDatabaseBootstrap : MonoBehaviour
    {
        public const string PlayerFarmId = "player-farm";
        private const decimal InitialCash = 25000m;
        private const string CurrencyCode = "IDR";

        public SqliteDatabase Database { get; private set; }
        public SqliteFarmFinanceStore FinanceStore { get; private set; }
        public SqliteWorldClockStore WorldClockStore { get; private set; }
        public SqliteSaveSlotManager SaveSlots { get; private set; }
        public bool IsReady { get; private set; }
        public decimal PersistedBalance { get; private set; }
        public string DatabasePath { get; private set; }
        public string Status { get; private set; } = "SQLite database is initializing...";

        private async void Start()
        {
            await InitializeAsync();
        }

        public async Task InitializeAsync()
        {
            if (IsReady) return;
            try
            {
                DatabasePath = Path.Combine(Application.persistentDataPath, "livestock-dynasty.sqlite");
                Database = new SqliteDatabase("Data Source=" + DatabasePath + ";Cache=Shared");

                string migrationDirectory = Path.Combine(Application.streamingAssetsPath,
                    "Database", "Migrations");
                if (!Directory.Exists(migrationDirectory))
                    throw new DirectoryNotFoundException("SQLite migrations folder is missing: " + migrationDirectory);

                string[] migrationFiles = Directory.GetFiles(migrationDirectory, "*.sql")
                    .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                    .ToArray();
                if (migrationFiles.Length != 16)
                    throw new InvalidDataException("Expected 16 versioned SQLite migrations; found " + migrationFiles.Length + ".");

                var migrations = migrationFiles.Select(path => new SqliteMigration(
                    Path.GetFileNameWithoutExtension(path), File.ReadAllText(path))).ToArray();
                await new SqliteMigrationRunner(Database).ApplyAsync(migrations);

                await Database.InitializeAsync(@"INSERT OR IGNORE INTO farms
                    (farm_id, farm_name, created_at_utc)
                    VALUES ('player-farm', 'My Farm', $created);".Replace("$created",
                        "'" + DateTimeOffset.UtcNow.ToString("O") + "'"));

                await Database.InitializeAsync(@"INSERT OR IGNORE INTO breeds
                    (breed_id, species_code, display_name, evidence_status) VALUES
                    ('prototype-unassigned-cattle', 'cattle', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-chicken', 'chicken', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-goat', 'goat', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-sheep', 'sheep', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-pig', 'pig', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-duck', 'duck', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-horse', 'horse', 'Unassigned prototype breed', 'unknown');");

                FinanceStore = new SqliteFarmFinanceStore(Database);
                var ledgerEntries = await FinanceStore.ReadAsync(PlayerFarmId);
                if (ledgerEntries.Count == 0)
                {
                    var openingLedger = new FarmFinanceLedger(CurrencyCode, InitialCash, new SimulationTime(0));
                    await FinanceStore.AppendAsync(PlayerFarmId, openingLedger.Transactions[0]);
                }

                PersistedBalance = await FinanceStore.GetBalanceAsync(PlayerFarmId);
                WorldClockStore = new SqliteWorldClockStore(Database);
                SaveSlots = new SqliteSaveSlotManager(Database,
                    Path.Combine(Application.persistentDataPath, "SaveSlots"));
                IsReady = true;
                Status = "SQLite ready — " + migrationFiles.Length + " migrations applied/verified.";
            }
            catch (Exception exception)
            {
                IsReady = false;
                Status = "SQLite initialization failed: " + exception.Message;
                Debug.LogError(Status);
            }
        }
    }
}