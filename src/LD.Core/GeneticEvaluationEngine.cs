using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    /// <summary>Calculates additive and configured dominance contributions from a genotype.</summary>
    public sealed class GeneticEvaluationEngine
    {
        public GeneticEvaluation Evaluate(GenotypeProfile genotype, IEnumerable<GeneticLocusRule> rules)
        {
            if (genotype == null) throw new ArgumentNullException(nameof(genotype));
            if (rules == null) throw new ArgumentNullException(nameof(rules));

            var totals = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var rule in rules)
            {
                if (rule == null) throw new ArgumentException("Rules cannot contain null entries.", nameof(rules));
                if (!string.Equals(rule.SpeciesCode, genotype.SpeciesCode, StringComparison.Ordinal))
                    throw new InvalidOperationException("Trait rule belongs to a different species.");
                var locus = genotype.GetLocus(rule.LocusId);
                double effect = rule.Evaluate(locus);
                totals.TryGetValue(rule.TraitId, out double current);
                totals[rule.TraitId] = current + effect;
            }
            if (totals.Count == 0) throw new ArgumentException("At least one matching genetic rule is required.", nameof(rules));
            return new GeneticEvaluation(genotype.AnimalId, genotype.SpeciesCode, totals);
        }
    }
}
