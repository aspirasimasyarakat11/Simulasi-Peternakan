using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqlitePersistenceTests
    {
        [Fact]
        public async Task PersistsAnimalLineageEventsAndWorldClockAcrossConnections()
        {
            var path = Path.GetTempFileName();
            var backupPath = Path.GetTempFileName();
            var restorePath = Path.GetTempFileName();
            var saveDirectory = Path.Combine(Path.GetTempPath(), "LivestockDynasty-" + Guid.NewGuid().ToString("N"));
            try
            {
                var database = new SqliteDatabase($"Data Source={path}");
                var schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql"));
                var migrationRunner = new SqliteMigrationRunner(database);
                var migration = new SqliteMigration("0001_core_schema", schema);
                var feedSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0002_farm_feed_stock.sql"));
                var feedMigration = new SqliteMigration("0002_farm_feed_stock", feedSchema);
                var financeSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0003_farm_finance_ledger.sql"));
                var financeMigration = new SqliteMigration("0003_farm_finance_ledger", financeSchema);
                var productionSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0004_animal_production_records.sql"));
                var productionMigration = new SqliteMigration("0004_animal_production_records", productionSchema);
                var healthSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0005_animal_health_history.sql"));
                var healthMigration = new SqliteMigration("0005_animal_health_history", healthSchema);
                var geneticsSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0006_animal_genetics.sql"));
                var geneticsMigration = new SqliteMigration("0006_animal_genetics", geneticsSchema);
                var horseSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0007_horse_career_results.sql"));
                var horseMigration = new SqliteMigration("0007_horse_career_results", horseSchema);
                var buildingSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0008_building_blueprints.sql"));
                var buildingMigration = new SqliteMigration("0008_building_blueprints", buildingSchema);
                var ownershipSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0009_animal_ownership.sql"));
                var ownershipMigration = new SqliteMigration("0009_animal_ownership", ownershipSchema);
                var lotSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0010_production_lot_inventory.sql"));
                var lotMigration = new SqliteMigration("0010_production_lot_inventory", lotSchema);
                var buildingInstanceSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0011_farm_building_instances.sql"));
                var buildingInstanceMigration = new SqliteMigration("0011_farm_building_instances", buildingInstanceSchema);
                var staffSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0012_farm_staff_payroll.sql"));
                var staffMigration = new SqliteMigration("0012_farm_staff_payroll", staffSchema);
                var assignmentSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0013_staff_assignments.sql"));
                var assignmentMigration = new SqliteMigration("0013_staff_assignments", assignmentSchema);
                var feedingHistorySchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0014_animal_feed_consumption_history.sql"));
                var feedingHistoryMigration = new SqliteMigration("0014_animal_feed_consumption_history", feedingHistorySchema);
                var disappearanceHistorySchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0015_animal_feed_disappearance_history.sql"));
                var disappearanceHistoryMigration = new SqliteMigration("0015_animal_feed_disappearance_history", disappearanceHistorySchema);
                var treatmentHistorySchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0016_animal_treatment_cost_history.sql"));
                var treatmentHistoryMigration = new SqliteMigration("0016_animal_treatment_cost_history", treatmentHistorySchema);
                var birthTimeSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0017_animal_birth_time_confidence.sql"));
                var birthTimeMigration = new SqliteMigration("0017_animal_birth_time_confidence", birthTimeSchema);
                var feedIngredientSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0018_farm_feed_ingredient_profiles.sql"));
                var feedIngredientMigration = new SqliteMigration("0018_farm_feed_ingredient_profiles", feedIngredientSchema);
                var prototypeBuildingsSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0019_prototype_scene_buildings.sql"));
                var prototypeBuildingsMigration = new SqliteMigration("0019_prototype_scene_buildings", prototypeBuildingsSchema);
                var staffTaskWorkSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0020_staff_task_work.sql"));
                var staffTaskWorkMigration = new SqliteMigration("0020_staff_task_work", staffTaskWorkSchema);
                var horseTrainingSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0021_horse_training_sessions.sql"));
                var horseTrainingMigration = new SqliteMigration("0021_horse_training_sessions", horseTrainingSchema);
                var horseTrainingStaffWorkSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0022_horse_training_staff_work.sql"));
                var horseTrainingStaffWorkMigration = new SqliteMigration("0022_horse_training_staff_work", horseTrainingStaffWorkSchema);
                var horseTrainingSkillAuditSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0023_horse_training_staff_skill_audit.sql"));
                var horseTrainingSkillAuditMigration = new SqliteMigration("0023_horse_training_staff_skill_audit", horseTrainingSkillAuditSchema);
                var horseTrainingCapacitySchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0024_horse_training_staff_capacity.sql"));
                var horseTrainingCapacityMigration = new SqliteMigration("0024_horse_training_staff_capacity", horseTrainingCapacitySchema);
                var horseRecoverySchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0025_horse_training_recovery_observations.sql"));
                var horseRecoveryMigration = new SqliteMigration("0025_horse_training_recovery_observations", horseRecoverySchema);
                var avianEggSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0026_avian_egg_clutch_lifecycle.sql"));
                var avianEggMigration = new SqliteMigration("0026_avian_egg_clutch_lifecycle", avianEggSchema);
                var avianLayingSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0027_avian_laying_schedule_history.sql"));
                var avianLayingMigration = new SqliteMigration("0027_avian_laying_schedule_history", avianLayingSchema);
                var avianMatingSchema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0028_avian_mating_history.sql"));
                var avianMatingMigration = new SqliteMigration("0028_avian_mating_history", avianMatingSchema);
                var migrations = new[] { migration, feedMigration, financeMigration, productionMigration, healthMigration, geneticsMigration, horseMigration, buildingMigration, ownershipMigration, lotMigration, buildingInstanceMigration, staffMigration, assignmentMigration, feedingHistoryMigration, disappearanceHistoryMigration, treatmentHistoryMigration, birthTimeMigration, feedIngredientMigration, prototypeBuildingsMigration, staffTaskWorkMigration, horseTrainingMigration, horseTrainingStaffWorkMigration, horseTrainingSkillAuditMigration, horseTrainingCapacityMigration, horseRecoveryMigration, avianEggMigration, avianLayingMigration, avianMatingMigration };
                Assert.Equal(28, (await migrationRunner.ApplyAsync(migrations)).Count);
                Assert.Empty(await migrationRunner.ApplyAsync(migrations));
                await Assert.ThrowsAsync<InvalidOperationException>(() => migrationRunner.ApplyAsync(
                    new[] { new SqliteMigration("0001_core_schema", schema + "\n-- changed after application") }));

                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var seed = connection.CreateCommand();
                    seed.CommandText = @"INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-test', 'Test Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO farms (farm_id, farm_name, created_at_utc)
                        VALUES ('farm-other', 'Other Farm', '2026-12-23T00:00:00Z');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('bali-test', 'cattle', 'Bali Test');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('thoroughbred-test', 'horse', 'Thoroughbred Test');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('quarter-horse-test', 'horse', 'Quarter Horse Test');
                        INSERT INTO breeds (breed_id, species_code, display_name)
                        VALUES ('layer-test', 'chicken', 'Layer Test');";
                    await seed.ExecuteNonQueryAsync();
                }

                var animals = new SqliteAnimalRepository(database);
                var damId = AnimalId.NewId();
                var dam = new AnimalIdentity(damId, "cattle", "bali-test", "farm-test",
                    AnimalSex.Female, new SimulationTime(100));
                await animals.AddAsync(dam);
                var calf = new AnimalIdentity(AnimalId.NewId(), "cattle", "bali-test", "farm-test",
                    AnimalSex.Male, new SimulationTime(1000), damId: damId);
                await animals.AddAsync(calf);

                Assert.True(await animals.ExistsAsync(calf.Id));
                var loaded = await animals.GetAsync(calf.Id);
                Assert.NotNull(loaded);
                Assert.Equal(damId, loaded.DamId.Value);
                Assert.Equal(2, (await animals.GetByFarmAsync("farm-test")).Count);
                var hen = new AnimalIdentity(AnimalId.NewId(), "chicken", "layer-test",
                    "farm-test", AnimalSex.Female, new SimulationTime(1000));
                var rooster = new AnimalIdentity(AnimalId.NewId(), "chicken", "layer-test",
                    "farm-test", AnimalSex.Male, new SimulationTime(1000));
                var chick = new AnimalIdentity(AnimalId.NewId(), "chicken", "layer-test",
                    "farm-test", AnimalSex.Female, new SimulationTime(1507),
                    damId: hen.Id, sireId: rooster.Id);
                await animals.AddAsync(hen);
                await animals.AddAsync(rooster);
                await animals.AddAsync(chick);
                Assert.Equal(AnimalLifecycleStatus.Alive, await animals.GetLifecycleStatusAsync(hen.Id));
                var matingStore = new SqliteAvianMatingStore(database);
                var mating = new AvianMatingRecord(hen, AnimalLifecycleStatus.Alive,
                    rooster, AnimalLifecycleStatus.Alive, new SimulationTime(4990));
                await matingStore.AppendAsync("farm-test", mating);
                var damMatingHistory = await matingStore.ReadByDamAsync("farm-test", hen.Id);
                Assert.Single(damMatingHistory);
                Assert.Equal(mating.MatingId, damMatingHistory[0].MatingId);
                Assert.Equal(rooster.Id, damMatingHistory[0].SireId);
                Assert.Single(await matingStore.ReadBySireAsync("farm-test", rooster.Id));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    matingStore.AppendAsync("farm-other", mating));
                await using (var matingConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await matingConnection.OpenAsync();
                    await using var updateMating = matingConnection.CreateCommand();
                    updateMating.CommandText = "UPDATE avian_mating_records SET mated_hour=4991 WHERE mating_id=$id";
                    updateMating.Parameters.AddWithValue("$id", mating.MatingId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => updateMating.ExecuteNonQueryAsync());
                    await using var deleteMating = matingConnection.CreateCommand();
                    deleteMating.CommandText = "DELETE FROM avian_mating_records WHERE mating_id=$id";
                    deleteMating.Parameters.AddWithValue("$id", mating.MatingId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteMating.ExecuteNonQueryAsync());
                }

                var eventStore = new SqliteEventStore(database);
                var first = new DomainEventEnvelope(Guid.NewGuid(), "AnimalRegistered", 1, "Animal",
                    calf.Id.ToString(), 1, new SimulationTime(1000), DateTimeOffset.UtcNow, "{}");
                await eventStore.AppendAsync(first, 0);
                Assert.Equal(1, await eventStore.GetLatestSequenceAsync("Animal", calf.Id.ToString()));
                Assert.Single(await eventStore.ReadAggregateAsync("Animal", calf.Id.ToString()));
                var conflict = new DomainEventEnvelope(Guid.NewGuid(), "InvalidSequence", 1, "Animal",
                    calf.Id.ToString(), 2, new SimulationTime(1001), DateTimeOffset.UtcNow, "{}");
                await Assert.ThrowsAsync<InvalidOperationException>(() => eventStore.AppendAsync(conflict, 0));

                var clockStore = new SqliteWorldClockStore(database);
                var snapshot = new WorldClockSnapshot(new SimulationTime(9876), 17.25, 8.0, DateTimeOffset.UtcNow);
                await clockStore.SaveAsync(snapshot);
                var restored = await clockStore.LoadAsync();
                Assert.NotNull(restored);
                Assert.Equal(snapshot.CurrentTime, restored.CurrentTime);
                Assert.Equal(snapshot.AccumulatorSeconds, restored.AccumulatorSeconds);
                Assert.Equal(snapshot.SpeedMultiplier, restored.SpeedMultiplier);

                var feed = new SqliteFeedInventoryStore(database);
                await feed.ReceiveAsync("farm-test", "alfalfa-hay", 125.5);
                await feed.ReceiveAsync("farm-test", "alfalfa-hay", 24.5);
                await feed.ReceiveAsync("farm-test", "corn", 50);
                Assert.Equal(150, await feed.GetAvailableAsync("farm-test", "alfalfa-hay"), 6);
                await feed.ConsumeAsync("farm-test", "alfalfa-hay", 37.25);
                Assert.Equal(112.75, await feed.GetAvailableAsync("farm-test", "alfalfa-hay"), 6);
                Assert.Equal(2, (await feed.GetAllAsync("farm-test")).Count);
                Assert.Equal(0, await feed.GetAvailableAsync("another-farm", "alfalfa-hay"));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    feed.ConsumeAsync("farm-test", "alfalfa-hay", 113));
                Assert.Equal(112.75, await feed.GetAvailableAsync("farm-test", "alfalfa-hay"), 6);
                await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
                    feed.ReceiveAsync("farm-test", "corn", double.NaN));

                var hay = new FeedIngredient("alfalfa-hay", 0.9, 8, 100, 300, 5, 2, 1m);
                var corn = new FeedIngredient("corn", 0.88, 13, 90, 20, 1, 3, 2m);
                await Assert.ThrowsAsync<InvalidOperationException>(() => feed.ConsumeRationAsync(
                    "farm-test", new[]
                    {
                        new RationLine(hay, 5),
                        new RationLine(corn, 60)
                    }));
                Assert.Equal(112.75, await feed.GetAvailableAsync("farm-test", "alfalfa-hay"), 6);
                Assert.Equal(50, await feed.GetAvailableAsync("farm-test", "corn"), 6);

                await feed.ConsumeRationAsync("farm-test", new[]
                {
                    new RationLine(hay, 2),
                    new RationLine(hay, 3),
                    new RationLine(corn, 10)
                });
                Assert.Equal(107.75, await feed.GetAvailableAsync("farm-test", "alfalfa-hay"), 6);
                Assert.Equal(40, await feed.GetAvailableAsync("farm-test", "corn"), 6);

                var offeredInventory = new FeedInventory();
                offeredInventory.Receive("alfalfa-hay", 3);
                var feedingFinance = new FarmFinanceLedger("IDR", 10000m, new SimulationTime(0));
                var feedingRecord = new IndividualFeedConsumptionService().RecordFeeding(
                    damId.ToString(), new SimulationTime(1190),
                    new[] { new RationLine(hay, 1.5) }, offeredInventory, feedingFinance, "feed-dam-1190");
                var feedingStore = new SqliteAnimalFeedConsumptionStore(database);
                await feedingStore.SaveAsync("farm-test", "IDR", "feed-dam-1190",
                    feedingRecord, DateTimeOffset.UtcNow);
                var feedingHistory = await feedingStore.ReadByAnimalAsync(damId.ToString());
                Assert.Single(feedingHistory);
                Assert.Equal(1.5, feedingHistory[0].TotalQuantityKgAsFed, 6);
                Assert.Equal(1.5m, feedingHistory[0].TotalCost);
                Assert.Equal("IDR", feedingHistory[0].CurrencyCode);
                var savedRationLines = await feedingStore.ReadRationLinesAsync(feedingHistory[0].EventId);
                Assert.Single(savedRationLines);
                Assert.Equal("alfalfa-hay", savedRationLines[0].IngredientId);
                Assert.Equal(1.5, savedRationLines[0].QuantityKgAsFed, 6);
                Assert.Equal(0.9, savedRationLines[0].DryMatterFraction, 6);
                Assert.Equal(100, savedRationLines[0].CrudeProteinGramsPerKgDm, 6);
                Assert.Equal(8, savedRationLines[0].MetabolizableEnergyMjPerKgDm, 6);
                Assert.Equal(1m, savedRationLines[0].CostPerKgAsFed);
                Assert.Empty(await feedingStore.ReadRationLinesAsync("unknown-feeding-event"));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    feedingStore.SaveAsync("farm-test", "IDR", "feed-dam-1190",
                        feedingRecord, DateTimeOffset.UtcNow));
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var immutableFeed = connection.CreateCommand();
                    immutableFeed.CommandText = @"UPDATE animal_feed_consumption_events
                        SET total_quantity_kg_as_fed = 99 WHERE reference_code = 'feed-dam-1190'";
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                        immutableFeed.ExecuteNonQueryAsync());
                }

                var disappearanceRecord = new FeedDisappearanceAssessmentEngine().Assess(
                    damId.ToString(), new SimulationTime(1195),
                    new[] { new RationLine(hay, 1.5) },
                    new[] { new FeedDisappearanceMeasurement(0, 0.25, 0.05, true) });
                var disappearanceStore = new SqliteAnimalFeedDisappearanceStore(database);
                await disappearanceStore.SaveAsync("farm-test", "disappearance-dam-1195",
                    disappearanceRecord, DateTimeOffset.UtcNow);
                var disappearanceHistory = await disappearanceStore.ReadByAnimalAsync(damId.ToString());
                Assert.Single(disappearanceHistory);
                Assert.Equal(1.5, disappearanceHistory[0].TotalOfferedKgAsFed, 6);
                Assert.Equal(0.25, disappearanceHistory[0].TotalRefusedKgAsFed, 6);
                Assert.Equal(0.05, disappearanceHistory[0].TotalSpilledKgAsFed, 6);
                Assert.Equal(1.2, disappearanceHistory[0].TotalApparentDisappearanceKgAsFed, 6);
                Assert.True(disappearanceHistory[0].AllLossesMeasured);
                var savedDisappearanceLines = await disappearanceStore.ReadLinesAsync(disappearanceHistory[0].EventId);
                Assert.Single(savedDisappearanceLines);
                Assert.Equal("alfalfa-hay", savedDisappearanceLines[0].IngredientId);
                Assert.Equal(1.2, savedDisappearanceLines[0].ApparentDisappearanceKgAsFed, 6);
                Assert.True(savedDisappearanceLines[0].AllLossesMeasured);
                Assert.Empty(await disappearanceStore.ReadLinesAsync("unknown-disappearance-event"));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    disappearanceStore.SaveAsync("farm-test", "disappearance-dam-1195",
                        disappearanceRecord, DateTimeOffset.UtcNow));
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var immutableDisappearance = connection.CreateCommand();
                    immutableDisappearance.CommandText = @"UPDATE animal_feed_disappearance_events
                        SET total_apparent_disappearance_kg_as_fed = 99
                        WHERE reference_code = 'disappearance-dam-1195'";
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                        immutableDisappearance.ExecuteNonQueryAsync());
                }

                var reportPrevious = new AnimalConditionSnapshot(damId, new SimulationTime(1180),
                    400, 3.0, 95, 95, 5);
                var reportCurrent = new AnimalConditionSnapshot(damId, new SimulationTime(1200),
                    410, 3.1, 96, 96, 4);
                var feedingGrowthReport = new AnimalFeedingGrowthReportEngine().Build(
                    dam, reportPrevious, reportCurrent, feedingHistory, disappearanceHistory);
                Assert.Equal(damId.ToString(), feedingGrowthReport.AnimalId);
                Assert.Equal(1180, feedingGrowthReport.WindowStartHour);
                Assert.Equal(1200, feedingGrowthReport.WindowEndHour);
                Assert.Equal(10, feedingGrowthReport.GrowthTrend.WeightChangeKg, 6);
                Assert.Equal(1, feedingGrowthReport.FeedingEventCount);
                Assert.Equal(1.5, feedingGrowthReport.TotalOfferedKgAsFed, 6);
                Assert.Equal(1.5m, feedingGrowthReport.TotalOfferedFeedCost);
                Assert.Equal("IDR", feedingGrowthReport.CurrencyCode);
                Assert.Equal(1, feedingGrowthReport.DisappearanceEventCount);
                Assert.Equal(1.2, feedingGrowthReport.TotalApparentDisappearanceKgAsFed, 6);
                Assert.Equal(1, feedingGrowthReport.FullyMeasuredDisappearanceEventCount);
                Assert.Equal(0.15m, feedingGrowthReport.OfferedFeedCostPerObservedKgGain.Value, 6);

                var productionStore = new SqliteAnimalProductionStore(database);
                var milkRecord = new AnimalProductionRecord(damId, new SimulationTime(1200),
                    ProductionOutputType.Milk, 12.5, "L", 86.5, "milk-2026-001",
                    "mid-lactation", "Morning milking");
                await productionStore.AppendAsync("farm-test", milkRecord);
                var animalProduction = await productionStore.ReadByAnimalAsync(damId);
                Assert.Single(animalProduction);
                Assert.Equal(milkRecord.RecordId, animalProduction[0].RecordId);
                Assert.Equal(12.5, animalProduction[0].Quantity, 6);
                Assert.Equal("milk-2026-001", animalProduction[0].LotId);
                Assert.Equal("mid-lactation", animalProduction[0].ProductionStageCode);
                Assert.Equal("l", animalProduction[0].UnitCode);
                var eveningMilk = new AnimalProductionRecord(damId, new SimulationTime(1210),
                    ProductionOutputType.Milk, 10, "L", 90, "milk-2026-002", "mid-lactation");
                await productionStore.AppendAsync("farm-test", eveningMilk);
                Assert.Equal(2, (await productionStore.ReadByAnimalAsync(damId)).Count);
                Assert.Equal(2, (await productionStore.ReadByFarmAsync("farm-test")).Count);
                var farmProduction = await productionStore.GetFarmSummaryAsync("farm-test");
                Assert.Single(farmProduction);
                Assert.Equal(22.5, farmProduction[0].TotalQuantity, 6);
                Assert.Equal(2, farmProduction[0].RecordCount);
                Assert.Equal(2, farmProduction[0].DistinctLotCount);
                Assert.Equal(1200, farmProduction[0].FirstRecordedHour);
                Assert.Equal(1210, farmProduction[0].LastRecordedHour);
                Assert.Equal((12.5 * 86.5 + 10 * 90) / 22.5,
                    farmProduction[0].QuantityWeightedQuality, 6);
                var productionInventoryStore = new SqliteProductionInventoryStore(database);
                var milkLotInventory = await productionInventoryStore.GetLotAsync("farm-test", "milk-2026-001");
                Assert.NotNull(milkLotInventory);
                Assert.Equal(12.5, milkLotInventory.QuantityProduced, 6);
                Assert.Equal(12.5, milkLotInventory.QuantityAvailable, 6);
                Assert.Equal(86.5, milkLotInventory.AverageQuality, 6);
                Assert.Equal(2, (await productionInventoryStore.GetLotsByFarmAsync("farm-test")).Count);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    productionStore.AppendAsync("farm-other", new AnimalProductionRecord(damId,
                        new SimulationTime(1201), ProductionOutputType.Milk, 11, "L", 85,
                        "milk-2026-002")));

                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var immutable = connection.CreateCommand();
                    immutable.CommandText = @"UPDATE animal_production_records
                        SET quantity = 99 WHERE record_id = $id";
                    immutable.Parameters.AddWithValue("$id", milkRecord.RecordId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => immutable.ExecuteNonQueryAsync());
                }

                var healthStore = new SqliteAnimalHealthStore(database);
                var condition = new AnimalConditionSnapshot(damId, new SimulationTime(1300),
                    412.5, 3.25, 92, 88, 12);
                await healthStore.AppendConditionAsync("farm-test", condition);
                var conditionHistory = await healthStore.ReadConditionsByAnimalAsync(damId);
                Assert.Single(conditionHistory);
                Assert.Equal(412.5, conditionHistory[0].LiveWeightKg, 6);
                Assert.Equal(3.25, conditionHistory[0].BodyConditionScore, 6);
                Assert.Equal(92, conditionHistory[0].HealthScore, 6);
                Assert.Equal(88, conditionHistory[0].HydrationScore, 6);
                Assert.Equal(12, conditionHistory[0].StressScore, 6);
                await healthStore.AppendConditionAsync("farm-test",
                    new AnimalConditionSnapshot(damId, new SimulationTime(1324), 414.0, 3.3, 93, 89, 10));
                conditionHistory = await healthStore.ReadConditionsByAnimalAsync(damId);
                Assert.Equal(2, conditionHistory.Count);
                var growthTrends = await healthStore.ReadGrowthTrendsByAnimalAsync(dam);
                Assert.Single(growthTrends);
                Assert.Equal(1.5, growthTrends[0].AverageDailyGainKg, 6);
                Assert.Equal(1.5 / 412.5 * 100, growthTrends[0].WeightChangePercent, 6);
                var reportInventory = new FeedInventory();
                reportInventory.Receive("alfalfa-hay", 2);
                var reportFinance = new FarmFinanceLedger("IDR", 100m, new SimulationTime(0));
                var reportFeedEvent = new IndividualFeedConsumptionService().RecordFeeding(
                    damId.ToString(), new SimulationTime(1310),
                    new[] { new RationLine(hay, 1) }, reportInventory, reportFinance,
                    "feed-dam-report-1310");
                await feedingStore.SaveAsync("farm-test", "IDR", "feed-dam-report-1310",
                    reportFeedEvent, DateTimeOffset.UtcNow);
                var reportLossEvent = new FeedDisappearanceAssessmentEngine().Assess(reportFeedEvent,
                    new[] { new FeedDisappearanceMeasurement(0, 0.1, 0.1, true) });
                await disappearanceStore.SaveAsync("farm-test", "disappearance-dam-report-1312",
                    reportLossEvent, DateTimeOffset.UtcNow);
                var persistedReportService = new SqliteAnimalFeedingGrowthReportService(
                    healthStore, feedingStore, disappearanceStore);
                var persistedReport = await persistedReportService.BuildLatestAsync(dam, "farm-test");
                Assert.Equal(1300, persistedReport.WindowStartHour);
                Assert.Equal(1324, persistedReport.WindowEndHour);
                Assert.Equal(1, persistedReport.FeedingEventCount);
                Assert.Equal(1, persistedReport.TotalOfferedKgAsFed, 6);
                Assert.Equal(1m, persistedReport.TotalOfferedFeedCost);
                Assert.Equal(1, persistedReport.DisappearanceEventCount);
                Assert.Equal(0.8, persistedReport.TotalApparentDisappearanceKgAsFed, 6);
                Assert.Equal(1, persistedReport.FullyMeasuredDisappearanceEventCount);
                Assert.Equal(1m / 1.5m, persistedReport.OfferedFeedCostPerObservedKgGain.Value, 6);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    healthStore.AppendConditionAsync("farm-test",
                        new AnimalConditionSnapshot(damId, new SimulationTime(1300), 413, 3.3, 93, 89, 10)));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    healthStore.AppendConditionAsync("farm-other",
                        new AnimalConditionSnapshot(damId, new SimulationTime(1310), 413, 3.3, 93, 89, 10)));

                var healthObservation = new HealthObservation(damId, new SimulationTime(1301),
                    "reduced-appetite", 2, "Feed intake below normal", "Farm manager");
                await healthStore.AppendObservationAsync("farm-test", healthObservation);
                var observations = await healthStore.ReadObservationsByAnimalAsync(damId);
                Assert.Single(observations);
                Assert.Equal(healthObservation.ObservationId, observations[0].ObservationId);
                Assert.Equal("reduced-appetite", observations[0].SignCode);
                Assert.Equal(2, observations[0].Severity);
                Assert.Equal("Farm manager", observations[0].RecordedBy);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    healthStore.AppendObservationAsync("farm-other",
                        new HealthObservation(damId, new SimulationTime(1302), "cough", 1)));

                var treatmentStore = new SqliteAnimalTreatmentStore(database);
                var treatment = new AnimalTreatmentRecord(damId, new SimulationTime(1303),
                    "vet-consult", "Veterinary examination", 175000m, "IDR",
                    "Clinical examination", "Local veterinarian", "follow-up", "Review after observation");
                await treatmentStore.AppendAsync("farm-test", treatment);
                var treatmentHistory = await treatmentStore.ReadByAnimalAsync(damId);
                Assert.Single(treatmentHistory);
                Assert.Equal(treatment.TreatmentId, treatmentHistory[0].TreatmentId);
                Assert.Equal(175000m, treatmentHistory[0].Cost);
                Assert.Equal("IDR", treatmentHistory[0].CurrencyCode);
                Assert.Equal("Clinical examination", treatmentHistory[0].MedicationOrService);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    treatmentStore.AppendAsync("farm-other",
                        new AnimalTreatmentRecord(damId, new SimulationTime(1304),
                            "visit", "Wrong farm", 1m, "IDR")));
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var immutableTreatment = connection.CreateCommand();
                    immutableTreatment.CommandText = @"UPDATE animal_treatment_events SET cost = '0'
                        WHERE treatment_id = $id";
                    immutableTreatment.Parameters.AddWithValue("$id", treatment.TreatmentId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => immutableTreatment.ExecuteNonQueryAsync());
                }

                var geneticsStore = new SqliteAnimalGeneticsStore(database);
                var genotype = new GenotypeProfile(damId, "cattle", new[]
                {
                    new LocusGenotype("coat-colour", "black", "red"),
                    new LocusGenotype("milk-protein", "A", "B")
                });
                await geneticsStore.SaveGenotypeAsync(genotype);
                var restoredGenotype = await geneticsStore.LoadGenotypeAsync(damId);
                Assert.NotNull(restoredGenotype);
                Assert.Equal("cattle", restoredGenotype.SpeciesCode);
                Assert.Equal("black", restoredGenotype.GetLocus("coat-colour").MaternalAllele);
                Assert.Equal("red", restoredGenotype.GetLocus("coat-colour").PaternalAllele);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    geneticsStore.SaveGenotypeAsync(genotype));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    geneticsStore.SaveGenotypeAsync(new GenotypeProfile(calf.Id, "chicken",
                        new[] { new LocusGenotype("feather", "A", "B") })));

                var evaluation = new GeneticEvaluation(damId, "cattle",
                    new Dictionary<string, double>
                    {
                        ["milk-yield-index"] = 3.4,
                        ["fertility-index"] = 1.2
                    });
                await geneticsStore.SaveEvaluationAsync(evaluation, new SimulationTime(1400));
                var evaluations = await geneticsStore.ReadEvaluationsByAnimalAsync(damId);
                Assert.Single(evaluations);
                Assert.Equal(1400, evaluations[0].EvaluatedAt.TotalHours);
                Assert.Equal(3.4, evaluations[0].Evaluation.TraitValues["milk-yield-index"], 6);
                Assert.Equal(1.2, evaluations[0].Evaluation.TraitValues["fertility-index"], 6);

                var horse1 = new AnimalIdentity(AnimalId.NewId(), "horse", "thoroughbred-test",
                    "farm-test", AnimalSex.Male, new SimulationTime(200));
                var horse2 = new AnimalIdentity(AnimalId.NewId(), "horse", "quarter-horse-test",
                    "farm-test", AnimalSex.Female, new SimulationTime(220));
                await animals.AddAsync(horse1);
                await animals.AddAsync(horse2);
                var raceDefinition = new HorseRaceDefinition(Guid.NewGuid(), 1200,
                    HorseRaceDistanceCategory.Sprint, 50, 50, 1000m, new[] { 60m, 30m });
                var raceResults = new HorseRaceSimulationService().Run(raceDefinition, new[]
                {
                    new HorseRaceEntrant(horse1, AnimalLifecycleStatus.Alive, 92, 91, 18),
                    new HorseRaceEntrant(horse2, AnimalLifecycleStatus.Alive, 90, 88, 15)
                });
                var horseCareerStore = new SqliteHorseCareerStore(database);
                foreach (var raceResult in raceResults)
                    await horseCareerStore.AppendResultAsync("farm-test", raceResult.RaceId,
                        raceResult.HorseId, new SimulationTime(1600), raceResult.Placing,
                        raceResult.FinishTimeSeconds, raceResult.PrizeMoney);
                var horseHistory = await horseCareerStore.ReadByHorseAsync(horse1.Id);
                Assert.Single(horseHistory);
                Assert.Equal(1, horseHistory[0].Placing);
                Assert.Equal(600m, horseHistory[0].PrizeMoney);
                var horseSummary = await horseCareerStore.GetCareerSummaryAsync(horse1.Id);
                Assert.NotNull(horseSummary);
                Assert.Equal(1, horseSummary.Starts);
                Assert.Equal(1, horseSummary.Wins);
                Assert.Equal(1, horseSummary.TopThreeFinishes);
                Assert.Equal(600m, horseSummary.CareerPrizeMoney);
                Assert.Equal(horseHistory[0].FinishTimeSeconds, horseSummary.BestFinishTimeSeconds);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    horseCareerStore.AppendResultAsync("farm-test", raceDefinition.RaceId,
                        horse1.Id, new SimulationTime(1600), 1, 66.67, 600m));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    horseCareerStore.AppendResultAsync("farm-other", Guid.NewGuid(), horse1.Id,
                        new SimulationTime(1610), 1, 66.5, 500m));

                var trainingStore = new SqliteHorseTrainingStore(database);
                var trainingRecord = HorseTrainingSessionRecord.Create(horse1.Id,
                    new SimulationTime(1700), new SimulationTime(1701),
                    HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Moderate,
                    3.2, 124, null, "Evening flatwork");
                await trainingStore.AppendAsync("farm-test", trainingRecord);
                var persistedTraining = await trainingStore.ReadByHorseAsync(horse1.Id);
                Assert.Single(persistedTraining);
                Assert.Equal(trainingRecord.RecordId, persistedTraining[0].RecordId);
                Assert.Equal(horse1.Id, persistedTraining[0].HorseId);
                Assert.Equal(HorseTrainingDiscipline.Flatwork, persistedTraining[0].Discipline);
                Assert.Equal(HorseTrainingIntensity.Moderate, persistedTraining[0].Intensity);
                Assert.Equal(60d, persistedTraining[0].DurationMinutes);
                Assert.Equal(3.2, persistedTraining[0].DistanceKm.Value);
                Assert.Equal(124d, persistedTraining[0].AverageHeartRateBpm.Value);
                Assert.Equal("Evening flatwork", persistedTraining[0].Notes);
                Assert.Single(await trainingStore.ReadByFarmAsync("farm-test"));
                var restoredTrainingLedger = await trainingStore.LoadLedgerAsync(horse1.Id);
                Assert.Single(restoredTrainingLedger.Records);
                Assert.Equal(trainingRecord.RecordId, restoredTrainingLedger.Records[0].RecordId);
                Assert.Equal(trainingRecord.DurationMinutes, restoredTrainingLedger.Records[0].DurationMinutes);

                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    trainingStore.AppendAsync("farm-other", trainingRecord));
                var nonHorseTraining = HorseTrainingSessionRecord.Create(dam.Id,
                    new SimulationTime(1700), new SimulationTime(1701),
                    HorseTrainingDiscipline.Groundwork, HorseTrainingIntensity.Light);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    trainingStore.AppendAsync("farm-test", nonHorseTraining));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    trainingStore.AppendAsync("farm-test", trainingRecord));

                await using (var trainingConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await trainingConnection.OpenAsync();
                    await using var updateTraining = trainingConnection.CreateCommand();
                    updateTraining.CommandText = "UPDATE horse_training_sessions SET intensity=2 WHERE record_id=$id";
                    updateTraining.Parameters.AddWithValue("$id", trainingRecord.RecordId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => updateTraining.ExecuteNonQueryAsync());
                    await using var deleteTraining = trainingConnection.CreateCommand();
                    deleteTraining.CommandText = "DELETE FROM horse_training_sessions WHERE record_id=$id";
                    deleteTraining.Parameters.AddWithValue("$id", trainingRecord.RecordId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteTraining.ExecuteNonQueryAsync());
                }

                var blueprintStore = new SqliteBuildingBlueprintStore(database);
                var blueprint = new BuildingBlueprint(Guid.NewGuid(), "Dairy Barn — Modified",
                    "cattle", ConstructionMode.ModifiedTemplate, 120, 150, 8, 75,
                    true, 60, 30,
                    new[]
                    {
                        new ConstructionMaterialLine("concrete", 20m, 50000m),
                        new ConstructionMaterialLine("steel", 10m, 100000m)
                    },
                    new[]
                    {
                        new ConstructionLaborLine("carpentry", 16m, 75000m),
                        new ConstructionLaborLine("masonry", 12m, 80000m)
                    }, 0.15m, 500000m);
                await blueprintStore.SaveAsync("farm-test", blueprint);
                var savedBlueprint = await blueprintStore.GetAsync("farm-test", blueprint.BlueprintId);
                Assert.NotNull(savedBlueprint);
                Assert.Equal(blueprint.BlueprintId, savedBlueprint.Blueprint.BlueprintId);
                Assert.Equal("cattle", savedBlueprint.Blueprint.SpeciesCode);
                Assert.Equal(ConstructionMode.ModifiedTemplate, savedBlueprint.Blueprint.Mode);
                Assert.Equal(120, savedBlueprint.Blueprint.UsableFloorAreaM2, 6);
                Assert.Equal(150, savedBlueprint.Blueprint.FeederLengthCm, 6);
                Assert.Equal(30, savedBlueprint.Blueprint.DesignCapacityLimit);
                Assert.Equal(0.15m, savedBlueprint.Blueprint.ComplexitySurchargeRate);
                Assert.Equal(500000m, savedBlueprint.Blueprint.DesignFee);
                Assert.Equal(2, savedBlueprint.Blueprint.Materials.Count);
                Assert.Equal("concrete", savedBlueprint.Blueprint.Materials[0].MaterialCode);
                Assert.Equal(20m, savedBlueprint.Blueprint.Materials[0].Quantity);
                Assert.Equal(2, savedBlueprint.Blueprint.Labor.Count);
                Assert.Equal("masonry", savedBlueprint.Blueprint.Labor[1].SkillCode);
                Assert.Single(await blueprintStore.GetByFarmAsync("farm-test"));
                var buildingStore = new SqliteFarmBuildingStore(database);
                var buildingInstanceId = await buildingStore.PlaceAsync("farm-test", blueprint.BlueprintId,
                    10, 20, 90, 100, 100, true, 1500);
                var placedBuildings = await buildingStore.ReadByFarmAsync("farm-test");
                Assert.Single(placedBuildings);
                Assert.Equal(buildingInstanceId, placedBuildings[0].InstanceId);
                Assert.Equal(10, placedBuildings[0].PositionX, 6);
                Assert.Equal(20, placedBuildings[0].PositionZ, 6);
                Assert.Equal(90, placedBuildings[0].RotationDegrees, 6);
                Assert.True(placedBuildings[0].IsOperational);
                Assert.Single(await buildingStore.ReadHistoryAsync(buildingInstanceId));
                await buildingStore.UpdateStateAsync(buildingInstanceId, 2000, 100, 82, true);
                var maintainedBuilding = Assert.Single(await buildingStore.ReadByFarmAsync("farm-test"));
                Assert.Equal(82, maintainedBuilding.StructuralCondition, 6);
                var buildingHistory = await buildingStore.ReadHistoryAsync(buildingInstanceId);
                Assert.Equal(2, buildingHistory.Count);
                Assert.Equal(82, buildingHistory[1].StructuralCondition, 6);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    buildingStore.UpdateStateAsync(buildingInstanceId, 2100, 90, 82, true));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    buildingStore.UpdateStateAsync(buildingInstanceId, 1999, 100, 80, true));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    buildingStore.PlaceAsync("farm-other", blueprint.BlueprintId,
                        0, 0, 0, 100, 100, true, 1500));
                Assert.Null(await blueprintStore.GetAsync("farm-other", blueprint.BlueprintId));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    blueprintStore.SaveAsync("farm-test", blueprint));
                await using (var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await connection.OpenAsync();
                    await using var immutableMaterial = connection.CreateCommand();
                    immutableMaterial.CommandText = @"UPDATE building_blueprint_materials
                        SET quantity_decimal = '1' WHERE blueprint_id = $id";
                    immutableMaterial.Parameters.AddWithValue("$id", blueprint.BlueprintId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                        immutableMaterial.ExecuteNonQueryAsync());
                }

                var ownershipStore = new SqliteAnimalOwnershipStore(database);
                Assert.Equal("farm-test", await ownershipStore.GetCurrentOwnerAsync(calf.Id));
                var transfer = await ownershipStore.TransferAsync(calf.Id, "farm-test", "farm-other",
                    new SimulationTime(1700), "animal-sale-calf-001");
                Assert.Equal("farm-test", transfer.PreviousOwnerFarmId);
                Assert.Equal("farm-other", transfer.NewOwnerFarmId);
                Assert.Equal("farm-other", await ownershipStore.GetCurrentOwnerAsync(calf.Id));
                Assert.Single(await ownershipStore.ReadHistoryAsync(calf.Id));
                Assert.Equal(6, (await animals.GetByFarmAsync("farm-test")).Count);
                Assert.Contains((await animals.GetByFarmAsync("farm-other")), x => x.Id == calf.Id);
                Assert.Equal("farm-test", (await animals.GetAsync(calf.Id)).FarmId);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    ownershipStore.TransferAsync(calf.Id, "farm-test", "farm-other",
                        new SimulationTime(1710), "wrong-current-owner"));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    ownershipStore.TransferAsync(calf.Id, "farm-other", "farm-test",
                        new SimulationTime(1699), "out-of-order-transfer"));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    ownershipStore.TransferAsync(calf.Id, "farm-other", "farm-test",
                        new SimulationTime(1710), "animal-sale-calf-001"));

                var ledger = new FarmFinanceLedger("IDR", 100000m, new SimulationTime(0));
                var financeStore = new SqliteFarmFinanceStore(database);
                await financeStore.AppendAsync("farm-test", ledger.Transactions[0]);
                var feedPurchase = ledger.Spend(new SimulationTime(10), FinanceTransactionType.FeedPurchase,
                    12500m, "Pembelian pakan", "feed-invoice-001");
                await financeStore.AppendAsync("farm-test", feedPurchase);
                var productionIncome = ledger.Receive(new SimulationTime(11), FinanceTransactionType.ProductionSale,
                    5000m, "Penjualan telur", "egg-sale-001");
                await financeStore.AppendAsync("farm-test", productionIncome);

                Assert.Equal(92500m, await financeStore.GetBalanceAsync("farm-test"));
                var financeEntries = await financeStore.ReadAsync("farm-test");
                Assert.Equal(3, financeEntries.Count);
                Assert.Equal(3, financeEntries[2].EntrySequence);
                Assert.Equal(productionIncome.TransactionId, financeEntries[2].TransactionId);
                Assert.Equal(92500m, financeEntries[2].BalanceAfter);
                Assert.Equal("IDR", financeEntries[0].CurrencyCode);

                var unaffordable = new FinanceTransaction(new SimulationTime(12),
                    FinanceTransactionType.Equipment, 999999m, "IDR", "Equipment purchase", "too-expensive");
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    financeStore.AppendAsync("farm-test", unaffordable));
                Assert.Equal(92500m, await financeStore.GetBalanceAsync("farm-test"));

                var outOfOrder = new FinanceTransaction(new SimulationTime(9),
                    FinanceTransactionType.OtherIncome, 100m, "IDR", "Late import", "old-transaction");
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    financeStore.AppendAsync("farm-test", outOfOrder));

                var staffStore = new SqliteFarmStaffStore(database);
                var managerId = await staffStore.HireAsync("farm-test", "Rina", "farm_manager",
                    90, 1000m, 0);
                var caretakerId = await staffStore.HireAsync("farm-test", "Budi", "animal_caretaker",
                    75, 600m, 0);
                Assert.Equal(2, (await staffStore.GetByFarmAsync("farm-test")).Count);
                var firstPayroll = await staffStore.PayDailyPayrollAsync("farm-test",
                    new SimulationTime(24), "IDR", "farm-test-payroll-day-1");
                Assert.Equal(2, firstPayroll.Count);
                Assert.Equal(1000m, firstPayroll.Single(x => x.StaffId == managerId).Amount);
                Assert.Equal(600m, firstPayroll.Single(x => x.StaffId == caretakerId).Amount);
                Assert.All(firstPayroll, x => Assert.Equal(1, x.DaysPaid));
                Assert.Equal(90900m, await financeStore.GetBalanceAsync("farm-test"));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    staffStore.PayDailyPayrollAsync("farm-test", new SimulationTime(24),
                        "IDR", "duplicate-payroll-day-1"));
                await staffStore.UpdateContractAsync(caretakerId, "senior_animal_caretaker",
                    82, 750m, true, 25);
                Assert.Equal(2, (await staffStore.ReadHistoryAsync(caretakerId)).Count);
                var secondPayroll = await staffStore.PayDailyPayrollAsync("farm-test",
                    new SimulationTime(48), "IDR", "farm-test-payroll-day-2");
                Assert.Equal(2, secondPayroll.Count);
                Assert.Equal(750m, secondPayroll.Single(x => x.StaffId == caretakerId).Amount);
                Assert.Equal(1000m, secondPayroll.Single(x => x.StaffId == managerId).Amount);
                var caretakerPayrollHistory = await staffStore.ReadPayrollHistoryAsync(caretakerId);
                Assert.Equal(2, caretakerPayrollHistory.Count);
                Assert.Equal(600m, caretakerPayrollHistory[0].Amount);
                Assert.Equal(750m, caretakerPayrollHistory[1].Amount);
                Assert.Equal(1, caretakerPayrollHistory[1].DaysPaid);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    staffStore.UpdateContractAsync(caretakerId, "backdated_role", 85, 800m, true, 30));
                Assert.Equal(89150m, await financeStore.GetBalanceAsync("farm-test"));

                var assignmentStore = new SqliteFarmStaffAssignmentStore(database);
                var managerAssignmentId = await assignmentStore.AssignAsync(managerId, "farm-test",
                    "management", 1600);
                var caretakerAssignmentId = await assignmentStore.AssignAsync(caretakerId, "farm-test",
                    "animal_care", 1600, buildingInstanceId, "cattle");
                var activeAssignments = await assignmentStore.ReadActiveByFarmAsync("farm-test");
                Assert.Equal(2, activeAssignments.Count);
                Assert.Equal(1.16, activeAssignments.Single(x => x.StaffId == caretakerId).EfficiencyMultiplier, 6);
                Assert.Equal(buildingInstanceId,
                    activeAssignments.Single(x => x.StaffId == caretakerId).BuildingInstanceId);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    assignmentStore.AssignAsync(caretakerId, "farm-test", "feeding", 1601));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    assignmentStore.AssignAsync(managerId, "farm-other", "management", 1601));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    assignmentStore.AssignAsync(managerId, "farm-test", "animal_care", 1601,
                        null, "bees"));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    staffStore.UpdateContractAsync(managerId, "farm_manager", 90, 1000m, false, 1601));
                await assignmentStore.EndAsync(caretakerAssignmentId, 1700);
                await assignmentStore.EndAsync(managerAssignmentId, 1700);
                Assert.Empty(await assignmentStore.ReadActiveByFarmAsync("farm-test"));
                Assert.Equal(2, (await assignmentStore.ReadHistoryAsync(caretakerAssignmentId)).Count);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    assignmentStore.EndAsync(managerAssignmentId, 1701));

                var horseTrainerId = await staffStore.HireAsync("farm-test", "Dewi",
                    "horse_trainer", 80, 900m, 1700);
                var horseTrainingAssignmentId = await assignmentStore.AssignAsync(horseTrainerId,
                    "farm-test", "horse_training", 1700, null, "horse");
                var staffLinkedTraining = HorseTrainingSessionRecord.Create(horse1.Id,
                    new SimulationTime(1701), new SimulationTime(1702),
                    HorseTrainingDiscipline.Flatwork, HorseTrainingIntensity.Moderate,
                    2.5, 118, horseTrainerId, "Trainer-led flatwork");
                var trainingStoreWithWork = new SqliteHorseTrainingStore(database);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    trainingStoreWithWork.AppendWithStaffWorkAsync("farm-test", staffLinkedTraining,
                        managerAssignmentId, 60d));
                var afterRejectedStaffAssignment = await trainingStoreWithWork.ReadByHorseAsync(horse1.Id);
                Assert.DoesNotContain(afterRejectedStaffAssignment,
                    item => item.RecordId == staffLinkedTraining.RecordId);
                await trainingStoreWithWork.AppendWithStaffWorkAsync("farm-test", staffLinkedTraining,
                    horseTrainingAssignmentId, 60d);

                var overlappingStaffTraining = HorseTrainingSessionRecord.Create(horse2.Id,
                    new SimulationTime(1701), new SimulationTime(1702),
                    HorseTrainingDiscipline.Trail, HorseTrainingIntensity.Light,
                    2.0, 110, horseTrainerId, "Overlapping trainer session");
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    trainingStoreWithWork.AppendWithStaffWorkAsync("farm-test",
                        overlappingStaffTraining, horseTrainingAssignmentId, 60d));

                await staffStore.UpdateContractAsync(horseTrainerId, "horse_trainer", 90,
                    900m, true, 1703);
                var laterStaffTraining = HorseTrainingSessionRecord.Create(horse2.Id,
                    new SimulationTime(1703), new SimulationTime(1704),
                    HorseTrainingDiscipline.Groundwork, HorseTrainingIntensity.Light,
                    1.5, 105, horseTrainerId, "Later trainer session");
                await trainingStoreWithWork.AppendWithStaffWorkAsync("farm-test",
                    laterStaffTraining, horseTrainingAssignmentId, 60d);

                var trainerWork = await trainingStoreWithWork.ReadStaffWorkByAssignmentAsync(horseTrainingAssignmentId);
                Assert.Equal(2, trainerWork.Count);
                Assert.Equal(staffLinkedTraining.RecordId, trainerWork[0].TrainingRecordId);
                Assert.Equal(80d, trainerWork[0].StaffSkillLevel.Value);
                Assert.Equal(1.15, trainerWork[0].EfficiencyMultiplier.Value, 2);
                Assert.Equal(60d, trainerWork[0].BaseWorkUnitsPerHour.Value);
                Assert.Equal(69d, trainerWork[0].WorkUnits);
                Assert.Equal(1d, trainerWork[0].HoursUsed);
                Assert.Equal(1702, trainerWork[0].SimulationHour);
                Assert.Equal(90d, trainerWork[1].StaffSkillLevel.Value);
                Assert.Equal(1.20, trainerWork[1].EfficiencyMultiplier.Value, 2);
                Assert.Equal(72d, trainerWork[1].WorkUnits);
                Assert.Equal(1704, trainerWork[1].SimulationHour);

                var recoveryStore = new SqliteHorseTrainingRecoveryStore(database);
                var recoveryObservation = HorseTrainingRecoveryObservationRecord.Create(horse1.Id,
                    staffLinkedTraining.RecordId, 5, 96, 18, "standard_1_5_15",
                    "Indoor arena; same footing", "Cool-down completed");
                await recoveryStore.AppendAsync("farm-test", recoveryObservation);
                var horseRecovery = await recoveryStore.ReadByHorseAsync(horse1.Id);
                Assert.Single(horseRecovery);
                Assert.Equal(staffLinkedTraining.RecordId, horseRecovery[0].TrainingRecordId);
                Assert.Equal(5, horseRecovery[0].MinutesAfterEnd);
                Assert.Equal(96d, horseRecovery[0].HeartRateBpm.GetValueOrDefault());
                Assert.Equal(18d, horseRecovery[0].RespirationRateBpm.GetValueOrDefault());
                Assert.Equal("standard_1_5_15", horseRecovery[0].ProtocolCode);
                Assert.Equal("Indoor arena; same footing", horseRecovery[0].EnvironmentNotes);
                Assert.Single(await recoveryStore.ReadByTrainingSessionAsync(staffLinkedTraining.RecordId));

                var duplicateRecovery = HorseTrainingRecoveryObservationRecord.Create(horse1.Id,
                    staffLinkedTraining.RecordId, 5, 100, null, "standard_1_5_15");
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    recoveryStore.AppendAsync("farm-test", duplicateRecovery));
                var mismatchedHorseRecovery = HorseTrainingRecoveryObservationRecord.Create(horse2.Id,
                    staffLinkedTraining.RecordId, 10, 80, null, "standard_1_5_15");
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    recoveryStore.AppendAsync("farm-test", mismatchedHorseRecovery));
                await using (var recoveryConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await recoveryConnection.OpenAsync();
                    await using var updateRecovery = recoveryConnection.CreateCommand();
                    updateRecovery.CommandText = "UPDATE horse_training_recovery_observations SET heart_rate_bpm=90 WHERE observation_id=$id";
                    updateRecovery.Parameters.AddWithValue("$id", recoveryObservation.ObservationId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => updateRecovery.ExecuteNonQueryAsync());
                    await using var deleteRecovery = recoveryConnection.CreateCommand();
                    deleteRecovery.CommandText = "DELETE FROM horse_training_recovery_observations WHERE observation_id=$id";
                    deleteRecovery.Parameters.AddWithValue("$id", recoveryObservation.ObservationId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteRecovery.ExecuteNonQueryAsync());
                }

                var avianEggStore = new SqliteAvianEggStore(database);
                var clutch = new AvianEggClutch(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(1000));
                var hatchedEgg = new AvianEgg(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(1001));
                var infertileEgg = new AvianEgg(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(1002));
                var nonViableEgg = new AvianEgg(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(1003));
                clutch.AddEgg(hatchedEgg);
                clutch.AddEgg(infertileEgg);
                clutch.AddEgg(nonViableEgg);
                await avianEggStore.CreateClutchAsync("farm-test", clutch);
                await avianEggStore.AppendEggAsync("farm-test", clutch.ClutchId, hatchedEgg);
                await avianEggStore.AppendEggAsync("farm-test", clutch.ClutchId, infertileEgg);
                await avianEggStore.AppendEggAsync("farm-test", clutch.ClutchId, nonViableEgg);

                hatchedEgg.MarkFertilized(rooster.Id);
                await avianEggStore.SaveEggStateAsync("farm-test", hatchedEgg, new SimulationTime(1002));
                hatchedEgg.BeginIncubation(new SimulationTime(1003), 504);
                await avianEggStore.SaveEggStateAsync("farm-test", hatchedEgg, new SimulationTime(1003));
                hatchedEgg.RecordCandling(new SimulationTime(1100), true);
                await avianEggStore.SaveEggStateAsync("farm-test", hatchedEgg, new SimulationTime(1100));
                hatchedEgg.Hatch(new SimulationTime(1507), chick.Id);
                await avianEggStore.SaveEggStateAsync("farm-test", hatchedEgg, new SimulationTime(1507));

                infertileEgg.MarkInfertile("No viable sperm observed");
                await avianEggStore.SaveEggStateAsync("farm-test", infertileEgg, new SimulationTime(1003));

                nonViableEgg.MarkFertilized(rooster.Id);
                await avianEggStore.SaveEggStateAsync("farm-test", nonViableEgg, new SimulationTime(1004));
                nonViableEgg.BeginIncubation(new SimulationTime(1005), 504);
                await avianEggStore.SaveEggStateAsync("farm-test", nonViableEgg, new SimulationTime(1005));
                nonViableEgg.RecordCandling(new SimulationTime(1100), false);
                await avianEggStore.SaveEggStateAsync("farm-test", nonViableEgg, new SimulationTime(1100));

                var persistedClutch = await avianEggStore.ReadClutchAsync(clutch.ClutchId);
                Assert.NotNull(persistedClutch);
                Assert.Equal(3, persistedClutch.Eggs.Count);
                Assert.Equal(AvianEggStatus.Hatched, persistedClutch.Eggs[0].Status);
                Assert.Equal(chick.Id, persistedClutch.Eggs[0].HatchlingId.Value);
                Assert.Equal(AvianEggStatus.Infertile, persistedClutch.Eggs[1].Status);
                Assert.Equal(AvianEggStatus.Failed, persistedClutch.Eggs[2].Status);
                var eggEvents = await avianEggStore.ReadEggEventsAsync(hatchedEgg.EggId);
                Assert.Equal(new[] { "laid", "fertilized", "incubation_started", "candled", "hatched" },
                    eggEvents.Select(item => item.EventCode).ToArray());
                Assert.Equal(5, eggEvents.Count);

                var geneticsStore = new SqliteAnimalGeneticsStore(database);
                var damGenotype = new GenotypeProfile(hen.Id, "chicken",
                    new[] { new LocusGenotype("comb-shape", "R", "r") });
                var sireGenotype = new GenotypeProfile(rooster.Id, "chicken",
                    new[] { new LocusGenotype("comb-shape", "r", "r") });
                await geneticsStore.SaveGenotypeAsync(damGenotype);
                await geneticsStore.SaveGenotypeAsync(sireGenotype);

                var inheritedClutch = new AvianEggClutch(Guid.NewGuid(), hen.Id,
                    "chicken", new SimulationTime(2000));
                await avianEggStore.CreateClutchAsync("farm-test", inheritedClutch);
                var inheritedEgg = new AvianEgg(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(2001));
                inheritedClutch.AddEgg(inheritedEgg);
                await avianEggStore.AppendEggAsync("farm-test", inheritedClutch.ClutchId, inheritedEgg);
                inheritedEgg.MarkFertilized(rooster.Id);
                await avianEggStore.SaveEggStateAsync("farm-test", inheritedEgg, new SimulationTime(2002));
                inheritedEgg.BeginIncubation(new SimulationTime(2003), 504);
                await avianEggStore.SaveEggStateAsync("farm-test", inheritedEgg, new SimulationTime(2003));
                inheritedEgg.RecordCandling(new SimulationTime(2100), true);
                await avianEggStore.SaveEggStateAsync("farm-test", inheritedEgg, new SimulationTime(2100));

                var hatchlingRecord = new AvianHatchlingCreationService().Hatch(inheritedEgg,
                    hen, damGenotype, rooster, sireGenotype, "farm-test", "layer-test",
                    new SimulationTime(2507), new SeededAlleleRandomSource(90210));
                var invalidHatchlingIdentity = new AnimalIdentity(hatchlingRecord.Identity.Id,
                    "chicken", "missing-hatchling-breed", "farm-test", AnimalSex.Unknown,
                    new SimulationTime(2507), damId: hen.Id, sireId: rooster.Id);
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    avianEggStore.HatchWithHatchlingAsync("farm-test", inheritedEgg,
                        invalidHatchlingIdentity, hatchlingRecord.Genotype, new SimulationTime(2507)));
                Assert.False(await animals.ExistsAsync(hatchlingRecord.Identity.Id));
                Assert.Null(await geneticsStore.LoadGenotypeAsync(hatchlingRecord.Identity.Id));
                var eggAfterRejectedHatch = (await avianEggStore.ReadByFarmAsync("farm-test"))
                    .Single(item => item.EggId == inheritedEgg.EggId);
                Assert.Equal(AvianEggStatus.Incubating, eggAfterRejectedHatch.Status);

                await avianEggStore.HatchWithHatchlingAsync("farm-test", inheritedEgg,
                    hatchlingRecord.Identity, hatchlingRecord.Genotype, new SimulationTime(2507));
                var persistedHatchling = await animals.GetAsync(hatchlingRecord.Identity.Id);
                Assert.NotNull(persistedHatchling);
                Assert.Equal(hen.Id, persistedHatchling.DamId.Value);
                Assert.Equal(rooster.Id, persistedHatchling.SireId.Value);
                Assert.True(persistedHatchling.BirthTimeKnown);
                Assert.Equal(new SimulationTime(2507), persistedHatchling.BirthTime);
                var persistedInheritedGenotype = await geneticsStore.LoadGenotypeAsync(hatchlingRecord.Identity.Id);
                Assert.NotNull(persistedInheritedGenotype);
                Assert.Equal("R", persistedInheritedGenotype.GetLocus("comb-shape").MaternalAllele);
                Assert.Equal("r", persistedInheritedGenotype.GetLocus("comb-shape").PaternalAllele);
                var persistedInheritedEgg = (await avianEggStore.ReadByFarmAsync("farm-test"))
                    .Single(item => item.EggId == inheritedEgg.EggId);
                Assert.Equal(AvianEggStatus.Hatched, persistedInheritedEgg.Status);
                Assert.Equal(hatchlingRecord.Identity.Id, persistedInheritedEgg.HatchlingId.Value);
                Assert.Contains("hatched", (await avianEggStore.ReadEggEventsAsync(inheritedEgg.EggId))
                    .Select(item => item.EventCode));

                var layingProfile = new AvianLayingProfile("chicken", 150, 24,
                    2.0, 4.0, 70, 70, 40, 1000);
                var layingSchedule = new AvianLayingSchedule(hen.Id, "chicken", new SimulationTime(5000));
                var layingService = new AvianLayingService();
                var layingStore = new SqliteAvianLayingScheduleStore(database);
                var layingClutch = new AvianEggClutch(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(5000));
                await layingStore.CreateAsync("farm-test", layingSchedule);
                var healthyHenCondition = new AnimalConditionSnapshot(hen.Id,
                    new SimulationTime(5000), 1.8, 3.0, 90, 90, 10);
                var firstLayingBatch = layingService.ProcessDue(hen, AnimalLifecycleStatus.Alive,
                    healthyHenCondition, layingProfile, layingSchedule, layingClutch, new SimulationTime(5000));
                Assert.Single(firstLayingBatch.EggsLaid);
                Assert.Single(firstLayingBatch.Attempts);
                var wrongEggProductionRecord = new AnimalProductionRecord(hen.Id,
                    firstLayingBatch.EggsLaid[0].LaidAt, ProductionOutputType.Egg, 1,
                    "egg", 0, "wrong-clutch-lot", "laying");
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    layingStore.PersistAttemptsWithClutchAsync("farm-test", layingClutch,
                        layingSchedule, firstLayingBatch.Attempts, firstLayingBatch.EggsLaid,
                        new[] { wrongEggProductionRecord }));
                var scheduleAfterRejectedBatch = await layingStore.ReadAsync("farm-test", hen.Id);
                Assert.Equal(new SimulationTime(5000), scheduleAfterRejectedBatch.Schedule.NextLayAt);
                Assert.Equal(0, scheduleAfterRejectedBatch.Schedule.EggsLaid);
                Assert.Empty(await new SqliteAnimalProductionStore(database).ReadByAnimalAsync(hen.Id));
                Assert.Null(await avianEggStore.ReadClutchAsync(layingClutch.ClutchId));
                await layingStore.PersistAttemptsWithClutchAsync("farm-test", layingClutch,
                    layingSchedule, firstLayingBatch.Attempts, firstLayingBatch.EggsLaid,
                    firstLayingBatch.ProductionRecords);
                var eggProductionRecords = await new SqliteAnimalProductionStore(database)
                    .ReadByAnimalAsync(hen.Id);
                Assert.Single(eggProductionRecords);
                Assert.Equal(ProductionOutputType.Egg, eggProductionRecords[0].OutputType);
                Assert.Equal("egg", eggProductionRecords[0].UnitCode);
                var eggLot = await new SqliteProductionInventoryStore(database)
                    .GetLotAsync("farm-test", layingClutch.ClutchId.ToString("N"));
                Assert.NotNull(eggLot);
                Assert.Equal(1, eggLot.QuantityAvailable);
                var persistedNewEgg = (await avianEggStore.ReadByFarmAsync("farm-test"))
                    .Single(x => x.EggId == firstLayingBatch.EggsLaid[0].EggId);
                var eggForHatching = AvianEgg.Restore(persistedNewEgg.EggId,
                    persistedNewEgg.DamId, persistedNewEgg.SpeciesCode, persistedNewEgg.LaidAt,
                    persistedNewEgg.Status, persistedNewEgg.SireId, persistedNewEgg.IncubationStartedAt,
                    persistedNewEgg.DueAt, persistedNewEgg.LastCandledAt,
                    persistedNewEgg.LastEmbryoViability, persistedNewEgg.HatchlingId,
                    persistedNewEgg.OutcomeReason, persistedNewEgg.LastEventAt);
                var fertilityResult = new AvianFertilizationService().Assess(eggForHatching,
                    damMatingHistory, new AvianFertilityProfile("chicken", 168, 1.0), 41027);
                Assert.True(fertilityResult.Fertilized);
                await avianEggStore.SaveEggStateAsync("farm-test", eggForHatching, new SimulationTime(5000));
                eggForHatching.BeginIncubation(new SimulationTime(5000), 21 * 24);
                await avianEggStore.SaveEggStateAsync("farm-test", eggForHatching, new SimulationTime(5000));
                eggForHatching.RecordCandling(new SimulationTime(5200), true);
                await avianEggStore.SaveEggStateAsync("farm-test", eggForHatching, new SimulationTime(5200));

                var layingGeneticsStore = new SqliteAnimalGeneticsStore(database);
                var henGenotype = new GenotypeProfile(hen.Id, "chicken",
                    new[] { new LocusGenotype("test-marker", "A", "a") });
                var roosterGenotype = new GenotypeProfile(rooster.Id, "chicken",
                    new[] { new LocusGenotype("test-marker", "B", "b") });
                await layingGeneticsStore.SaveGenotypeAsync(henGenotype);
                await layingGeneticsStore.SaveGenotypeAsync(roosterGenotype);
                var layingHatchlingRecord = new AvianHatchlingCreationService().Hatch(
                    eggForHatching, hen, henGenotype, rooster, roosterGenotype,
                    "farm-test", "layer-test", new SimulationTime(5504),
                    new SeededAlleleRandomSource(123), AnimalSex.Unknown);
                Assert.Equal(AvianEggStatus.Hatched, eggForHatching.Status);
                Assert.Equal("test-marker", layingHatchlingRecord.Genotype.Loci.Keys.Single());
                Assert.Contains(layingHatchlingRecord.Genotype.GetLocus("test-marker").MaternalAllele, new[] { "A", "a" });
                Assert.Contains(layingHatchlingRecord.Genotype.GetLocus("test-marker").PaternalAllele, new[] { "B", "b" });
                await avianEggStore.HatchWithHatchlingAsync("farm-test", eggForHatching,
                    layingHatchlingRecord.Identity, layingHatchlingRecord.Genotype, new SimulationTime(5504));
                var savedHatchling = await animals.GetAsync(layingHatchlingRecord.Identity.Id);
                Assert.NotNull(savedHatchling);
                Assert.Equal(hen.Id, savedHatchling.DamId.Value);
                Assert.Equal(rooster.Id, savedHatchling.SireId.Value);
                Assert.NotNull(await layingGeneticsStore.LoadGenotypeAsync(layingHatchlingRecord.Identity.Id));

                var allFarmEggs = await avianEggStore.ReadByFarmAsync("farm-test");
                Assert.Equal(4, allFarmEggs.Count);
                var persistedHatchedEgg = allFarmEggs.Single(x => x.EggId == hatchedEgg.EggId);
                var restoredHatchedEgg = AvianEgg.Restore(persistedHatchedEgg.EggId,
                    persistedHatchedEgg.DamId, persistedHatchedEgg.SpeciesCode,
                    persistedHatchedEgg.LaidAt, persistedHatchedEgg.Status, persistedHatchedEgg.SireId,
                    persistedHatchedEgg.IncubationStartedAt, persistedHatchedEgg.DueAt,
                    persistedHatchedEgg.LastCandledAt, persistedHatchedEgg.LastEmbryoViability,
                    persistedHatchedEgg.HatchlingId, persistedHatchedEgg.OutcomeReason,
                    persistedHatchedEgg.LastEventAt);
                Assert.Equal(AvianEggStatus.Hatched, restoredHatchedEgg.Status);
                Assert.Equal(chick.Id, restoredHatchedEgg.HatchlingId.Value);

                var poorHenCondition = new AnimalConditionSnapshot(hen.Id,
                    new SimulationTime(5024), 1.8, 3.0, 20, 90, 10);
                var skippedLayingBatch = layingService.ProcessDue(hen, AnimalLifecycleStatus.Alive,
                    poorHenCondition, layingProfile, layingSchedule, clutch, new SimulationTime(5048));
                Assert.Empty(skippedLayingBatch.EggsLaid);
                Assert.Equal(2, skippedLayingBatch.AttemptsSkipped);
                Assert.Equal(2, skippedLayingBatch.Attempts.Count);
                await layingStore.PersistAttemptsAsync("farm-test", layingClutch.ClutchId,
                    layingSchedule, skippedLayingBatch.Attempts, skippedLayingBatch.EggsLaid,
                    skippedLayingBatch.ProductionRecords);

                var persistedSchedule = await layingStore.ReadAsync("farm-test", hen.Id);
                Assert.NotNull(persistedSchedule);
                Assert.Equal(new SimulationTime(5072), persistedSchedule.Schedule.NextLayAt);
                Assert.Equal(new SimulationTime(5048), persistedSchedule.Schedule.LastAttemptAt.Value);
                Assert.Equal(1, persistedSchedule.Schedule.EggsLaid);
                Assert.Equal(2, persistedSchedule.Schedule.AttemptsSkipped);
                var layingAttempts = await layingStore.ReadAttemptsAsync("farm-test", hen.Id);
                Assert.Equal(3, layingAttempts.Count);
                Assert.True(layingAttempts[0].Attempt.EggLaid);
                Assert.False(layingAttempts[1].Attempt.EggLaid);
                Assert.False(layingAttempts[2].Attempt.EggLaid);
                Assert.Equal(firstLayingBatch.EggsLaid[0].EggId, layingAttempts[0].Attempt.EggId.Value);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    layingStore.PersistAttemptsAsync("farm-test", layingClutch.ClutchId,
                        AvianLayingSchedule.Restore(hen.Id, "chicken", new SimulationTime(5096),
                            new SimulationTime(5072), 2, 2),
                        new[] { new AvianLayingAttempt(new SimulationTime(5072), 24, false, null) },
                        Array.Empty<AvianEgg>()));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    layingStore.CreateAsync("farm-other",
                        new AvianLayingSchedule(hen.Id, "chicken", new SimulationTime(5000))));

                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    avianEggStore.CreateClutchAsync("farm-other",
                        new AvianEggClutch(Guid.NewGuid(), hen.Id, "chicken", new SimulationTime(1000))));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    avianEggStore.CreateClutchAsync("farm-test",
                        new AvianEggClutch(Guid.NewGuid(), hen.Id, "duck", new SimulationTime(1000))));
                var wrongDamEgg = new AvianEgg(Guid.NewGuid(), rooster.Id, "chicken", new SimulationTime(1004));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    avianEggStore.AppendEggAsync("farm-test", clutch.ClutchId, wrongDamEgg));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    avianEggStore.SaveEggStateAsync("farm-other", hatchedEgg, new SimulationTime(1507)));
                await using (var eggEventConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await eggEventConnection.OpenAsync();
                    await using var updateEggEvent = eggEventConnection.CreateCommand();
                    updateEggEvent.CommandText = "UPDATE avian_egg_events SET event_code='changed' WHERE egg_id=$egg";
                    updateEggEvent.Parameters.AddWithValue("$egg", hatchedEgg.EggId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => updateEggEvent.ExecuteNonQueryAsync());
                    await using var deleteEggEvent = eggEventConnection.CreateCommand();
                    deleteEggEvent.CommandText = "DELETE FROM avian_egg_events WHERE egg_id=$egg";
                    deleteEggEvent.Parameters.AddWithValue("$egg", hatchedEgg.EggId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteEggEvent.ExecuteNonQueryAsync());
                    await using var deleteEgg = eggEventConnection.CreateCommand();
                    deleteEgg.CommandText = "DELETE FROM avian_eggs WHERE egg_id=$egg";
                    deleteEgg.Parameters.AddWithValue("$egg", hatchedEgg.EggId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteEgg.ExecuteNonQueryAsync());
                    await using var updateClutch = eggEventConnection.CreateCommand();
                    updateClutch.CommandText = "UPDATE avian_egg_clutches SET started_hour=11 WHERE clutch_id=$clutch";
                    updateClutch.Parameters.AddWithValue("$clutch", clutch.ClutchId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => updateClutch.ExecuteNonQueryAsync());
                    await using var deleteClutch = eggEventConnection.CreateCommand();
                    deleteClutch.CommandText = "DELETE FROM avian_egg_clutches WHERE clutch_id=$clutch";
                    deleteClutch.Parameters.AddWithValue("$clutch", clutch.ClutchId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteClutch.ExecuteNonQueryAsync());
                }

                await assignmentStore.EndAsync(horseTrainingAssignmentId, 1705);
                await using (var staffWorkConnection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={path};Foreign Keys=True"))
                {
                    await staffWorkConnection.OpenAsync();
                    await using var deleteWork = staffWorkConnection.CreateCommand();
                    deleteWork.CommandText = "DELETE FROM horse_training_staff_work WHERE assignment_id=$id";
                    deleteWork.Parameters.AddWithValue("$id", horseTrainingAssignmentId.ToString("D"));
                    await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() => deleteWork.ExecuteNonQueryAsync());
                }

                var buyerLedger = new FarmFinanceLedger("IDR", 50000m, new SimulationTime(0));
                await financeStore.AppendAsync("farm-other", buyerLedger.Transactions[0]);
                var buyerStaffOne = await staffStore.HireAsync("farm-other", "Worker One",
                    "animal_caretaker", 60, 30000m, 0);
                var buyerStaffTwo = await staffStore.HireAsync("farm-other", "Worker Two",
                    "feed_operator", 65, 30000m, 0);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    staffStore.PayDailyPayrollAsync("farm-other", new SimulationTime(24),
                        "IDR", "farm-other-payroll-insufficient"));
                Assert.Equal(50000m, await financeStore.GetBalanceAsync("farm-other"));
                Assert.Null((await staffStore.GetByFarmAsync("farm-other"))
                    .Single(x => x.StaffId == buyerStaffOne).LastPaidHour);
                Assert.Null((await staffStore.GetByFarmAsync("farm-other"))
                    .Single(x => x.StaffId == buyerStaffTwo).LastPaidHour);
                var tradeSettlementStore = new SqliteAnimalTradeSettlementStore(database);
                var saleSettlement = await tradeSettlementStore.SettleSaleAsync(horse2.Id,
                    "farm-test", "farm-other", new SimulationTime(1800), 25000m,
                    "IDR", "horse-sale-001");
                Assert.Equal(25000m, saleSettlement.BuyerBalanceAfter);
                Assert.Equal(114150m, saleSettlement.SellerBalanceAfter);
                Assert.Equal("farm-other", await ownershipStore.GetCurrentOwnerAsync(horse2.Id));
                Assert.Equal(25000m, await financeStore.GetBalanceAsync("farm-other"));
                Assert.Equal(114150m, await financeStore.GetBalanceAsync("farm-test"));
                var buyerEntries = await financeStore.ReadAsync("farm-other");
                Assert.Equal(FinanceTransactionType.AnimalPurchase, buyerEntries[1].Type);
                var sellerEntries = await financeStore.ReadAsync("farm-test");
                Assert.Equal(FinanceTransactionType.AnimalSale, sellerEntries[7].Type);
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    tradeSettlementStore.SettleSaleAsync(horse1.Id, "farm-test", "farm-other",
                        new SimulationTime(1810), 30000m, "IDR", "horse-sale-insufficient"));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    tradeSettlementStore.SettleSaleAsync(horse1.Id, "farm-test", "farm-other",
                        new SimulationTime(1810), 1000m, "IDR", "horse-sale-001"));
                Assert.Equal("farm-test", await ownershipStore.GetCurrentOwnerAsync(horse1.Id));
                Assert.Equal(25000m, await financeStore.GetBalanceAsync("farm-other"));
                Assert.Equal(114150m, await financeStore.GetBalanceAsync("farm-test"));

                var milkSale = await productionInventoryStore.SellLotAsync("farm-test",
                    "milk-2026-001", 5m, 10000m, "IDR", new SimulationTime(1900),
                    "milk-sale-2026-001");
                Assert.Equal(50000m, milkSale.TotalPrice);
                var remainingMilk = await productionInventoryStore.GetLotAsync("farm-test", "milk-2026-001");
                Assert.Equal(7.5, remainingMilk.QuantityAvailable, 6);
                Assert.Single(await productionInventoryStore.ReadSalesByLotAsync("farm-test", "milk-2026-001"));
                Assert.Equal(164150m, await financeStore.GetBalanceAsync("farm-test"));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    productionInventoryStore.SellLotAsync("farm-test", "milk-2026-001",
                        8m, 10000m, "IDR", new SimulationTime(1910), "milk-sale-too-much"));
                await Assert.ThrowsAsync<Microsoft.Data.Sqlite.SqliteException>(() =>
                    productionInventoryStore.SellLotAsync("farm-test", "milk-2026-001",
                        1m, 10000m, "IDR", new SimulationTime(1910), "milk-sale-2026-001"));
                Assert.Equal(7.5, (await productionInventoryStore.GetLotAsync(
                    "farm-test", "milk-2026-001")).QuantityAvailable, 6);
                Assert.Equal(164150m, await financeStore.GetBalanceAsync("farm-test"));

                var backupService = new SqliteDatabaseBackupService(database);
                await backupService.BackupToAsync($"Data Source={backupPath}");
                await backupService.ValidateIntegrityAsync();

                var restoredDatabase = new SqliteDatabase($"Data Source={restorePath}");
                var restoreService = new SqliteDatabaseBackupService(restoredDatabase);
                await restoreService.RestoreFromAsync($"Data Source={backupPath}");
                await restoreService.ValidateIntegrityAsync();
                Assert.Equal(164150m, await new SqliteFarmFinanceStore(restoredDatabase).GetBalanceAsync("farm-test"));
                var restoredStaff = await new SqliteFarmStaffStore(restoredDatabase).GetByFarmAsync("farm-test");
                Assert.Equal(3, restoredStaff.Count);
                Assert.Equal(48, restoredStaff.Single(x => x.StaffId == caretakerId).LastPaidHour);
                Assert.Equal(2, (await new SqliteFarmStaffStore(restoredDatabase)
                    .ReadPayrollHistoryAsync(caretakerId)).Count);
                Assert.Equal(2, (await new SqliteFarmStaffStore(restoredDatabase)
                    .GetByFarmAsync("farm-other")).Count);
                var restoredAvianClutch = await new SqliteAvianEggStore(restoredDatabase)
                    .ReadClutchAsync(clutch.ClutchId);
                Assert.NotNull(restoredAvianClutch);
                Assert.Equal(3, restoredAvianClutch.Eggs.Count);
                var restoredLayingClutch = await new SqliteAvianEggStore(restoredDatabase)
                    .ReadClutchAsync(layingClutch.ClutchId);
                Assert.NotNull(restoredLayingClutch);
                Assert.Single(restoredLayingClutch.Eggs);
                Assert.Equal(AvianEggStatus.Hatched, restoredLayingClutch.Eggs[0].Status);
                var restoredHatchling = await new SqliteAnimalRepository(restoredDatabase)
                    .GetAsync(layingHatchlingRecord.Identity.Id);
                Assert.NotNull(restoredHatchling);
                Assert.Equal(hen.Id, restoredHatchling.DamId.Value);
                var restoredHatchlingGenotype = await new SqliteAnimalGeneticsStore(restoredDatabase)
                    .LoadGenotypeAsync(layingHatchlingRecord.Identity.Id);
                Assert.NotNull(restoredHatchlingGenotype);
                Assert.Equal(layingHatchlingRecord.Genotype.GetLocus("test-marker").MaternalAllele,
                    restoredHatchlingGenotype.GetLocus("test-marker").MaternalAllele);
                Assert.Equal(5, (await new SqliteAvianEggStore(restoredDatabase)
                    .ReadEggEventsAsync(hatchedEgg.EggId)).Count);
                var restoredLayingSchedule = await new SqliteAvianLayingScheduleStore(restoredDatabase)
                    .ReadAsync("farm-test", hen.Id);
                Assert.Equal(new SimulationTime(5072), restoredLayingSchedule.Schedule.NextLayAt);
                Assert.Equal(1, restoredLayingSchedule.Schedule.EggsLaid);
                Assert.Equal(2, restoredLayingSchedule.Schedule.AttemptsSkipped);
                Assert.Equal(3, (await new SqliteAvianLayingScheduleStore(restoredDatabase)
                    .ReadAttemptsAsync("farm-test", hen.Id)).Count);
                var restoredMatingHistory = await new SqliteAvianMatingStore(restoredDatabase)
                    .ReadByDamAsync("farm-test", hen.Id);
                Assert.Single(restoredMatingHistory);
                Assert.Equal(mating.MatingId, restoredMatingHistory[0].MatingId);
                var restoredEggProduction = await new SqliteAnimalProductionStore(restoredDatabase)
                    .ReadByAnimalAsync(hen.Id);
                Assert.Single(restoredEggProduction);
                Assert.Equal(layingClutch.ClutchId.ToString("N"), restoredEggProduction[0].LotId);
                var restoredEggLot = await new SqliteProductionInventoryStore(restoredDatabase)
                    .GetLotAsync("farm-test", layingClutch.ClutchId.ToString("N"));
                Assert.Equal(1, restoredEggLot.QuantityAvailable);
                Assert.Empty(await new SqliteFarmStaffAssignmentStore(restoredDatabase)
                    .ReadActiveByFarmAsync("farm-test"));
                var restoredHorseTrainingWork = await new SqliteHorseTrainingStore(restoredDatabase)
                    .ReadStaffWorkByAssignmentAsync(horseTrainingAssignmentId);
                Assert.Equal(2, restoredHorseTrainingWork.Count);
                Assert.Equal(staffLinkedTraining.RecordId, restoredHorseTrainingWork[0].TrainingRecordId);
                Assert.Equal(laterStaffTraining.RecordId, restoredHorseTrainingWork[1].TrainingRecordId);
                Assert.Equal(80d, restoredHorseTrainingWork[0].StaffSkillLevel.Value);
                Assert.Equal(90d, restoredHorseTrainingWork[1].StaffSkillLevel.Value);
                var restoredRecovery = await new SqliteHorseTrainingRecoveryStore(restoredDatabase)
                    .ReadByTrainingSessionAsync(staffLinkedTraining.RecordId);
                Assert.Single(restoredRecovery);
                Assert.Equal(96d, restoredRecovery[0].HeartRateBpm.GetValueOrDefault());
                Assert.Equal(2, (await new SqliteFarmStaffAssignmentStore(restoredDatabase)
                    .ReadHistoryAsync(caretakerAssignmentId)).Count);
                Assert.Equal(25000m, await new SqliteFarmFinanceStore(restoredDatabase).GetBalanceAsync("farm-other"));
                Assert.Equal(2, (await new SqliteAnimalProductionStore(restoredDatabase)
                    .ReadByAnimalAsync(damId)).Count);
                Assert.Equal(2, (await new SqliteAnimalHealthStore(restoredDatabase)
                    .ReadConditionsByAnimalAsync(damId)).Count);
                var restoredGrowthTrends = await new SqliteAnimalHealthStore(restoredDatabase)
                    .ReadGrowthTrendsByAnimalAsync(dam);
                Assert.Single(restoredGrowthTrends);
                Assert.Equal(1.5, restoredGrowthTrends[0].AverageDailyGainKg, 6);
                Assert.Single(await new SqliteAnimalHealthStore(restoredDatabase)
                    .ReadObservationsByAnimalAsync(damId));
                Assert.Equal(1, (await new SqliteHorseCareerStore(restoredDatabase)
                    .GetCareerSummaryAsync(horse1.Id)).Starts);
                Assert.Equal("farm-other", await new SqliteAnimalOwnershipStore(restoredDatabase)
                    .GetCurrentOwnerAsync(calf.Id));
                Assert.Equal("farm-other", await new SqliteAnimalOwnershipStore(restoredDatabase)
                    .GetCurrentOwnerAsync(horse2.Id));
                Assert.NotNull(await new SqliteBuildingBlueprintStore(restoredDatabase)
                    .GetAsync("farm-test", blueprint.BlueprintId));
                var restoredBuildings = await new SqliteFarmBuildingStore(restoredDatabase)
                    .ReadByFarmAsync("farm-test");
                Assert.Single(restoredBuildings);
                Assert.Equal(82, restoredBuildings[0].StructuralCondition, 6);
                Assert.Equal(2, (await new SqliteFarmBuildingStore(restoredDatabase)
                    .ReadHistoryAsync(buildingInstanceId)).Count);
                Assert.Equal(107.75, await new SqliteFeedInventoryStore(restoredDatabase)
                    .GetAvailableAsync("farm-test", "alfalfa-hay"), 6);
                var restoredFeedStore = new SqliteAnimalFeedConsumptionStore(restoredDatabase);
                var restoredFeedHistory = await restoredFeedStore.ReadByAnimalAsync(damId.ToString());
                Assert.Equal(2, restoredFeedHistory.Count);
                var restoredRationLines = await restoredFeedStore.ReadRationLinesAsync(restoredFeedHistory[0].EventId);
                Assert.Single(restoredRationLines);
                Assert.Equal("alfalfa-hay", restoredRationLines[0].IngredientId);
                Assert.Equal(1.5, restoredRationLines[0].QuantityKgAsFed, 6);
                Assert.Equal(7.5, (await new SqliteProductionInventoryStore(restoredDatabase)
                    .GetLotAsync("farm-test", "milk-2026-001")).QuantityAvailable, 6);
                Assert.Single(await new SqliteProductionInventoryStore(restoredDatabase)
                    .ReadSalesByLotAsync("farm-test", "milk-2026-001"));

                var saveSlots = new SqliteSaveSlotManager(database, saveDirectory, "0.1.0");
                var slotInfo = await saveSlots.SaveAsync("main-save", "Main Farm — Day 1");
                Assert.Equal("main-save", slotInfo.SlotId);
                Assert.Equal("Main Farm — Day 1", slotInfo.DisplayName);
                Assert.Equal(28, slotInfo.SchemaMigrationCount);
                Assert.Single(await saveSlots.ListSlotsAsync());
                var restoredSlotInfo = await new SqliteSaveSlotManager(restoredDatabase, saveDirectory)
                    .RestoreAsync("main-save");
                Assert.Equal(slotInfo.SlotId, restoredSlotInfo.SlotId);
                Assert.Equal(164150m, await new SqliteFarmFinanceStore(restoredDatabase)
                    .GetBalanceAsync("farm-test"));
                Assert.Equal(7.5, (await new SqliteProductionInventoryStore(restoredDatabase)
                    .GetLotAsync("farm-test", "milk-2026-001")).QuantityAvailable, 6);
                await Assert.ThrowsAsync<ArgumentException>(() =>
                    saveSlots.SaveAsync("../escape", "Invalid Slot"));
                await saveSlots.DeleteAsync("main-save");
                Assert.Empty(await saveSlots.ListSlotsAsync());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
                if (File.Exists(backupPath)) File.Delete(backupPath);
                if (File.Exists(restorePath)) File.Delete(restorePath);
                if (Directory.Exists(saveDirectory)) Directory.Delete(saveDirectory, true);
            }
        }
    }
}
