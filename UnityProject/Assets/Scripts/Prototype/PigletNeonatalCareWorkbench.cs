using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Records append-only, player-observed neonatal care for individually identified piglets.
    /// This is an observation ledger, not a diagnosis or survival prediction system.
    /// </summary>
    public sealed class PigletNeonatalCareWorkbench : MonoBehaviour
    {
        private static readonly string[] VigorLabels =
            { "Not assessed", "Alert", "Weak observed", "Unresponsive observed" };
        private static readonly string[] VigorCodes =
            { "not_assessed", "alert", "weak_observed", "unresponsive_observed" };
        private static readonly string[] SurvivalLabels =
            { "Unknown", "Alive observed", "Deceased observed" };
        private static readonly string[] SurvivalCodes =
            { "unknown", "alive_observed", "deceased_observed" };

        private SqliteDatabase _database;
        private SqliteAnimalRepository _animals;
        private SqlitePigletNeonatalObservationStore _store;
        private AnimalIdentity[] _piglets = Array.Empty<AnimalIdentity>();
        private AnimalIdentity[] _farmNursingSows = Array.Empty<AnimalIdentity>();
        private AnimalIdentity[] _nursingSows = Array.Empty<AnimalIdentity>();
        private PigletNeonatalObservation[] _history = Array.Empty<PigletNeonatalObservation>();
        private string _farmId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private int _pigletIndex;
        private int _nursingDamIndex;
        private int _vigorIndex;
        private int _survivalIndex;
        private string _birthWeightKg = "";
        private string _firstColostrumHour = "";
        private string _colostrumVolumeMl = "";
        private string _colostrumBrix = "";
        private string _mortalityReason = "";
        private string _notes = "";
        private string _status = "Select a registered piglet.";
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private Vector2 _scroll;

        public bool IsVisible => _visible;

        public void InitializePersistent(SqliteDatabase database, string farmId)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _animals = new SqliteAnimalRepository(database);
            _store = new SqlitePigletNeonatalObservationStore(database);
            _ = RefreshAsync();
        }

        public void SetSimulationTime(SimulationTime time)
        {
            if (_currentTime != time)
            {
                _currentTime = time;
                if (_visible) _ = RefreshAsync();
            }
        }

        public void Toggle()
        {
            _visible = !_visible;
            if (_visible) _ = RefreshAsync();
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (visible) _ = RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            if (_animals == null || _refreshing || _busy) return;
            _refreshing = true;
            _ready = false;
            try
            {
                var farmAnimals = (await _animals.GetByFarmAsync(_farmId)).ToArray();
                _piglets = farmAnimals.Where(x => x.SpeciesCode == "pig" && x.BirthTimeKnown)
                    .OrderBy(x => x.BirthTime.TotalHours).ToArray();
                _farmNursingSows = farmAnimals.Where(x => x.SpeciesCode == "pig" &&
                    x.Sex == AnimalSex.Female).ToArray();
                _history = (await _store.ReadByFarmAsync(_farmId)).ToArray();
                _pigletIndex = Math.Min(_pigletIndex, Math.Max(0, _piglets.Length - 1));
                if (_piglets.Length == 0)
                    _status = "No registered piglets with verified birth times are owned by this farm.";
                else
                {
                    ConfigureCurrentPiglet();
                    _status = "Loaded " + _piglets.Length + " registered piglet(s) and " +
                        _history.Length + " immutable care observation(s).";
                }
            }
            catch (Exception exception)
            {
                _status = "Piglet care history load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
                _refreshing = false;
            }
        }

        private void ConfigureCurrentPiglet()
        {
            if (_piglets.Length == 0)
            {
                _nursingDamIndex = 0;
                return;
            }

            var piglet = _piglets[_pigletIndex];
            _nursingSows = _farmNursingSows.Where(x => x.Id != piglet.Id).ToArray();
            var latest = _history.Where(x => x.PigletId == piglet.Id)
                .OrderBy(x => x.RecordedAt.TotalHours).LastOrDefault();
            AnimalId? nursingDam = latest == null ? piglet.DamId : latest.NursingDamId;
            int sowIndex = nursingDam.HasValue
                ? Array.FindIndex(_nursingSows, x => x.Id == nursingDam.Value)
                : -1;
            _nursingDamIndex = sowIndex < 0 ? 0 : sowIndex + 1;
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 440, 16, 420, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("PIGLET CARE  |  NEONATAL RECORDS");
            if (GUILayout.Button("Refresh", GUILayout.Width(64))) _ = RefreshAsync();
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (!_ready)
                GUILayout.Label("Loading registered piglets and care history...");
            else if (_piglets.Length == 0)
                GUILayout.Label(_status);
            else
            {
                GUILayout.Label("1. Select individually identified piglet");
                int next = GUILayout.SelectionGrid(_pigletIndex,
                    _piglets.Select(x => x.BreedId + " | " + ShortId(x.Id) +
                        " | " + x.Sex + " | born h" + x.BirthTime.TotalHours).ToArray(), 1);
                if (next != _pigletIndex)
                {
                    _pigletIndex = next;
                    ConfigureCurrentPiglet();
                    _birthWeightKg = "";
                    _firstColostrumHour = "";
                    _colostrumVolumeMl = "";
                    _colostrumBrix = "";
                    _mortalityReason = "";
                    _notes = "";
                }

                var piglet = _piglets[_pigletIndex];
                GUILayout.Label("Permanent ID: " + piglet.Id);
                GUILayout.Label("Genetic dam: " + (piglet.DamId.HasValue ? ShortId(piglet.DamId.Value) : "Unknown"));
                GUILayout.Label("Genetic sire: " + (piglet.SireId.HasValue ? ShortId(piglet.SireId.Value) : "Unknown"));
                GUILayout.Label("Verified birth hour: " + piglet.BirthTime.TotalHours +
                    " | current simulation hour: " + _currentTime.TotalHours);

                GUILayout.Space(6);
                GUILayout.Label("2. Record observed measurements (leave unknown values blank)");
                _birthWeightKg = Field("Measured birth weight (kg)", _birthWeightKg);
                GUILayout.Label("Observed vigor");
                _vigorIndex = GUILayout.SelectionGrid(_vigorIndex, VigorLabels, 2);
                _firstColostrumHour = Field("First colostrum hour", _firstColostrumHour);
                _colostrumVolumeMl = Field("Measured colostrum volume (ml)", _colostrumVolumeMl);
                _colostrumBrix = Field("Measured colostrum Brix (%)", _colostrumBrix);

                GUILayout.Label("Current nursing sow (genetic parentage never changes)");
                string[] sowOptions = new[] { "No nursing sow recorded" }.Concat(
                    _nursingSows.Select(x => x.BreedId + " | " + ShortId(x.Id))).ToArray();
                _nursingDamIndex = GUILayout.SelectionGrid(
                    Mathf.Clamp(_nursingDamIndex, 0, sowOptions.Length - 1), sowOptions, 1);

                GUILayout.Label("Observed survival status");
                _survivalIndex = GUILayout.SelectionGrid(_survivalIndex, SurvivalLabels, 3);
                if (_survivalIndex == 2)
                    _mortalityReason = Field("Observed mortality reason", _mortalityReason);
                _notes = GUILayout.TextArea(_notes, GUILayout.MinHeight(42));
                GUI.enabled = !_busy && _currentTime >= piglet.BirthTime;
                if (GUILayout.Button("Append piglet care observation to SQLite"))
                    RecordObservation();
                GUI.enabled = true;

                GUILayout.Space(8);
                var records = _history.Where(x => x.PigletId == piglet.Id)
                    .OrderByDescending(x => x.RecordedAt.TotalHours).Take(8).ToArray();
                GUILayout.Label("3. Recorded history (" + records.Length + " latest event(s))");
                foreach (var item in records)
                {
                    GUILayout.Label("Hour " + item.RecordedAt.TotalHours + " | " +
                        item.SurvivalObservationCode + " | vigor: " + item.VigorObservationCode);
                    if (item.BirthWeightKg.HasValue)
                        GUILayout.Label("Birth weight: " + item.BirthWeightKg.Value.ToString("0.###", CultureInfo.InvariantCulture) + " kg");
                    if (item.NursingDamId.HasValue)
                        GUILayout.Label("Nursing sow: " + ShortId(item.NursingDamId.Value));
                    if (!string.IsNullOrWhiteSpace(item.Notes))
                        GUILayout.Label(item.Notes);
                }
                GUILayout.Label("All values are player-entered observations. No diagnosis, survival probability, treatment, or automatic growth effect is inferred.");
            }

            GUILayout.EndScrollView();
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndArea();
        }

        private async void RecordObservation()
        {
            // Claim the UI mutation synchronously before awaiting the database lease.
            // Otherwise two rapid clicks can queue and both append duplicate observations.
            if (_busy || !_ready || _piglets.Length == 0 || _database == null) return;
            _busy = true;
            try
            {
                using var lease = await _database.Operations.EnterMutationAsync();
                var piglet = _piglets[_pigletIndex];
                if (_currentTime < piglet.BirthTime)
                    throw new InvalidOperationException("Observation time cannot precede verified piglet birth.");
                double? weight = ParseOptional(_birthWeightKg, "birth weight", true);
                long? colostrumHour = ParseOptionalLong(_firstColostrumHour, "first colostrum hour");
                double? volume = ParseOptional(_colostrumVolumeMl, "colostrum volume", false);
                double? brix = ParseOptional(_colostrumBrix, "colostrum Brix", false);
                if (colostrumHour.HasValue &&
                    (colostrumHour.Value < piglet.BirthTime.TotalHours || colostrumHour.Value > _currentTime.TotalHours))
                    throw new ArgumentException("First-colostrum hour must be between birth and current simulation time.");
                if (brix.HasValue && (brix.Value < 0 || brix.Value > 100))
                    throw new ArgumentOutOfRangeException(nameof(_colostrumBrix), "Brix must be between 0 and 100.");
                if (_vigorIndex < 0 || _vigorIndex >= VigorCodes.Length)
                    throw new InvalidOperationException("Select an observed vigor category.");
                if (_survivalIndex < 0 || _survivalIndex >= SurvivalCodes.Length)
                    throw new InvalidOperationException("Select an observed survival category.");

                AnimalId? nursingDam = _nursingDamIndex <= 0 ? (AnimalId?)null :
                    _nursingSows[_nursingDamIndex - 1].Id;
                var observation = new PigletNeonatalObservation(piglet.Id, nursingDam, _farmId,
                    piglet.BirthTime, _currentTime, weight, VigorCodes[_vigorIndex],
                    colostrumHour.HasValue ? (SimulationTime?)new SimulationTime(colostrumHour.Value) : null,
                    volume, brix, SurvivalCodes[_survivalIndex],
                    _survivalIndex == 2 ? _mortalityReason : null,
                    string.IsNullOrWhiteSpace(_notes) ? null : _notes.Trim());
                await _store.RecordAsync(observation);
                _history = _history.Concat(new[] { observation }).ToArray();
                _birthWeightKg = "";
                _firstColostrumHour = "";
                _colostrumVolumeMl = "";
                _colostrumBrix = "";
                _mortalityReason = "";
                _notes = "";
                _status = "Saved append-only piglet observation at simulation hour " +
                    _currentTime.TotalHours + ".";
            }
            catch (Exception exception)
            {
                _status = "Piglet observation was not saved: " + exception.Message;
            }
            finally { _busy = false; }
        }

        private static string Field(string label, string value)
        {
            GUILayout.Label(label);
            return GUILayout.TextField(value ?? "");
        }

        private static double? ParseOptional(string raw, string label, bool positive)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
                double.IsNaN(value) || double.IsInfinity(value) ||
                (positive ? value <= 0 : value < 0))
                throw new ArgumentException(label + (positive ? " must be a positive number." : " must be zero or greater."));
            return value;
        }

        private static long? ParseOptionalLong(string raw, string label)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            if (!long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) || value < 0)
                throw new ArgumentException(label + " must be a non-negative whole simulation hour.");
            return value;
        }

        private static string ShortId(AnimalId id)
        {
            string value = id.ToString();
            return value.Length > 8 ? value.Substring(0, 8) : value;
        }
    }
}
