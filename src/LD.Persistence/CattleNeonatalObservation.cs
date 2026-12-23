using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Immutable observed neonatal data for one individually identified calf.
    /// Values are recorded as observations and are not clinical diagnoses.
    /// </summary>
    public sealed class CattleNeonatalObservation
    {
        public AnimalId CalfId { get; }
        public string FarmId { get; }
        public SimulationTime BirthAt { get; }
        public SimulationTime RecordedAt { get; }
        public double? BirthWeightKg { get; }
        public string VigorObservationCode { get; }
        public string CalvingAssistanceCode { get; }
        public SimulationTime? FirstStandingAt { get; }
        public SimulationTime? FirstColostrumAt { get; }
        public double? ColostrumVolumeMl { get; }
        public double? ColostrumBrixPercent { get; }
        public string Notes { get; }
        public DateTimeOffset CreatedAtUtc { get; }

        public CattleNeonatalObservation(AnimalId calfId, string farmId,
            SimulationTime birthAt, SimulationTime recordedAt, double? birthWeightKg,
            string vigorObservationCode, string calvingAssistanceCode,
            SimulationTime? firstStandingAt, SimulationTime? firstColostrumAt,
            double? colostrumVolumeMl, double? colostrumBrixPercent, string notes = null)
            : this(calfId, farmId, birthAt, recordedAt, birthWeightKg, vigorObservationCode,
                calvingAssistanceCode, firstStandingAt, firstColostrumAt, colostrumVolumeMl,
                colostrumBrixPercent, notes, DateTimeOffset.UtcNow)
        {
        }

        internal CattleNeonatalObservation(AnimalId calfId, string farmId,
            SimulationTime birthAt, SimulationTime recordedAt, double? birthWeightKg,
            string vigorObservationCode, string calvingAssistanceCode,
            SimulationTime? firstStandingAt, SimulationTime? firstColostrumAt,
            double? colostrumVolumeMl, double? colostrumBrixPercent, string notes,
            DateTimeOffset createdAtUtc)
        {
            if (calfId == default) throw new ArgumentException("Calf ID is required.", nameof(calfId));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (recordedAt < birthAt) throw new ArgumentException("Observation cannot predate calf birth.", nameof(recordedAt));
            if (birthWeightKg.HasValue && (double.IsNaN(birthWeightKg.Value) ||
                double.IsInfinity(birthWeightKg.Value) || birthWeightKg.Value <= 0))
                throw new ArgumentOutOfRangeException(nameof(birthWeightKg));
            if (vigorObservationCode != "alert" && vigorObservationCode != "weak_observed" &&
                vigorObservationCode != "unresponsive_observed" && vigorObservationCode != "not_assessed")
                throw new ArgumentException("Unsupported vigor observation code.", nameof(vigorObservationCode));
            if (calvingAssistanceCode != "none_reported" && calvingAssistanceCode != "assisted_reported" &&
                calvingAssistanceCode != "surgical_reported" && calvingAssistanceCode != "unknown")
                throw new ArgumentException("Unsupported calving assistance code.", nameof(calvingAssistanceCode));
            if (firstStandingAt.HasValue && firstStandingAt.Value < birthAt)
                throw new ArgumentException("First-standing time cannot predate birth.", nameof(firstStandingAt));
            if (firstColostrumAt.HasValue && firstColostrumAt.Value < birthAt)
                throw new ArgumentException("First-colostrum time cannot predate birth.", nameof(firstColostrumAt));
            if (colostrumVolumeMl.HasValue && (double.IsNaN(colostrumVolumeMl.Value) ||
                double.IsInfinity(colostrumVolumeMl.Value) || colostrumVolumeMl.Value < 0))
                throw new ArgumentOutOfRangeException(nameof(colostrumVolumeMl));
            if (colostrumBrixPercent.HasValue && (double.IsNaN(colostrumBrixPercent.Value) ||
                double.IsInfinity(colostrumBrixPercent.Value) || colostrumBrixPercent.Value < 0 ||
                colostrumBrixPercent.Value > 100))
                throw new ArgumentOutOfRangeException(nameof(colostrumBrixPercent));
            if (notes != null && notes.Length > 1000) throw new ArgumentOutOfRangeException(nameof(notes));

            CalfId = calfId;
            FarmId = farmId.Trim();
            BirthAt = birthAt;
            RecordedAt = recordedAt;
            BirthWeightKg = birthWeightKg;
            VigorObservationCode = vigorObservationCode;
            CalvingAssistanceCode = calvingAssistanceCode;
            FirstStandingAt = firstStandingAt;
            FirstColostrumAt = firstColostrumAt;
            ColostrumVolumeMl = colostrumVolumeMl;
            ColostrumBrixPercent = colostrumBrixPercent;
            Notes = notes;
            CreatedAtUtc = createdAtUtc;
        }
    }
}
