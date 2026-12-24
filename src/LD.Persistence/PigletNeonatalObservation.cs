using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Persistence
{
    /// <summary>
    /// Append-only, player-observed neonatal care snapshot for one piglet.
    /// Measurements and survival/fostering observations do not infer diagnoses or outcomes.
    /// </summary>
    public sealed class PigletNeonatalObservation
    {
        public AnimalId PigletId { get; }
        public AnimalId? NursingDamId { get; }
        public string FarmId { get; }
        public SimulationTime BirthAt { get; }
        public SimulationTime RecordedAt { get; }
        public double? BirthWeightKg { get; }
        public string VigorObservationCode { get; }
        public SimulationTime? FirstColostrumAt { get; }
        public double? ColostrumVolumeMl { get; }
        public double? ColostrumBrixPercent { get; }
        public string SurvivalObservationCode { get; }
        public string MortalityReason { get; }
        public string Notes { get; }
        public DateTimeOffset CreatedAtUtc { get; }

        public PigletNeonatalObservation(AnimalId pigletId, AnimalId? nursingDamId,
            string farmId, SimulationTime birthAt, SimulationTime recordedAt,
            double? birthWeightKg, string vigorObservationCode,
            SimulationTime? firstColostrumAt, double? colostrumVolumeMl,
            double? colostrumBrixPercent, string survivalObservationCode,
            string mortalityReason = null, string notes = null)
            : this(pigletId, nursingDamId, farmId, birthAt, recordedAt, birthWeightKg,
                vigorObservationCode, firstColostrumAt, colostrumVolumeMl,
                colostrumBrixPercent, survivalObservationCode, mortalityReason,
                notes, DateTimeOffset.UtcNow)
        {
        }

        internal PigletNeonatalObservation(AnimalId pigletId, AnimalId? nursingDamId,
            string farmId, SimulationTime birthAt, SimulationTime recordedAt,
            double? birthWeightKg, string vigorObservationCode,
            SimulationTime? firstColostrumAt, double? colostrumVolumeMl,
            double? colostrumBrixPercent, string survivalObservationCode,
            string mortalityReason, string notes, DateTimeOffset createdAtUtc)
        {
            if (pigletId == default) throw new ArgumentException("Piglet ID is required.", nameof(pigletId));
            if (nursingDamId.HasValue && nursingDamId.Value == default)
                throw new ArgumentException("Nursing dam ID cannot be empty.", nameof(nursingDamId));
            if (nursingDamId.HasValue && nursingDamId.Value == pigletId)
                throw new ArgumentException("A piglet cannot be its own nursing dam.", nameof(nursingDamId));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (recordedAt < birthAt) throw new ArgumentException("Observation cannot predate piglet birth.", nameof(recordedAt));
            if (birthWeightKg.HasValue && (!IsFinite(birthWeightKg.Value) || birthWeightKg.Value <= 0))
                throw new ArgumentOutOfRangeException(nameof(birthWeightKg));
            if (vigorObservationCode != "alert" && vigorObservationCode != "weak_observed" &&
                vigorObservationCode != "unresponsive_observed" && vigorObservationCode != "not_assessed")
                throw new ArgumentException("Unsupported vigor observation code.", nameof(vigorObservationCode));
            if (firstColostrumAt.HasValue && (firstColostrumAt.Value < birthAt || firstColostrumAt.Value > recordedAt))
                throw new ArgumentException("First-colostrum time must be between birth and observation time.", nameof(firstColostrumAt));
            if (colostrumVolumeMl.HasValue && (!IsFinite(colostrumVolumeMl.Value) || colostrumVolumeMl.Value < 0))
                throw new ArgumentOutOfRangeException(nameof(colostrumVolumeMl));
            if (colostrumBrixPercent.HasValue && (!IsFinite(colostrumBrixPercent.Value) ||
                colostrumBrixPercent.Value < 0 || colostrumBrixPercent.Value > 100))
                throw new ArgumentOutOfRangeException(nameof(colostrumBrixPercent));
            if (survivalObservationCode != "alive_observed" && survivalObservationCode != "deceased_observed" &&
                survivalObservationCode != "unknown")
                throw new ArgumentException("Unsupported survival observation code.", nameof(survivalObservationCode));
            if (survivalObservationCode == "deceased_observed" && string.IsNullOrWhiteSpace(mortalityReason))
                throw new ArgumentException("A recorded mortality reason is required for a deceased observation.", nameof(mortalityReason));
            if (survivalObservationCode != "deceased_observed" && !string.IsNullOrWhiteSpace(mortalityReason))
                throw new ArgumentException("Mortality reason is only valid for a deceased observation.", nameof(mortalityReason));
            if (mortalityReason != null && mortalityReason.Length > 500)
                throw new ArgumentOutOfRangeException(nameof(mortalityReason));
            if (notes != null && notes.Length > 1000) throw new ArgumentOutOfRangeException(nameof(notes));

            PigletId = pigletId;
            NursingDamId = nursingDamId;
            FarmId = farmId.Trim();
            BirthAt = birthAt;
            RecordedAt = recordedAt;
            BirthWeightKg = birthWeightKg;
            VigorObservationCode = vigorObservationCode;
            FirstColostrumAt = firstColostrumAt;
            ColostrumVolumeMl = colostrumVolumeMl;
            ColostrumBrixPercent = colostrumBrixPercent;
            SurvivalObservationCode = survivalObservationCode;
            MortalityReason = mortalityReason?.Trim();
            Notes = notes;
            CreatedAtUtc = createdAtUtc;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
