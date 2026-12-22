using System;
using System.Collections.Generic;
using System.Linq;

namespace LivestockDynasty.Core
{
    /// <summary>
    /// Groups individual fertile eggs in one incubator run. Egg identity and outcome remain independent.
    /// Capacity is an explicit equipment configuration, not inferred from tray geometry.
    /// </summary>
    public sealed class IncubationBatch
    {
        private readonly Dictionary<Guid, IncubationEggPosition> _positions = new Dictionary<Guid, IncubationEggPosition>();
        private readonly List<IncubationEnvironmentReading> _readings = new List<IncubationEnvironmentReading>();
        private readonly List<IncubationAssessment> _assessments = new List<IncubationAssessment>();
        private readonly List<EmbryoDevelopmentObservation> _embryoObservations = new List<EmbryoDevelopmentObservation>();

        public Guid BatchId { get; }
        public string IncubatorId { get; }
        public AvianIncubationProfile Profile { get; }
        public SimulationTime StartedAt { get; }
        public int Capacity { get; }
        public IncubationBatchStatus Status { get; private set; }
        public IReadOnlyDictionary<Guid, IncubationEggPosition> EggPositions => _positions;
        public IReadOnlyList<IncubationEnvironmentReading> EnvironmentReadings => _readings.AsReadOnly();
        public IncubationExposureSummary ExposureSummary => new IncubationExposureSummary(_assessments, _readings);
        public IReadOnlyList<EmbryoDevelopmentObservation> EmbryoObservations => _embryoObservations.AsReadOnly();
        public int EggCount => _positions.Count;
        public int RemainingCapacity => Capacity - EggCount;

        public IncubationBatch(Guid batchId, string incubatorId, AvianIncubationProfile profile,
            SimulationTime startedAt, int capacity)
        {
            if (batchId == Guid.Empty) throw new ArgumentException("Batch ID cannot be empty.", nameof(batchId));
            if (string.IsNullOrWhiteSpace(incubatorId)) throw new ArgumentException("Incubator ID is required.", nameof(incubatorId));
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            BatchId = batchId;
            IncubatorId = incubatorId.Trim();
            Profile = profile;
            StartedAt = startedAt;
            Capacity = capacity;
            Status = IncubationBatchStatus.Open;
        }

        public void AddEgg(AvianEgg egg, IncubationEggPosition position)
        {
            if (Status != IncubationBatchStatus.Open) throw new InvalidOperationException("Eggs can only be added while the batch is open.");
            if (egg == null) throw new ArgumentNullException(nameof(egg));
            if (position == null) throw new ArgumentNullException(nameof(position));
            if (egg.SpeciesCode != Profile.SpeciesCode) throw new InvalidOperationException("Egg species does not match the incubation profile.");
            if (egg.Status != AvianEggStatus.Fertilized) throw new InvalidOperationException("Only confirmed fertilized eggs can enter an incubation batch.");
            if (egg.LaidAt > StartedAt) throw new InvalidOperationException("Egg cannot be loaded before it has been laid.");
            if (_positions.ContainsKey(egg.EggId)) throw new InvalidOperationException("Egg is already in this batch.");
            if (_positions.Values.Any(x => x.Equals(position))) throw new InvalidOperationException("Incubator position is already occupied.");
            if (EggCount >= Capacity) throw new InvalidOperationException("Incubator capacity has been reached.");

            egg.BeginIncubation(StartedAt, checked((long)Profile.IncubationDays * 24L));
            _positions.Add(egg.EggId, position);
            _eggReferences.Add(egg.EggId, egg);
        }

        public void Start()
        {
            if (Status != IncubationBatchStatus.Open) throw new InvalidOperationException("Only an open batch can be started.");
            if (EggCount == 0) throw new InvalidOperationException("Cannot start an empty incubation batch.");
            Status = IncubationBatchStatus.Incubating;
        }

        public IncubationAssessment RecordEnvironment(IncubationEnvironmentReading reading)
        {
            if (Status != IncubationBatchStatus.Incubating) throw new InvalidOperationException("Batch is not incubating.");
            if (reading == null) throw new ArgumentNullException(nameof(reading));
            if (!string.Equals(reading.IncubatorId, IncubatorId, StringComparison.Ordinal))
                throw new InvalidOperationException("Reading belongs to another incubator.");
            if (reading.RecordedAt < StartedAt) throw new ArgumentOutOfRangeException(nameof(reading), "Reading predates batch start.");
            if (_readings.Any(x => x.ReadingId == reading.ReadingId)) throw new InvalidOperationException("Reading ID is duplicated.");
            if (_readings.Count > 0 && reading.RecordedAt <= _readings[_readings.Count - 1].RecordedAt)
                throw new InvalidOperationException("Environment readings must be recorded in strictly increasing timestamp order.");
            var day = checked((int)((reading.RecordedAt.TotalHours - StartedAt.TotalHours) / 24L) + 1);
            var assessment = IncubationAssessmentEngine.Assess(Profile, reading, day);
            _readings.Add(reading);
            _assessments.Add(assessment);
            return assessment;
        }

        public void RecordEmbryoObservation(EmbryoDevelopmentObservation observation)
        {
            if (Status != IncubationBatchStatus.Incubating) throw new InvalidOperationException("Batch is not incubating.");
            if (observation == null) throw new ArgumentNullException(nameof(observation));
            if (!_positions.ContainsKey(observation.EggId)) throw new InvalidOperationException("Observed egg is not in this batch.");
            var egg = FindEgg(observation.EggId);
            if (observation.RecordedAt < egg.IncubationStartedAt.Value || observation.RecordedAt > egg.DueAt.Value)
                throw new ArgumentOutOfRangeException(nameof(observation), "Observation must occur during the egg's incubation window.");
            var expectedDay = checked((int)((observation.RecordedAt.TotalHours - StartedAt.TotalHours) / 24L) + 1);
            if (observation.IncubationDay != expectedDay) throw new InvalidOperationException("Observation day does not match its simulation timestamp.");
            if (_embryoObservations.Any(x => x.ObservationId == observation.ObservationId))
                throw new InvalidOperationException("Observation ID is duplicated.");
            _embryoObservations.Add(observation);
            if (observation.Viable == false) egg.RecordCandling(observation.RecordedAt, false);
            else if (observation.Viable == true) egg.RecordCandling(observation.RecordedAt, true);
        }

        public void Complete(SimulationTime now)
        {
            if (Status != IncubationBatchStatus.Incubating) throw new InvalidOperationException("Batch is not incubating.");
            if (now < StartedAt.AddHours(checked((long)Profile.IncubationDays * 24L)))
                throw new InvalidOperationException("Batch cannot complete before the configured incubation duration.");
            if (_positions.Keys.Any(id => FindEgg(id).Status == AvianEggStatus.Incubating))
                throw new InvalidOperationException("Every egg must have a recorded hatch or failure outcome before batch completion.");
            Status = IncubationBatchStatus.Completed;
        }

        public void Cancel()
        {
            if (Status != IncubationBatchStatus.Open) throw new InvalidOperationException("Only an open batch can be cancelled.");
            Status = IncubationBatchStatus.Cancelled;
        }

        private AvianEgg FindEgg(Guid eggId)
        {
            // Egg references are kept by the owning batch through this private registry.
            return _eggReferences[eggId];
        }

        private readonly Dictionary<Guid, AvianEgg> _eggReferences = new Dictionary<Guid, AvianEgg>();
    }
}