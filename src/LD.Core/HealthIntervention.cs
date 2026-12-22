using System;

namespace LivestockDynasty.Core
{
    public enum HealthInterventionType
    {
        Vaccination = 0,
        Medication = 1,
        Procedure = 2,
        SupportiveCare = 3,
        DiagnosticTest = 4
    }

    /// <summary>Immutable record of a performed or planned health intervention.</summary>
    public sealed class HealthIntervention
    {
        public Guid InterventionId { get; }
        public AnimalId AnimalId { get; }
        public Guid? HealthCaseId { get; }
        public SimulationTime PerformedAt { get; }
        public HealthInterventionType Type { get; }
        public string ProtocolCode { get; }
        public string ProductCode { get; }
        public string DoseDescription { get; }
        public string Provider { get; }
        public SimulationTime? NextDueAt { get; }

        public HealthIntervention(AnimalId animalId, SimulationTime performedAt,
            HealthInterventionType type, string protocolCode, string productCode = null,
            string doseDescription = null, string provider = null,
            Guid? healthCaseId = null, SimulationTime? nextDueAt = null)
        {
            if (!Enum.IsDefined(typeof(HealthInterventionType), type))
                throw new ArgumentOutOfRangeException(nameof(type));
            if (string.IsNullOrWhiteSpace(protocolCode))
                throw new ArgumentException("Protocol code is required.", nameof(protocolCode));
            if (nextDueAt.HasValue && nextDueAt.Value.CompareTo(performedAt) < 0)
                throw new ArgumentException("Next due time cannot predate the intervention.", nameof(nextDueAt));
            InterventionId = Guid.NewGuid();
            AnimalId = animalId;
            HealthCaseId = healthCaseId;
            PerformedAt = performedAt;
            Type = type;
            ProtocolCode = protocolCode.Trim().ToLowerInvariant();
            ProductCode = productCode == null ? null : productCode.Trim();
            DoseDescription = doseDescription == null ? null : doseDescription.Trim();
            Provider = provider == null ? null : provider.Trim();
            NextDueAt = nextDueAt;
        }
    }
}