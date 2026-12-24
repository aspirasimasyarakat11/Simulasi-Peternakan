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
    /// Player workbench for measured poultry condition, persistent laying schedules,
    /// individual egg production, and sale of traceable egg lots.
    /// </summary>
    public sealed class AvianProductionWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private readonly AvianLayingService _layingService = new AvianLayingService();
        private SqliteAnimalRepository _animals;
        private SqliteAnimalHealthStore _health;
        private SqliteAvianLayingScheduleStore _schedules;
        private SqliteProductionInventoryStore _inventory;
        private SqliteFarmFinanceStore _finance;
        private PrototypeAnimalSelectionController _selection;
        private Func<Task> _afterSale;
        private readonly List<ProductionLotInventory> _eggLots = new List<ProductionLotInventory>();
        private PersistedAvianLayingSchedule _schedule;
        private AnimalIdentity _animal;
        private AnimalConditionSnapshot _latestCondition;
        private string _farmId;
        private string _loadedAnimalId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private decimal _balance;
        private string _liveWeight = "";
        private string _bodyCondition = "";
        private string _healthScore = "";
        private string _hydration = "";
        private string _stress = "";
        private string _layingIntervalHours = "48";
        private string _duckMinimumAgeDays = "172";
        private string _eggSalePrice = "2500";
        private string _eggSaleQuantity = "1";
        private string _status = "Select a female chicken or domestic duck to inspect laying production.";
        private Vector2 _scrollPosition;

        public bool IsVisible => _visible;
        public bool IsReady => _ready;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection, Func<Task> afterSale = null)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _animals = new SqliteAnimalRepository(database);
            _health = new SqliteAnimalHealthStore(database);
            _schedules = new SqliteAvianLayingScheduleStore(database);
            _inventory = new SqliteProductionInventoryStore(database);
            _finance = new SqliteFarmFinanceStore(database);
            _afterSale = afterSale;
            _ = RefreshAsync();
        }

        public void SetSimulationTime(SimulationTime currentTime) => _currentTime = currentTime;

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
            if (_animals == null || _selection == null || _refreshing) return;
            _refreshing = true;
            _ready = false;
            try
            {
                var actor = _selection.SelectedAnimal;
                if (actor == null || !AnimalId.TryParse(actor.PersistentAnimalId, out var animalId))
                {
                    _animal = null;
                    _latestCondition = null;
                    _schedule = null;
                    // Keep the raw token for an unregistered prototype actor so OnGUI
                    // does not request the same database refresh on every rendered frame.
                    _loadedAnimalId = actor == null ? null : actor.PersistentAnimalId;
                    _eggLots.Clear();
                    _status = "Select a registered chicken or domestic duck in the farm.";
                    _balance = await _finance.GetBalanceAsync(_farmId);
                    _ready = true;
                    return;
                }

                if (!string.Equals(_loadedAnimalId, animalId.ToString(), StringComparison.Ordinal))
                {
                    _liveWeight = "";
                    _bodyCondition = "";
                    _healthScore = "";
                    _hydration = "";
                    _stress = "";
                    _layingIntervalHours = actor.Species == "duck" ? "36" : "48";
                }
                _loadedAnimalId = animalId.ToString();
                _animal = await _animals.GetAsync(animalId);
                if (_animal == null)
                    throw new InvalidOperationException("Selected animal was not found in the persistent farm database.");

                if (_animal.SpeciesCode != "chicken" && _animal.SpeciesCode != "duck")
                {
                    _schedule = null;
                    _status = "This workbench handles chickens and domestic ducks only.";
                }
                else if (_animal.Sex != AnimalSex.Female)
                {
                    _schedule = null;
                    _status = "Only a recorded female bird can have a laying schedule. Sex is " + _animal.Sex + ".";
                }
                else if (!_animal.BirthTimeKnown)
                {
                    _schedule = null;
                    _status = "Birth time is unknown. Record a verified hatch/birth time before calculating laying age.";
                }
                else
                {
                    _schedule = await _schedules.ReadAsync(_farmId, animalId);
                    _status = _schedule == null
                        ? "No laying schedule exists. Create one after reviewing the farm's laying interval."
                        : "Laying schedule restored from SQLite.";
                }

                var conditions = await _health.ReadConditionsByAnimalAsync(animalId);
                if (conditions.Count > 0)
                {
                    var latest = conditions[conditions.Count - 1];
                    _latestCondition = new AnimalConditionSnapshot(latest.AnimalId,
                        latest.ObservedAt, latest.LiveWeightKg, latest.BodyConditionScore,
                        latest.HealthScore, latest.HydrationScore, latest.StressScore);
                    _liveWeight = latest.LiveWeightKg.ToString("0.###", CultureInfo.InvariantCulture);
                    _bodyCondition = latest.BodyConditionScore.ToString("0.##", CultureInfo.InvariantCulture);
                    _healthScore = latest.HealthScore.ToString("0.##", CultureInfo.InvariantCulture);
                    _hydration = latest.HydrationScore.ToString("0.##", CultureInfo.InvariantCulture);
                    _stress = latest.StressScore.ToString("0.##", CultureInfo.InvariantCulture);
                }
                else
                {
                    _latestCondition = null;
                }

                _eggLots.Clear();
                foreach (var lot in await _inventory.GetLotsByFarmAsync(_farmId))
                    if (lot.OutputType == ProductionOutputType.Egg &&
                        string.Equals(lot.UnitCode, "egg", StringComparison.OrdinalIgnoreCase) &&
                        lot.QuantityAvailable > 0)
                        _eggLots.Add(lot);
                _eggLots.Sort((a, b) => a.FirstRecordedHour.CompareTo(b.FirstRecordedHour));
                _balance = await _finance.GetBalanceAsync(_farmId);
            }
            catch (Exception exception)
            {
                _status = "Poultry workbench load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
                _refreshing = false;
            }
        }

        private AvianLayingProfile BuildProfile()
        {
            if (_animal == null) throw new InvalidOperationException("Select a bird first.");
            if (!long.TryParse(_layingIntervalHours, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out long interval) || interval < 1 || interval > 24 * 7)
                throw new ArgumentException("Laying interval must be between 1 and 168 hours.");

            if (_animal.SpeciesCode == "chicken")
                return AvianLayingProfileFactory.CreateBackyardChickenLayer(
                    interval, 2.0, 4.0, 60, 60, 50, 72);

            if (!long.TryParse(_duckMinimumAgeDays, NumberStyles.Integer,
                CultureInfo.InvariantCulture, out long duckAge) || duckAge < 1 || duckAge > 1000)
                throw new ArgumentException("Duck first-lay planning age must be between 1 and 1000 days.");
            return AvianLayingProfileFactory.CreateDuckLayer(
                duckAge, interval, 2.0, 4.0, 60, 60, 50, 72);
        }

        private async void CreateSchedule()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_animal == null || _animal.Sex != AnimalSex.Female ||
                    (_animal.SpeciesCode != "chicken" && _animal.SpeciesCode != "duck") ||
                    !_animal.BirthTimeKnown)
                    throw new InvalidOperationException("A known-age female chicken or domestic duck is required.");
                var profile = BuildProfile();
                var maturityHour = checked(_animal.BirthTime.TotalHours +
                    profile.MinimumLayingAgeDays * 24);
                var firstDue = new SimulationTime(Math.Max(maturityHour, _currentTime.TotalHours));
                var schedule = new AvianLayingSchedule(_animal.Id, _animal.SpeciesCode, firstDue);
                await _schedules.CreateAsync(_farmId, schedule);
                string successMessage = "Laying schedule created. First eligible age gate: day " +
                    profile.MinimumLayingAgeDays + "; first scheduled attempt: hour " +
                    firstDue.TotalHours + ".";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Schedule creation failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void RecordConditionObservation()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_animal == null || _animal.Sex != AnimalSex.Female ||
                    (_animal.SpeciesCode != "chicken" && _animal.SpeciesCode != "duck") ||
                    !_animal.BirthTimeKnown)
                    throw new InvalidOperationException("A known-age female chicken or domestic duck is required.");

                double weight = ParsePositive(_liveWeight, "live weight");
                double bcs = ParseRange(_bodyCondition, 0, 5, "body condition score");
                double health = ParseRange(_healthScore, 0, 100, "health score");
                double hydration = ParseRange(_hydration, 0, 100, "hydration score");
                double stress = ParseRange(_stress, 0, 100, "stress score");
                _latestCondition = new AnimalConditionSnapshot(_animal.Id, _currentTime,
                    weight, bcs, health, hydration, stress);
                await _health.AppendConditionAsync(_farmId, _latestCondition);
                string successMessage = "Condition observation saved at hour " + _currentTime.TotalHours +
                    ". It can support due laying attempts at or after this observation while still fresh.";
                await RefreshAsync();
                _status = successMessage;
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

        private async void ProcessDueAttempts()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_animal == null || _schedule == null)
                    throw new InvalidOperationException("Select an eligible bird and create its laying schedule first.");
                if (_latestCondition == null)
                    throw new InvalidOperationException("Record a condition observation before processing laying attempts.");
                if (_currentTime < _schedule.Schedule.NextLayAt)
                    throw new InvalidOperationException("The next laying attempt is not due yet.");

                var profile = BuildProfile();
                var clutch = new AvianEggClutch(Guid.NewGuid(), _animal.Id,
                    _animal.SpeciesCode, _schedule.Schedule.NextLayAt);
                var result = _layingService.ProcessDue(_animal, AnimalLifecycleStatus.Alive,
                    _latestCondition, profile, _schedule.Schedule, clutch, _currentTime);

                if (result.Attempts.Count == 0)
                {
                    _status = "No attempt was processed. Record a fresh condition observation at or before the scheduled due hour; missed opportunities are never backdated.";
                    return;
                }

                if (result.EggsLaid.Count > 0)
                {
                    await _schedules.PersistAttemptsWithClutchAsync(_farmId, clutch,
                        _schedule.Schedule, result.Attempts, result.EggsLaid,
                        result.ProductionRecords);
                }
                else
                {
                    await _schedules.PersistAttemptsAsync(_farmId, Guid.Empty,
                        _schedule.Schedule, result.Attempts, result.EggsLaid,
                        result.ProductionRecords);
                }

                string successMessage = "Processed " + result.Attempts.Count + " laying attempt(s): " +
                    result.EggsLaid.Count + " egg(s) laid, " + result.AttemptsSkipped +
                    " skipped. Egg records, production lots, and schedule were committed together.";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Laying processing failed: " + exception.Message +
                    " Refresh the schedule before retrying if an attempt was advanced in memory.";
                await RefreshAsync();
            }
            finally
            {
                _busy = false;
            }
        }

        private async void SellOldestEggLot()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_eggLots.Count == 0) throw new InvalidOperationException("No measured egg inventory is available to sell.");
                if (!decimal.TryParse(_eggSalePrice, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out decimal unitPrice) || unitPrice <= 0)
                    throw new ArgumentException("Enter a sale price greater than zero per egg.");

                var lot = _eggLots[0];
                if (!decimal.TryParse(_eggSaleQuantity, NumberStyles.Number,
                    CultureInfo.InvariantCulture, out decimal quantity) ||
                    quantity <= 0 || quantity != decimal.Truncate(quantity) ||
                    quantity > (decimal)lot.QuantityAvailable)
                    throw new ArgumentException("Egg sale quantity must be a whole number between 1 and the oldest lot's available stock.");
                var sale = await _inventory.SellLotAsync(_farmId, lot.LotId,
                    quantity, unitPrice, "IDR", _currentTime,
                    "egg-sale-" + Guid.NewGuid().ToString("N"));
                _balance = await _finance.GetBalanceAsync(_farmId);
                if (_afterSale != null) await _afterSale();
                string successMessage = "Sold " + quantity.ToString("0.###", CultureInfo.InvariantCulture) +
                    " eggs from lot " + lot.LotId + " for Rp " +
                    sale.TotalPrice.ToString("N0", CultureInfo.InvariantCulture) +
                    ". Cash balance: Rp " + _balance.ToString("N0", CultureInfo.InvariantCulture) + ".";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Egg sale failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            string selectedId = _selection == null || _selection.SelectedAnimal == null
                ? null : _selection.SelectedAnimal.PersistentAnimalId;
            if (!_busy && _ready &&
                !string.Equals(selectedId, _loadedAnimalId, StringComparison.Ordinal))
                _ = RefreshAsync();

            GUILayout.BeginArea(new Rect(Screen.width - 430, 16, 410, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("POULTRY PRODUCTION  |  SQLITE");
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();
            if (!_ready)
            {
                GUILayout.Label("Loading selected bird and saved laying history...", GUI.skin.textArea);
                GUILayout.EndArea();
                return;
            }

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            GUILayout.Label("Farm cash: Rp " + _balance.ToString("N0", CultureInfo.InvariantCulture));
            if (_animal == null)
                GUILayout.Label(_status, GUI.skin.textArea);
            else
            {
                GUILayout.Label("Selected: " + _animal.SpeciesCode.ToUpperInvariant() +
                    "  |  " + _animal.Id);
                GUILayout.Label("Sex: " + _animal.Sex + "  |  Birth time known: " + _animal.BirthTimeKnown);
                if (_animal.BirthTimeKnown && _currentTime >= _animal.BirthTime)
                    GUILayout.Label("Age: " + ((_currentTime.TotalHours - _animal.BirthTime.TotalHours) / 24.0).ToString("0.0") + " days");

                if (_animal.SpeciesCode == "chicken" || _animal.SpeciesCode == "duck")
                {
                    GUILayout.Space(5);
                    GUILayout.Label("Laying profile settings");
                    _layingIntervalHours = Field("Laying interval (hours; farm setting)", _layingIntervalHours);
                    if (_animal.SpeciesCode == "duck")
                        _duckMinimumAgeDays = Field("Duck first-lay planning age (days)", _duckMinimumAgeDays);
                    GUILayout.Label(_animal.SpeciesCode == "chicken"
                        ? "Chicken onset uses the backyard-hen reference (~180 days). Interval is a farm setting."
                        : "Duck age and interval are configurable planning settings; published genotype means are not individual guarantees.",
                        GUI.skin.textArea);

                    if (_schedule == null)
                    {
                        GUI.enabled = !_busy && _animal.Sex == AnimalSex.Female && _animal.BirthTimeKnown;
                        if (GUILayout.Button("Create persistent laying schedule")) CreateSchedule();
                        GUI.enabled = true;
                    }
                    else
                    {
                        GUILayout.Label("Next due: hour " + _schedule.Schedule.NextLayAt.TotalHours);
                        GUILayout.Label("Eggs laid: " + _schedule.Schedule.EggsLaid +
                            "  |  Attempts skipped: " + _schedule.Schedule.AttemptsSkipped);
                        GUILayout.Label("Last attempt: " + (_schedule.Schedule.LastAttemptAt.HasValue
                            ? "hour " + _schedule.Schedule.LastAttemptAt.Value.TotalHours : "none"));

                        GUILayout.Space(5);
                        GUILayout.Label("Record current condition (measured / assessed)");
                        _liveWeight = Field("Live weight (kg)", _liveWeight);
                        _bodyCondition = Field("Body condition (0–5)", _bodyCondition);
                        _healthScore = Field("Health score (0–100)", _healthScore);
                        _hydration = Field("Hydration score (0–100)", _hydration);
                        _stress = Field("Stress score (0–100)", _stress);
                        GUILayout.Label("These are player-entered observations, not an automatic diagnosis or sensor reading.",
                            GUI.skin.textArea);
                        if (_latestCondition != null)
                            GUILayout.Label("Latest condition observation: hour " + _latestCondition.ObservedAt.TotalHours);
                        GUI.enabled = !_busy;
                        if (GUILayout.Button("Save condition observation")) RecordConditionObservation();
                        GUI.enabled = !_busy && _latestCondition != null &&
                            _currentTime >= _schedule.Schedule.NextLayAt;
                        if (GUILayout.Button("Process due laying attempts")) ProcessDueAttempts();
                        GUI.enabled = true;
                    }
                }
            }

            GUILayout.Space(8);
            GUILayout.Label("Saleable egg inventory");
            decimal totalEggsAvailable = _eggLots.Sum(lot => (decimal)lot.QuantityAvailable);
            GUILayout.Label("Total available: " + totalEggsAvailable.ToString("0", CultureInfo.InvariantCulture) + " eggs");
            foreach (var lot in _eggLots)
                GUILayout.Label(lot.LotId + "  |  " +
                    lot.QuantityAvailable.ToString("0.###", CultureInfo.InvariantCulture) + " eggs available");
            _eggSaleQuantity = Field("Quantity to sell from oldest lot (whole eggs)", _eggSaleQuantity);
            _eggSalePrice = Field("Sale price (Rp per egg)", _eggSalePrice);
            GUI.enabled = !_busy && _eggLots.Count > 0;
            if (GUILayout.Button("Sell selected quantity from oldest lot"))
                SellOldestEggLot();
            GUI.enabled = true;
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static string Field(string label, string value)
        {
            GUILayout.Label(label);
            return GUILayout.TextField(value);
        }

        private static double ParsePositive(string value, string label)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result) ||
                double.IsNaN(result) || double.IsInfinity(result) || result <= 0)
                throw new ArgumentException("Enter a measured " + label + " greater than zero.");
            return result;
        }

        private static double ParseRange(string value, double minimum, double maximum, string label)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result) ||
                double.IsNaN(result) || double.IsInfinity(result) || result < minimum || result > maximum)
                throw new ArgumentException(label + " must be between " + minimum + " and " + maximum + ".");
            return result;
        }
    }
}
