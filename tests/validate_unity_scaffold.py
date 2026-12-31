#!/usr/bin/env python3
"""Static validation for the Unity 6 project scaffold (does not replace Unity Editor compilation)."""
import json
import xml.etree.ElementTree as ET
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT / "UnityProject"

def read_json(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))

manifest = read_json(UNITY / "Packages" / "manifest.json")
dependencies = manifest.get("dependencies", {})
expected = {
    "com.livestockdynasty.core": ("../src/LD.Core", "LivestockDynasty.Core", "LD.Core.asmdef"),
    "com.livestockdynasty.species": ("../src/LD.Species", "LivestockDynasty.Species", "LD.Species.asmdef"),
    "com.livestockdynasty.persistence": ("../src/LD.Persistence", "LivestockDynasty.Persistence", "LD.Persistence.asmdef"),
}
for package_name, (relative_path, assembly_name, assembly_file) in expected.items():
    assert dependencies.get(package_name) == "file:" + relative_path, package_name
    package_dir = (UNITY / relative_path).resolve()
    package = read_json(package_dir / "package.json")
    assembly = read_json(package_dir / assembly_file)
    assert package["name"] == package_name
    assert assembly["name"] == assembly_name

species_package = read_json(ROOT / "src" / "LD.Species" / "package.json")
assert species_package["dependencies"]["com.livestockdynasty.core"] == "0.1.0"
persistence_package = read_json(ROOT / "src" / "LD.Persistence" / "package.json")
assert persistence_package["dependencies"]["com.livestockdynasty.core"] == "0.1.0"
assert persistence_package["dependencies"]["com.livestockdynasty.species"] == "0.1.0"
assert dependencies["com.github-glitchenzo.nugetforunity"] == "4.5.0"
assert any("com.github-glitchenzo.nugetforunity" in registry.get("scopes", [])
           for registry in manifest.get("scopedRegistries", []))
packages = ET.parse(UNITY / "Assets" / "packages.config").getroot()
assert any(package.attrib == {"id": "Microsoft.Data.Sqlite", "version": "8.0.11"}
           for package in packages.findall("package"))
assert (UNITY / "Assets" / "NuGet.config").is_file()
assert "Assets/Packages/" in (UNITY / ".gitignore").read_text(encoding="utf-8")

migration_source = ROOT / "database" / "migrations"
migration_runtime = UNITY / "Assets" / "StreamingAssets" / "Database" / "Migrations"
source_migrations = sorted(migration_source.glob("*.sql"))
runtime_migrations = sorted(migration_runtime.glob("*.sql"))
assert len(source_migrations) >= 31
assert [path.name for path in runtime_migrations] == [path.name for path in source_migrations]
assert "0030_mammalian_breeding_policy_snapshots.sql" in [path.name for path in source_migrations]
assert "0031_cattle_neonatal_records.sql" in [path.name for path in source_migrations]
for source, runtime in zip(source_migrations, runtime_migrations):
    assert source.read_bytes() == runtime.read_bytes(), f"Unity migration copy is stale: {source.name}"

