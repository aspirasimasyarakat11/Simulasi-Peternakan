using System;
using System.Collections.Generic;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// A validated, explainable care action proposed by a domain assessment.
    /// Signal values are normalized inputs from the relevant species/domain rules;
    /// this type does not infer biological risk or establish clinical thresholds.
    /// </summary>
    public sealed class AstraCareCandidate
    {
        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public string ActionCode { get; }
        public double WelfareRisk { get; }
        public double TimeUrgency { get; }
        public double EvidenceConfidence { get; }
        public string SourceAssessmentReference { get; }

        public AstraCareCandidate(AnimalId animalId, string speciesCode, string actionCode,
            double welfareRisk, double timeUrgency, double evidenceConfidence,
            string sourceAssessmentReference)
        {
            if (animalId.Value == Guid.Empty)
                throw new ArgumentException("A permanent animal identity is required.", nameof(animalId));
            SpeciesCode = NormalizeCode(speciesCode, nameof(speciesCode));
            ActionCode = NormalizeCode(actionCode, nameof(actionCode));
            ValidateSignal(welfareRisk, nameof(welfareRisk));
            ValidateSignal(timeUrgency, nameof(timeUrgency));
            ValidateSignal(evidenceConfidence, nameof(evidenceConfidence));
            if (string.IsNullOrWhiteSpace(sourceAssessmentReference))
                throw new ArgumentException("A source assessment reference is required.", nameof(sourceAssessmentReference));

            AnimalId = animalId;
            WelfareRisk = welfareRisk;
            TimeUrgency = timeUrgency;
            EvidenceConfidence = evidenceConfidence;
            SourceAssessmentReference = sourceAssessmentReference.Trim();
        }

        private static string NormalizeCode(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new ArgumentException("A non-empty code is required.", parameterName);
            return value.Trim().ToLowerInvariant();
        }

        private static void ValidateSignal(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 1)
                throw new ArgumentOutOfRangeException(parameterName, "Signals must be finite values from 0 through 1.");
        }
    }

    /// <summary>One candidate with its deterministic one-based position in the care queue.</summary>
    public sealed class AstraCarePriority
    {
        public int Position { get; }
        public AstraCareCandidate Candidate { get; }

        internal AstraCarePriority(int position, AstraCareCandidate candidate)
        {
            Position = position;
            Candidate = candidate ?? throw new ArgumentNullException(nameof(candidate));
        }
    }

    /// <summary>
    /// Deterministically orders proposed care actions. Welfare risk is the primary
    /// key, time urgency is secondary, and evidence confidence is tertiary.
    /// Exact ties are resolved by species, permanent animal ID, and action code.
    /// This engine ranks validated assessments; it does not diagnose or prescribe treatment.
    /// </summary>
    public sealed class AstraCarePriorityEngine
    {
        public IReadOnlyList<AstraCarePriority> Rank(IEnumerable<AstraCareCandidate> candidates)
        {
            if (candidates == null) throw new ArgumentNullException(nameof(candidates));

            var ordered = new List<AstraCareCandidate>();
            var uniqueKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (var candidate in candidates)
            {
                if (candidate == null)
                    throw new ArgumentException("Care candidate collections cannot contain null entries.", nameof(candidates));

                string key = candidate.AnimalId + "|" + candidate.ActionCode;
                if (!uniqueKeys.Add(key))
                    throw new ArgumentException("A care action may appear only once per animal and action code.", nameof(candidates));
                ordered.Add(candidate);
            }

            ordered.Sort(CompareCandidates);
            var result = new List<AstraCarePriority>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
                result.Add(new AstraCarePriority(i + 1, ordered[i]));
            return result.AsReadOnly();
        }

        private static int CompareCandidates(AstraCareCandidate left, AstraCareCandidate right)
        {
            int comparison = right.WelfareRisk.CompareTo(left.WelfareRisk);
            if (comparison != 0) return comparison;

            comparison = right.TimeUrgency.CompareTo(left.TimeUrgency);
            if (comparison != 0) return comparison;

            comparison = right.EvidenceConfidence.CompareTo(left.EvidenceConfidence);
            if (comparison != 0) return comparison;

            comparison = string.Compare(left.SpeciesCode, right.SpeciesCode, StringComparison.Ordinal);
            if (comparison != 0) return comparison;

            comparison = string.Compare(left.AnimalId.ToString(), right.AnimalId.ToString(), StringComparison.Ordinal);
            if (comparison != 0) return comparison;

            return string.Compare(left.ActionCode, right.ActionCode, StringComparison.Ordinal);
        }
    }
}
