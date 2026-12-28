using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteAnimalCareResourceStaffWorkStoreTests
    {
        [Fact]
        public async Task AppendsFarmScopedCareWorkAndEnforcesAssignmentCapacity()
        {
            string path = Path.GetTempFileName();
            try
            {
                string migrations = string.Join(Environment.NewLine,
                    Directory.GetFiles(AppContext.BaseDirectory, "*.sql")
                        .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal)
                        .Select(File.ReadAllText));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(migrations);
                const string farmId = "resource-care-farm";
                await new SqliteFarmStore(database).EnsureExistsAsync(farmId,
                    "Resource Care Farm", DateTimeOffset.UtcNow);

                Guid staffId = await new SqliteFarmStaffStore(database).HireAsync(
                    farmId, "Ayu", "animal_care", 100, 100m, 0);
                Guid assignmentId = await new SqliteFarmStaffAssignmentStore(database)
                    .AssignAsync(staffId, farmId, "animal_care", 0, speciesCode: "goat");

                var profile = new WaterRequirementProfile("goat", "reference-population",
                    "adult", "maintenance", 1, "Synthetic test fixture",
                    "https://example.org/water", "Test publisher",
                    "Synthetic test only; not husbandry guidance",
                    BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
                var assessment = new WaterProvisionAssessmentEngine().Assess("goat",
                    "reference-population", "adult", "maintenance", 5, 0, profile);
                var environmentProfile = new EnvironmentalRangeProfile("goat",
                    "reference-population", "adult", "maintenance", 10, 30, 30, 70,
                    "Synthetic environment fixture", "https://example.org/environment",
                    "Test publisher", "Synthetic test only; not husbandry guidance",
                    BiologicalEvidenceGrade.GovernmentOrUniversity, "approved");
                var environment = new EnvironmentalRangeAssessmentEngine().Assess("goat",
                    "reference-population", "adult", "maintenance", 20, 50, environmentProfile);
                var signals = new AnimalCareResourceSignalEngine().Combine(assessment, environment);
                var task = Assert.Single(new AnimalCareResourceTaskPlanner().BuildTasks(signals));

                var store = new SqliteAnimalCareResourceStaffWorkStore(database);
                Guid eventId = await store.AppendAsync(farmId, task, assignmentId,
                    new SimulationTime(2), 4, 1.5, "Water provision completed",
                    DateTimeOffset.Parse("2026-12-28T00:00:00Z"));
                var history = await store.GetByFarmAsync(farmId);
                var item = Assert.Single(history);
                Assert.Equal(eventId, item.WorkEventId);
                Assert.Equal(assignmentId, item.AssignmentId);
                Assert.Equal("goat", item.SpeciesCode);
                Assert.Equal("clean_water_shortfall", item.ReasonCode);
                Assert.Equal(5, item.AffectedAnimalCount);
                Assert.Equal(4, item.CompletedWorkUnits);
                Assert.Equal(1.5, item.HoursUsed);

                await Assert.ThrowsAsync<SqliteException>(() => store.AppendAsync(
                    farmId, task, assignmentId, new SimulationTime(2), 1, 0.6));
                Assert.Single(await store.GetByFarmAsync(farmId));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