version = (UNITY / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
assert "m_EditorVersion: 6000.0.0f1" in version

required_files = [
    UNITY / "Assets" / "Editor" / "LivestockDynastySceneBuilder.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "LivestockDynastyPrototypeBootstrap.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeCameraController.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "UnityPrototypeSaveService.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "UnityFarmDatabaseBootstrap.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "AvianProductionWorkbench.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "SmallRuminantProductionWorkbench.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "AvianHatcheryWorkbench.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "AstraCareWorkbench.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PigletNeonatalCareWorkbench.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PigletNeonatalCareWorkbench.cs",
]
for path in required_files:
    assert path.is_file(), f"Missing Unity prototype source: {path}"

animal_factory = (UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs").read_text(encoding="utf-8")
assert "CreatePrototypeId(species)" in animal_factory
assert "_nextPrototypeSequence++" in animal_factory
assert '"-P"' in animal_factory
assert '"-001"' not in animal_factory, "Prototype animal IDs must not be hard-coded per species."


animal_actor = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs").read_text(encoding="utf-8")
selection_controller = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
assert "SetSelected(bool selected)" in animal_actor
assert "_selectionMarker.SetActive(selected)" in animal_actor
assert "KeyCode.Escape" in selection_controller
assert "ClearSelection();" in selection_controller
assert "Close inspection" in selection_controller
assert "Permanent Animal ID:" in selection_controller
assert "Birth time:" in selection_controller
assert "SelectedAnimal => _selected" in selection_controller
assert "ANIMATION PREVIEW — presentation only" in selection_controller
assert "PreviewActivity(AnimalPresentationActivity.Graze)" in selection_controller
assert "PreviewActivity(AnimalPresentationActivity.Trot)" in selection_controller
assert "does not change simulation behaviour" in selection_controller
assert "HasPresentationAnimator" in animal_actor
assert "IsPointerOverPrototypeGui()" in selection_controller

save_service = (UNITY / "Assets" / "Scripts" / "Prototype" / "UnityPrototypeSaveService.cs").read_text(encoding="utf-8")
bootstrap = (UNITY / "Assets" / "Scripts" / "Prototype" / "LivestockDynastyPrototypeBootstrap.cs").read_text(encoding="utf-8")
assert "CurrentSchemaVersion" in save_service
assert "persistentAnimalId" in save_service
assert "AnimalId.TryParse" in save_service
assert "File.Replace(temporary, destination, null)" in save_service
assert "File.Move(temporary, destination)" in save_service
assert "SaveCurrentFarm()" in bootstrap and "LoadSavedFarm()" in bootstrap
assert "prototypeId = actors[i].PrototypeId" in bootstrap
assert "persistentAnimalId = actors[i].PersistentAnimalId" in bootstrap
assert "birthTimeKnown = actors[i].BirthTimeKnown" in bootstrap
assert "needsAttention = actors[i].NeedsAttention" in bootstrap
assert "SaveSlots.SaveUnderExclusiveLeaseAsync(" in bootstrap
assert "SaveSlots.ListSlotsAsync()" in bootstrap
assert "saveSlotCreatedAtUtc" in bootstrap
assert "Main Farm save files do not match" in bootstrap
assert "_databaseBootstrap = gameObject.AddComponent<UnityFarmDatabaseBootstrap>()" in bootstrap
assert "_databaseBootstrap.Status" in bootstrap
assert "private static readonly Dictionary<Color, Material> EnvironmentMaterials" in bootstrap
assert "EnvironmentMaterials.TryGetValue(color, out var cached)" in bootstrap
assert "EnvironmentMaterials[color] = material;" in bootstrap
assert "private void OnApplicationQuit()" in bootstrap
assert "EnvironmentMaterials.Clear();" in bootstrap
assert "new Material(shader)" in bootstrap

database_bootstrap = (UNITY / "Assets" / "Scripts" / "Prototype" / "UnityFarmDatabaseBootstrap.cs").read_text(encoding="utf-8")
assert "Application.persistentDataPath" in database_bootstrap
assert "Application.streamingAssetsPath" in database_bootstrap
assert "new SqliteMigrationRunner(Database).ApplyAsync(migrations)" in database_bootstrap
assert "migrationFiles.Length < 33" in database_bootstrap
assert "SqliteAstraCareAssessmentStore AstraCareAssessmentStore" in database_bootstrap
assert "new SqliteAstraCareAssessmentStore(Database)" in database_bootstrap
assert (ROOT / "src" / "LD.Persistence" / "SqliteAstraCareAssessmentStore.cs").is_file()
assert "0032_astra_care_assessment_history.sql" in [path.name for path in source_migrations]
avian_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "AvianProductionWorkbench.cs").read_text(encoding="utf-8")
assert "SqliteAvianLayingScheduleStore" in avian_workbench
assert "PersistAttemptsWithClutchAsync" in avian_workbench
assert "RecordConditionObservation" in avian_workbench
assert "ProcessDueAttempts" in avian_workbench
assert "SellOldestEggLot" in avian_workbench
assert "Quantity to sell from oldest lot" in avian_workbench
assert "quantity != decimal.Truncate(quantity)" in avian_workbench
assert "PersistAttemptsAsync" in avian_workbench
assert "_refreshing" in avian_workbench
assert "_avianProductionWorkbench.InitializePersistent" in bootstrap
assert "SetSimulationTime(_clock.CurrentTime)" in bootstrap
assert "poultry.IsVisible" in selection_controller
hatchery_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "AvianHatcheryWorkbench.cs").read_text(encoding="utf-8")
assert "SqliteAvianMatingStore" in hatchery_workbench
assert "ReadByFarmAsync" in hatchery_workbench
assert "AssessFertility" in hatchery_workbench
assert "StartIncubation" in hatchery_workbench
assert "RecordCandling" in hatchery_workbench
assert "SaveParentGenotype" in hatchery_workbench
assert "HatchAndRegister" in hatchery_workbench
assert "SqliteAvianHatchlingStore" in hatchery_workbench
assert "SaveHatchlingAsync" in hatchery_workbench
assert "AnimalSex.Male" in bootstrap
assert "initialSex: AnimalSex.Male" in bootstrap
assert "InitialSex" in (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs").read_text(encoding="utf-8")
assert "Rooster tail feather" in (UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs").read_text(encoding="utf-8")
assert "Drake green head marking" in (UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs").read_text(encoding="utf-8")
assert "GetLifecycleStatusAsync" in hatchery_workbench
assert "_avianHatcheryWorkbench.InitializePersistent" in bootstrap
assert "hatchery.IsVisible" in selection_controller
assert "new SqliteFarmStore(Database).EnsureExistsAsync" in database_bootstrap
assert "new SqliteSaveSlotManager(Database" in database_bootstrap
assert "new SqlitePrototypeSceneBuildingStore(Database)" in database_bootstrap
assert "EnsureStarterBarnAsync" in database_bootstrap
assert "BirthTimeKnown" in database_bootstrap
assert "new AnimalIdentity(AnimalId.NewId()" in database_bootstrap
assert "RegisterPrototypeAnimalsCoreAsync()" in database_bootstrap
assert "birthTimeKnown: starterAvian" in database_bootstrap
assert "bool starterAvian = actor.Species == \"chicken\" || actor.Species == \"duck\"" in database_bootstrap
assert "actor.InitialSex ??" in database_bootstrap
assert "identity.BirthTimeKnown" in database_bootstrap
assert "(!actor.InitialSex.HasValue || identity.Sex == actor.InitialSex.Value) &&" in database_bootstrap
assert "actor.SetPersistentAnimalId(identity.Id.ToString(), identity.BirthTimeKnown)" in database_bootstrap
assert "InitializePersistentDatabaseAsync()" in bootstrap
assert "_feedWorkbench.InitializePersistent" in bootstrap
assert "_horseTrainingWorkbench.InitializePersistent" in bootstrap
assert "_horseTrainingWorkbench.SetSimulationTime(_clock.CurrentTime)" in bootstrap
assert "Open horse training workbench" in bootstrap
assert "_selectionController.ClearSelection()" in bootstrap
milk_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "CattleMilkProductionWorkbench.cs").read_text(encoding="utf-8")
assert "DairyMilkRecordingService().RecordMeasuredMilk" in milk_workbench
assert "CattleDairyLactationAssessmentEngine().Assess" in milk_workbench
assert "SqliteAnimalProductionStore" in milk_workbench
assert "SqliteProductionInventoryStore" in milk_workbench
assert "SellLotAsync" in milk_workbench
assert "_selection.SelectedAnimal" in milk_workbench
assert 'private string _calvingHour = "";' in milk_workbench
assert 'private string _lactationNumber = "";' in milk_workbench
assert 'private string _qualityScore = "";' in milk_workbench
assert "_loadedAnimalId = actor == null ? null : actor.PersistentAnimalId;" in milk_workbench
assert "must not trigger a database refresh on every visible GUI frame" in milk_workbench

avian_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "AvianProductionWorkbench.cs").read_text(encoding="utf-8")
assert "_loadedAnimalId = actor == null ? null : actor.PersistentAnimalId;" in avian_workbench
assert "does not request the same database refresh on every rendered frame" in avian_workbench

assert "_cattleMilkProductionWorkbench.InitializePersistent" in bootstrap
assert "_cattleMilkProductionWorkbench.SetSimulationTime(_clock.CurrentTime)" in bootstrap
assert "Open dairy milk production" in bootstrap

small_ruminant_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "SmallRuminantProductionWorkbench.cs").read_text(encoding="utf-8")
assert "GoatMilkRecordingService().RecordMeasuredMilk" in small_ruminant_workbench
assert "SheepWoolRecordingService().RecordShearing" in small_ruminant_workbench
assert "SqliteAnimalProductionStore" in small_ruminant_workbench
assert "SqliteProductionInventoryStore" in small_ruminant_workbench
assert "SellLotAsync" in small_ruminant_workbench
assert "_smallRuminantProductionWorkbench.InitializePersistent" in bootstrap
assert "_smallRuminantProductionWorkbench.SetSimulationTime(_clock.CurrentTime)" in bootstrap
assert "Open goat milk & sheep wool" in bootstrap
assert "(_smallRuminantProductionWorkbench != null && _smallRuminantProductionWorkbench.IsVisible)" in bootstrap
assert "SmallRuminantProductionWorkbench _smallRuminantWorkbench" in selection_controller
assert "smallRuminants != null && smallRuminants.IsVisible" in selection_controller
update_method = bootstrap.split("private void Update()", 1)[1].split("private void BuildFarm()", 1)[0]
persistent_init = bootstrap.split("private async void InitializePersistentDatabaseAsync()", 1)[1].split("private async System.Threading.Tasks.Task PersistWorldClockAsync", 1)[0]
assert "AddComponent<SmallRuminantProductionWorkbench>()" not in update_method, "Small-ruminant workbench must not be created every frame"
assert "_smallRuminantProductionWorkbench = gameObject.AddComponent<SmallRuminantProductionWorkbench>()" in persistent_init
assert "_smallRuminantProductionWorkbench.InitializePersistent" in persistent_init
assert "No milk or fleece quantity is auto-generated" in small_ruminant_workbench
assert "kiddingAt < _animal.BirthTime" in small_ruminant_workbench
assert "_currentTime < _animal.BirthTime" in small_ruminant_workbench

