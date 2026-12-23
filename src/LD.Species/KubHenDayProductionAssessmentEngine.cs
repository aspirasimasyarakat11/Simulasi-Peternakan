using System;
using System.Collections.Generic;
using System.Linq;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public enum KubHenDayProductionStatus
    {
        BelowReference = 0,
        WithinReference = 1,
        AboveReference = 2
    }

    /// <summary>Measured KUB-1 flock egg output compared with the published hen-day range.</summary>
    public sealed class KubHenDayProductionAssessment
    {
        public int FlockHenCount { get; }
        public long PeriodDays { get; }
        public long ObservedHenDays { get; }
        public int EggRecordCount { get; }
        public double EggsProduced { get; }
        public double ActualHenDayPercent { get; }
        public double ReferenceMinimumPercent { get; }
        public double ReferenceMaximumPercent { get; }
        public double ReferenceAveragePercent { get; }
        public KubHenDayProductionStatus Status { get; }

        internal KubHenDayProductionAssessment(int henCount, long periodDays,
            long observedHenDays, int eggRecordCount, double eggsProduced,
            double actualPercent, double minimum, double maximum, double average)
        {
            FlockHenCount = henCount;
            PeriodDays = periodDays;
            ObservedHenDays = observedHenDays;
            EggRecordCount = eggRecordCount;
            EggsProduced = eggsProduced;
            ActualHenDayPercent = actualPercent;
            ReferenceMinimumPercent = minimum;
            ReferenceMaximumPercent = maximum;
            ReferenceAveragePercent = average;
            Status = actualPercent < minimum
                ? KubHenDayProductionStatus.BelowReference
                : actualPercent > maximum
                    ? KubHenDayProductionStatus.AboveReference
                    : KubHenDayProductionStatus.WithinReference;
        }
    }

    /// <summary>
    /// Aggregates actual egg production from individual KUB-1 hen ledgers. observedHenDays
    /// is supplied by the caller from the flock's live-animal exposure records, so birds
    /// entering/leaving during the period need not be treated as present for the whole window.
    /// Period end is exclusive.
    /// </summary>
    public sealed class KubHenDayProductionAssessmentEngine
    {
        public KubHenDayProductionAssessment Assess(IEnumerable<AnimalIdentity> flockHens,
            IEnumerable<AnimalProductionRecord> productionRecords, long observedHenDays,
            SimulationTime periodStart, SimulationTime periodEnd,
            SpeciesBiologyProfile chickenProfile)
        {
            if (flockHens == null) throw new ArgumentNullException(nameof(flockHens));
            if (productionRecords == null) throw new ArgumentNullException(nameof(productionRecords));
            if (chickenProfile == null) throw new ArgumentNullException(nameof(chickenProfile));
            if (chickenProfile.SpeciesCode != "chicken")
                throw new InvalidOperationException("A chicken biology profile is required.");

            long periodHours = periodEnd.TotalHours - periodStart.TotalHours;
            if (periodHours <= 0 || periodHours % 24 != 0)
                throw new ArgumentException("Production period must be a positive whole number of days.");
            long periodDays = periodHours / 24;

            var hens = flockHens.ToList();
            if (hens.Count == 0 || hens.Any(x => x == null))
                throw new ArgumentException("At least one non-null flock hen is required.", nameof(flockHens));
            if (hens.Any(x => x.SpeciesCode != "chicken" || x.Sex != AnimalSex.Female ||
                !string.Equals(x.BreedId, "kub-1", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("The flock must contain only female KUB-1 chickens.");
            var henIds = new HashSet<AnimalId>(hens.Select(x => x.Id));
            if (henIds.Count != hens.Count)
                throw new ArgumentException("Flock hen IDs must be unique.", nameof(flockHens));

            long maximumHenDays = checked((long)hens.Count * periodDays);
            if (observedHenDays <= 0 || observedHenDays > maximumHenDays)
                throw new ArgumentOutOfRangeException(nameof(observedHenDays),
                    "Observed hen-days must be positive and cannot exceed the flock's maximum exposure for this period.");

            var records = productionRecords.ToList();
            if (records.Any(x => x == null))
                throw new ArgumentException("Production records cannot contain null.", nameof(productionRecords));
            var inPeriod = records.Where(x => x.RecordedAt >= periodStart && x.RecordedAt < periodEnd).ToList();
            if (inPeriod.Any(x => x.OutputType != ProductionOutputType.Egg ||
                !string.Equals(x.UnitCode, "egg", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException("Only egg production records measured in eggs can be assessed.");
            if (inPeriod.Any(x => !henIds.Contains(x.AnimalId)))
                throw new InvalidOperationException("Every in-period egg record must belong to a hen in the assessed flock.");
            if (inPeriod.Select(x => x.RecordId).Distinct().Count() != inPeriod.Count)
                throw new InvalidOperationException("Duplicate egg production record IDs are not allowed.");

            var producingHenCount = inPeriod.Select(x => x.AnimalId).Distinct().Count();
            if (observedHenDays < producingHenCount)
                throw new ArgumentOutOfRangeException(nameof(observedHenDays),
                    "Observed hen-days cannot be lower than the number of hens with egg records.");

            var minimum = Required(chickenProfile, "kub_layer_hen_day_min_percent");
            var maximum = Required(chickenProfile, "kub_layer_hen_day_max_percent");
            var average = Required(chickenProfile, "kub_layer_hen_day_average_percent");
            if (minimum.Value < 0 || maximum.Value < minimum.Value || maximum.Value > 100 ||
                average.Value < minimum.Value || average.Value > maximum.Value)
                throw new InvalidOperationException("KUB-1 hen-day reference parameters are invalid.");

            double eggsProduced = inPeriod.Sum(x => x.Quantity);
            double henDayPercent = eggsProduced / observedHenDays * 100d;
            return new KubHenDayProductionAssessment(hens.Count, periodDays,
                observedHenDays, inPeriod.Count, eggsProduced, henDayPercent,
                minimum.Value, maximum.Value, average.Value);
        }

        private static SpeciesBiologyParameter Required(SpeciesBiologyProfile profile, string code)
        {
            if (!profile.TryGetParameter(code, out var parameter) ||
                parameter.UnitCode != "percent" ||
                (parameter.EvidenceGrade != BiologicalEvidenceGrade.GovernmentOrUniversity &&
                 parameter.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed))
                throw new InvalidOperationException("A sourced KUB-1 hen-day parameter is missing or invalid: " + code);
            return parameter;
        }
    }
}
