using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    /// <summary>Relationship and inbreeding coefficients calculated from the available pedigree.</summary>
    public sealed class PedigreeAnalysis
    {
        private readonly Dictionary<string, double> _relationships;
        private readonly Dictionary<AnimalId, double> _inbreeding;

        internal PedigreeAnalysis(Dictionary<string, double> relationships, Dictionary<AnimalId, double> inbreeding)
        {
            _relationships = relationships;
            _inbreeding = inbreeding;
        }

        public double GetRelationshipCoefficient(AnimalId first, AnimalId second)
        {
            string key = MakeKey(first, second);
            return _relationships.TryGetValue(key, out double value) ? value : 0.0;
        }

        public double GetInbreedingCoefficient(AnimalId animalId)
        {
            return _inbreeding.TryGetValue(animalId, out double value) ? value : 0.0;
        }

        internal static string MakeKey(AnimalId first, AnimalId second)
        {
            string a = first.ToString();
            string b = second.ToString();
            return string.CompareOrdinal(a, b) <= 0 ? a + "|" + b : b + "|" + a;
        }
    }
}
