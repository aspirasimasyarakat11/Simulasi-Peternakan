using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Operator-facing Astra care queue workbench. It records observations, accepts
    /// explicit assessment signals, validates their provenance, ranks and persists
    /// the resulting queue. It does not diagnose animals or prescribe treatment.
    /// </summary>
    public sealed class AstraCareWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private PrototypeAnimalSelectionController _selection;
        private SqliteAnimalHealthStore _healthStore;
        private SqliteAnimalOwnershipStore _ownershipStore;
        private SqliteAstraCareAssessmentStore _assessmentStore;
        private SqliteAnimalProductionStore _productionStore;
        private SqliteAnimalFeedConsumptionStore _feedConsumptionStore;
        private SqliteFarmStaffAssignmentStore _staffAssignmentStore;
        private SqliteAnimalCareResourceStaffWorkStore _resourceStaffWorkStore;
        private readonly List<PersistedAnimalProductionRecord> _productionHistory = new List<PersistedAnimalProductionRecord>();
        private readonly List<AnimalFeedConsumptionSummary> _feedingHistory = new List<AnimalFeedConsumptionSummary>();
        private readonly List<PersistedFarmStaffAssignment> _activeStaffAssignments = new List<PersistedFarmStaffAssignment>();
        private readonly List<PersistedAnimalCareResourceStaffWork> _resourceStaffWorkHistory = new List<PersistedAnimalCareResourceStaffWork>();
        private string _farmId;
        private bool _visible;
        private bool _loading;
        private int _loadGeneration;
        private bool _ready;
        private string _loadedAnimalId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private readonly List<HealthObservation> _observations = new List<HealthObservation>();
        private readonly List<AstraCareAssessment> _assessments = new List<AstraCareAssessment>();
        private IReadOnlyList<AstraCarePriority> _lastQueue = Array.Empty<AstraCarePriority>();
        private Vector2 _scroll;
        private string _signCode = "reduced_appetite_observed";
        private string _severity = "2";
        private string _notes = "";
        private string _actionCode = "inspect_feed_access";
        private string _welfareRisk = "0.4";
        private string _timeUrgency = "0.5";
        private string _evidenceConfidence = "0.7";
        private string _status = "Select a registered animal to begin.";

        public bool IsVisible => _visible;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection,
            SqliteAstraCareAssessmentStore assessmentStore)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _assessmentStore = assessmentStore ?? throw new ArgumentNullException(nameof(assessmentStore));
            _healthStore = new SqliteAnimalHealthStore(database);
            _ownershipStore = new SqliteAnimalOwnershipStore(database);
            _productionStore = new SqliteAnimalProductionStore(database);
            _feedConsumptionStore = new SqliteAnimalFeedConsumptionStore(database);
            _staffAssignmentStore = new SqliteFarmStaffAssignmentStore(database);
            _resourceStaffWorkStore = new SqliteAnimalCareResourceStaffWorkStore(database);
            _farmId = farmId.Trim();
            _ready = true;
            _status = "Astra care workbench ready. Operator-entered assessments only.";
        }

        public void SetSimulationTime(SimulationTime currentTime) => _currentTime = currentTime;
        public void SetVisible(bool visible) => _visible = visible;
        public void Toggle() => _visible = !_visible;

        private void Update()
        {
            if (!_ready || _selection == null) return;
            var selected = _selection.SelectedAnimal;
            string animalId = selected == null ? null : selected.PersistentAnimalId;
            if (string.Equals(animalId, _loadedAnimalId, StringComparison.Ordinal)) return;
            _loadedAnimalId = animalId;
            _observations.Clear();
            _assessments.Clear();
            _productionHistory.Clear();
            _feedingHistory.Clear();
            _activeStaffAssignments.Clear();
            _resourceStaffWorkHistory.Clear();
            _lastQueue = Array.Empty<AstraCarePriority>();
            if (AnimalId.TryParse(animalId, out var parsed))
                _ = LoadHistoryAsync(parsed);
            else
                _status = "Select a registered animal with a permanent ID.";
        }

        private async Task LoadHistoryAsync(AnimalId animalId)
        {
            int generation = ++_loadGeneration;
            _loading = true;
            try
            {
                string currentOwner = await _ownershipStore.GetCurrentOwnerAsync(animalId);
                if (generation != _loadGeneration) return;
                if (!string.Equals(currentOwner, _farmId, StringComparison.Ordinal))
                    throw new InvalidOperationException("This farm is not the current owner of the selected animal.");
                var persisted = await _healthStore.ReadObservationsByAnimalAndFarmAsync(animalId, _farmId);
                if (generation != _loadGeneration) return;
                _observations.Clear();
                foreach (var item in persisted)
                {
                    _observations.Add(new HealthObservation(item.ObservationId, item.AnimalId,
                        item.ObservedAt, item.SignCode, item.Severity, item.Notes, item.RecordedBy));
                }
                var production = await _productionStore.ReadByAnimalAndFarmAsync(animalId, _farmId);
                if (generation != _loadGeneration) return;
                _productionHistory.Clear();
                _productionHistory.AddRange(production);
                var feeding = await _feedConsumptionStore.ReadByAnimalAndFarmAsync(animalId.ToString(), _farmId);
                if (generation != _loadGeneration) return;
                _feedingHistory.Clear();
                _feedingHistory.AddRange(feeding);
                var assignments = await _staffAssignmentStore.ReadActiveByFarmAsync(_farmId);
                if (generation != _loadGeneration) return;
                _activeStaffAssignments.Clear();
                _activeStaffAssignments.AddRange(assignments);
                var resourceWork = await _resourceStaffWorkStore.GetByFarmAsync(_farmId);
                if (generation != _loadGeneration) return;
                _resourceStaffWorkHistory.Clear();
                _resourceStaffWorkHistory.AddRange(resourceWork);
                _status = "Loaded " + _observations.Count + " health observation(s), " +
                    _productionHistory.Count + " production record(s), and " +
                    _feedingHistory.Count + " feeding event(s) for this farm.";
            }
            catch (Exception exception)
            {
                _status = "Could not load observation history: " + exception.Message;
            }
            finally
            {
                if (generation == _loadGeneration) _loading = false;
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 440, 16, 420, Screen.height - 32), GUI.skin.box);
            GUILayout.Label("ASTRA CARE QUEUE  |  SQLITE");
            if (!_ready)
            {
                GUILayout.Label("Persistent Astra services are not ready.", GUI.skin.textArea);
                GUILayout.EndArea();
                return;
            }

            var selected = _selection == null ? null : _selection.SelectedAnimal;
            string selectedId = selected == null ? null : selected.PersistentAnimalId;
            GUILayout.Label("Selected animal: " + (selected == null
                ? "None"
                : selected.Species.ToUpperInvariant() + " / " + selectedId));
            if (!AnimalId.TryParse(selectedId, out _))
            {
                GUILayout.Label("Select a registered animal before recording care data.");
                GUILayout.Label(_status, GUI.skin.textArea);
                GUILayout.EndArea();
                return;
            }

            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("1. RECORD AN OBSERVATION");
            GUILayout.Label("Observed sign code (not a diagnosis)");
            _signCode = GUILayout.TextField(_signCode);
            GUILayout.Label("Observed severity (0-5)");
            _severity = GUILayout.TextField(_severity);
            GUILayout.Label("Operator notes");
            _notes = GUILayout.TextArea(_notes, GUILayout.MinHeight(42));
            if (GUILayout.Button("Save observed sign to SQLite"))
                RecordObservation();

            GUILayout.Space(8);
            GUILayout.Label("Recorded observations: " + _observations.Count);
            foreach (var item in _observations.TakeLast(6))
                GUILayout.Label(item.ObservedAt + " | " + item.SignCode + " | severity " + item.Severity);

            GUILayout.Space(8);
            GUILayout.Label("2. RECENT MEASURED FARM ACTIVITY  |  READ ONLY");
            if (_productionHistory.Count == 0)
                GUILayout.Label("No individual production records have been recorded for this animal by this farm.");
            foreach (var record in _productionHistory.OrderByDescending(x => x.RecordedAt.TotalHours).Take(5))
                GUILayout.Label(record.RecordedAt + " | " + record.OutputType + " | " +
                    record.Quantity.ToString("0.###", CultureInfo.InvariantCulture) + " " +
                    record.UnitCode + " | quality " + record.QualityScore.ToString("0.##", CultureInfo.InvariantCulture));
            if (_feedingHistory.Count == 0)
                GUILayout.Label("No feeding events have been recorded for this animal by this farm.");
            foreach (var eventRecord in _feedingHistory.OrderByDescending(x => x.SimulationHour).Take(5))
                GUILayout.Label("Hour " + eventRecord.SimulationHour + " | offered " +
                    eventRecord.TotalQuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                    " kg as-fed | cost " + eventRecord.CurrencyCode + " " +
                    eventRecord.TotalCost.ToString("N0", CultureInfo.InvariantCulture));
            GUILayout.Label("These are historical measurements and transaction records only. They do not establish cause, diagnosis, intake, or production forecasts.", GUI.skin.textArea);

            GUILayout.Space(8);
            GUILayout.Label("3. FARM STAFF & RESOURCE-CARE WORK  |  READ ONLY");
            if (_activeStaffAssignments.Count == 0)
                GUILayout.Label("No active farm staff assignments are recorded.");
            foreach (var assignment in _activeStaffAssignments.Take(8))
                GUILayout.Label(assignment.StaffName + " | " + assignment.TaskCode +
                    " | " + (string.IsNullOrWhiteSpace(assignment.SpeciesCode) ? "all species" : assignment.SpeciesCode) +
                    " | skill " + assignment.SkillLevel.ToString("0.#", CultureInfo.InvariantCulture));
            var speciesWork = _resourceStaffWorkHistory
                .Where(x => string.Equals(x.SpeciesCode, selected.Species, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(x => x.SimulationHour).Take(5).ToArray();
            if (speciesWork.Length == 0)
                GUILayout.Label("No completed resource-care staff work is recorded for this species on this farm.");
            foreach (var work in speciesWork)
                GUILayout.Label("Hour " + work.SimulationHour + " | " + work.ReasonCode +
                    " | " + work.CompletedWorkUnits.ToString("0.##", CultureInfo.InvariantCulture) +
                    " units | " + work.HoursUsed.ToString("0.##", CultureInfo.InvariantCulture) + " h");
            GUILayout.Label("Staff assignments and completed work are farm-scoped history. This view does not infer shift hours, workload demand, or completed work from an assignment.", GUI.skin.textArea);

            GUILayout.Space(8);
            GUILayout.Label("4. OPERATOR ASSESSMENT INPUT");
            GUILayout.Label("Action code");
            _actionCode = GUILayout.TextField(_actionCode);
            GUILayout.Label("Welfare risk signal (0-1)");
            _welfareRisk = GUILayout.TextField(_welfareRisk);
            GUILayout.Label("Time urgency signal (0-1)");
            _timeUrgency = GUILayout.TextField(_timeUrgency);
            GUILayout.Label("Evidence confidence signal (0-1)");
            _evidenceConfidence = GUILayout.TextField(_evidenceConfidence);
            GUILayout.Label("These normalized signals are explicit operator/domain inputs. Astra does not infer a diagnosis.");
            if (GUILayout.Button("Add assessment to queue"))
                AddAssessment();

            GUILayout.Space(8);
            if (GUILayout.Button("Rank and permanently save care queue"))
                BuildAndPersistQueue();
            if (_lastQueue.Count > 0)
            {
                GUILayout.Label("LAST PERSISTED QUEUE");
                foreach (var item in _lastQueue)
                {
                    var candidate = item.Candidate;
                    GUILayout.Label("#" + item.Position + "  " + candidate.SpeciesCode +
                        "  " + candidate.ActionCode);
                    GUILayout.Label("Risk " + candidate.WelfareRisk.ToString("0.00", CultureInfo.InvariantCulture) +
                        " | urgency " + candidate.TimeUrgency.ToString("0.00", CultureInfo.InvariantCulture) +
                        " | evidence " + candidate.EvidenceConfidence.ToString("0.00", CultureInfo.InvariantCulture));
                }
            }
            GUILayout.EndScrollView();
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.Label("Astra ranks and records assessments; animal care decisions remain with the operator.");
            GUILayout.EndArea();
        }

        private async void RecordObservation()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            try
            {
                var selected = _selection.SelectedAnimal;
                if (selected == null || !AnimalId.TryParse(selected.PersistentAnimalId, out var animalId))
                    throw new InvalidOperationException("Select a registered animal first.");
                string currentOwner = await _ownershipStore.GetCurrentOwnerAsync(animalId);
                if (!string.Equals(currentOwner, _farmId, StringComparison.Ordinal))
                    throw new InvalidOperationException("This farm no longer owns the selected animal; observation was not saved.");
                if (string.IsNullOrWhiteSpace(_signCode))
                    throw new ArgumentException("Enter an observed sign code.");
                if (!int.TryParse(_severity, NumberStyles.Integer, CultureInfo.InvariantCulture, out int severity) ||
                    severity < 0 || severity > 5)
                    throw new ArgumentException("Observed severity must be a whole number from 0 to 5.");

                var observation = new HealthObservation(animalId, _currentTime,
                    _signCode, severity, _notes, "player_operator");
                await _healthStore.AppendObservationAsync(_farmId, observation);
                _observations.Add(observation);
                _notes = "";
                _status = "Observation saved with permanent ID " + observation.ObservationId.ToString("N") + ".";
            }
            catch (Exception exception)
            {
                _status = "Observation was not saved: " + exception.Message;
            }
        }

        private void AddAssessment()
        {
            try
            {
                var selected = _selection.SelectedAnimal;
                if (selected == null || !AnimalId.TryParse(selected.PersistentAnimalId, out var animalId))
                    throw new InvalidOperationException("Select a registered animal first.");
                if (_observations.Count == 0)
                    throw new InvalidOperationException("Record at least one health observation first.");
                double risk = ParseSignal(_welfareRisk, "welfare risk");
                double urgency = ParseSignal(_timeUrgency, "time urgency");
                double confidence = ParseSignal(_evidenceConfidence, "evidence confidence");
                string reference = "operator:" + Guid.NewGuid().ToString("N");
                var assessment = new AstraCareAssessment(animalId, selected.Species,
                    _actionCode, _currentTime, risk, urgency, confidence, reference,
                    _observations.Select(x => x.ObservationId));
                _assessments.RemoveAll(x => x.AnimalId == animalId &&
                    string.Equals(x.ActionCode, assessment.ActionCode, StringComparison.Ordinal));
                _assessments.Add(assessment);
                _status = "Assessment added. It is operator-supplied, not an automatic diagnosis.";
            }
            catch (Exception exception)
            {
                _status = "Assessment was not added: " + exception.Message;
            }
        }

        private async void BuildAndPersistQueue()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            try
            {
                var selected = _selection.SelectedAnimal;
                if (selected == null || !AnimalId.TryParse(selected.PersistentAnimalId, out var selectedAnimalId))
                    throw new InvalidOperationException("Select a registered animal first.");
                string currentOwner = await _ownershipStore.GetCurrentOwnerAsync(selectedAnimalId);
                if (!string.Equals(currentOwner, _farmId, StringComparison.Ordinal))
                    throw new InvalidOperationException("This farm no longer owns the selected animal; care queue was not saved.");
                if (_assessments.Count == 0)
                    throw new InvalidOperationException("Add at least one explicit assessment first.");
                var bridge = new AstraCareAssessmentBridge();
                _lastQueue = bridge.BuildPriorityQueue(_assessments, _observations);
                Guid snapshotId = Guid.NewGuid();
                foreach (var priority in _lastQueue)
                {
                    string reference = priority.Candidate.SourceAssessmentReference;
                    var assessment = _assessments.Single(x =>
                        string.Equals(x.AssessmentReference, reference, StringComparison.Ordinal));
                    await _assessmentStore.AppendAsync(_farmId, snapshotId, assessment,
                        priority.Position, "astra-care-priority/1");
                }
                _assessments.Clear();
                _status = "Saved " + _lastQueue.Count + " ranked care action(s) with observation provenance.";
            }
            catch (Exception exception)
            {
                _status = "Care queue was not saved: " + exception.Message;
            }
        }

        private static double ParseSignal(string value, string label)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ||
                double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed < 0 || parsed > 1)
                throw new ArgumentException(label + " must be a finite number from 0 to 1.");
            return parsed;
        }
    }
}
