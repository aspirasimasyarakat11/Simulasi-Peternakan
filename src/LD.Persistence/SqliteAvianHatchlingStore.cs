using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Atomically registers a newly hatched bird, its immutable inherited genotype,
    /// current farm ownership, and the egg's hatched lifecycle transition.
    /// </summary>
    public sealed class SqliteAvianHatchlingStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAvianHatchlingStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task SaveHatchlingAsync(string farmId, AvianHatchlingRecord hatchling,
            SimulationTime hatchedAt, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (hatchling == null) throw new ArgumentNullException(nameof(hatchling));

            var identity = hatchling.Identity;
            var genotype = hatchling.Genotype;
            var loci = genotype.Loci.Values.OrderBy(x => x.LocusId, StringComparer.Ordinal).ToArray();
            if (loci.Length == 0)
                throw new InvalidOperationException("A hatchling requires an inherited genotype with at least one locus.");
            if (identity.FarmId != farmId.Trim())
                throw new InvalidOperationException("Hatchling identity must belong to the target farm.");
            if (!identity.BirthTimeKnown || identity.BirthTime != hatchedAt)
                throw new InvalidOperationException("Hatchling birth time must be known and equal the hatch event time.");
            if (identity.DamId == null || identity.SireId == null)
                throw new InvalidOperationException("Hatchling must retain both parent identities.");
            if (identity.Id != genotype.AnimalId ||
                !string.Equals(identity.SpeciesCode, genotype.SpeciesCode, StringComparison.Ordinal))
                throw new InvalidOperationException("Hatchling genotype must match its identity.");

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

            string eggFarm;
            string eggDam;
            string eggSpecies;
            string eggSire;
            int eggStatus;
            long dueHour;
            long lastEventHour;
            await using (var readEgg = connection.CreateCommand())
            {
                readEgg.Transaction = (SqliteTransaction)transaction;
                readEgg.CommandText = @"SELECT farm_id, dam_id, species_code, sire_id,
                    status_code, due_hour, last_event_hour
                    FROM avian_eggs WHERE egg_id = $egg";
                readEgg.Parameters.AddWithValue("$egg", hatchling.EggId.ToString("D"));
                await using var reader = await readEgg.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Hatchling egg does not exist.");
                eggFarm = reader.GetString(0);
                eggDam = reader.GetString(1);
                eggSpecies = reader.GetString(2);
                eggSire = reader.IsDBNull(3) ? null : reader.GetString(3);
                eggStatus = reader.GetInt32(4);
                if (reader.IsDBNull(5)) throw new InvalidOperationException("Incubating egg has no due time.");
                dueHour = reader.GetInt64(5);
                lastEventHour = reader.GetInt64(6);
            }

            if (!string.Equals(eggFarm, farmId.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException("Egg does not belong to the target farm.");
            if (eggStatus != (int)AvianEggStatus.Incubating)
                throw new InvalidOperationException("Only an incubating egg can be committed as hatched.");
            if (hatchedAt.TotalHours < dueHour || hatchedAt.TotalHours < lastEventHour)
                throw new InvalidOperationException("Hatch time cannot precede the due time or latest egg event.");
            if (identity.DamId.Value.ToString() != eggDam ||
                identity.SireId.Value.ToString() != eggSire ||
                !string.Equals(identity.SpeciesCode, eggSpecies, StringComparison.Ordinal))
                throw new InvalidOperationException("Hatchling parentage and species must match the incubated egg.");

            await using (var breedCheck = connection.CreateCommand())
            {
                breedCheck.Transaction = (SqliteTransaction)transaction;
                breedCheck.CommandText = @"SELECT COUNT(*) FROM animals a
                    INNER JOIN animal_current_ownership o ON o.animal_id = a.animal_id
                    WHERE a.animal_id IN ($dam, $sire) AND a.species_code = $species
                      AND a.breed_id = $breed AND o.farm_id = $farm";
                breedCheck.Parameters.AddWithValue("$dam", identity.DamId.Value.ToString());
                breedCheck.Parameters.AddWithValue("$sire", identity.SireId.Value.ToString());
                breedCheck.Parameters.AddWithValue("$species", identity.SpeciesCode);
                breedCheck.Parameters.AddWithValue("$breed", identity.BreedId);
                breedCheck.Parameters.AddWithValue("$farm", farmId.Trim());
                if (Convert.ToInt64(await breedCheck.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) != 2)
                    throw new InvalidOperationException("Both parents must be currently owned by this farm and share the hatchling's registered breed.");
            }

            foreach (var parentId in new[] { identity.DamId.Value, identity.SireId.Value })
            {
                await using var parent = connection.CreateCommand();
                parent.Transaction = (SqliteTransaction)transaction;
                parent.CommandText = @"SELECT COUNT(*) FROM animal_genotype_loci
                    WHERE animal_id = $animal AND species_code = $species";
                parent.Parameters.AddWithValue("$animal", parentId.ToString());
                parent.Parameters.AddWithValue("$species", eggSpecies);
                if (Convert.ToInt64(await parent.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false)) == 0)
                    throw new InvalidOperationException("Both recorded parents must have persisted genotypes before hatching.");
            }

            var recordedAt = DateTimeOffset.UtcNow.ToString("O");
            await using (var insertAnimal = connection.CreateCommand())
            {
                insertAnimal.Transaction = (SqliteTransaction)transaction;
                insertAnimal.CommandText = @"INSERT INTO animals
                    (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, sire_id,
                     created_at_utc, birth_time_known)
                    VALUES ($id, $species, $breed, $farm, $sex, $birth, $dam, $sire, $created, 1)";
                insertAnimal.Parameters.AddWithValue("$id", identity.Id.ToString());
                insertAnimal.Parameters.AddWithValue("$species", identity.SpeciesCode);
                insertAnimal.Parameters.AddWithValue("$breed", identity.BreedId);
                insertAnimal.Parameters.AddWithValue("$farm", farmId.Trim());
                insertAnimal.Parameters.AddWithValue("$sex", (int)identity.Sex);
                insertAnimal.Parameters.AddWithValue("$birth", hatchedAt.TotalHours);
                insertAnimal.Parameters.AddWithValue("$dam", identity.DamId.Value.ToString());
                insertAnimal.Parameters.AddWithValue("$sire", identity.SireId.Value.ToString());
                insertAnimal.Parameters.AddWithValue("$created", recordedAt);
                await insertAnimal.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var ownership = connection.CreateCommand())
            {
                ownership.Transaction = (SqliteTransaction)transaction;
                ownership.CommandText = @"INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, $farm)";
                ownership.Parameters.AddWithValue("$animal", identity.Id.ToString());
                ownership.Parameters.AddWithValue("$farm", farmId.Trim());
                await ownership.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var locus in loci)
            {
                await using var insertLocus = connection.CreateCommand();
                insertLocus.Transaction = (SqliteTransaction)transaction;
                insertLocus.CommandText = @"INSERT INTO animal_genotype_loci
                    (animal_id, species_code, locus_id, maternal_allele, paternal_allele, recorded_at_utc)
                    VALUES ($animal, $species, $locus, $maternal, $paternal, $created)";
                insertLocus.Parameters.AddWithValue("$animal", identity.Id.ToString());
                insertLocus.Parameters.AddWithValue("$species", identity.SpeciesCode);
                insertLocus.Parameters.AddWithValue("$locus", locus.LocusId);
                insertLocus.Parameters.AddWithValue("$maternal", locus.MaternalAllele);
                insertLocus.Parameters.AddWithValue("$paternal", locus.PaternalAllele);
                insertLocus.Parameters.AddWithValue("$created", recordedAt);
                await insertLocus.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var updateEgg = connection.CreateCommand())
            {
                updateEgg.Transaction = (SqliteTransaction)transaction;
                updateEgg.CommandText = @"UPDATE avian_eggs SET status_code = $hatched,
                    hatchling_id = $hatchling, outcome_reason = 'Hatched',
                    last_event_hour = $event, updated_at_utc = $updated
                    WHERE egg_id = $egg AND farm_id = $farm AND status_code = $incubating
                      AND due_hour <= $event";
                updateEgg.Parameters.AddWithValue("$hatched", (int)AvianEggStatus.Hatched);
                updateEgg.Parameters.AddWithValue("$hatchling", identity.Id.ToString());
                updateEgg.Parameters.AddWithValue("$event", hatchedAt.TotalHours);
                updateEgg.Parameters.AddWithValue("$updated", recordedAt);
                updateEgg.Parameters.AddWithValue("$egg", hatchling.EggId.ToString("D"));
                updateEgg.Parameters.AddWithValue("$farm", farmId.Trim());
                updateEgg.Parameters.AddWithValue("$incubating", (int)AvianEggStatus.Incubating);
                if (await updateEgg.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Egg hatch transition did not update exactly one incubating egg.");
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