assert "Demo milk-lot sale" not in bootstrap
assert "manual_measurement" not in bootstrap
assert "PrototypeBuildings.PlacePurchasedBarnAsync" in bootstrap
assert "PrototypeBuildings.ReadByFarmAsync" in bootstrap
assert "SemaphoreSlim" in bootstrap
assert "await PersistWorldClockAsync()" in bootstrap
assert "financeHistory[financeHistory.Count - 1].RecordedAt" in bootstrap
assert "PersistWorldClockAsync()" in bootstrap
assert "WorldClockSnapshot.Capture(_clock, DateTimeOffset.UtcNow)" in bootstrap
assert "_clockSaveElapsed >= 15f" in bootstrap
assert "WorldClockStore.LoadAsync()" in bootstrap
assert "WorldClockStore.SaveAsync(" in bootstrap
astra_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "AstraCareWorkbench.cs").read_text(encoding="utf-8")
assert "AstraCareAssessmentBridge" in astra_workbench
assert "ReadObservationsByAnimalAndFarmAsync" in astra_workbench
assert "AppendObservationAsync" in astra_workbench
assert "Rank and permanently save care queue" in astra_workbench
assert "does not diagnose animals" in astra_workbench
assert "SqliteFarmStaffAssignmentStore" in astra_workbench
assert "SqliteAnimalCareResourceStaffWorkStore" in astra_workbench
assert "ReadActiveByFarmAsync(_farmId)" in astra_workbench
assert "GetByFarmAsync(_farmId)" in astra_workbench
assert "FARM STAFF & RESOURCE-CARE WORK  |  READ ONLY" in astra_workbench
assert "does not infer shift hours, workload demand, or completed work from an assignment" in astra_workbench
assert "InitializePersistent(_databaseBootstrap.Database" in bootstrap
assert "Open Astra care queue" in bootstrap
assert "astraCare.IsVisible" in selection_controller
piglet_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "PigletNeonatalCareWorkbench.cs").read_text(encoding="utf-8")
assert "SqlitePigletNeonatalObservationStore" in piglet_workbench
assert "EnterMutationAsync" in piglet_workbench
assert "Append piglet care observation to SQLite" in piglet_workbench
assert "No diagnosis, survival probability, treatment, or automatic growth effect is inferred" in piglet_workbench
assert "_pigletNeonatalCareWorkbench.InitializePersistent" in bootstrap
assert "_pigletNeonatalCareWorkbench.SetSimulationTime(_clock.CurrentTime)" in bootstrap
assert "Open piglet neonatal care" in bootstrap
assert "BeginScrollView(_hudScroll)" in bootstrap
assert "EndScrollView()" in bootstrap
assert "pigletCare != null && pigletCare.IsVisible" in selection_controller
assert "(_pigletNeonatalCareWorkbench != null && _pigletNeonatalCareWorkbench.IsVisible)" in bootstrap
assert "new HealthObservation(item.ObservationId" in astra_workbench


