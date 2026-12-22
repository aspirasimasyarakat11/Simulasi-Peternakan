using System;

namespace LivestockDynasty.Core
{
    /// <summary>Species/breed-configured fertilization inputs; no universal biological constants are assumed.</summary>
    public sealed class AvianFertilityProfile
    {
        public string SpeciesCode { get; }
        public long SpermStorageWindowHours { get; }
        public double FertilizationProbability { get; }

        public AvianFertilityProfile(string speciesCode, long spermStorageWindowHours,
            double fertilizationProbability)
        {
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            speciesCode = speciesCode.Trim().ToLowerInvariant();
            if (speciesCode != "chicken" && speciesCode != "duck")
                throw new ArgumentException("Fertility profile supports chicken and duck only.", nameof(speciesCode));
            if (spermStorageWindowHours < 1) throw new ArgumentOutOfRangeException(nameof(spermStorageWindowHours));
            if (double.IsNaN(fertilizationProbability) || double.IsInfinity(fertilizationProbability) ||
                fertilizationProbability < 0 || fertilizationProbability > 1)
                throw new ArgumentOutOfRangeException(nameof(fertilizationProbability));
            SpeciesCode = speciesCode;
            SpermStorageWindowHours = spermStorageWindowHours;
            FertilizationProbability = fertilizationProbability;
        }
    }
}
