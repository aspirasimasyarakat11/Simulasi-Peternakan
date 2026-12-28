using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Initializes the durable single-player SQLite database in persistentDataPath.
    /// Gameplay workbenches are wired to durable stores incrementally; modules not yet
    /// migrated continue to use their clearly marked prototype-only flows.
    /// </summary>
    public sealed class UnityFarmDatabaseBootstrap : MonoBehaviour
    {
        public const string PlayerFarmId = "player-farm";
        private const decimal InitialCash = 25000m;
        private const string CurrencyCode = "IDR";

        public SqliteDatabase Database { get; private set; }
        public SqliteFarmFinanceStore FinanceStore { get; private set; }
        public SqliteAnimalProductionStore AnimalProductionStore { get; private set; }
        public SqliteProductionInventoryStore ProductionInventoryStore { get; private set; }
        public SqliteFeedInventoryStore FeedInventoryStore { get; private set; }
        public SqliteAnimalFeedConsumptionStore AnimalFeedConsumptionStore { get; private set; }
        public SqliteAnimalProductionClassificationStore AnimalProductionClassificationStore { get; private set; }
        public SqlitePrototypeSceneBuildingStore PrototypeBuildings { get; private set; }
        public SqliteWorldClockStore WorldClockStore { get; private set;}
        public SqliteAstraCareAssessmentStore AstraCareAssessmentStore { get; private set; }
        public SqliteSpeciesNutrientRequirementProfileStore NutrientRequirementProfileStore { get; private set; }
        public SpeciesNutrientRequirementProfileCatalog NutrientRequirementProfileCatalog { get; private set; }
        public SqliteSaveSlotManager SaveSlots { get; private set; }
        public bool IsReady { get; private set; }
        public decimal PersistedBalance { get; private set; }
        public string DatabasePath { get; private set; }
        public string Status { get; private set; } = "SQLite database is initializing...";

        private async Task RegisterPrototypeAnimalsCoreAsync()
        {
            var repository = new SqliteAnimalRepository(Database);
            var ownership = new SqliteAnimalOwnershipStore(Database);
            var existingAnimals = await repository.GetByFarmAsync(PlayerFarmId);
            var bySpecies = existingAnimals
                .GroupBy(animal => animal.SpeciesCode, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(group => group.Key,
                    group => new Queue<AnimalIdentity>(group.OrderBy(animal => animal.Id.ToString())),
                    StringComparer.OrdinalIgnoreCase);
            var assignedIds = new HashSet<string>(StringComparer.Ordinal);
            var actors = FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None)
                .OrderBy(actor => actor.Species, StringComparer.Ordinal)
                .ThenBy(actor => actor.PrototypeId, StringComparer.Ordinal)
                .ToArray();

            foreach (var actor in actors)
            {
                if (AnimalId.TryParse(actor.PersistentAnimalId, out var savedId) &&
                    !assignedIds.Contains(savedId.ToString()) &&
                    await repository.ExistsAsync(savedId) &&
                    string.Equals(await ownership.GetCurrentOwnerAsync(savedId), PlayerFarmId, StringComparison.Ordinal))
                {
                    var savedIdentity = await repository.GetAsync(savedId);
                    bool compatibleSex = IsCompatiblePrototypeIdentity(actor, savedIdentity);
                    if (compatibleSex)
                    {
                        actor.SetPersistentAnimalId(savedId.ToString(), savedIdentity.BirthTimeKnown);
                        assignedIds.Add(savedId.ToString());
                        continue;
                    }
                }

                AnimalIdentity identity = null;
                if (bySpecies.TryGetValue(actor.Species, out var queue))
                {
                    while (queue.Count > 0 && identity == null)
                    {
                        var candidate = queue.Dequeue();
                        bool compatibleSex = IsCompatiblePrototypeIdentity(actor, candidate);
                        if (!assignedIds.Contains(candidate.Id.ToString()) && compatibleSex)
                            identity = candidate;
                    }
                }

                if (identity == null)
                {
                    string breedId = "prototype-unassigned-" + actor.Species;
                    // Starter poultry are known-age and sexed so mating and laying can be
                    // exercised in the prototype. Other species remain explicitly unknown.
                    bool starterAvian = actor.Species == "chicken" || actor.Species == "duck";
                    AnimalSex prototypeSex = actor.InitialSex ??
                        (actor.Species == "cattle" ? AnimalSex.Female : AnimalSex.Unknown);
                    identity = new AnimalIdentity(AnimalId.NewId(), actor.Species, breedId,
                        PlayerFarmId, prototypeSex, new SimulationTime(0), birthTimeKnown: starterAvian);
                    await repository.AddAsync(identity);
                }

                actor.SetPersistentAnimalId(identity.Id.ToString(), identity.BirthTimeKnown);
                assignedIds.Add(identity.Id.ToString());
            }
        }

        private static bool IsCompatiblePrototypeIdentity(PrototypeAnimalActor actor, AnimalIdentity identity)
        {
            if (actor == null || identity == null) return false;
            if (actor.Species == "cattle") return identity.Sex == AnimalSex.Female;
            if (actor.Species == "chicken" || actor.Species == "duck")
                return (!actor.InitialSex.HasValue || identity.Sex == actor.InitialSex.Value) &&
                    identity.BirthTimeKnown;
            return true;
        }

        public async Task RegisterSceneAnimalsAsync()
        {
            using var mutationLease = await Database.Operations.EnterMutationAsync();
            await RegisterPrototypeAnimalsCoreAsync();
        }

        public async Task RegisterSceneAnimalsUnderExclusiveLeaseAsync(IDisposable exclusiveLease)
        {
            if (Database == null || !Database.Operations.IsActiveExclusiveLease(exclusiveLease))
                throw new InvalidOperationException("The active database's exact exclusive farm-operation lease is required.");
            await RegisterPrototypeAnimalsCoreAsync();
        }

        public async Task InitializeAsync()
        {
            if (IsReady) return;
            try
            {
                DatabasePath = Path.Combine(Application.persistentDataPath, "livestock-dynasty.sqlite");
                Database = new SqliteDatabase("Data Source=" + DatabasePath + ";Cache=Shared");
                using var initializationLease = await Database.Operations.EnterMutationAsync();

                string migrationDirectory = Path.Combine(Application.streamingAssetsPath,
                    "Database", "Migrations");
                if (!Directory.Exists(migrationDirectory))
                    throw new DirectoryNotFoundException("SQLite migrations folder is missing: " + migrationDirectory);

                string[] migrationFiles = Directory.GetFiles(migrationDirectory, "*.sql")
                    .OrderBy(path => Path.GetFileName(path), StringComparer.Ordinal)
                    .ToArray();
                if (migrationFiles.Length < 33)
                    throw new InvalidDataException("Expected at least 33 versioned SQLite migrations; found " + migrationFiles.Length + ".");

                var migrations = migrationFiles.Select(path => new SqliteMigration(
                    Path.GetFileNameWithoutExtension(path), File.ReadAllText(path))).ToArray();
                await new SqliteMigrationRunner(Database).ApplyAsync(migrations);

                await new SqliteFarmStore(Database).EnsureExistsAsync(PlayerFarmId,
                    "My Farm", DateTimeOffset.UtcNow);

                await Database.InitializeAsync(@"INSERT OR IGNORE INTO breeds
                    (breed_id, species_code, display_name, evidence_status) VALUES
                    ('prototype-unassigned-cattle', 'cattle', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-chicken', 'chicken', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-goat', 'goat', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-sheep', 'sheep', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-pig', 'pig', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-duck', 'duck', 'Unassigned prototype breed', 'unknown'),
                    ('prototype-unassigned-horse', 'horse', 'Unassigned prototype breed', 'unknown');");

                await new SqliteBreedCatalogStore(Database).EnsureDefaultsAsync(
                    DefaultLivestockBreedCatalog.Create());

                NutrientRequirementProfileStore = new SqliteSpeciesNutrientRequirementProfileStore(Database);
                NutrientRequirementProfileCatalog = await NutrientRequirementProfileStore.LoadCatalogAsync();

                FinanceStore = new SqliteFarmFinanceStore(Database);
                AnimalProductionStore = new SqliteAnimalProductionStore(Database);
                ProductionInventoryStore = new SqliteProductionInventoryStore(Database);
                FeedInventoryStore = new SqliteFeedInventoryStore(Database);
                AnimalFeedConsumptionStore = new SqliteAnimalFeedConsumptionStore(Database);
                AnimalProductionClassificationStore = new SqliteAnimalProductionClassificationStore(Database);
                var ledgerEntries = await FinanceStore.ReadAsync(PlayerFarmId);
                if (ledgerEntries.Count == 0)
                {
                    var openingLedger = new FarmFinanceLedger(CurrencyCode, InitialCash, new SimulationTime(0));
                    await FinanceStore.AppendAsync(PlayerFarmId, openingLedger.Transactions[0]);
                }

                PersistedBalance = await FinanceStore.GetBalanceAsync(PlayerFarmId);
                PrototypeBuildings = new SqlitePrototypeSceneBuildingStore(Database);
                await PrototypeBuildings.EnsureStarterBarnAsync(PlayerFarmId,
                    -12, 0, 8, 0, new SimulationTime(0));
                await RegisterPrototypeAnimalsCoreAsync();
                WorldClockStore = new SqliteWorldClockStore(Database);
                AstraCareAssessmentStore = new SqliteAstraCareAssessmentStore(Database);
                SaveSlots = new SqliteSaveSlotManager(Database,
                    Path.Combine(Application.persistentDataPath, "SaveSlots"));
                IsReady = true;
                Status = "SQLite ready — " + migrationFiles.Length + " migrations verified; " +
                    NutrientRequirementProfileCatalog.Profiles.Count + " reviewed nutrient profiles loaded; " +
                    FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None).Length +
                    " scene animals linked to permanent IDs.";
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