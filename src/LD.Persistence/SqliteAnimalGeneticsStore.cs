using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Persists inherited allele pairs separately from evaluated genetic merit.
    /// Genotypes and evaluation observations are append-only; current phenotype and
    /// body condition are stored by the animal health/condition repository.
    /// </summary>
    public sealed class SqliteAnimalGeneticsStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAnimalGeneticsStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task SaveGenotypeAsync(GenotypeProfile genotype,
            CancellationToken cancellationToken = default)
        {
            if (genotype == null) throw new ArgumentNullException(nameof(genotype));
            var loci = genotype.Loci.Values.OrderBy(x => x.LocusId, StringComparer.Ordinal).ToArray();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            await using (var exists = connection.CreateCommand())
            {
                exists.Transaction = (SqliteTransaction)transaction;
                exists.CommandText = "SELECT 1 FROM animal_genotype_loci WHERE animal_id = $animal LIMIT 1";
                exists.Parameters.AddWithValue("$animal", genotype.AnimalId.ToString());
                if (await exists.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) != null)
                    throw new InvalidOperationException("An inherited genotype is already recorded for this animal.");
            }

            foreach (var locus in loci)
            {
                await using var insert = connection.CreateCommand();
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_genotype_loci
                    (animal_id, species_code, locus_id, maternal_allele, paternal_allele, recorded_at_utc)
                    VALUES ($animal, $species, $locus, $maternal, $paternal, $created)";
                insert.Parameters.AddWithValue("$animal", genotype.AnimalId.ToString());
                insert.Parameters.AddWithValue("$species", genotype.SpeciesCode);
                insert.Parameters.AddWithValue("$locus", locus.LocusId);
                insert.Parameters.AddWithValue("$maternal", locus.MaternalAllele);
                insert.Parameters.AddWithValue("$paternal", locus.PaternalAllele);
                insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<GenotypeProfile> LoadGenotypeAsync(AnimalId animalId,
            CancellationToken cancellationToken = default)
        {
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT species_code, locus_id, maternal_allele, paternal_allele
                FROM animal_genotype_loci WHERE animal_id = $animal ORDER BY locus_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            string speciesCode = null;
            var loci = new List<LocusGenotype>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var rowSpecies = reader.GetString(0);
                if (speciesCode != null && !string.Equals(speciesCode, rowSpecies, StringComparison.Ordinal))
                    throw new InvalidOperationException("Genotype rows contain inconsistent species codes.");
                speciesCode = rowSpecies;
                loci.Add(new LocusGenotype(reader.GetString(1), reader.GetString(2), reader.GetString(3)));
            }
            return loci.Count == 0 ? null : new GenotypeProfile(animalId, speciesCode, loci);
        }

        /// <summary>
        /// Loads inherited genotype only when the requesting farm currently owns the animal.
        /// Genotype follows the animal on transfer; former owners cannot read it through this API.
        /// </summary>
        public async Task<GenotypeProfile> LoadGenotypeByAnimalAndFarmAsync(AnimalId animalId,
            string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT g.species_code, g.locus_id, g.maternal_allele, g.paternal_allele
                FROM animal_genotype_loci g
                INNER JOIN animal_current_ownership o ON o.animal_id = g.animal_id
                WHERE g.animal_id = $animal AND o.farm_id = $farm
                ORDER BY g.locus_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            string speciesCode = null;
            var loci = new List<LocusGenotype>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                var rowSpecies = reader.GetString(0);
                if (speciesCode != null && !string.Equals(speciesCode, rowSpecies, StringComparison.Ordinal))
                    throw new InvalidOperationException("Genotype rows contain inconsistent species codes.");
                speciesCode = rowSpecies;
                loci.Add(new LocusGenotype(reader.GetString(1), reader.GetString(2), reader.GetString(3)));
            }
            return loci.Count == 0 ? null : new GenotypeProfile(animalId, speciesCode, loci);
        }

        public async Task SaveEvaluationAsync(GeneticEvaluation evaluation, SimulationTime evaluatedAt,
            CancellationToken cancellationToken = default)
        {
            if (evaluation == null) throw new ArgumentNullException(nameof(evaluation));
            var traits = evaluation.TraitValues.OrderBy(x => x.Key, StringComparer.Ordinal).ToArray();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            foreach (var trait in traits)
            {
                await using var insert = connection.CreateCommand();
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_genetic_evaluations
                    (animal_id, species_code, simulation_hour, trait_id, trait_value, recorded_at_utc)
                    VALUES ($animal, $species, $hour, $trait, $value, $created)";
                insert.Parameters.AddWithValue("$animal", evaluation.AnimalId.ToString());
                insert.Parameters.AddWithValue("$species", evaluation.SpeciesCode);
                insert.Parameters.AddWithValue("$hour", evaluatedAt.TotalHours);
                insert.Parameters.AddWithValue("$trait", trait.Key);
                insert.Parameters.AddWithValue("$value", trait.Value);
                insert.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Reads genetic merit history only for the animal's current owning farm.
        /// Evaluation values remain estimates, not measured phenotype or production.
        /// </summary>
        public async Task<IReadOnlyList<PersistedGeneticEvaluation>> ReadEvaluationsByAnimalAndFarmAsync(
            AnimalId animalId, string farmId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var rows = new List<(long Hour, string Species, string Trait, double Value)>();
            await using (var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT e.simulation_hour, e.species_code, e.trait_id, e.trait_value
                    FROM animal_genetic_evaluations e
                    INNER JOIN animal_current_ownership o ON o.animal_id = e.animal_id
                    WHERE e.animal_id = $animal AND o.farm_id = $farm
                    ORDER BY e.simulation_hour, e.trait_id";
                command.Parameters.AddWithValue("$animal", animalId.ToString());
                command.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    rows.Add((reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetDouble(3)));
            }

            var result = new List<PersistedGeneticEvaluation>();
            foreach (var group in rows.GroupBy(x => x.Hour).OrderBy(x => x.Key))
            {
                string species = group.First().Species;
                if (group.Any(x => !string.Equals(x.Species, species, StringComparison.Ordinal)))
                    throw new InvalidOperationException("Genetic evaluation rows contain inconsistent species codes.");
                var traits = group.ToDictionary(x => x.Trait, x => x.Value, StringComparer.Ordinal);
                result.Add(new PersistedGeneticEvaluation(new SimulationTime(group.Key),
                    new GeneticEvaluation(animalId, species, traits)));
            }
            return result.AsReadOnly();
        }

        public async Task<IReadOnlyList<PersistedGeneticEvaluation>> ReadEvaluationsByAnimalAsync(
            AnimalId animalId, CancellationToken cancellationToken = default)
        {
            var rows = new List<(long Hour, string Species, string Trait, double Value)>();
            await using (var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false))
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT simulation_hour, species_code, trait_id, trait_value
                    FROM animal_genetic_evaluations WHERE animal_id = $animal
                    ORDER BY simulation_hour, trait_id";
                command.Parameters.AddWithValue("$animal", animalId.ToString());
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    rows.Add((reader.GetInt64(0), reader.GetString(1), reader.GetString(2), reader.GetDouble(3)));
            }

            var result = new List<PersistedGeneticEvaluation>();
            foreach (var group in rows.GroupBy(x => x.Hour).OrderBy(x => x.Key))
            {
                string species = group.First().Species;
                if (group.Any(x => !string.Equals(x.Species, species, StringComparison.Ordinal)))
                    throw new InvalidOperationException("Genetic evaluation rows contain inconsistent species codes.");
                var traits = group.ToDictionary(x => x.Trait, x => x.Value, StringComparer.Ordinal);
                result.Add(new PersistedGeneticEvaluation(new SimulationTime(group.Key),
                    new GeneticEvaluation(animalId, species, traits)));
            }
            return result.AsReadOnly();
        }
    }
}
