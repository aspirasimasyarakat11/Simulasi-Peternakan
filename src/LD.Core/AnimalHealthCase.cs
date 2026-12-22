using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    public enum HealthCaseStatus { Open = 0, Monitoring = 1, Resolved = 2, Closed = 3 }

    /// <summary>Longitudinal health case for one animal; diagnosis and treatment remain explicit records.</summary>
    public sealed class AnimalHealthCase
    {
        private readonly List<HealthObservation> _observations = new List<HealthObservation>();
        public Guid CaseId { get; }
        public AnimalId AnimalId { get; }
        public string CaseCode { get; }
        public SimulationTime OpenedAt { get; }
        public HealthCaseStatus Status { get; private set; }
        public string DiagnosisCode { get; private set; }
        public SimulationTime? ResolvedAt { get; private set; }
        public IReadOnlyList<HealthObservation> Observations => _observations.AsReadOnly();

        public AnimalHealthCase(AnimalId animalId, string caseCode, SimulationTime openedAt)
        {
            if (string.IsNullOrWhiteSpace(caseCode))
                throw new ArgumentException("Case code is required.", nameof(caseCode));
            CaseId = Guid.NewGuid();
            AnimalId = animalId;
            CaseCode = caseCode.Trim().ToLowerInvariant();
            OpenedAt = openedAt;
            Status = HealthCaseStatus.Open;
        }

        public void AddObservation(HealthObservation observation)
        {
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            if (observation.AnimalId != AnimalId)
                throw new InvalidOperationException("Observation belongs to a different animal.");
            if (Status == HealthCaseStatus.Resolved || Status == HealthCaseStatus.Closed)
                throw new InvalidOperationException("Cannot add observations to a resolved case.");
            if (_observations.Any(x => x.ObservationId == observation.ObservationId))
                throw new InvalidOperationException("Observation is already recorded.");
            _observations.Add(observation);
        }

        public void SetDiagnosis(string diagnosisCode)
        {
            if (Status == HealthCaseStatus.Resolved || Status == HealthCaseStatus.Closed)
                throw new InvalidOperationException("Cannot change diagnosis on a resolved case.");
            if (string.IsNullOrWhiteSpace(diagnosisCode))
                throw new ArgumentException("Diagnosis code is required.", nameof(diagnosisCode));
            DiagnosisCode = diagnosisCode.Trim().ToLowerInvariant();
            Status = HealthCaseStatus.Monitoring;
        }

        public void Resolve(SimulationTime resolvedAt)
        {
            if (Status == HealthCaseStatus.Resolved || Status == HealthCaseStatus.Closed)
                throw new InvalidOperationException("Health case is already resolved.");
            if (resolvedAt.CompareTo(OpenedAt) < 0)
                throw new ArgumentException("Resolution cannot predate case opening.", nameof(resolvedAt));
            Status = HealthCaseStatus.Resolved;
            ResolvedAt = resolvedAt;
        }

        public void Close()
        {
            if (Status != HealthCaseStatus.Resolved)
                throw new InvalidOperationException("Only a resolved case can be closed.");
            Status = HealthCaseStatus.Closed;
        }
    }
}