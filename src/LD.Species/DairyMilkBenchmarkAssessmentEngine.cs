using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class DairyMilkBenchmarkAssessment
    {
        public AnimalId CowId { get; }
        public int LactationNumber { get; }
        public long DayInMilk { get; }
        public double MeasuredYieldKg { get; }
        public double ReferenceYieldKg { get; }
        public double DifferenceFromReferenceKg { get; }
        public double PercentOfReference { get; }
        public string PopulationScope { get; }

        internal DairyMilkBenchmarkAssessment(AnimalId cowId, int lactationNumber,
            long dayInMilk, double measured, double reference, string scope)
        {
            CowId = cowId;
            LactationNumber = lactationNumber;
            DayInMilk = dayInMilk;
            MeasuredYieldKg = measured;
            ReferenceYieldKg = reference;
            DifferenceFromReferenceKg = measured - reference;
            PercentOfReference = measured / reference * 100d;
            PopulationScope = scope;
        }
    }

    /// <summary>
    /// Compares a measured Holstein yield with exact-day peer-reviewed population means.
    /// It is a descriptive benchmark, not a diagnosis or an Indonesian herd production target.
    /// </summary>
    public sealed class DairyMilkBenchmarkAssessmentEngine
    {
        public DairyMilkBenchmarkAssessment Assess(AnimalIdentity cow, int lactationNumber,
            long dayInMilk, double measuredYieldKg, SpeciesBiologyProfile profile)
        {
            if (cow == null) throw new ArgumentNullException(nameof(cow));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (cow.SpeciesCode != "cattle" || cow.Sex != AnimalSex.Female)
                throw new InvalidOperationException("Milk benchmark applies only to female cattle.");
            if (!string.Equals(cow.BreedId, "holstein", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("This benchmark is scoped to Holstein cows only.");
            if (lactationNumber < 1) throw new ArgumentOutOfRangeException(nameof(lactationNumber));
            if (dayInMilk < 0) throw new ArgumentOutOfRangeException(nameof(dayInMilk));
            if (double.IsNaN(measuredYieldKg) || double.IsInfinity(measuredYieldKg) || measuredYieldKg <= 0)
                throw new ArgumentOutOfRangeException(nameof(measuredYieldKg));

            string yieldCode;
            string scope;
            if (lactationNumber == 1 && dayInMilk == 15)
            {
                yieldCode = "holstein_parity1_day15_yield_kg";
                scope = "US Holstein first parity, 305-day lactations, calvings 1997–2003";
            }
            else if (lactationNumber == 1 && dayInMilk == 94)
            {
                yieldCode = "holstein_parity1_peak_yield_kg";
                scope = "US Holstein first parity, 305-day lactations, calvings 1997–2003";
            }
            else if (lactationNumber >= 3 && dayInMilk == 15)
            {
                yieldCode = "holstein_parity3plus_day15_yield_kg";
                scope = "US Holstein third and greater parity, 305-day lactations, calvings 1997–2003";
            }
            else if (lactationNumber >= 3 && dayInMilk == 51)
            {
                yieldCode = "holstein_parity3plus_peak_yield_kg";
                scope = "US Holstein third and greater parity, 305-day lactations, calvings 1997–2003";
            }
            else
            {
                return null;
            }

            if (!profile.TryGetParameter(yieldCode, out var reference) ||
                reference.EvidenceGrade != BiologicalEvidenceGrade.PeerReviewed)
                throw new InvalidOperationException("Peer-reviewed Holstein benchmark is missing or has an invalid evidence grade.");

            return new DairyMilkBenchmarkAssessment(cow.Id, lactationNumber,
                dayInMilk, measuredYieldKg, reference.Value, scope);
        }
    }
}