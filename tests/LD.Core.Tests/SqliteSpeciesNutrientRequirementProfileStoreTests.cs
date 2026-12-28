using System;
using System.IO;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;
using Xunit;

namespace LivestockDynasty.Tests
{
    public sealed class SqliteSpeciesNutrientRequirementProfileStoreTests
    {
        [Fact]
        public async Task ProfilesPersistWithEvidenceAndApprovalAndOnlyApprovedProfilesResolve()
        {
            string path = Path.GetTempFileName();
            try
            {
                string schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql")) +
                    Environment.NewLine +
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0040_species_nutrient_requirement_profiles.sql"));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(schema);
                var store = new SqliteSpeciesNutrientRequirementProfileStore(database);
                var profile = new SpeciesNutrientRequirementProfile("cattle", "Bali", "adult", "maintenance",
                    new NutrientRequirements("cattle-bali-adult-maintenance", 2, 3, 20, 400, 100, 10, 7),
                    "Synthetic test source", "https://example.org/test", "Test publisher",
                    "Synthetic test population", BiologicalEvidenceGrade.Preliminary, "approved");
                await store.AddAsync(profile, new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero));

                var loaded = await store.LoadCatalogAsync();
                Assert.True(loaded.TryFindApproved("cattle", "Bali", "adult", "maintenance", out var resolved));
                Assert.Equal("cattle-bali-adult-maintenance", resolved.Requirements.ProfileId);
                Assert.Equal("Synthetic test source", resolved.SourceTitle);
                Assert.Equal("Synthetic test population", resolved.PopulationScope);
                Assert.Equal(BiologicalEvidenceGrade.Preliminary, resolved.EvidenceGrade);
                await Assert.ThrowsAsync<SqliteException>(() => store.AddAsync(profile,
                    DateTimeOffset.UtcNow));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }

        [Fact]
        public async Task ResearchOnlyProfilePersistsButDoesNotResolveForGameplay()
        {
            string path = Path.GetTempFileName();
            try
            {
                string schema = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0001_core_schema.sql")) +
                    Environment.NewLine +
                    File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "0040_species_nutrient_requirement_profiles.sql"));
                var database = new SqliteDatabase("Data Source=" + path);
                await database.InitializeAsync(schema);
                var store = new SqliteSpeciesNutrientRequirementProfileStore(database);
                await store.AddAsync(new SpeciesNutrientRequirementProfile("goat", "Kacang", "adult", "maintenance",
                    new NutrientRequirements("goat-kacang-research", 1, 2, 10, 200, 50, 5, 3),
                    "Synthetic research source", "https://example.org/research", "Test publisher",
                    "Synthetic research population", BiologicalEvidenceGrade.Preliminary, "research"),
                    DateTimeOffset.UtcNow);

                var catalog = await store.LoadCatalogAsync();
                Assert.False(catalog.TryFindApproved("goat", "Kacang", "adult", "maintenance", out _));
                Assert.Single(await store.ReadAllAsync());
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}