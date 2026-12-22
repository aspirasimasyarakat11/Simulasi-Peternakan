using System;
using LivestockDynasty.Core;

namespace LivestockDynasty.Species
{
    public sealed class HorseForageAssessment
    {
        public double TotalRationDryMatterKg { get; }
        public double ForageDryMatterKg { get; }
        public double ForagePercentOfRation { get; }
        public double ForagePercentOfBodyWeight { get; }
        public bool MeetsForageShare { get; }
        public bool MeetsMinimumRoughage { get; }
        public bool MeetsTypicalRoughageTarget { get; }

        internal HorseForageAssessment(double total, double forage, double forageShare,
            double bodyWeightShare, double minimumShare, double minimumBodyWeight,
            double typicalBodyWeight)
        {
            TotalRationDryMatterKg = total;
            ForageDryMatterKg = forage;
            ForagePercentOfRation = forageShare;
            ForagePercentOfBodyWeight = bodyWeightShare;
            MeetsForageShare = forageShare >= minimumShare;
            MeetsMinimumRoughage = bodyWeightShare >= minimumBodyWeight;
            MeetsTypicalRoughageTarget = bodyWeightShare >= typicalBodyWeight;
        }
    }

    /// <summary>Checks forage share and roughage intake using dry-matter quantities supplied by the ration.</summary>
    public sealed class HorseForageAssessmentEngine
    {
        public HorseForageAssessment Assess(double totalRationDryMatterKg,
            double forageDryMatterKg, double liveWeightKg, SpeciesBiologyProfile profile)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (profile.SpeciesCode != "horse" ||
                !profile.TryGetParameter("forage_minimum_percent_of_ration", out var minimumShare) ||
                !profile.TryGetParameter("roughage_minimum_percent_of_body_weight", out var minimumBodyWeight) ||
                !profile.TryGetParameter("roughage_typical_percent_of_body_weight", out var typicalBodyWeight))
                throw new InvalidOperationException("A complete horse forage profile is required.");
            ValidatePositive(totalRationDryMatterKg, nameof(totalRationDryMatterKg));
            ValidatePositive(forageDryMatterKg, nameof(forageDryMatterKg));
            ValidatePositive(liveWeightKg, nameof(liveWeightKg));
            if (forageDryMatterKg > totalRationDryMatterKg)
                throw new ArgumentOutOfRangeException(nameof(forageDryMatterKg),
                    "Forage dry matter cannot exceed total ration dry matter.");

            double forageShare = forageDryMatterKg / totalRationDryMatterKg * 100d;
            double bodyWeightShare = forageDryMatterKg / liveWeightKg * 100d;
            return new HorseForageAssessment(totalRationDryMatterKg, forageDryMatterKg,
                forageShare, bodyWeightShare, minimumShare.Value,
                minimumBodyWeight.Value, typicalBodyWeight.Value);
        }

        private static void ValidatePositive(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
                throw new ArgumentOutOfRangeException(name);
        }
    }
}