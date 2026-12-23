using System;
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
    /// Records player-measured poultry condition and compares known-age individuals
    /// with an exact-age, registered-line performance reference when one exists.
    /// No breed, weight, feed intake, FCR or health status is inferred.
    /// </summary>
    public sealed class PoultryPerformanceWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private SqliteAnimalRepository _animals;
        private SqliteAnimalHealthStore _health;
        private SourcedPoultryPerformanceCatalog _catalog;
        private PrototypeAnimalSelectionController _selection;
        private AnimalIdentity _identity;
        private PersistedAnimalConditionSnapshot[] _history = Array.Empty<PersistedAnimalConditionSnapshot>();
        private PoultryPerformanceComparison _comparison;
        private string _farmId;
        private string _loadedAnimalId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private string _weightKg = "";
        private string _bodyCondition = "";
        private string _healthScore = "";
        private string _hydrationScore = "";
        private string _stressScore = "";
        private string _status = "Select any registered animal to record a measured condition.";
        private bool _visible;
        private bool _ready;
        private bool _refreshing;
        private bool _busy;

        public bool IsVisible => _visible;
        public bool IsReady => _ready;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _animals = new SqliteAnimalRepository(database);
            _health = new SqliteAnimalHealthStore(database);
            _catalog = SourcedPoultryPerformanceCatalog.CreateSourcedStarterCatalog();
            _ = RefreshAsync();
        }

        public void SetSimulationTime(SimulationTime time) => _currentTime = time;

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
            if (_animals == null || _refreshing) return;
            _refreshing = true;
            _ready = false;
            try
            {
                var actor = _selection == null ? null : _selection.SelectedAnimal;
                string selectedId = actor == null ? null : actor.PersistentAnimalId;
                _identity = null;
                _history = Array.Empty<PersistedAnimalConditionSnapshot>();
                _comparison = null;
                _loadedAnimalId = selectedId;

                if (AnimalId.TryParse(selectedId, out var id))
                {
                    _identity = await _animals.GetAsync(id);
                    if (_identity != null)
                    {
                        var saved = await _health.ReadConditionsByAnimalAsync(id);
                        _history = saved.Where(x => string.Equals(x.FarmId, _farmId,
                            StringComparison.Ordinal)).OrderBy(x => x.ObservedAt.TotalHours).ToArray();
                        var latest = _history.LastOrDefault();
                        var reference = _catalog.Find(_identity.SpeciesCode, _identity.BreedId);
                        if (latest != null && reference != null && _identity.BirthTimeKnown)
                        {
                            var snapshot = ToSnapshot(latest);
                            new PoultryPerformanceComparisonEngine().TryCompare(
                                _identity, snapshot, reference, out _comparison);
                        }
                    }
                }

                _status = _identity == null
                    ? "Select a registered chicken or duck in the farm scene."
                    : "Loaded " + _history.Length + " measured condition observation(s) for " +
                      _identity.SpeciesCode + " / " + _identity.BreedId + ".";
            }
            catch (Exception exception)
            {
                _status = "Poultry performance load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
                _refreshing = false;
            }
        }

        private void Update()
        {
            if (!_busy && _ready && _visible)
            {
                var actor = _selection == null ? null : _selection.SelectedAnimal;
                string selectedId = actor == null ? null : actor.PersistentAnimalId;
                if (!string.Equals(selectedId, _loadedAnimalId, StringComparison.Ordinal))
                    _ = RefreshAsync();
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 430, 16, 410, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("ANIMAL CONDITION  |  POULTRY BENCHMARKS");
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            if (!_ready)
            {
                GUILayout.Label("Loading saved condition history...");
                GUILayout.EndArea();
                return;
            }

            if (_identity == null)
            {
                GUILayout.Label(_status, GUI.skin.textArea);
                GUILayout.Label("Select a chicken or domestic duck in the 3D farm to inspect measured growth.");
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("Animal: " + _identity.SpeciesCode.ToUpperInvariant());
            GUILayout.Label("Permanent ID: " + _identity.Id);
            GUILayout.Label("Registered line: " + _identity.BreedId);
            string ageLabel;
            if (!_identity.BirthTimeKnown)
                ageLabel = "Age: unknown — growth comparison is disabled.";
            else if (_identity.TryGetAgeHours(_currentTime, out long ageHours))
                ageLabel = "Age: " + (ageHours / 24) + " days";
            else
                ageLabel = "Birth time is not valid at the current simulation time.";
            GUILayout.Label(ageLabel);

            GUILayout.Space(6);
            GUILayout.Label("Record a real measurement (not an estimate)");
            _weightKg = Field("Live weight (kg)", _weightKg);
            _bodyCondition = Field("Condition score (0–5 normalized; not species-specific BCS)", _bodyCondition);
            _healthScore = Field("Observed health score (0–100)", _healthScore);
            _hydrationScore = Field("Observed hydration score (0–100)", _hydrationScore);
            _stressScore = Field("Observed stress score (0–100)", _stressScore);
            GUI.enabled = !_busy;
            if (GUILayout.Button("Save measured condition"))
                RecordCondition();
            GUI.enabled = true;

            GUILayout.Space(8);
            GUILayout.Label("Saved measurements: " + _history.Length);
            foreach (var item in _history.Reverse().Take(3))
                GUILayout.Label("Day " + (item.ObservedAt.TotalHours / 24).ToString("0.##", CultureInfo.InvariantCulture) +
                    " | " + item.LiveWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + " kg");

            GUILayout.Space(8);
            GUILayout.Label("Sourced performance comparison");
            if (_comparison != null)
            {
                GUILayout.Label("Age " + _comparison.AgeDays + " days | " +
                    _comparison.ObservedWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + " kg measured");
                GUILayout.Label("Reference: " +
                    _comparison.ReferenceWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + " kg");
                GUILayout.Label("Deviation: " +
                    _comparison.DeviationKg.ToString("+0.###;-0.###;0", CultureInfo.InvariantCulture) + " kg (" +
                    _comparison.DeviationPercent.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + "%)");
                GUILayout.Label("Published weight range: " +
                    _comparison.ReferenceMinimumWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + "–" +
                    _comparison.ReferenceMaximumWeightKg.ToString("0.###", CultureInfo.InvariantCulture) + " kg | " +
                    (_comparison.WithinPublishedWeightRange ? "within range" : "outside range"));
                if (_comparison.ReferenceDailyFeedIntakeKg.HasValue)
                    GUILayout.Label("Reference daily feed: " +
                        (_comparison.ReferenceDailyFeedIntakeKg.Value * 1000).ToString("0", CultureInfo.InvariantCulture) + " g");
                if (_comparison.ReferenceCumulativeFeedIntakeKg.HasValue)
                    GUILayout.Label("Reference cumulative feed: " +
                        (_comparison.ReferenceCumulativeFeedIntakeKg.Value).ToString("0.###", CultureInfo.InvariantCulture) + " kg");
                if (_comparison.ReferenceFeedConversionRatio.HasValue)
                    GUILayout.Label("Reference FCR: " +
                        _comparison.ReferenceFeedConversionRatio.Value.ToString("0.000", CultureInfo.InvariantCulture));
                GUILayout.Label("Source: " + _comparison.SourcePublisher + " — " + _comparison.SourceTitle);
            }
            else
            {
                if (!_identity.BirthTimeKnown)
                    GUILayout.Label("Birth time is unknown. The measured condition is saved, but age-based comparison is withheld.");
                else if (_identity.SpeciesCode == "chicken" || _identity.SpeciesCode == "duck")
                    GUILayout.Label("No exact-age benchmark is available for this registered breed/line. No substitute breed is used.");
                else
                    GUILayout.Label("No sourced performance benchmark is registered for this species yet. Measured condition history remains available.");
            }

            GUILayout.Label("Condition scores are normalized player observations, not veterinary diagnoses or species-specific BCS. Poultry feed/FCR values are population reference objectives, not measured individual intake or FCR.");
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndArea();
        }

        private async void RecordCondition()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready || _identity == null) return;
            _busy = true;
            try
            {
                if (_identity.BirthTimeKnown && _currentTime < _identity.BirthTime)
                    throw new InvalidOperationException("Observation time cannot precede the animal's birth.");

                double weight = Parse(_weightKg, "Live weight", 0.001, 100000);
                double body = Parse(_bodyCondition, "Body condition score", 0, 5);
                double health = Parse(_healthScore, "Health score", 0, 100);
                double hydration = Parse(_hydrationScore, "Hydration score", 0, 100);
                double stress = Parse(_stressScore, "Stress score", 0, 100);

                var snapshot = new AnimalConditionSnapshot(_identity.Id, _currentTime,
                    weight, body, health, hydration, stress);
                await _health.AppendConditionAsync(_farmId, snapshot);
                await RefreshAsync();
                _status = "Saved measured condition at simulation hour " + _currentTime.TotalHours + ".";
            }
            catch (Exception exception)
            {
                _status = "Condition recording failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private static AnimalConditionSnapshot ToSnapshot(PersistedAnimalConditionSnapshot value) =>
            new AnimalConditionSnapshot(value.AnimalId, value.ObservedAt, value.LiveWeightKg,
                value.BodyConditionScore, value.HealthScore, value.HydrationScore, value.StressScore);

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(205));
            value = GUILayout.TextField(value);
            GUILayout.EndHorizontal();
            return value;
        }

        private static double Parse(string value, string label, double minimum, double maximum)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ||
                double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed < minimum || parsed > maximum)
                throw new ArgumentException(label + " must be between " + minimum + " and " + maximum + ".");
            return parsed;
        }
    }
}
