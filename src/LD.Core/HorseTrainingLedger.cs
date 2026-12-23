using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    public enum HorseTrainingDiscipline
    {
        Groundwork = 0,
        Flatwork = 1,
        Jumping = 2,
        Trail = 3,
        Endurance = 4,
        RaceConditioning = 5,
        Rehabilitation = 6
    }

    public enum HorseTrainingIntensity
    {
        Light = 0,
        Moderate = 1,
        Heavy = 2
    }

    /// <summary>Immutable record of a completed, measured horse training session.</summary>
    public sealed class HorseTrainingSessionRecord
    {
        public Guid RecordId { get; }
        public AnimalId HorseId { get; }
        public SimulationTime StartedAt { get; }
        public SimulationTime EndedAt { get; }
        public HorseTrainingDiscipline Discipline { get; }
        public HorseTrainingIntensity Intensity { get; }
        public double DurationMinutes { get; }
        public double? DistanceKm { get; }
        public double? AverageHeartRateBpm { get; }
        public Guid? TrainerStaffId { get; }
        public string Notes { get; }

        internal HorseTrainingSessionRecord(AnimalId horseId, SimulationTime startedAt,
            SimulationTime endedAt, HorseTrainingDiscipline discipline,
            HorseTrainingIntensity intensity, double? distanceKm,
            double? averageHeartRateBpm, Guid? trainerStaffId, string notes)
        {
            RecordId = Guid.NewGuid();
            HorseId = horseId;
            StartedAt = startedAt;
            EndedAt = endedAt;
            Discipline = discipline;
            Intensity = intensity;
            DurationMinutes = (endedAt.TotalHours - startedAt.TotalHours) * 60d;
            DistanceKm = distanceKm;
            AverageHeartRateBpm = averageHeartRateBpm;
            TrainerStaffId = trainerStaffId;
            Notes = notes;
        }
    }

    /// <summary>Append-only in-memory training history for one horse.</summary>
    public sealed class HorseTrainingLedger
    {
        private readonly List<HorseTrainingSessionRecord> _records =
            new List<HorseTrainingSessionRecord>();

        public AnimalId HorseId { get; }
        public IReadOnlyList<HorseTrainingSessionRecord> Records => _records.AsReadOnly();

        public HorseTrainingLedger(AnimalId horseId)
        {
            HorseId = horseId;
        }

        public void Append(HorseTrainingSessionRecord record)
        {
            if (record == null) throw new ArgumentNullException(nameof(record));
            if (record.HorseId != HorseId)
                throw new InvalidOperationException("Training record belongs to another horse.");
            if (_records.Any(x => x.RecordId == record.RecordId))
                throw new InvalidOperationException("Duplicate training record ID.");
            _records.Add(record);
        }
    }
}
