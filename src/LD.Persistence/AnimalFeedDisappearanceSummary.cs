using System;

namespace LivestockDynasty.Persistence
{
    /// <summary>Persisted per-animal apparent feed-disappearance summary; not voluntary intake.</summary>
    public sealed class AnimalFeedDisappearanceSummary
    {
        public string EventId { get; }
        public string FarmId { get; }
        public string AnimalId { get; }
        public long SimulationHour { get; }
        public double TotalOfferedKgAsFed { get; }
        public double TotalRefusedKgAsFed { get; }
        public double TotalSpilledKgAsFed { get; }
        public double TotalApparentDisappearanceKgAsFed { get; }
        public double TotalApparentDryMatterDisappearanceKg { get; }
        public double TotalCrudeProteinDisappearedGrams { get; }
        public double TotalMetabolizableEnergyDisappearedMj { get; }
        public bool AllLossesMeasured { get; }
        public string ReferenceCode { get; }
        public DateTimeOffset RecordedAtUtc { get; }

        internal AnimalFeedDisappearanceSummary(string eventId, string farmId, string animalId,
            long simulationHour, double offered, double refused, double spilled, double disappearance,
            double dryMatter, double protein, double energy, bool allLossesMeasured,
            string referenceCode, DateTimeOffset recordedAtUtc)
        {
            EventId = eventId; FarmId = farmId; AnimalId = animalId;
            SimulationHour = simulationHour; TotalOfferedKgAsFed = offered;
            TotalRefusedKgAsFed = refused; TotalSpilledKgAsFed = spilled;
            TotalApparentDisappearanceKgAsFed = disappearance;
            TotalApparentDryMatterDisappearanceKg = dryMatter;
            TotalCrudeProteinDisappearedGrams = protein;
            TotalMetabolizableEnergyDisappearedMj = energy;
            AllLossesMeasured = allLossesMeasured;
            ReferenceCode = referenceCode; RecordedAtUtc = recordedAtUtc;
        }
    }
}