animal_actor = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs").read_text(encoding="utf-8")
assert "PersistentAnimalId" in animal_actor
assert "SetPersistentAnimalId" in animal_actor
identity = (ROOT / "src" / "LD.Core" / "AnimalIdentity.cs").read_text(encoding="utf-8")
repository = (ROOT / "src" / "LD.Persistence" / "SqliteAnimalRepository.cs").read_text(encoding="utf-8")
assert "BirthTimeKnown" in identity
assert "TryGetAgeHours" in identity
feed_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "FeedManagementWorkbench.cs").read_text(encoding="utf-8")
assert "InitializePersistent" in feed_workbench
assert "_beforeSettlement" in feed_workbench
assert "await _beforeSettlement()" in feed_workbench
assert "SqliteFeedIngredientStore" in feed_workbench
assert "_ingredientStore.UpsertAsync" in feed_workbench
assert "_inventoryStore.ReceiveAsync" in feed_workbench
assert "_settlementStore.RecordFeedingAsync" in feed_workbench
assert "public async Task RefreshPersistentStateAsync()" in feed_workbench
assert "sourceReference" in (ROOT / "src" / "LD.Persistence" / "SqliteFeedIngredientStore.cs").read_text(encoding="utf-8")
horse_training_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "HorseTrainingWorkbench.cs").read_text(encoding="utf-8")
assert "SqliteHorseTrainingStore" in horse_training_workbench
assert "AppendWithStaffWorkAsync" in horse_training_workbench
assert "SqliteHorseTrainingRecoveryStore" in horse_training_workbench
assert "RecordRecoveryObservation" in horse_training_workbench
assert "HorseTrainingWorkloadTrendAssessmentEngine" in horse_training_workbench
assert "TRAINING VOLUME" in horse_training_workbench
assert "DistanceSessionCount" in horse_training_workbench
assert "DurationWeightedAverageHeartRateBpm" in horse_training_workbench
assert "not a fitness score" in horse_training_workbench
assert "same protocol and minute mark" in horse_training_workbench
assert "Record completed training session" in horse_training_workbench
assert "GUILayout.BeginScrollView" in horse_training_workbench
assert "HireAndAssignTrainer" in horse_training_workbench
assert "RefreshSelectedHorseAsync" in horse_training_workbench
finance_store = (ROOT / "src" / "LD.Persistence" / "SqliteFarmFinanceStore.cs").read_text(encoding="utf-8")
building_store = (ROOT / "src" / "LD.Persistence" / "SqlitePrototypeSceneBuildingStore.cs").read_text(encoding="utf-8")
assert "public async Task<PersistedFinanceTransaction> RecordAsync" in finance_store
assert "PlacePurchasedBarnAsync" in building_store
assert "FinanceTransactionType.Construction" in building_store
assert "await transaction.CommitAsync" in building_store
assert "birth_time_known" in repository
poultry_performance_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "PoultryPerformanceWorkbench.cs").read_text(encoding="utf-8")
assert "SourcedPoultryPerformanceCatalog.CreateSourcedStarterCatalog()" in poultry_performance_workbench
assert "PoultryPerformanceComparisonEngine" in poultry_performance_workbench
assert "AppendConditionAsync" in poultry_performance_workbench
assert "ReadConditionsByAnimalAsync" in poultry_performance_workbench
assert "No exact-age benchmark is available" in poultry_performance_workbench
assert "not measured individual intake or FCR" in poultry_performance_workbench
assert "AddComponent<PoultryPerformanceWorkbench>()" in bootstrap
assert "Open animal condition workbench" in bootstrap
assert "InitializePersistent(_databaseBootstrap.Database," in bootstrap
assert "PoultryPerformanceWorkbench" in (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
assert "SqliteAnimalProductionStore AnimalProductionStore" in database_bootstrap
assert "SqliteProductionInventoryStore ProductionInventoryStore" in database_bootstrap
assert "AnimalSex.Female" in database_bootstrap
assert "DefaultLivestockBreedCatalog.Create()" in database_bootstrap
assert "new SqliteBreedCatalogStore(Database).EnsureDefaultsAsync" in database_bootstrap
animal_registration_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalRegistrationWorkbench.cs").read_text(encoding="utf-8")
assert "DefaultLivestockBreedCatalog.Create()" in animal_registration_workbench
assert "new AnimalIdentity" in animal_registration_workbench
assert "_animals.AddAsync(identity)" in animal_registration_workbench
assert "AnimalPlaceholderFactory.Create" in animal_registration_workbench
assert "_selection.SelectAnimal(actor)" in animal_registration_workbench
assert "Open animal registration" in bootstrap
assert "public void SelectAnimal(PrototypeAnimalActor actor)" in (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
mammalian_breeding_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "MammalianBreedingWorkbench.cs").read_text(encoding="utf-8")
assert "BreedingEligibilityEngine" in mammalian_breeding_workbench
assert "ReproductionService" in mammalian_breeding_workbench
assert "SqliteReproductiveCycleStore" in mammalian_breeding_workbench
assert "ReadActiveByDamAsync" in mammalian_breeding_workbench
assert "Record a measured health/condition observation" in mammalian_breeding_workbench
assert "no hidden biological defaults" in mammalian_breeding_workbench
assert "AddComponent<MammalianBreedingWorkbench>()" in bootstrap
assert "Open mammalian breeding" in bootstrap
assert "MammalianBreedingWorkbench" in (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
assert "PolicySnapshot" in mammalian_breeding_workbench
assert "AppendAsync(_farmId, cycle, _preparedProfile, _preparedPolicy)" in mammalian_breeding_workbench
policy_migration = (ROOT / "database" / "migrations" / "0030_mammalian_breeding_policy_snapshots.sql").read_text(encoding="utf-8")
assert "policy_snapshot_status" in policy_migration
assert "trg_mammalian_policy_snapshot_immutable" in policy_migration
assert "PolicySnapshot" in (ROOT / "src" / "LD.Persistence" / "PersistedMammalianReproductiveCycle.cs").read_text(encoding="utf-8")
assert "0030_mammalian_breeding_policy_snapshots.sql" in (ROOT / "tests" / "LD.Core.Tests" / "LD.Core.Tests.csproj").read_text(encoding="utf-8")
assert "0031_cattle_neonatal_records.sql" in (ROOT / "tests" / "LD.Core.Tests" / "LD.Core.Tests.csproj").read_text(encoding="utf-8")
assert "0030_mammalian_breeding_policy_snapshots.sql" in (ROOT / "tests" / "validate_sqlite_schema.py").read_text(encoding="utf-8")
animal_genetics_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalGeneticsWorkbench.cs").read_text(encoding="utf-8")
assert "_selection.SelectedAnimal" in animal_genetics_workbench
assert "new LocusGenotype" in animal_genetics_workbench
assert "SaveGenotypeAsync" in animal_genetics_workbench
assert "UNVERIFIED USER INPUT" in animal_genetics_workbench
assert "AddComponent<AnimalGeneticsWorkbench>()" in bootstrap
assert "Open animal genetics" in bootstrap
assert "AnimalGeneticsWorkbench" in (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
mammalian_birth_workbench = (UNITY / "Assets" / "Scripts" / "Prototype" / "MammalianBirthWorkbench.cs").read_text(encoding="utf-8")
assert "SqliteMammalianBirthStore" in mammalian_birth_workbench
assert "SeededAlleleRandomSource" in mammalian_birth_workbench
assert "Record the observed sex of every offspring" in mammalian_birth_workbench
assert "AnimalPlaceholderFactory.Create" in mammalian_birth_workbench
assert "AddComponent<MammalianBirthWorkbench>()" in bootstrap
assert "Open mammalian birth delivery" in bootstrap
assert "MammalianBirthWorkbench" in (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
assert "0031_cattle_neonatal_records.sql" in (ROOT / "tests" / "LD.Core.Tests" / "LD.Core.Tests.csproj").read_text(encoding="utf-8")
assert "cattle_neonatal_records" in (ROOT / "database" / "migrations" / "0031_cattle_neonatal_records.sql").read_text(encoding="utf-8")
assert (ROOT / "src" / "LD.Persistence" / "SqliteCattleNeonatalObservationStore.cs").is_file()
assert (ROOT / "src" / "LD.Persistence" / "CattleNeonatalObservation.cs").is_file()
assert "append-only" in (ROOT / "src" / "LD.Persistence" / "SqliteCattleNeonatalObservationStore.cs").read_text(encoding="utf-8").lower()
assert "0031_cattle_neonatal_records.sql" in (ROOT / "tests" / "validate_sqlite_schema.py").read_text(encoding="utf-8")
assert "AnimalSex prototypeSex = actor.InitialSex ??" in database_bootstrap
assert '(actor.Species == "cattle" ? AnimalSex.Female : AnimalSex.Unknown)' in database_bootstrap

assert "0020_staff_task_work.sql" in [path.name for path in source_migrations]
assert "0021_horse_training_sessions.sql" in [path.name for path in source_migrations]
assert "0022_horse_training_staff_work.sql" in [path.name for path in source_migrations]
assert "0023_horse_training_staff_skill_audit.sql" in [path.name for path in source_migrations]
assert "0024_horse_training_staff_capacity.sql" in [path.name for path in source_migrations]
assert "0025_horse_training_recovery_observations.sql" in [path.name for path in source_migrations]
assert "0026_avian_egg_clutch_lifecycle.sql" in [path.name for path in source_migrations]
assert "0027_avian_laying_schedule_history.sql" in [path.name for path in source_migrations]
assert "0028_avian_mating_history.sql" in [path.name for path in source_migrations]
assert "0029_mammalian_reproductive_cycles.sql" in [path.name for path in source_migrations]
assert "0028_avian_mating_history.sql" in [path.name for path in source_migrations]
assert (ROOT / "src" / "LD.Persistence" / "SqliteAvianLayingScheduleStore.cs").exists()
assert (ROOT / "src" / "LD.Persistence" / "SqliteAvianEggStore.cs").exists()
print("Unity scaffold validation passed: Unity 6 packages, permanent animal IDs, SQLite world clock, durable feed settlement, staff task-work, and persistent horse training, trainer skill audit, recovery observations, staff-work, all-species condition recording, sourced poultry performance comparison, breed-aware registration, animal genotype entry, mammalian breeding and atomic birth-delivery integration.")
print("Note: this is static repository validation; opening/compiling in Unity Editor is still required.")

feed_presentation = (UNITY / "Assets" / "Scripts" / "Prototype" / "FeedManagementWorkbench.cs").read_text(encoding="utf-8")
assert "event Action<string> FeedingRecorded" in feed_presentation
assert "PublishFeedingRecorded(recordedAnimalId)" in feed_presentation
assert "FeedingRecorded?.Invoke(animalId)" in feed_presentation
assert "Presentation listeners must never turn a committed feeding record into a false failure." in feed_presentation
assert "_feedWorkbench.FeedingRecorded += _selectionController.OnFeedingRecorded" in bootstrap
assert "public void OnFeedingRecorded(string animalId)" in selection_controller
assert "actor.PlayPresentationCue(AnimalPresentationActivity.Graze, 3f)" in selection_controller
assert "actor.SetPresentationActivity(AnimalPresentationActivity.Graze)" not in selection_controller

assert "string targetAnimalId =" in feed_presentation
assert "AnimalId.TryParse(targetAnimalId" in feed_presentation
assert "RecordFeedingAsync(_farmId,\n                        permanentId.ToString()" in feed_presentation
assert "RecordFeeding(targetAnimalId" in feed_presentation
assert "PublishFeedingRecorded(recordedAnimalId)" in feed_presentation

assert "private bool _feedingInProgress" in feed_presentation
assert "if (_feedingInProgress) return;" in feed_presentation
assert "RationLine[] rationSnapshot = _ration.ToArray();" in feed_presentation
assert "SimulationTime feedingAt = _currentTime;" in feed_presentation
assert "feedingAt, rationSnapshot" in feed_presentation
assert "foreach (var submittedLine in rationSnapshot)" in feed_presentation
assert "finally\n            {\n                _feedingInProgress = false;" in feed_presentation


horse_training_presentation = (UNITY / "Assets" / "Scripts" / "Prototype" / "HorseTrainingWorkbench.cs").read_text(encoding="utf-8")
assert "event Action<string> TrainingSessionRecorded" in horse_training_presentation
assert "PublishTrainingSessionRecorded(recordedHorseId)" in horse_training_presentation
assert "TrainingSessionRecorded?.Invoke(horseId)" in horse_training_presentation
assert "persisted training session into a false failure" in horse_training_presentation
assert "_horseTrainingWorkbench.TrainingSessionRecorded += _selectionController.OnHorseTrainingSessionRecorded" in bootstrap
assert "public void OnHorseTrainingSessionRecorded(string horseId)" in selection_controller
assert "no gait animation is inferred from the training log" in selection_controller


save_service = (UNITY / "Assets" / "Scripts" / "Prototype" / "UnityPrototypeSaveService.cs").read_text(encoding="utf-8")
assert "PlayableSpecies.Contains(animal.species.Trim())" in save_service
assert "prototypeIds.Add(animal.prototypeId.Trim())" in save_service
assert "permanentAnimalIds.Add(animal.persistentAnimalId.Trim())" in save_service
assert "IsFinite(animal.position)" in save_service
assert "IsValidRotation(animal.rotation)" in save_service
assert "Saved prototype animal IDs must be unique" in save_service
assert "A permanent AnimalId cannot be assigned to multiple saved animals" in save_service
assert "foreach (BuildingSnapshot barn in snapshot.barns)" in save_service
assert "IsFinite(barn.position)" in save_service
assert "magnitudeSquared > 0.000001f" in save_service


# Prototype sidecar must preserve sex so restored poultry retain their permanent identities.
assert "CurrentSchemaVersion = 3" in save_service
assert "public string initialSexCode;" in save_service
assert "UpgradeLegacySnapshot(snapshot);" in save_service
assert "snapshot.schemaVersion == 2" in save_service
assert "public static AnimalSex? ParseInitialSex(string sexCode)" in save_service
assert "ParseInitialSex(animal.initialSexCode);" in save_service
assert "initialSexCode = actors[i].InitialSex.HasValue" in bootstrap
assert "UnityPrototypeSaveService.ParseInitialSex(animal.initialSexCode)" in bootstrap
assert "(!actor.InitialSex.HasValue || identity.Sex == actor.InitialSex.Value)" in database_bootstrap


# Farm save/restore operations must be serialized with periodic world-clock persistence.
assert "private bool _farmIoInProgress;" in bootstrap
assert "if (_clockPersistenceReady && !_farmIoInProgress)" in bootstrap
assert "if (_farmIoInProgress)" in bootstrap
assert bootstrap.count("_farmIoInProgress = true;") == 2
assert bootstrap.count("_farmIoInProgress = false;") == 2
assert "_clockSaveElapsed = 0f;" in bootstrap
assert bootstrap.count("await PersistWorldClockAsync();") >= 1
assert "GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null" in bootstrap
assert "PersistWorldClockAsync(bool allowDuringFarmIo = false)" in bootstrap
assert "(_farmIoInProgress && !allowDuringFarmIo)" in bootstrap
assert "PersistWorldClockAsync(allowDuringFarmIo: true)" in bootstrap
assert "No new periodic write can start while _farmIoInProgress is true." not in bootstrap


# Farm persistence operation coordinator coverage.
coordinator = (ROOT / "src" / "LD.Persistence" / "FarmPersistenceCoordinator.cs").read_text(encoding="utf-8")
database_source = (ROOT / "src" / "LD.Persistence" / "SqliteDatabase.cs").read_text(encoding="utf-8")
save_slots = (ROOT / "src" / "LD.Persistence" / "SqliteSaveSlotManager.cs").read_text(encoding="utf-8")
persistence_coordination_tests = (ROOT / "tests" / "LD.Core.Tests" / "FarmPersistenceCoordinationIntegrationTests.cs").read_text(encoding="utf-8")
assert "public FarmPersistenceCoordinator Operations { get; }" in database_source
assert "EnterMutationAsync" in coordinator
assert "EnterExclusiveAsync" in coordinator
assert save_slots.count("EnterExclusiveAsync(cancellationToken)") == 3

coordinated_workbench_writes = {
    "FeedManagementWorkbench.cs": 3,
    "AnimalRegistrationWorkbench.cs": 1,
    "MammalianBreedingWorkbench.cs": 1,
    "MammalianBirthWorkbench.cs": 1,
    "AvianProductionWorkbench.cs": 4,
    "AvianHatcheryWorkbench.cs": 6,
    "HorseTrainingWorkbench.cs": 2,
    "AnimalGeneticsWorkbench.cs": 1,
    "AstraCareWorkbench.cs": 2,
    "PoultryPerformanceWorkbench.cs": 1,
}
for filename, expected_leases in coordinated_workbench_writes.items():
    source = (UNITY / "Assets" / "Scripts" / "Prototype" / filename).read_text(encoding="utf-8")
    assert source.count("using var mutationLease = await _database.Operations.EnterMutationAsync();") == expected_leases, filename


# Full Unity save/restore lease scope and bootstrap mutation coverage.
assert save_slots.count("SaveUnderExclusiveLeaseAsync") >= 2
assert save_slots.count("RestoreUnderExclusiveLeaseAsync") >= 2
assert "EnsureExclusiveOperationActive(exclusiveLease);" in save_slots
assert "IsActiveExclusiveLease" in coordinator
assert bootstrap.count("using var exclusiveLease = await _databaseBootstrap.Database.Operations.EnterExclusiveAsync();") == 2
assert "SaveUnderExclusiveLeaseAsync(" in bootstrap
assert "RestoreUnderExclusiveLeaseAsync(" in bootstrap
assert bootstrap.count("using var mutationLease = await _databaseBootstrap.Database.Operations.EnterMutationAsync();") == 1
assert "using var lease = await _database.Operations.EnterMutationAsync();" in milk_workbench


# Save-slot deletion shares the exclusive farm-operation boundary.
assert "public async Task DeleteAsync" in save_slots
assert "EnterExclusiveAsync(cancellationToken)" in save_slots
assert "DeleteWaitsForActiveFarmMutations" in persistence_coordination_tests
assert "ExpiredExclusiveLeaseCannotBeReusedForSnapshotOperations" in persistence_coordination_tests


# Unity 6 URP rendering foundation.
unity_manifest = json.loads((ROOT / "UnityProject" / "Packages" / "manifest.json").read_text(encoding="utf-8"))
assert unity_manifest["dependencies"].get("com.unity.render-pipelines.universal") == "17.0.3"
urp_builder = (ROOT / "UnityProject" / "Assets" / "Editor" / "CattleVerticalSlicePrefabBuilder.cs").read_text(encoding="utf-8")
assert "EnsureUrpPipeline();" in urp_builder
assert "UniversalRenderPipelineAsset.Create(rendererData)" in urp_builder
assert "GraphicsSettings.defaultRenderPipeline = pipeline;" in urp_builder
assert "QualitySettings.renderPipeline = pipeline;" in urp_builder
assert "Setup URP Rendering" in urp_builder
assert "requires the configured URP asset" in urp_builder


# Cattle PBR materials must be converted to URP/Lit and retain hero maps.
urp_builder = (ROOT / "UnityProject" / "Assets" / "Editor" / "CattleVerticalSlicePrefabBuilder.cs").read_text(encoding="utf-8")
assert "ConvertMaterialsToUrp(root);" in urp_builder
assert 'Shader.Find(UrpLitShaderName)' in urp_builder
assert 'FindTextureProperty(source, "_BaseMap", "_MainTex")' in urp_builder
assert 'target.SetTexture("_BumpMap", null)' in urp_builder
assert 'target.EnableKeyword("_NORMALMAP")' in urp_builder
assert "Cattle material is not using URP/Lit" in urp_builder
assert "lost its base-colour texture" in urp_builder
assert "lost its normal map" in urp_builder

assert "ModelImporterMaterialImportMode.ImportStandard" in urp_builder


# Cattle URP look-development scene builder.
lookdev_builder = (ROOT / "UnityProject" / "Assets" / "Editor" / "CattleUrpLookDevSceneBuilder.cs").read_text(encoding="utf-8")
assert "CattleVerticalSlicePrefabBuilder.SetupUrpRendering();" in lookdev_builder
assert "CattleURPLookDev.unity" in lookdev_builder
assert "Universal Render Pipeline/Lit" in lookdev_builder
assert "ReflectionProbeMode.Realtime" in lookdev_builder
assert "LightShadows.Soft" in lookdev_builder
assert "BuildForBatchMode()" in lookdev_builder
assert "LIVESTOCK_DYNASTY_CATTLE_LOOKDEV_VALIDATION:PASS" in lookdev_builder


# Lookdev scene generation must not close or replace the developer's open scenes.
assert "NewSceneMode.Additive" in lookdev_builder
assert "EditorSceneManager.SetActiveScene(scene);" in lookdev_builder


# Unified Unity Editor batch validation entry point.
batch_validator = (ROOT / "UnityProject" / "Assets" / "Editor" / "CattleVerticalSliceBatchValidator.cs").read_text(encoding="utf-8")
assert "CattleVerticalSlicePrefabBuilder.Build();" in batch_validator
assert "CattleUrpLookDevSceneBuilder.Build();" in batch_validator
assert "BuildAndValidateForBatchMode()" in batch_validator
assert "LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS" in batch_validator
assert "exactly three LOD levels" in batch_validator
assert "has no base-colour texture" in batch_validator
assert "lookdev scene is not the active saved scene" in batch_validator


# Scene animal registration must participate in farm mutation/exclusive leases.
database_bootstrap = (ROOT / "UnityProject" / "Assets" / "Scripts" / "Prototype" / "UnityFarmDatabaseBootstrap.cs").read_text(encoding="utf-8")
prototype_bootstrap = (ROOT / "UnityProject" / "Assets" / "Scripts" / "Prototype" / "LivestockDynastyPrototypeBootstrap.cs").read_text(encoding="utf-8")
assert "using var initializationLease = await Database.Operations.EnterMutationAsync();" in database_bootstrap
assert "using var mutationLease = await Database.Operations.EnterMutationAsync();" in database_bootstrap
assert "RegisterSceneAnimalsUnderExclusiveLeaseAsync(IDisposable exclusiveLease)" in database_bootstrap
assert "IsActiveExclusiveLease(exclusiveLease)" in database_bootstrap
assert "RegisterSceneAnimalsUnderExclusiveLeaseAsync(exclusiveLease)" in prototype_bootstrap


# Strict cattle LOD validation must only accept the hero Animator skeleton.
cattle_batch_validator = (UNITY / "Assets" / "Editor" / "CattleVerticalSliceBatchValidator.cs").read_text(encoding="utf-8")
assert "animators[0].transform.GetComponentsInChildren<Transform>(true)" in cattle_batch_validator
assert "animators[0].transform.root.GetComponentsInChildren<Transform>(true)" not in cattle_batch_validator
assert "authoritative hero skeleton" in cattle_batch_validator
assert "bindposes.Length != skinned.bones.Length" in cattle_batch_validator
assert "LOD transition thresholds must descend" in cattle_batch_validator
assert 'new[] { "Idle", "Graze", "Walk", "Trot" }' in cattle_batch_validator


# Validate real cattle clip assignments and LOD fade behavior, not just state labels.
assert "LODFadeMode.CrossFade" in cattle_batch_validator
assert "animateCrossFading" in cattle_batch_validator
assert "animators[0].applyRootMotion" in cattle_batch_validator
assert "AnimationUtility.GetAnimationClipSettings(clip)" in cattle_batch_validator
assert "clip.length <= 0f" in cattle_batch_validator
assert "clipSettings.loopTime" in cattle_batch_validator


# Lower cattle LODs must have persistent meshes with bind poses recalculated for hero bones.
cattle_prefab_builder = (UNITY / "Assets" / "Editor" / "CattleVerticalSlicePrefabBuilder.cs").read_text(encoding="utf-8")
assert "ReboundMeshFolder" in cattle_prefab_builder
assert "bindposes[index] = rebound[index].worldToLocalMatrix * rendererToWorld" in cattle_prefab_builder
assert "AssetDatabase.CreateAsset(reboundMesh, meshPath)" in cattle_prefab_builder
assert "CleanupOldReboundMeshBuilds(meshBuildFolder)" in cattle_prefab_builder
assert "meshAssetPath.StartsWith(\"Assets/Art/Cattle/ReboundMeshes/\"" in cattle_batch_validator
assert "MatrixApproximately(bindposes[boneIndex], expectedBindpose, 0.001f)" in cattle_batch_validator


# Recorded feeding is a short presentation cue, not a permanent animal activity state.
animal_actor_source = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs").read_text(encoding="utf-8")
selection_source = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
assert "PlayPresentationCue(AnimalPresentationActivity activity, float durationSeconds)" in animal_actor_source
assert "ResetPresentationCueAfter" in animal_actor_source
assert "yield return new WaitForSeconds(durationSeconds)" in animal_actor_source
assert "ApplyPresentationActivity(AnimalPresentationActivity.Idle)" in animal_actor_source
assert "actor.PlayPresentationCue(AnimalPresentationActivity.Graze, 3f)" in selection_source
assert "actor.SetPresentationActivity(AnimalPresentationActivity.Graze)" not in selection_source


# Cattle lookdev scene acceptance checks must inspect render components, not object names only.
assert 'lookDevCamera.fieldOfView < 35f' in cattle_batch_validator
assert 'lookDevCamera.allowHDR' in cattle_batch_validator
assert 'keyLight.shadows != LightShadows.Soft' in cattle_batch_validator
assert 'fill.type != LightType.Point' in cattle_batch_validator
assert 'reflectionProbe.mode != ReflectionProbeMode.Realtime' in cattle_batch_validator
assert 'groundRenderer.sharedMaterial.shader.name != UrpLitShaderName' in cattle_batch_validator


# Animator state names and clips are insufficient unless simulation Activity values can reach them.
assert 'parameter.name == "Activity"' in cattle_batch_validator
assert "AnimatorControllerParameterType.Int" in cattle_batch_validator
assert "anyStateTransitions" in cattle_batch_validator
assert "AnimatorConditionMode.Equals" in cattle_batch_validator
assert 'condition.parameter == "Activity"' in cattle_batch_validator
assert "transition.duration <= 0.5f" in cattle_batch_validator
assert "transition.hasExitTime" in cattle_batch_validator


# Validate cattle interaction collision geometry and LOD reference bounds.
assert "GetComponent<CapsuleCollider>()" in cattle_batch_validator
assert "collider.enabled" in cattle_batch_validator
assert "collider.direction != 1" in cattle_batch_validator
assert "collider.height < collider.radius * 2f" in cattle_batch_validator
assert "IsFinite(lodGroup.size)" in cattle_batch_validator
assert "lodGroup.localReferencePoint" in cattle_batch_validator
assert "RenderSettings.ambientMode != AmbientMode.Trilight" in cattle_batch_validator


# The generated interaction capsule must cover the visible production cattle bounds.
assert 'Mathf.Max(bounds.size.x, bounds.size.z) * 0.5f' in cattle_prefab_builder
assert 'var visualBounds = lods.SelectMany(lod => lod.renderers)' in cattle_batch_validator
assert 'var colliderBounds = collider.bounds' in cattle_batch_validator
assert 'colliderBounds.min.x > visualBounds.min.x' in cattle_batch_validator
assert 'colliderBounds.max.z < visualBounds.max.z' in cattle_batch_validator
assert 'colliderCoverageTolerance = 0.02f' in cattle_batch_validator


# Runtime selection marker materials are owned by their animal actor and must be released.
assert "private static Material _sharedSelectionMarkerMaterial;" in animal_actor
assert "GetSharedSelectionMarkerMaterial()" in animal_actor
assert "renderer.sharedMaterial = GetSharedSelectionMarkerMaterial();" in animal_actor
assert "LD_Runtime_SharedSelectionMarker_Material" in animal_actor
assert "_selectionMarkerMaterial" not in animal_actor
assert "private void OnApplicationQuit()" in animal_actor


# Prototype blockout renderers share one material and use per-renderer color property blocks.
assert "renderer.sharedMaterial = SharedAnimalMaterial();" in animal_factory
assert "renderer.SetPropertyBlock(properties);" in animal_factory
assert "private static MaterialPropertyBlock _sharedAnimalPropertyBlock;" in animal_factory
assert "SharedAnimalPropertyBlock()" in animal_factory
assert "properties.Clear();" in animal_factory
assert "var properties = new MaterialPropertyBlock();" not in animal_factory
assert 'properties.SetColor("_BaseColor", color);' in animal_factory
assert 'properties.SetColor("_Color", color);' in animal_factory
assert "private static Material _sharedAnimalMaterial;" in animal_factory
assert "new Material(shader)" in animal_factory
assert "new Material(shader);" not in animal_factory


# Disabling inspection must clear selected actor feedback and stale controller state.
assert "private void OnDisable()" in selection_controller
assert "ClearSelection();" in selection_controller


# Persistent actor lookups use an identity registry instead of scanning all scene actors per event.
assert "ActorsByPersistentId" in animal_actor
assert "TryFindByPersistentId" in animal_actor
assert "StringComparer.OrdinalIgnoreCase" in animal_actor
assert "RegisterPersistentIdentity();" in animal_actor
assert "UnregisterPersistentIdentity();" in animal_actor
assert "TryFindByPersistentId(horseId" in selection_controller
assert "TryFindByPersistentId(animalId" in selection_controller
assert "FindObjectsByType<PrototypeAnimalActor>" not in selection_controller

# Right-side UI hit testing reuses cached workbench references instead of searching the scene on every click.
assert "private bool IsPointerOverPrototypeGui()" in selection_controller
assert "private static T GetOrFindWorkbench<T>(ref T cached)" in selection_controller
assert "FindFirstObjectByType<T>()" in selection_controller
assert "GetOrFindWorkbench(ref _feedWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _trainingWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _poultryWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _hatcheryWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _performanceWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _registrationWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _mammalianBreedingWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _geneticsWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _mammalianBirthWorkbench)" in selection_controller
assert "GetOrFindWorkbench(ref _astraCareWorkbench)" in selection_controller


# Selecting an animal synchronizes the feed target; clearing an ID cannot retain a stale target.
assert "_animalId = string.IsNullOrWhiteSpace(animalId) ? string.Empty : animalId.Trim();" in feed_workbench
assert "GetOrFindWorkbench(ref _feedWorkbench)?.SetAnimalId(actor.PersistentAnimalId);" in selection_controller

assert "GetOrFindWorkbench(ref _feedWorkbench)?.SetAnimalId(null);" in selection_controller


# Piglet care claims the mutation guard before awaiting the database lease.
piglet_care = (UNITY / "Assets" / "Scripts" / "Prototype" / "PigletNeonatalCareWorkbench.cs").read_text(encoding="utf-8")
record_observation = piglet_care.split("private async void RecordObservation()", 1)[1]
assert record_observation.index("if (_busy || !_ready || _piglets.Length == 0 || _database == null) return;") < record_observation.index("await _database.Operations.EnterMutationAsync()")
assert record_observation.index("_busy = true;") < record_observation.index("await _database.Operations.EnterMutationAsync()")
assert "_history = _history.Concat(new[] { observation }).ToArray();" in record_observation
assert "await RefreshAsync();" not in record_observation

# The seven-species visual coverage audit is a Unity Editor source tool. This
# static check protects its species scope and report disclaimer in CI; only a
# licensed Unity Editor run can validate compilation and execute the menu item.
visual_audit = UNITY / "Assets" / "Editor" / "SevenSpeciesVisualCoverageAudit.cs"
assert visual_audit.is_file(), f"Missing seven-species visual audit: {visual_audit}"
visual_audit_source = visual_audit.read_text(encoding="utf-8")
for species in ("cattle", "chicken", "goat", "sheep", "pig", "duck", "horse"):
    assert '"' + species + '"' in visual_audit_source, f"Visual audit missing species: {species}"
assert "LODGroup" in visual_audit_source
assert "SkinnedMeshRenderer" in visual_audit_source
assert "RuntimeAnimatorController" in visual_audit_source
assert "manual anatomy" in visual_audit_source
assert "does not claim species completion" in visual_audit_source
