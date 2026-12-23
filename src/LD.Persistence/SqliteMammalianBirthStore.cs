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
    /// Atomically resolves a due mammalian gestation into individually identified
    /// offspring, inherited genotype records, ownership and a completed cycle.
    /// </summary>
    public sealed class SqliteMammalianBirthStore
    {
        private readonly SqliteDatabase _database;
        private readonly MammalianBirthService _birthService;

        public SqliteMammalianBirthStore(SqliteDatabase database,
            MammalianBirthService birthService = null)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _birthService = birthService ?? new MammalianBirthService();
        }

        public async Task<MammalianBirthRecord> DeliverAsync(string farmId, Guid cycleId,
            string offspringBreedId, IEnumerable<AnimalSex> offspringSexes, SimulationTime at,
            IAlleleRandomSource random, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (cycleId == Guid.Empty) throw new ArgumentException("Cycle ID cannot be empty.", nameof(cycleId));
            if (string.IsNullOrWhiteSpace(offspringBreedId))
                throw new ArgumentException("Offspring breed ID is required.", nameof(offspringBreedId));
            if (offspringSexes == null) throw new ArgumentNullException(nameof(offspringSexes));
            if (random == null) throw new ArgumentNullException(nameof(random));
            var sexes = offspringSexes.ToArray();

            await using var connection = await _database.OpenConnectionAsync(cancellationToken)
                .ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken)
                .ConfigureAwait(false);

            var cycleData = await ReadCycleAsync(connection, (SqliteTransaction)transaction,
                farmId.Trim(), cycleId, cancellationToken).ConfigureAwait(false);
            if (cycleData.Status != ReproductiveCycleStatus.InProgress)
                throw new InvalidOperationException("Only an active gestation cycle can be delivered.");
            if (!cycleData.SireId.HasValue)
                throw new InvalidOperationException("Gestation cycle has no recorded sire.");

            long durationHours = cycleData.DueHour - cycleData.StartedHour;
            var cycle = new ReproductiveCycle(cycleData.CycleId, cycleData.DamId,
                cycleData.SpeciesCode, ReproductiveCycleType.Gestation,
                new SimulationTime(cycleData.StartedHour), durationHours,
                cycleData.ExpectedMinimum, cycleData.ExpectedMaximum, cycleData.SireId);

            var dam = await ReadParentAsync(connection, (SqliteTransaction)transaction,
                cycleData.DamId, farmId.Trim(), cancellationToken).ConfigureAwait(false);
            var sire = await ReadParentAsync(connection, (SqliteTransaction)transaction,
                cycleData.SireId.Value, farmId.Trim(), cancellationToken).ConfigureAwait(false);
            var damGenotype = await ReadGenotypeAsync(connection, (SqliteTransaction)transaction,
                dam.Id, cancellationToken).ConfigureAwait(false);
            var sireGenotype = await ReadGenotypeAsync(connection, (SqliteTransaction)transaction,
                sire.Id, cancellationToken).ConfigureAwait(false);

            var birth = _birthService.Deliver(cycle, dam, damGenotype, sire, sireGenotype,
                offspringBreedId.Trim(), sexes, at, random);

            if (birth.Offspring.Count != birth.OffspringGenotypes.Count)
                throw new InvalidOperationException("Offspring identity and genotype counts do not match.");

            for (int i = 0; i < birth.Offspring.Count; i++)
            {
                var offspring = birth.Offspring[i];
                var genotype = birth.OffspringGenotypes[i];
                ValidateOffspring(offspring, genotype, cycleData, farmId.Trim(), at);
                await InsertOffspringAsync(connection, (SqliteTransaction)transaction,
                    offspring, genotype, cancellationToken).ConfigureAwait(false);
            }

            long nextEligibleHour = checked(at.TotalHours + cycleData.RecoveryHours);
            await using (var complete = connection.CreateCommand())
            {
                complete.Transaction = (SqliteTransaction)transaction;
                complete.CommandText = @"UPDATE mammalian_reproductive_cycles
                    SET status = 2, outcome_reason = $outcome, ended_hour = $ended,
                        next_eligible_hour = $eligible
                    WHERE farm_id = $farm AND cycle_id = $id AND status = 1";
                complete.Parameters.AddWithValue("$outcome", "completed:" + birth.Offspring.Count);
                complete.Parameters.AddWithValue("$ended", at.TotalHours);
                complete.Parameters.AddWithValue("$eligible", nextEligibleHour);
                complete.Parameters.AddWithValue("$farm", farmId.Trim());
                complete.Parameters.AddWithValue("$id", cycleId.ToString("D"));
                int changed = await complete.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                if (changed != 1)
                    throw new InvalidOperationException("Gestation cycle was already transitioned or changed concurrently.");
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return birth;
        }

        private static async Task<CycleRow> ReadCycleAsync(SqliteConnection connection,
            SqliteTransaction transaction, string farmId, Guid cycleId,
            CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"SELECT cycle_id, dam_id, sire_id, species_code, cycle_type,
                started_hour, due_hour, expected_offspring_min, expected_offspring_max,
                recovery_hours, status FROM mammalian_reproductive_cycles
                WHERE farm_id = $farm AND cycle_id = $id";
            command.Parameters.AddWithValue("$farm", farmId);
            command.Parameters.AddWithValue("$id", cycleId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("Gestation cycle was not found for this farm.");
            AnimalId.TryParse(reader.GetString(1), out var damId);
            AnimalId? sireId = reader.IsDBNull(2) ? (AnimalId?)null :
                ParseAnimalId(reader.GetString(2));
            return new CycleRow(Guid.Parse(reader.GetString(0)), damId, sireId,
                reader.GetString(3), (ReproductiveCycleType)reader.GetInt32(4),
                reader.GetInt64(5), reader.GetInt64(6), reader.GetInt32(7),
                reader.GetInt32(8), reader.GetInt64(9),
                (ReproductiveCycleStatus)reader.GetInt32(10));
        }

        private static async Task<AnimalIdentity> ReadParentAsync(SqliteConnection connection,
            SqliteTransaction transaction, AnimalId animalId, string farmId,
            CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"SELECT a.animal_id, a.species_code, a.breed_id, a.farm_id,
                a.sex, a.birth_hour, a.dam_id, a.sire_id, a.birth_time_known, a.lifecycle_status
                FROM animals a
                INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
                WHERE a.animal_id = $animal AND o.farm_id = $farm";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            command.Parameters.AddWithValue("$farm", farmId);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                throw new InvalidOperationException("Both parents must currently belong to the gestation farm.");
            if ((AnimalLifecycleStatus)reader.GetInt32(9) != AnimalLifecycleStatus.Alive)
                throw new InvalidOperationException("Both gestation parents must still be alive.");
            AnimalId? damId = reader.IsDBNull(6) ? (AnimalId?)null : ParseAnimalId(reader.GetString(6));
            AnimalId? sireId = reader.IsDBNull(7) ? (AnimalId?)null : ParseAnimalId(reader.GetString(7));
            return new AnimalIdentity(ParseAnimalId(reader.GetString(0)), reader.GetString(1),
                reader.GetString(2), reader.GetString(3), (AnimalSex)reader.GetInt32(4),
                new SimulationTime(reader.GetInt64(5)), damId, sireId, reader.GetInt32(8) == 1);
        }

        private static async Task<GenotypeProfile> ReadGenotypeAsync(SqliteConnection connection,
            SqliteTransaction transaction, AnimalId animalId, CancellationToken cancellationToken)
        {
            await using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = @"SELECT species_code, locus_id, maternal_allele, paternal_allele
                FROM animal_genotype_loci WHERE animal_id = $animal ORDER BY locus_id";
            command.Parameters.AddWithValue("$animal", animalId.ToString());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            string species = null;
            var loci = new List<LocusGenotype>();
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                string rowSpecies = reader.GetString(0);
                if (species != null && !string.Equals(species, rowSpecies, StringComparison.Ordinal))
                    throw new InvalidOperationException("Parent genotype contains inconsistent species codes.");
                species = rowSpecies;
                loci.Add(new LocusGenotype(reader.GetString(1), reader.GetString(2), reader.GetString(3)));
            }
            if (loci.Count == 0)
                throw new InvalidOperationException("Both parents need a persisted genotype before mammalian birth.");
            return new GenotypeProfile(animalId, species, loci);
        }

        private static async Task InsertOffspringAsync(SqliteConnection connection,
            SqliteTransaction transaction, AnimalIdentity animal, GenotypeProfile genotype,
            CancellationToken cancellationToken)
        {
            await using (var insertAnimal = connection.CreateCommand())
            {
                insertAnimal.Transaction = transaction;
                insertAnimal.CommandText = @"INSERT INTO animals
                    (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id,
                     sire_id, created_at_utc, birth_time_known)
                    VALUES ($id, $species, $breed, $farm, $sex, $birth, $dam,
                     $sire, $created, 1)";
                insertAnimal.Parameters.AddWithValue("$id", animal.Id.ToString());
                insertAnimal.Parameters.AddWithValue("$species", animal.SpeciesCode);
                insertAnimal.Parameters.AddWithValue("$breed", animal.BreedId);
                insertAnimal.Parameters.AddWithValue("$farm", animal.FarmId);
                insertAnimal.Parameters.AddWithValue("$sex", (int)animal.Sex);
                insertAnimal.Parameters.AddWithValue("$birth", animal.BirthTime.TotalHours);
                insertAnimal.Parameters.AddWithValue("$dam", animal.DamId.Value.ToString());
                insertAnimal.Parameters.AddWithValue("$sire", animal.SireId.Value.ToString());
                insertAnimal.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insertAnimal.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var ownership = connection.CreateCommand())
            {
                ownership.Transaction = transaction;
                ownership.CommandText = @"INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, $farm)";
                ownership.Parameters.AddWithValue("$animal", animal.Id.ToString());
                ownership.Parameters.AddWithValue("$farm", animal.FarmId);
                await ownership.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var locus in genotype.Loci.Values.OrderBy(x => x.LocusId, StringComparer.Ordinal))
            {
                await using var insertLocus = connection.CreateCommand();
                insertLocus.Transaction = transaction;
                insertLocus.CommandText = @"INSERT INTO animal_genotype_loci
                    (animal_id, species_code, locus_id, maternal_allele, paternal_allele, recorded_at_utc)
                    VALUES ($animal, $species, $locus, $maternal, $paternal, $created)";
                insertLocus.Parameters.AddWithValue("$animal", genotype.AnimalId.ToString());
                insertLocus.Parameters.AddWithValue("$species", genotype.SpeciesCode);
                insertLocus.Parameters.AddWithValue("$locus", locus.LocusId);
                insertLocus.Parameters.AddWithValue("$maternal", locus.MaternalAllele);
                insertLocus.Parameters.AddWithValue("$paternal", locus.PaternalAllele);
                insertLocus.Parameters.AddWithValue("$created", DateTimeOffset.UtcNow.ToString("O"));
                await insertLocus.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        private static void ValidateOffspring(AnimalIdentity offspring, GenotypeProfile genotype,
            CycleRow cycle, string farmId, SimulationTime at)
        {
            if (offspring == null || genotype == null)
                throw new InvalidOperationException("Offspring identity and genotype are required.");
            if (offspring.FarmId != farmId || offspring.SpeciesCode != cycle.SpeciesCode ||
                offspring.DamId != cycle.DamId || offspring.SireId != cycle.SireId ||
                !offspring.BirthTimeKnown || offspring.BirthTime.TotalHours != at.TotalHours)
                throw new InvalidOperationException("Offspring identity does not match the gestation, farm or delivery time.");
            if (genotype.AnimalId != offspring.Id || genotype.SpeciesCode != offspring.SpeciesCode)
                throw new InvalidOperationException("Offspring genotype identity/species mismatch.");
        }

        private static AnimalId ParseAnimalId(string value)
        {
            if (!AnimalId.TryParse(value, out var id))
                throw new InvalidOperationException("Database contains an invalid animal identifier.");
            return id;
        }

        private sealed class CycleRow
        {
            public Guid CycleId { get; }
            public AnimalId DamId { get; }
            public AnimalId? SireId { get; }
            public string SpeciesCode { get; }
            public ReproductiveCycleType CycleType { get; }
            public long StartedHour { get; }
            public long DueHour { get; }
            public int ExpectedMinimum { get; }
            public int ExpectedMaximum { get; }
            public long RecoveryHours { get; }
            public ReproductiveCycleStatus Status { get; }

            public CycleRow(Guid cycleId, AnimalId damId, AnimalId? sireId, string speciesCode,
                ReproductiveCycleType cycleType, long startedHour, long dueHour,
                int expectedMinimum, int expectedMaximum, long recoveryHours,
                ReproductiveCycleStatus status)
            {
                CycleId = cycleId;
                DamId = damId;
                SireId = sireId;
                SpeciesCode = speciesCode;
                CycleType = cycleType;
                StartedHour = startedHour;
                DueHour = dueHour;
                ExpectedMinimum = expectedMinimum;
                ExpectedMaximum = expectedMaximum;
                RecoveryHours = recoveryHours;
                Status = status;
            }
        }
    }
}
