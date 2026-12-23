using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using Microsoft.Data.Sqlite;

namespace LivestockDynasty.Persistence
{
    public sealed class PersistedAvianEgg
    {
        public Guid EggId { get; }
        public string FarmId { get; }
        public Guid ClutchId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public SimulationTime LaidAt { get; }
        public AnimalId? SireId { get; }
        public AvianEggStatus Status { get; }
        public SimulationTime? IncubationStartedAt { get; }
        public SimulationTime? DueAt { get; }
        public SimulationTime? LastCandledAt { get; }
        public bool? LastEmbryoViability { get; }
        public AnimalId? HatchlingId { get; }
        public string OutcomeReason { get; }
        public SimulationTime LastEventAt { get; }
        public DateTimeOffset CreatedAtUtc { get; }
        public DateTimeOffset UpdatedAtUtc { get; }

        internal PersistedAvianEgg(Guid eggId, string farmId, Guid clutchId,
            AnimalId damId, string speciesCode, SimulationTime laidAt,
            AnimalId? sireId, AvianEggStatus status, SimulationTime? incubationStartedAt,
            SimulationTime? dueAt, SimulationTime? lastCandledAt,
            bool? lastEmbryoViability, AnimalId? hatchlingId, string outcomeReason,
            SimulationTime lastEventAt, DateTimeOffset createdAtUtc,
            DateTimeOffset updatedAtUtc)
        {
            EggId = eggId;
            FarmId = farmId;
            ClutchId = clutchId;
            DamId = damId;
            SpeciesCode = speciesCode;
            LaidAt = laidAt;
            SireId = sireId;
            Status = status;
            IncubationStartedAt = incubationStartedAt;
            DueAt = dueAt;
            LastCandledAt = lastCandledAt;
            LastEmbryoViability = lastEmbryoViability;
            HatchlingId = hatchlingId;
            OutcomeReason = outcomeReason;
            LastEventAt = lastEventAt;
            CreatedAtUtc = createdAtUtc;
            UpdatedAtUtc = updatedAtUtc;
        }
    }

    public sealed class PersistedAvianEggClutch
    {
        public Guid ClutchId { get; }
        public string FarmId { get; }
        public AnimalId DamId { get; }
        public string SpeciesCode { get; }
        public SimulationTime StartedAt { get; }
        public DateTimeOffset CreatedAtUtc { get; }
        public IReadOnlyList<PersistedAvianEgg> Eggs { get; }

        internal PersistedAvianEggClutch(Guid clutchId, string farmId,
            AnimalId damId, string speciesCode, SimulationTime startedAt,
            DateTimeOffset createdAtUtc, IReadOnlyList<PersistedAvianEgg> eggs)
        {
            ClutchId = clutchId;
            FarmId = farmId;
            DamId = damId;
            SpeciesCode = speciesCode;
            StartedAt = startedAt;
            CreatedAtUtc = createdAtUtc;
            Eggs = eggs;
        }
    }

    public sealed class PersistedAvianEggEvent
    {
        public Guid EventId { get; }
        public string FarmId { get; }
        public Guid EggId { get; }
        public string EventCode { get; }
        public SimulationTime At { get; }
        public AvianEggStatus? PreviousStatus { get; }
        public AvianEggStatus NewStatus { get; }
        public AnimalId? SireId { get; }
        public SimulationTime? IncubationStartedAt { get; }
        public SimulationTime? DueAt { get; }
        public SimulationTime? LastCandledAt { get; }
        public bool? LastEmbryoViability { get; }
        public AnimalId? HatchlingId { get; }
        public string OutcomeReason { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        internal PersistedAvianEggEvent(Guid eventId, string farmId, Guid eggId,
            string eventCode, SimulationTime at, AvianEggStatus? previousStatus,
            AvianEggStatus newStatus, AnimalId? sireId,
            SimulationTime? incubationStartedAt, SimulationTime? dueAt,
            SimulationTime? lastCandledAt, bool? lastEmbryoViability,
            AnimalId? hatchlingId, string outcomeReason, DateTimeOffset recordedAtUtc)
        {
            EventId = eventId;
            FarmId = farmId;
            EggId = eggId;
            EventCode = eventCode;
            At = at;
            PreviousStatus = previousStatus;
            NewStatus = newStatus;
            SireId = sireId;
            IncubationStartedAt = incubationStartedAt;
            DueAt = dueAt;
            LastCandledAt = lastCandledAt;
            LastEmbryoViability = lastEmbryoViability;
            HatchlingId = hatchlingId;
            OutcomeReason = outcomeReason;
            RecordedAtUtc = recordedAtUtc;
        }
    }

