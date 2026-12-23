using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// An explicit, explainable care assessment produced by a validated domain or species
    /// assessment. Scores are supplied by that assessment; this type does not derive
    /// biological thresholds or diagnose disease.
    /// </summary>
    public sealed class AstraCareAssessment
    {
        private readonly List<Guid> _sourceObservationIds;

        public AnimalId AnimalId { get; }
        public string SpeciesCode { get; }
        public string ActionCode { get; }
        public SimulationTime AssessedAt { get; }
        public double WelfareRisk { get; }
        public double TimeUrgency { get; }
        public double EvidenceConfidence { get; }
        public string AssessmentReference { get; }
        public IReadOnlyList<Guid> SourceObservationIds => _sourceObservationIds.AsReadOnly();

        public AstraCareAssessment(AnimalId animalId, string speciesCode, string actionCode,
            SimulationTime assessedAt, double welfareRisk, double timeUrgency,
            double evidenceConfidence, string assessmentReference,
            IEnumerable<Guid> sourceObservationIds)
        {
            if (animalId.Value == Guid.Empty)
                throw new ArgumentException("A permanent animal identity is required.", nameof(animalId));
            if (string.IsNullOrWhiteSpace(speciesCode))
                throw new ArgumentException("Species code is required.", nameof(speciesCode));
            if (string.IsNullOrWhiteSpace(actionCode))
                throw new ArgumentException("Action code is required.", nameof(actionCode));
            if (string.IsNullOrWhiteSpace(assessmentReference))
                throw new ArgumentException("Assessment reference is required.", nameof(assessmentReference));
            ValidateSignal(welfareRisk, nameof(welfareRisk));
            ValidateSignal(timeUrgency, nameof(timeUrgency));
            ValidateSignal(evidenceConfidence, nameof(evidenceConfidence));
            if (sourceObservationIds == null)
                throw new ArgumentNullException(nameof(sourceObservationIds));

            _sourceObservationIds = sourceObservationIds.ToList();
            if (_sourceObservationIds.Count == 0)
                throw new ArgumentException("At least one source observation is required.", nameof(sourceObservationIds));
            if (_sourceObservationIds.Any(x => x == Guid.Empty))
                throw new ArgumentException("Source observation IDs cannot be empty.", nameof(sourceObservationIds));
            if (_sourceObservationIds.Distinct().Count() != _sourceObservationIds.Count)
                throw new ArgumentException("Source observation IDs must be unique.", nameof(sourceObservationIds));

            AnimalId = animalId;
            SpeciesCode = speciesCode.Trim().ToLowerInvariant();
            ActionCode = actionCode.Trim().ToLowerInvariant();
            AssessedAt = assessedAt;
            WelfareRisk = welfareRisk;
            TimeUrgency = timeUrgency;
            EvidenceConfidence = evidenceConfidence;
            AssessmentReference = assessmentReference.Trim();
        }

        internal AstraCareCandidate ToCandidate(IReadOnlyDictionary<Guid, HealthObservation> observations)
        {
            foreach (var observationId in _sourceObservationIds)
            {
                if (!observations.TryGetValue(observationId, out var observation))
                    throw new InvalidOperationException("A care assessment references an observation that is not present in the supplied history.");
                if (observation.AnimalId != AnimalId)
                    throw new InvalidOperationException("A care assessment cannot use another animal's observation.");
                if (observation.ObservedAt > AssessedAt)
                    throw new InvalidOperationException("A care assessment cannot cite a future observation.");
            }

            return new AstraCareCandidate(AnimalId, SpeciesCode, ActionCode,
                WelfareRisk, TimeUrgency, EvidenceConfidence, AssessmentReference);
        }

        private static void ValidateSignal(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0 || value > 1)
                throw new ArgumentOutOfRangeException(parameterName, "Signals must be finite values from 0 through 1.");
        }
    }

    /// <summary>
    /// Bridges recorded animal-health observations and explicit domain assessments
    /// into Astra's deterministic care queue. It validates provenance and identity,
    /// but never derives a score, diagnosis, treatment, or biological threshold.
    /// </summary>
    public sealed class AstraCareAssessmentBridge
    {
        private readonly AstraCarePriorityEngine _priorityEngine;

        public AstraCareAssessmentBridge()
            : this(new AstraCarePriorityEngine())
        {
        }

        public AstraCareAssessmentBridge(AstraCarePriorityEngine priorityEngine)
        {
            _priorityEngine = priorityEngine ?? throw new ArgumentNullException(nameof(priorityEngine));
        }

        public IReadOnlyList<AstraCarePriority> BuildPriorityQueue(
            IEnumerable<AstraCareAssessment> assessments,
            IEnumerable<HealthObservation> healthHistory)
        {
            if (assessments == null) throw new ArgumentNullException(nameof(assessments));
            if (healthHistory == null) throw new ArgumentNullException(nameof(healthHistory));

            var observations = new Dictionary<Guid, HealthObservation>();
            foreach (var observation in healthHistory)
            {
                if (observation == null)
                    throw new ArgumentException("Health history cannot contain null observations.", nameof(healthHistory));
                if (!observations.TryAdd(observation.ObservationId, observation))
                    throw new ArgumentException("Health history contains a duplicate observation ID.", nameof(healthHistory));
            }

            var candidates = new List<AstraCareCandidate>();
            foreach (var assessment in assessments)
            {
                if (assessment == null)
                    throw new ArgumentException("Assessment collections cannot contain null entries.", nameof(assessments));
                candidates.Add(assessment.ToCandidate(observations));
            }

            return _priorityEngine.Rank(candidates);
        }
    }
}
