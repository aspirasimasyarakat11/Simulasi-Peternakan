using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Builds the numerator relationship matrix from known parent links.
    /// Unknown parents are treated as unrelated founders; results are therefore
    /// conditional on the pedigree completeness supplied by the caller.
    /// </summary>
    public sealed class PedigreeAnalyzer
    {
        public PedigreeAnalysis Analyze(IEnumerable<AnimalIdentity> animals)
        {
            if (animals == null) throw new ArgumentNullException(nameof(animals));
            var byId = new Dictionary<AnimalId, AnimalIdentity>();
            foreach (var animal in animals)
            {
                if (animal == null) throw new ArgumentException("Pedigree cannot contain null animals.", nameof(animals));
                if (!byId.TryAdd(animal.Id, animal))
                    throw new ArgumentException("Duplicate animal ID in pedigree: " + animal.Id, nameof(animals));
            }

            var ordered = byId.Values.OrderBy(a => a.BirthTime.TotalHours).ThenBy(a => a.Id.ToString(), StringComparer.Ordinal).ToList();
            var matrix = new Dictionary<string, double>();
            var inbreeding = new Dictionary<AnimalId, double>();

            foreach (var animal in ordered)
            {
                ValidateParentChronology(animal, byId);
                foreach (var other in ordered)
                {
                    if (other.BirthTime >= animal.BirthTime) break;
                    double value = 0.0;
                    if (animal.DamId.HasValue)
                        value += 0.5 * GetKnownRelationship(matrix, animal.DamId.Value, other.Id);
                    if (animal.SireId.HasValue)
                        value += 0.5 * GetKnownRelationship(matrix, animal.SireId.Value, other.Id);
                    matrix[PedigreeAnalysis.MakeKey(animal.Id, other.Id)] = value;
                }

                double f = 0.0;
                if (animal.DamId.HasValue && animal.SireId.HasValue)
                    f = 0.5 * GetKnownRelationship(matrix, animal.DamId.Value, animal.SireId.Value);
                inbreeding[animal.Id] = f;
                matrix[PedigreeAnalysis.MakeKey(animal.Id, animal.Id)] = 1.0 + f;
            }

            return new PedigreeAnalysis(matrix, inbreeding);
        }

        private static double GetKnownRelationship(Dictionary<string, double> matrix, AnimalId first, AnimalId second)
        {
            return matrix.TryGetValue(PedigreeAnalysis.MakeKey(first, second), out double value) ? value : 0.0;
        }

        private static void ValidateParentChronology(AnimalIdentity animal, Dictionary<AnimalId, AnimalIdentity> byId)
        {
            ValidateParent(animal, animal.DamId, "dam", byId);
            ValidateParent(animal, animal.SireId, "sire", byId);
        }

        private static void ValidateParent(AnimalIdentity child, AnimalId? parentId, string relation,
            Dictionary<AnimalId, AnimalIdentity> byId)
        {
            if (!parentId.HasValue || !byId.TryGetValue(parentId.Value, out var parent)) return;
            if (parent.BirthTime >= child.BirthTime)
                throw new InvalidOperationException("Known " + relation + " must be older than offspring " + child.Id + ".");
        }
    }
}
