using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Prototype horse-training panel backed by SQLite. It records completed sessions
    /// only; a selected staff assignment also receives an atomic, immutable work entry.
    /// </summary>
    public sealed class HorseTrainingWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private static readonly string[] DisciplineNames =
        {
            "Groundwork", "Flatwork", "Jumping", "Trail", "Endurance",
            "Race conditioning", "Rehabilitation"
        };
        private static readonly string[] IntensityNames = { "Light", "Moderate", "Heavy" };

        private SqliteHorseTrainingStore _trainingStore;
        private SqliteHorseTrainingRecoveryStore _recoveryStore;
        private SqliteFarmStaffStore _staffStore;
        private SqliteFarmStaffAssignmentStore _assignmentStore;
        private PrototypeAnimalSelectionController _selection;
        private readonly List<PersistedFarmStaffAssignment> _horseAssignments =
            new List<PersistedFarmStaffAssignment>();
        private readonly List<PersistedHorseTrainingSessionRecord> _recentRecords =
            new List<PersistedHorseTrainingSessionRecord>();
        private readonly List<PersistedHorseTrainingSessionRecord> _allTrainingRecords =
            new List<PersistedHorseTrainingSessionRecord>();
        private HorseTrainingWorkloadTrend _workloadTrend;
        private readonly List<PersistedHorseTrainingRecoveryObservation> _recentRecoveryObservations =
            new List<PersistedHorseTrainingRecoveryObservation>();

        private string _farmId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private string _selectedAnimalId;
        private string _startHour = "0";
        private string _endHour = "1";
        private string _distanceKm = "";
        private string _heartRate = "";
        private string _notes = "";
        private string _trainerName = "";
        private string _trainerSkill = "50";
        private string _trainerDailyWage = "";
        private string _recoveryMinutes = "5";
        private string _recoveryHeartRate = "";
        private string _recoveryRespiration = "";
        private string _recoveryProtocol = "standard_1_5_15";
        private string _recoveryEnvironment = "";
        private string _recoveryNotes = "";
        private Vector2 _scrollPosition;
        private int _disciplineIndex;
        private int _intensityIndex;
        private int _assignmentIndex;
        private int _recoverySessionIndex;
        private string _status = "Select a horse to inspect its training record.";

        public bool IsVisible => _visible;
        public event Action<string> TrainingSessionRecorded;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _trainingStore = new SqliteHorseTrainingStore(database);
            _recoveryStore = new SqliteHorseTrainingRecoveryStore(database);
            _staffStore = new SqliteFarmStaffStore(database);
            _assignmentStore = new SqliteFarmStaffAssignmentStore(database);
            _ = RefreshAsync();
        }

        public void SetSimulationTime(SimulationTime currentTime)
        {
            if (_currentTime.TotalHours == currentTime.TotalHours) return;
            _currentTime = currentTime;
            RecalculateWorkloadTrend();
        }

        public void Toggle()
        {
            _visible = !_visible;
            if (_visible) _ = RefreshAsync();
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_visible) _ = RefreshAsync();
        }

        public async Task RefreshAsync()
        {
            if (_trainingStore == null || _assignmentStore == null) return;
            _ready = false;
            try
            {
                var assignments = await _assignmentStore.ReadActiveByFarmAsync(_farmId);
                _horseAssignments.Clear();
                _horseAssignments.AddRange(assignments.Where(item =>
                    item.TaskCode == "horse_training" &&
                    (string.IsNullOrWhiteSpace(item.SpeciesCode) || item.SpeciesCode == "horse")));
                _assignmentIndex = Math.Max(0, Math.Min(_assignmentIndex, _horseAssignments.Count));
                await RefreshSelectedHorseAsync();
                _ready = true;
                _status = "SQLite ready — " + _horseAssignments.Count +
                    " active horse-training staff assignment(s).";
            }
            catch (Exception exception)
            {
                _status = "Horse training data failed to load: " + exception.Message;
                Debug.LogError(_status);
            }
        }

        private async Task RefreshSelectedHorseAsync()
        {
            var selected = _selection == null ? null : _selection.SelectedAnimal;
            _recentRecords.Clear();
            _allTrainingRecords.Clear();
            _recentRecoveryObservations.Clear();
            _workloadTrend = null;
            if (selected == null || selected.Species != "horse" ||
                !AnimalId.TryParse(selected.PersistentAnimalId, out var horseId))
                return;

            _selectedAnimalId = selected.PersistentAnimalId;
            _allTrainingRecords.AddRange(await _trainingStore.ReadByHorseAsync(horseId));
            _recentRecords.AddRange(_allTrainingRecords
                .OrderByDescending(item => item.StartedAt.TotalHours)
                .Take(5));
            RecalculateWorkloadTrend();
            _recoverySessionIndex = Math.Max(0, Math.Min(_recoverySessionIndex, Math.Max(0, _recentRecords.Count - 1)));
            _recentRecoveryObservations.AddRange((await _recoveryStore.ReadByHorseAsync(horseId)).Take(12));
        }

        private void RecalculateWorkloadTrend()
        {
            if (_allTrainingRecords.Count == 0)
            {
                _workloadTrend = null;
                return;
            }

            var selected = _selection == null ? null : _selection.SelectedAnimal;
            if (selected == null || selected.Species != "horse" ||
                !AnimalId.TryParse(selected.PersistentAnimalId, out var horseId) ||
                _allTrainingRecords.Any(item => item.HorseId != horseId))
            {
                _workloadTrend = null;
                return;
            }

            var ledger = new HorseTrainingLedger(horseId);
            foreach (var item in _allTrainingRecords)
            {
                ledger.Append(HorseTrainingSessionRecord.Rehydrate(item.RecordId, item.HorseId,
                    item.StartedAt, item.EndedAt, item.Discipline, item.Intensity,
                    item.DistanceKm, item.AverageHeartRateBpm, item.TrainerStaffId, item.Notes));
            }
            _workloadTrend = new HorseTrainingWorkloadTrendAssessmentEngine()
                .Compare(ledger, _currentTime);
        }

        private void Update()
        {
            var selected = _selection == null ? null : _selection.SelectedAnimal;
            string currentId = selected != null && selected.Species == "horse"
                ? selected.PersistentAnimalId : null;
            if (!string.Equals(currentId, _selectedAnimalId, StringComparison.Ordinal))
            {
                _selectedAnimalId = currentId;
                _recentRecords.Clear();
                if (!string.IsNullOrWhiteSpace(currentId))
                {
                    long end = Math.Max(1, _currentTime.TotalHours);
                    _startHour = Math.Max(0, end - 1).ToString(CultureInfo.InvariantCulture);
                    _endHour = end.ToString(CultureInfo.InvariantCulture);
                    _ = RefreshSelectedHorseAsync();
                }
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 430, 16, 410, Screen.height - 32), GUI.skin.box);
            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            GUILayout.Label("HORSE TRAINING  |  SQLITE");
            GUILayout.Label("Simulation hour: " + _currentTime.TotalHours);
            if (!_ready || _busy)
            {
                GUILayout.Label(_busy ? "Saving completed session..." : _status, GUI.skin.textArea);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }

            var selected = _selection == null ? null : _selection.SelectedAnimal;
            if (selected == null || selected.Species != "horse" ||
                !AnimalId.TryParse(selected.PersistentAnimalId, out _))
            {
                GUILayout.Label("Select a registered horse in the 3D farm to open its training record.");
                GUILayout.Label(_status, GUI.skin.textArea);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("Horse: " + selected.PrototypeId);
            GUILayout.Label("Permanent ID: " + selected.PersistentAnimalId);
            GUILayout.Space(5);
            GUILayout.Label("Completed session time (whole in-game hours)");
            _startHour = LabeledField("Start hour", _startHour);
            _endHour = LabeledField("End hour", _endHour);
            _disciplineIndex = GUILayout.SelectionGrid(_disciplineIndex, DisciplineNames, 2);
            _intensityIndex = GUILayout.SelectionGrid(_intensityIndex, IntensityNames, 3);
            _distanceKm = LabeledField("Distance km (optional)", _distanceKm);
            _heartRate = LabeledField("Average HR bpm (optional)", _heartRate);
            _notes = LabeledField("Session notes", _notes);

            GUILayout.Space(5);
            GUILayout.Label("Trainer assignment (optional)");
            var assignmentNames = new string[_horseAssignments.Count + 1];
            assignmentNames[0] = "No staff work link";
            for (int i = 0; i < _horseAssignments.Count; i++)
                assignmentNames[i + 1] = _horseAssignments[i].StaffName + "  |  skill " +
                    _horseAssignments[i].SkillLevel.ToString("0", CultureInfo.InvariantCulture) +
                    "  |  from hour " + _horseAssignments[i].AssignedHour;
            int nextAssignment = GUILayout.SelectionGrid(_assignmentIndex, assignmentNames, 1);
            if (nextAssignment != _assignmentIndex)
            {
                _assignmentIndex = nextAssignment;
                if (_assignmentIndex > 0)
                {
                    long start = _horseAssignments[_assignmentIndex - 1].AssignedHour;
                    _startHour = start.ToString(CultureInfo.InvariantCulture);
                    _endHour = checked(start + 1).ToString(CultureInfo.InvariantCulture);
                }
            }

            GUI.enabled = !_busy;
            if (GUILayout.Button("Record completed training session"))
                RecordSession();
            GUI.enabled = true;

            GUILayout.Space(8);
            GUILayout.Label("Hire and assign a horse trainer");
            _trainerName = LabeledField("Trainer name", _trainerName);
            _trainerSkill = LabeledField("Skill 0–100", _trainerSkill);
            _trainerDailyWage = LabeledField("Daily wage Rp", _trainerDailyWage);
            if (GUILayout.Button("Hire trainer and assign to horses"))
                HireAndAssignTrainer();

            GUILayout.Space(8);
            GUILayout.Label("Recent sessions");
            foreach (var record in _recentRecords.OrderByDescending(item => item.StartedAt.TotalHours))
                GUILayout.Label(record.StartedAt.TotalHours + "–" + record.EndedAt.TotalHours +
                    "  |  " + record.Discipline + " / " + record.Intensity +
                    "  |  " + record.DurationMinutes.ToString("0", CultureInfo.InvariantCulture) + " min");

            if (_workloadTrend != null)
            {
                var currentLoad = _workloadTrend.CurrentPeriod;
                GUILayout.Space(6);
                GUILayout.Label(_workloadTrend.HasFullCurrentPeriod
                    ? "TRAINING VOLUME  |  LAST 7 IN-GAME DAYS"
                    : "TRAINING VOLUME  |  SINCE FARM START (PARTIAL WINDOW)");
                GUILayout.Label(currentLoad.SessionCount + " sessions  |  " +
                    currentLoad.TotalMinutes.ToString("0", CultureInfo.InvariantCulture) + " min");
                GUILayout.Label(currentLoad.DistanceSessionCount > 0
                    ? currentLoad.RecordedDistanceKm.ToString("0.0", CultureInfo.InvariantCulture) +
                        " km recorded across " + currentLoad.DistanceSessionCount + " session(s)"
                    : "No distance measurements recorded in this window.");
                GUILayout.Label(currentLoad.DurationWeightedAverageHeartRateBpm.HasValue
                    ? "Duration-weighted measured HR: " +
                        currentLoad.DurationWeightedAverageHeartRateBpm.Value.ToString("0.0", CultureInfo.InvariantCulture) + " bpm"
                    : "No average heart-rate measurements recorded in this window.");
                GUILayout.Label("Light " + currentLoad.LightMinutes.ToString("0", CultureInfo.InvariantCulture) +
                    "m  /  Moderate " + currentLoad.ModerateMinutes.ToString("0", CultureInfo.InvariantCulture) +
                    "m  /  Heavy " + currentLoad.HeavyMinutes.ToString("0", CultureInfo.InvariantCulture) + "m");
                if (_workloadTrend.HasFullPreviousPeriod)
                {
                    if (_workloadTrend.TotalMinutesChangePercent.HasValue)
                        GUILayout.Label("vs previous 7 days: " +
                            _workloadTrend.TotalMinutesChange.Value.ToString("+0;-0;0", CultureInfo.InvariantCulture) +
                            " min (" + _workloadTrend.TotalMinutesChangePercent.Value.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "%)");
                    else
                        GUILayout.Label("Previous 7-day window has no recorded work; percentage change is not calculated.");
                }
                else
                {
                    GUILayout.Label("A complete previous 7-day window is not available yet.");
                }
                GUILayout.Label("Descriptive workload only — not a fitness score, injury-risk estimate, or training prescription.");
            }

            GUILayout.Space(8);
            GUILayout.Label("POST-SESSION RECOVERY OBSERVATIONS");
            GUILayout.Label("Measured values only. Compare the same protocol and minute mark after similar exercise; no diagnosis is inferred.");
            if (_recentRecords.Count > 0)
            {
                var recoverySessionNames = _recentRecords.Select(item =>
                    item.StartedAt.TotalHours + "–" + item.EndedAt.TotalHours + " | " +
                    item.Discipline + " | " + item.Intensity).ToArray();
                _recoverySessionIndex = GUILayout.SelectionGrid(_recoverySessionIndex,
                    recoverySessionNames, 1);
                _recoveryMinutes = LabeledField("Minutes after session", _recoveryMinutes);
                _recoveryHeartRate = LabeledField("Recovery HR bpm", _recoveryHeartRate);
                _recoveryRespiration = LabeledField("Recovery breaths/min", _recoveryRespiration);
                _recoveryProtocol = LabeledField("Protocol tag", _recoveryProtocol);
                _recoveryEnvironment = LabeledField("Environment", _recoveryEnvironment);
                _recoveryNotes = LabeledField("Observation notes", _recoveryNotes);
                if (GUILayout.Button("Save recovery observation"))
                    RecordRecoveryObservation();

                if (int.TryParse(_recoveryMinutes, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out int compareMinute))
                {
                    var comparable = _recentRecoveryObservations
                        .Where(item => item.ProtocolCode == _recoveryProtocol &&
                            item.MinutesAfterEnd == compareMinute && item.HeartRateBpm.HasValue)
                        .OrderBy(item => item.SessionEndedAt.TotalHours).ToArray();
                    if (comparable.Length >= 2)
                    {
                        double first = comparable[0].HeartRateBpm.Value;
                        double latest = comparable[comparable.Length - 1].HeartRateBpm.Value;
                        GUILayout.Label("Same protocol / minute mark: " +
                            first.ToString("0.0", CultureInfo.InvariantCulture) + " → " +
                            latest.ToString("0.0", CultureInfo.InvariantCulture) + " bpm (Δ " +
                            (latest - first).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + ")");
                    }
                }
            }
            else
            {
                GUILayout.Label("Record a training session before adding recovery measurements.");
            }
            foreach (var observation in _recentRecoveryObservations.Take(5))
                GUILayout.Label(observation.SessionEndedAt.TotalHours + "h +" +
                    observation.MinutesAfterEnd + "m | " + observation.ProtocolCode +
                    " | HR " + (observation.HeartRateBpm.HasValue
                        ? observation.HeartRateBpm.Value.ToString("0", CultureInfo.InvariantCulture) : "—") +
                    " | RR " + (observation.RespirationRateBpm.HasValue
                        ? observation.RespirationRateBpm.Value.ToString("0", CultureInfo.InvariantCulture) : "—"));
            GUILayout.Label(_status, GUI.skin.textArea);
            if (GUILayout.Button("Close training workbench")) _visible = false;
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static string LabeledField(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(175));
            value = GUILayout.TextField(value);
            GUILayout.EndHorizontal();
            return value;
        }

        private async void RecordSession()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy) return;
            _busy = true;
            try
            {
                var selected = _selection == null ? null : _selection.SelectedAnimal;
                if (selected == null || selected.Species != "horse" ||
                    !AnimalId.TryParse(selected.PersistentAnimalId, out var horseId))
                    throw new InvalidOperationException("Select a registered horse first.");
                if (!long.TryParse(_startHour, NumberStyles.Integer, CultureInfo.InvariantCulture, out long start) ||
                    !long.TryParse(_endHour, NumberStyles.Integer, CultureInfo.InvariantCulture, out long end) ||
                    start < 0 || end <= start || end > _currentTime.TotalHours)
                    throw new ArgumentException("Session hours must be chronological and completed by the current simulation hour.");

                double? distance = ParseOptionalPositive(_distanceKm, "Distance");
                double? heartRate = ParseOptionalPositive(_heartRate, "Average heart rate");
                string recordedHorseId = horseId.ToString();
                var existing = await _trainingStore.ReadByHorseAsync(horseId);
                if (existing.Any(item => start < item.EndedAt.TotalHours && end > item.StartedAt.TotalHours))
                    throw new InvalidOperationException("This horse already has a recorded session overlapping that time window.");

                PersistedFarmStaffAssignment assignment = _assignmentIndex > 0 &&
                    _assignmentIndex <= _horseAssignments.Count
                    ? _horseAssignments[_assignmentIndex - 1] : null;
                Guid? trainerId = assignment == null ? (Guid?)null : assignment.StaffId;
                var record = HorseTrainingSessionRecord.Create(horseId,
                    new SimulationTime(start), new SimulationTime(end),
                    (HorseTrainingDiscipline)_disciplineIndex,
                    (HorseTrainingIntensity)_intensityIndex,
                    distance, heartRate, trainerId, _notes);

                if (assignment == null)
                    await _trainingStore.AppendAsync(_farmId, record);
                else
                    await _trainingStore.AppendWithStaffWorkAsync(_farmId, record, assignment.AssignmentId, 60d);

                PublishTrainingSessionRecorded(recordedHorseId);
                await RefreshSelectedHorseAsync();
                _status = assignment == null
                    ? "Training session saved. No trainer work was assigned."
                    : "Training session and " + record.DurationMinutes.ToString("0", CultureInfo.InvariantCulture) +
                      " trainer work-minutes saved atomically.";
                _distanceKm = "";
                _heartRate = "";
                _notes = "";
            }
            catch (Exception exception)
            {
                _status = "Training session not saved: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void HireAndAssignTrainer()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy) return;
            _busy = true;
            try
            {
                if (string.IsNullOrWhiteSpace(_trainerName) ||
                    !double.TryParse(_trainerSkill, NumberStyles.Float, CultureInfo.InvariantCulture, out double skill) ||
                    !decimal.TryParse(_trainerDailyWage, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal wage) ||
                    skill < 0 || skill > 100 || wage <= 0)
                    throw new ArgumentException("Enter a trainer name, skill from 0–100, and a positive daily wage in Rp.");

                Guid staffId = await _staffStore.HireAsync(_farmId, _trainerName.Trim(),
                    "horse_trainer", skill, wage, _currentTime.TotalHours);
                await _assignmentStore.AssignAsync(staffId, _farmId, "horse_training",
                    _currentTime.TotalHours, null, "horse");
                _trainerName = "";
                await RefreshAsync();
                _status = "Horse trainer hired and assigned. Daily wage will be handled by the farm payroll system.";
            }
            catch (Exception exception)
            {
                _status = "Trainer was not assigned: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private void PublishTrainingSessionRecorded(string horseId)
        {
            try
            {
                TrainingSessionRecorded?.Invoke(horseId);
            }
            catch (Exception exception)
            {
                // Presentation listeners must not turn a persisted training session into a false failure.
                Debug.LogWarning("Training session was recorded, but a presentation listener failed: " +
                    exception.Message);
            }
        }

        private static double? ParseOptionalPositive(string value, string label)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ||
                double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed <= 0)
                throw new ArgumentOutOfRangeException(label, label + " must be a positive measured value.");
            return parsed;
        }
    }
}
