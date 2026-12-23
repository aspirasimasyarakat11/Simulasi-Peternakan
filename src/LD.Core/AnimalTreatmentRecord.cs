using System;
using System.Globalization;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// An immutable, costed care event for one animal. It records what the farm paid
    /// without prescribing medication, dosage, diagnosis, or clinical outcome.
    /// </summary>
    public sealed class AnimalTreatmentRecord
    {
        public Guid TreatmentId { get; }
        public AnimalId AnimalId { get; }
        public SimulationTime OccurredAt { get; }
        public string TreatmentCode { get; }
        public string Description { get; }
        public string MedicationOrService { get; }
        public string Provider { get; }
        public decimal Cost { get; }
        public string CurrencyCode { get; }
        public string OutcomeCode { get; }
        public string Notes { get; }

        public AnimalTreatmentRecord(AnimalId animalId, SimulationTime occurredAt,
            string treatmentCode, string description, decimal cost, string currencyCode,
            string medicationOrService = null, string provider = null,
            string outcomeCode = null, string notes = null)
            : this(Guid.NewGuid(), animalId, occurredAt, treatmentCode, description, cost,
                currencyCode, medicationOrService, provider, outcomeCode, notes)
        {
        }

        public AnimalTreatmentRecord(Guid treatmentId, AnimalId animalId, SimulationTime occurredAt,
            string treatmentCode, string description, decimal cost, string currencyCode,
            string medicationOrService = null, string provider = null,
            string outcomeCode = null, string notes = null)
        {
            if (treatmentId == Guid.Empty) throw new ArgumentException("Treatment ID is required.", nameof(treatmentId));
            if (string.IsNullOrWhiteSpace(treatmentCode)) throw new ArgumentException("Treatment code is required.", nameof(treatmentCode));
            if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Treatment description is required.", nameof(description));
            if (cost < 0) throw new ArgumentOutOfRangeException(nameof(cost), "Treatment cost cannot be negative.");
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3 ||
                !IsAsciiLetters(currencyCode.Trim()))
                throw new ArgumentException("Currency must be a three-letter code.", nameof(currencyCode));
            TreatmentId = treatmentId;
            AnimalId = animalId;
            OccurredAt = occurredAt;
            TreatmentCode = treatmentCode.Trim().ToLowerInvariant();
            Description = description.Trim();
            Cost = cost;
            CurrencyCode = currencyCode.Trim().ToUpperInvariant();
            MedicationOrService = CleanOptional(medicationOrService);
            Provider = CleanOptional(provider);
            OutcomeCode = CleanOptional(outcomeCode);
            Notes = CleanOptional(notes);
        }

        private static string CleanOptional(string value) => value == null ? null : value.Trim();
        private static bool IsAsciiLetters(string value)
        {
            foreach (var c in value)
                if (!((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))) return false;
            return true;
        }
    }
}