    /// <summary>
    /// Persists chicken/duck clutches and individual egg state. SQLite triggers append
    /// immutable lifecycle events whenever an egg is created or changes state.
    /// </summary>
    public sealed class SqliteAvianEggStore
    {
        private readonly SqliteDatabase _database;

        public SqliteAvianEggStore(SqliteDatabase database)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
        }

        public async Task CreateClutchAsync(string farmId, AvianEggClutch clutch,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (clutch == null) throw new ArgumentNullException(nameof(clutch));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO avian_egg_clutches
                (clutch_id, farm_id, dam_id, species_code, started_hour, created_at_utc)
                VALUES ($clutch, $farm, $dam, $species, $started, $created)";
            command.Parameters.AddWithValue("$clutch", clutch.ClutchId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$dam", clutch.DamId.ToString());
            command.Parameters.AddWithValue("$species", clutch.SpeciesCode);
            command.Parameters.AddWithValue("$started", clutch.StartedAt.TotalHours);
            command.Parameters.AddWithValue("$created", UtcNow());
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task AppendEggAsync(string farmId, Guid clutchId, AvianEgg egg,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (clutchId == Guid.Empty) throw new ArgumentException("Clutch ID cannot be empty.", nameof(clutchId));
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (egg.Status != AvianEggStatus.Laid)
                throw new InvalidOperationException("A newly persisted egg must still be in the laid state.");

            var now = UtcNow();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"INSERT INTO avian_eggs
                (egg_id, farm_id, clutch_id, dam_id, species_code, laid_hour, sire_id,
                 status_code, incubation_started_hour, due_hour, last_candled_hour,
                 last_embryo_viability, hatchling_id, outcome_reason, last_event_hour,
                 created_at_utc, updated_at_utc)
                VALUES ($egg, $farm, $clutch, $dam, $species, $laid, NULL, 0, NULL, NULL,
                        NULL, NULL, NULL, NULL, $laid, $created, $created)";
            command.Parameters.AddWithValue("$egg", egg.EggId.ToString("D"));
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            command.Parameters.AddWithValue("$clutch", clutchId.ToString("D"));
            command.Parameters.AddWithValue("$dam", egg.DamId.ToString());
            command.Parameters.AddWithValue("$species", egg.SpeciesCode);
            command.Parameters.AddWithValue("$laid", egg.LaidAt.TotalHours);
            command.Parameters.AddWithValue("$created", now);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task SaveEggStateAsync(string farmId, AvianEgg egg,
            SimulationTime eventAt, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (eventAt < egg.LaidAt)
                throw new ArgumentOutOfRangeException(nameof(eventAt));

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            int oldStatus;
            long oldEventHour;
            string storedDamId;
            string storedSpeciesCode;
            long storedLaidHour;
            await using (var current = connection.CreateCommand())
            {
                current.Transaction = (SqliteTransaction)transaction;
                current.CommandText = @"SELECT status_code, last_event_hour, dam_id, species_code, laid_hour
                    FROM avian_eggs WHERE egg_id = $egg AND farm_id = $farm";
                current.Parameters.AddWithValue("$egg", egg.EggId.ToString("D"));
                current.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await current.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Avian egg does not exist in this farm.");
                oldStatus = reader.GetInt32(0);
                oldEventHour = reader.GetInt64(1);
                storedDamId = reader.GetString(2);
                storedSpeciesCode = reader.GetString(3);
                storedLaidHour = reader.GetInt64(4);
            }

            if (!string.Equals(storedDamId, egg.DamId.ToString(), StringComparison.Ordinal) ||
                !string.Equals(storedSpeciesCode, egg.SpeciesCode, StringComparison.Ordinal) ||
                storedLaidHour != egg.LaidAt.TotalHours)
                throw new InvalidOperationException("Egg state update cannot change its original dam, species, or laid time.");
            ValidateTransition((AvianEggStatus)oldStatus, egg.Status, eventAt, egg);
            if (eventAt.TotalHours < oldEventHour)
                throw new InvalidOperationException("Egg lifecycle event time cannot move backwards.");

            await using (var update = connection.CreateCommand())
            {
                update.Transaction = (SqliteTransaction)transaction;
                update.CommandText = @"UPDATE avian_eggs SET
                    sire_id = $sire, status_code = $status,
                    incubation_started_hour = $incubation, due_hour = $due,
                    last_candled_hour = $candled, last_embryo_viability = $viability,
                    hatchling_id = $hatchling, outcome_reason = $reason,
                    last_event_hour = $event, updated_at_utc = $updated
                    WHERE egg_id = $egg AND farm_id = $farm";
                update.Parameters.AddWithValue("$sire", egg.SireId.HasValue ? (object)egg.SireId.Value.ToString() : DBNull.Value);
                update.Parameters.AddWithValue("$status", (int)egg.Status);
                update.Parameters.AddWithValue("$incubation", egg.IncubationStartedAt.HasValue ? (object)egg.IncubationStartedAt.Value.TotalHours : DBNull.Value);
                update.Parameters.AddWithValue("$due", egg.DueAt.HasValue ? (object)egg.DueAt.Value.TotalHours : DBNull.Value);
                update.Parameters.AddWithValue("$candled", egg.LastCandledAt.HasValue ? (object)egg.LastCandledAt.Value.TotalHours : DBNull.Value);
                update.Parameters.AddWithValue("$viability", egg.LastEmbryoViability.HasValue ? (object)(egg.LastEmbryoViability.Value ? 1 : 0) : DBNull.Value);
                update.Parameters.AddWithValue("$hatchling", egg.HatchlingId.HasValue ? (object)egg.HatchlingId.Value.ToString() : DBNull.Value);
                update.Parameters.AddWithValue("$reason", (object)egg.OutcomeReason ?? DBNull.Value);
                update.Parameters.AddWithValue("$event", eventAt.TotalHours);
                update.Parameters.AddWithValue("$updated", UtcNow());
                update.Parameters.AddWithValue("$egg", egg.EggId.ToString("D"));
                update.Parameters.AddWithValue("$farm", farmId.Trim());
                if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Avian egg state update did not affect exactly one record.");
            }
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Atomically registers a hatchling identity and inherited genotype, then transitions
        /// the source egg to Hatched. Any failed insert or lifecycle trigger rolls back all writes.
        /// </summary>
        public async Task HatchWithHatchlingAsync(string farmId, AvianEgg egg,
            AnimalIdentity hatchling, GenotypeProfile genotype, SimulationTime eventAt,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (hatchling == null) throw new ArgumentNullException(nameof(hatchling));
            if (genotype == null) throw new ArgumentNullException(nameof(genotype));
            if (egg.Status != AvianEggStatus.Hatched || !egg.HatchlingId.HasValue ||
                !egg.DueAt.HasValue || !egg.SireId.HasValue ||
                !hatchling.DamId.HasValue || !hatchling.SireId.HasValue ||
                egg.HatchlingId.Value != hatchling.Id ||
                genotype.AnimalId != hatchling.Id ||
                !string.Equals(genotype.SpeciesCode, hatchling.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(hatchling.SpeciesCode, egg.SpeciesCode, StringComparison.Ordinal) ||
                !string.Equals(hatchling.FarmId, farmId.Trim(), StringComparison.Ordinal) ||
                hatchling.DamId.Value != egg.DamId || hatchling.SireId.Value != egg.SireId.Value ||
                !hatchling.BirthTimeKnown || hatchling.BirthTime != eventAt ||
                eventAt < egg.DueAt.Value)
                throw new InvalidOperationException("Hatchling identity and genotype must match the hatched egg, parents, farm, and hatch hour.");

            var loci = genotype.Loci.Values.OrderBy(x => x.LocusId, StringComparer.Ordinal).ToArray();
            if (loci.Length == 0)
                throw new InvalidOperationException("A hatchling requires at least one inherited genotype locus.");

            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            int oldStatus;
            long oldEventHour;
            string storedDamId;
            string storedSpeciesCode;
            long storedLaidHour;
            await using (var current = connection.CreateCommand())
            {
                current.Transaction = (SqliteTransaction)transaction;
                current.CommandText = @"SELECT status_code, last_event_hour, dam_id, species_code, laid_hour
                    FROM avian_eggs WHERE egg_id=$egg AND farm_id=$farm";
                current.Parameters.AddWithValue("$egg", egg.EggId.ToString("D"));
                current.Parameters.AddWithValue("$farm", farmId.Trim());
                await using var reader = await current.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    throw new InvalidOperationException("Avian egg does not exist in this farm.");
                oldStatus = reader.GetInt32(0);
                oldEventHour = reader.GetInt64(1);
                storedDamId = reader.GetString(2);
                storedSpeciesCode = reader.GetString(3);
                storedLaidHour = reader.GetInt64(4);
            }

            if (!string.Equals(storedDamId, egg.DamId.ToString(), StringComparison.Ordinal) ||
                !string.Equals(storedSpeciesCode, egg.SpeciesCode, StringComparison.Ordinal) ||
                storedLaidHour != egg.LaidAt.TotalHours)
                throw new InvalidOperationException("Egg state update cannot change its original dam, species, or laid time.");
            ValidateTransition((AvianEggStatus)oldStatus, egg.Status, eventAt, egg);
            if ((AvianEggStatus)oldStatus != AvianEggStatus.Incubating ||
                eventAt.TotalHours < oldEventHour)
                throw new InvalidOperationException("Only a chronological incubating egg can be atomically hatched.");

            await using (var animal = connection.CreateCommand())
            {
                animal.Transaction = (SqliteTransaction)transaction;
                animal.CommandText = @"INSERT INTO animals
                    (animal_id, species_code, breed_id, farm_id, sex, birth_hour, dam_id, sire_id,
                     created_at_utc, birth_time_known)
                    VALUES ($id, $species, $breed, $farm, $sex, $birth, $dam, $sire, $created, 1)";
                animal.Parameters.AddWithValue("$id", hatchling.Id.ToString());
                animal.Parameters.AddWithValue("$species", hatchling.SpeciesCode);
                animal.Parameters.AddWithValue("$breed", hatchling.BreedId);
                animal.Parameters.AddWithValue("$farm", hatchling.FarmId);
                animal.Parameters.AddWithValue("$sex", (int)hatchling.Sex);
                animal.Parameters.AddWithValue("$birth", hatchling.BirthTime.TotalHours);
                animal.Parameters.AddWithValue("$dam", hatchling.DamId.Value.ToString());
                animal.Parameters.AddWithValue("$sire", hatchling.SireId.Value.ToString());
                animal.Parameters.AddWithValue("$created", UtcNow());
                await animal.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var ownership = connection.CreateCommand())
            {
                ownership.Transaction = (SqliteTransaction)transaction;
                ownership.CommandText = @"INSERT INTO animal_current_ownership (animal_id, farm_id)
                    VALUES ($animal, $farm)";
                ownership.Parameters.AddWithValue("$animal", hatchling.Id.ToString());
                ownership.Parameters.AddWithValue("$farm", farmId.Trim());
                await ownership.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var locus in loci)
            {
                await using var insert = connection.CreateCommand();
                insert.Transaction = (SqliteTransaction)transaction;
                insert.CommandText = @"INSERT INTO animal_genotype_loci
                    (animal_id, species_code, locus_id, maternal_allele, paternal_allele, recorded_at_utc)
                    VALUES ($animal, $species, $locus, $maternal, $paternal, $recorded)";
                insert.Parameters.AddWithValue("$animal", hatchling.Id.ToString());
                insert.Parameters.AddWithValue("$species", genotype.SpeciesCode);
                insert.Parameters.AddWithValue("$locus", locus.LocusId);
                insert.Parameters.AddWithValue("$maternal", locus.MaternalAllele);
                insert.Parameters.AddWithValue("$paternal", locus.PaternalAllele);
                insert.Parameters.AddWithValue("$recorded", UtcNow());
                await insert.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            await using (var update = connection.CreateCommand())
            {
                update.Transaction = (SqliteTransaction)transaction;
                update.CommandText = @"UPDATE avian_eggs SET
                    sire_id=$sire, status_code=$status,
                    incubation_started_hour=$incubation, due_hour=$due,
                    last_candled_hour=$candled, last_embryo_viability=$viability,
                    hatchling_id=$hatchling, outcome_reason=$reason,
                    last_event_hour=$event, updated_at_utc=$updated
                    WHERE egg_id=$egg AND farm_id=$farm";
                update.Parameters.AddWithValue("$sire", egg.SireId.Value.ToString());
                update.Parameters.AddWithValue("$status", (int)egg.Status);
                update.Parameters.AddWithValue("$incubation", egg.IncubationStartedAt.Value.TotalHours);
                update.Parameters.AddWithValue("$due", egg.DueAt.Value.TotalHours);
                update.Parameters.AddWithValue("$candled", egg.LastCandledAt.HasValue ? (object)egg.LastCandledAt.Value.TotalHours : DBNull.Value);
                update.Parameters.AddWithValue("$viability", egg.LastEmbryoViability.HasValue ? (object)(egg.LastEmbryoViability.Value ? 1 : 0) : DBNull.Value);
                update.Parameters.AddWithValue("$hatchling", hatchling.Id.ToString());
                update.Parameters.AddWithValue("$reason", (object)egg.OutcomeReason ?? DBNull.Value);
                update.Parameters.AddWithValue("$event", eventAt.TotalHours);
                update.Parameters.AddWithValue("$updated", UtcNow());
                update.Parameters.AddWithValue("$egg", egg.EggId.ToString("D"));
                update.Parameters.AddWithValue("$farm", farmId.Trim());
                if (await update.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false) != 1)
                    throw new InvalidOperationException("Avian egg hatch update did not affect exactly one record.");
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<PersistedAvianEgg>> ReadByFarmAsync(string farmId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            var eggs = new List<PersistedAvianEgg>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT egg_id, farm_id, clutch_id, dam_id, species_code,
                laid_hour, sire_id, status_code, incubation_started_hour, due_hour,
                last_candled_hour, last_embryo_viability, hatchling_id, outcome_reason,
                last_event_hour, created_at_utc, updated_at_utc
                FROM avian_eggs WHERE farm_id=$farm ORDER BY laid_hour, egg_id";
            command.Parameters.AddWithValue("$farm", farmId.Trim());
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                eggs.Add(ReadEgg(reader));
            return eggs.AsReadOnly();
        }

        public async Task<PersistedAvianEggClutch> ReadClutchAsync(Guid clutchId,
            CancellationToken cancellationToken = default)
        {
            if (clutchId == Guid.Empty) throw new ArgumentException("Clutch ID cannot be empty.", nameof(clutchId));
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            string farmId;
            AnimalId damId;
            string speciesCode;
            SimulationTime startedAt;
            DateTimeOffset createdAt;
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT farm_id, dam_id, species_code, started_hour, created_at_utc
                    FROM avian_egg_clutches WHERE clutch_id = $clutch";
                command.Parameters.AddWithValue("$clutch", clutchId.ToString("D"));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false)) return null;
                farmId = reader.GetString(0);
                damId = ParseAnimalId(reader.GetString(1));
                speciesCode = reader.GetString(2);
                startedAt = new SimulationTime(reader.GetInt64(3));
                createdAt = ParseTimestamp(reader.GetString(4));
            }

            var eggs = new List<PersistedAvianEgg>();
            await using (var command = connection.CreateCommand())
            {
                command.CommandText = @"SELECT egg_id, farm_id, clutch_id, dam_id, species_code,
                    laid_hour, sire_id, status_code, incubation_started_hour, due_hour,
                    last_candled_hour, last_embryo_viability, hatchling_id, outcome_reason,
                    last_event_hour, created_at_utc, updated_at_utc
                    FROM avian_eggs WHERE clutch_id = $clutch ORDER BY laid_hour, egg_id";
                command.Parameters.AddWithValue("$clutch", clutchId.ToString("D"));
                await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                    eggs.Add(ReadEgg(reader));
            }
            return new PersistedAvianEggClutch(clutchId, farmId, damId, speciesCode,
                startedAt, createdAt, eggs.AsReadOnly());
        }

        public async Task<IReadOnlyList<PersistedAvianEggEvent>> ReadEggEventsAsync(Guid eggId,
            CancellationToken cancellationToken = default)
        {
            if (eggId == Guid.Empty) throw new ArgumentException("Egg ID cannot be empty.", nameof(eggId));
            var events = new List<PersistedAvianEggEvent>();
            await using var connection = await _database.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
            await using var command = connection.CreateCommand();
            command.CommandText = @"SELECT event_id, farm_id, egg_id, event_code, simulation_hour,
                previous_status, new_status, sire_id, incubation_started_hour, due_hour,
                last_candled_hour, last_embryo_viability, hatchling_id, outcome_reason, recorded_at_utc
                FROM avian_egg_events WHERE egg_id = $egg ORDER BY rowid";
            command.Parameters.AddWithValue("$egg", eggId.ToString("D"));
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                events.Add(ReadEvent(reader));
            return events.AsReadOnly();
        }

        private static void ValidateTransition(AvianEggStatus oldStatus,
            AvianEggStatus newStatus, SimulationTime eventAt, AvianEgg egg)
        {
            bool valid = (oldStatus == AvianEggStatus.Laid &&
                    (newStatus == AvianEggStatus.Fertilized || newStatus == AvianEggStatus.Infertile)) ||
                (oldStatus == AvianEggStatus.Fertilized && newStatus == AvianEggStatus.Incubating) ||
                (oldStatus == AvianEggStatus.Incubating &&
                    (newStatus == AvianEggStatus.Incubating || newStatus == AvianEggStatus.Hatched || newStatus == AvianEggStatus.Failed));
            if (!valid)
                throw new InvalidOperationException("Invalid avian egg lifecycle transition.");

            if (newStatus == AvianEggStatus.Incubating)
            {
                var expectedEventAt = oldStatus == AvianEggStatus.Fertilized
                    ? egg.IncubationStartedAt : egg.LastCandledAt;
                if (!expectedEventAt.HasValue || expectedEventAt.Value != eventAt)
                    throw new InvalidOperationException("Incubation and candling event times must match the egg state.");
            }
            if (newStatus == AvianEggStatus.Hatched &&
                (!egg.DueAt.HasValue || eventAt < egg.DueAt.Value))
                throw new InvalidOperationException("Egg cannot be persisted as hatched before due time.");
            if (newStatus == AvianEggStatus.Failed &&
                (!egg.IncubationStartedAt.HasValue || eventAt < egg.IncubationStartedAt.Value))
                throw new InvalidOperationException("Failed incubation event must follow incubation start.");
            if (newStatus == AvianEggStatus.Failed && egg.LastEmbryoViability == false &&
                (!egg.LastCandledAt.HasValue || eventAt != egg.LastCandledAt.Value))
                throw new InvalidOperationException("Non-viable candling failure must use the recorded candling time.");
        }

        private static PersistedAvianEgg ReadEgg(SqliteDataReader reader)
        {
            return new PersistedAvianEgg(Guid.Parse(reader.GetString(0)), reader.GetString(1),
                Guid.Parse(reader.GetString(2)), ParseAnimalId(reader.GetString(3)), reader.GetString(4),
                new SimulationTime(reader.GetInt64(5)),
                reader.IsDBNull(6) ? (AnimalId?)null : ParseAnimalId(reader.GetString(6)),
                (AvianEggStatus)reader.GetInt32(7),
                reader.IsDBNull(8) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(8)),
                reader.IsDBNull(9) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(9)),
                reader.IsDBNull(10) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(10)),
                reader.IsDBNull(11) ? (bool?)null : reader.GetInt32(11) == 1,
                reader.IsDBNull(12) ? (AnimalId?)null : ParseAnimalId(reader.GetString(12)),
                reader.IsDBNull(13) ? null : reader.GetString(13),
                new SimulationTime(reader.GetInt64(14)),
                ParseTimestamp(reader.GetString(15)), ParseTimestamp(reader.GetString(16)));
        }

        private static PersistedAvianEggEvent ReadEvent(SqliteDataReader reader)
        {
            return new PersistedAvianEggEvent(Guid.Parse(reader.GetString(0)), reader.GetString(1),
                Guid.Parse(reader.GetString(2)), reader.GetString(3), new SimulationTime(reader.GetInt64(4)),
                reader.IsDBNull(5) ? (AvianEggStatus?)null : (AvianEggStatus)reader.GetInt32(5),
                (AvianEggStatus)reader.GetInt32(6),
                reader.IsDBNull(7) ? (AnimalId?)null : ParseAnimalId(reader.GetString(7)),
                reader.IsDBNull(8) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(8)),
                reader.IsDBNull(9) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(9)),
                reader.IsDBNull(10) ? (SimulationTime?)null : new SimulationTime(reader.GetInt64(10)),
                reader.IsDBNull(11) ? (bool?)null : reader.GetInt32(11) == 1,
                reader.IsDBNull(12) ? (AnimalId?)null : ParseAnimalId(reader.GetString(12)),
                reader.IsDBNull(13) ? null : reader.GetString(13),
                ParseTimestamp(reader.GetString(14)));
        }

        private static AnimalId ParseAnimalId(string value)
        {
            if (!AnimalId.TryParse(value, out var id))
                throw new InvalidOperationException("Database contains an invalid animal identifier.");
            return id;
        }

        private static DateTimeOffset ParseTimestamp(string value) =>
            DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.None);

        private static string UtcNow() =>
            DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture);
    }
}
