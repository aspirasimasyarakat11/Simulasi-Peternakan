using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Species;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Durable, evidence-scoped nutrient requirement profile catalog.
    /// Records are insert-only by scope; changing a reviewed profile requires an explicit migration/review workflow.
    /// </summary>
    public sealed class SqliteSpeciesNutrientRequirementProfileStore
    {
        private readonly SqliteDatabase _database;

        public SqliteSpeciesNutrientRequirementProfileStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task AddAsync(SpeciesNutrientRequirementProfile profile,
            DateTimeOffset createdAtUtc, CancellationToken cancellationToken = default)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            var requirements = profile.Requirements;
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO species_nutrient_requirement_profiles
                (profile_id, species_code, breed_scope, animal_class, production_stage,
                 minimum_dry_matter_kg, maximum_dry_matter_kg, minimum_energy_mj,
                 minimum_crude_protein_grams, minimum_crude_fiber_grams, minimum_calcium_grams,
                 minimum_phosphorus_grams, source_title, source_uri, source_publisher,
                 population_scope, evidence_grade, review_status, created_at_utc)
                VALUES ($id, $species, $breed, $class, $stage, $minDm, $maxDm, $energy,
                 $protein, $fiber, $calcium, $phosphorus, $title, $uri, $publisher,
                 $population, $grade, $status, $created)";
            command.Parameters.AddWithValue("$id", requirements.ProfileId);
            command.Parameters.AddWithValue("$species", profile.SpeciesCode);
            command.Parameters.AddWithValue("$breed", profile.BreedScope);
            command.Parameters.AddWithValue("$class", profile.AnimalClass);
            command.Parameters.AddWithValue("$stage", profile.ProductionStage);
            command.Parameters.AddWithValue("$minDm", requirements.MinimumDryMatterKg);
            command.Parameters.AddWithValue("$maxDm", requirements.MaximumDryMatterKg);
            command.Parameters.AddWithValue("$energy", requirements.MinimumEnergyMj);
            command.Parameters.AddWithValue("$protein", requirements.MinimumCrudeProteinGrams);
            command.Parameters.AddWithValue("$fiber", requirements.MinimumCrudeFiberGrams);
            command.Parameters.AddWithValue("$calcium", requirements.MinimumCalciumGrams);
            command.Parameters.AddWithValue("$phosphorus", requirements.MinimumPhosphorusGrams);
            command.Parameters.AddWithValue("$title", profile.SourceTitle);
            command.Parameters.AddWithValue("$uri", profile.SourceUri);
            command.Parameters.AddWithValue("$publisher", profile.SourcePublisher);
            command.Parameters.AddWithValue("$population", profile.PopulationScope);
            command.Parameters.AddWithValue("$grade", (int)profile.EvidenceGrade);
            command.Parameters.AddWithValue("$status", profile.ReviewStatus);
            command.Parameters.AddWithValue("$created", createdAtUtc.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<SpeciesNutrientRequirementProfile>> ReadAllAsync(
            CancellationToken cancellationToken = default)
        {
            var profiles = new List<SpeciesNutrientRequirementProfile>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT profile_id, species_code, breed_scope, animal_class,
                production_stage, minimum_dry_matter_kg, maximum_dry_matter_kg, minimum_energy_mj,
                minimum_crude_protein_grams, minimum_crude_fiber_grams, minimum_calcium_grams,
                minimum_phosphorus_grams, source_title, source_uri, source_publisher,
                population_scope, evidence_grade, review_status
                FROM species_nutrient_requirement_profiles
                ORDER BY species_code, breed_scope, animal_class, production_stage";
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var requirements = new NutrientRequirements(reader.GetString(0),
                    reader.GetDouble(5), reader.GetDouble(6), reader.GetDouble(7),
                    reader.GetDouble(8), reader.GetDouble(9), reader.GetDouble(10), reader.GetDouble(11));
                profiles.Add(new SpeciesNutrientRequirementProfile(reader.GetString(1), reader.GetString(2),
                    reader.GetString(3), reader.GetString(4), requirements, reader.GetString(12),
                    reader.GetString(13), reader.GetString(14), reader.GetString(15),
                    (BiologicalEvidenceGrade)reader.GetInt32(16), reader.GetString(17)));
            }
            return profiles.AsReadOnly();
        }

        public async Task<SpeciesNutrientRequirementProfileCatalog> LoadCatalogAsync(
            CancellationToken cancellationToken = default)
        {
            var catalog = new SpeciesNutrientRequirementProfileCatalog();
            foreach (var profile in await ReadAllAsync(cancellationToken).ConfigureAwait(false))
                catalog.Add(profile);
            return catalog;
        }
    }
}