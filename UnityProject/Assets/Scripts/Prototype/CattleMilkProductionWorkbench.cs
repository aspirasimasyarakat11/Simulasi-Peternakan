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
    /// Records measured milk against the currently selected female cattle identity.
    /// Lactation timing is explicitly entered from a verified calving event; no yield is forecast.
    /// </summary>
    public sealed class CattleMilkProductionWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private SqliteAnimalRepository _animals;
        private SqliteAnimalProductionStore _production;
        private SqliteProductionInventoryStore _inventory;
        private SqliteFarmFinanceStore _finance;
        private PrototypeAnimalSelectionController _selection;
        private AnimalIdentity _animal;
        private readonly List<ProductionLotInventory> _milkLots = new List<ProductionLotInventory>();
        private string _farmId;
        private string _loadedAnimalId;
        private string _calvingHour = "";
        private string _lactationNumber = "";
        private string _quantityLitres = "";
        private string _qualityScore = "";
        private string _unitPrice = "2500";
        private string _saleQuantity = "";
        private string _notes = "";
        private string _status = "Select a registered female cattle to record measured milk.";
        private decimal _balance;
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private Vector2 _scroll;

        public bool IsVisible => _visible;
        public bool IsReady => _ready;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _animals = new SqliteAnimalRepository(database);
            _production = new SqliteAnimalProductionStore(database);
            _inventory = new SqliteProductionInventoryStore(database);
            _finance = new SqliteFarmFinanceStore(database);
            _ = RefreshAsync();
        }

        public void SetSimulationTime(SimulationTime time) => _currentTime = time;
        public void Toggle() { _visible = !_visible; if (_visible) _ = RefreshAsync(); }
        public void SetVisible(bool visible) { _visible = visible; if (visible) _ = RefreshAsync(); }

        public async Task RefreshAsync()
        {
            if (_animals == null || _selection == null || _refreshing) return;
            _refreshing = true;
            _ready = false;
            try
            {
                var actor = _selection.SelectedAnimal;
                if (actor == null || !AnimalId.TryParse(actor.PersistentAnimalId, out var id))
                {
                    _animal = null;
                    // Cache the raw selection token too: an unregistered prototype actor
                    // must not trigger a database refresh on every visible GUI frame.
                    _loadedAnimalId = actor == null ? null : actor.PersistentAnimalId;
                    _status = "Select a registered female cattle in the farm.";
                }
                else
                {
                    string idText = id.ToString();
                    if (!string.Equals(_loadedAnimalId, idText, StringComparison.Ordinal))
                    {
                        _quantityLitres = "";
                        _qualityScore = "";
                        _notes = "";
                    }
                    _loadedAnimalId = idText;
                    _animal = await _animals.GetAsync(id);
                    if (_animal == null) throw new InvalidOperationException("Selected animal was not found in the farm database.");
                    if (_animal.SpeciesCode != "cattle" || _animal.Sex != AnimalSex.Female)
                        _status = "Milk recording requires a registered female cattle identity.";
                    else
                        _status = "Ready for a measured milking event. Enter the verified calving hour and lactation number.";
                }

                _milkLots.Clear();
                foreach (var lot in await _inventory.GetLotsByFarmAsync(_farmId))
                    if (lot.OutputType == ProductionOutputType.Milk &&
                        string.Equals(lot.UnitCode, "litre", StringComparison.OrdinalIgnoreCase) &&
                        lot.QuantityAvailable > 0)
                        _milkLots.Add(lot);
                _milkLots.Sort((a, b) => a.FirstRecordedHour.CompareTo(b.FirstRecordedHour));
                _balance = await _finance.GetBalanceAsync(_farmId);
            }
            catch (Exception ex) { _status = "Milk workbench load failed: " + ex.Message; }
            finally { _ready = true; _refreshing = false; }
        }

        private async void RecordMeasuredMilk()
        {
            using var lease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_animal == null || _animal.SpeciesCode != "cattle" || _animal.Sex != AnimalSex.Female)
                    throw new InvalidOperationException("Select a registered female cattle first.");
                long calvingHour = ParseLong(_calvingHour, "verified calving hour", 0, _currentTime.TotalHours);
                int parity = (int)ParseLong(_lactationNumber, "lactation number", 1, 30);
                double quantity = ParsePositive(_quantityLitres, "measured milk quantity");
                double quality = ParseRange(_qualityScore, 0, 100, "milk quality score");
                var calvingAt = new SimulationTime(calvingHour);
                if (_currentTime < calvingAt)
                    throw new InvalidOperationException("Calving hour cannot be later than current simulation time.");

                var ledger = new AnimalProductionLedger(_animal.Id);
                string lotId = "milk-" + Guid.NewGuid().ToString("N");
                var record = new DairyMilkRecordingService().RecordMeasuredMilk(
                    _animal, ledger, calvingAt, _currentTime, parity, quantity, quality, lotId,
                    string.IsNullOrWhiteSpace(_notes) ? "Player-entered measured milking event." : _notes.Trim());
                await _production.AppendAsync(_farmId, record);

                var assessment = new CattleDairyLactationAssessmentEngine().Assess(
                    calvingAt, _currentTime, CattleDairyBiologyProfileFactory.Create(), parity);
                await RefreshAsync();
                _status = "Saved " + quantity.ToString("0.###", CultureInfo.InvariantCulture) +
                    " L for " + _animal.Id + " | lot " + lotId + " | " +
                    assessment.DaysInMilk + " days in milk | " + assessment.Stage +
                    ". Quantity is measured input, not a simulated estimate.";
            }
            catch (Exception ex) { _status = "Milk recording failed: " + ex.Message; }
            finally { _busy = false; }
        }

        private async void SellSelectedMilkLot()
        {
            using var lease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_milkLots.Count == 0) throw new InvalidOperationException("No measured milk inventory is available.");
                var lot = _milkLots[0];
                decimal quantity = ParseDecimal(_saleQuantity, "sale quantity");
                decimal price = ParseDecimal(_unitPrice, "sale price per litre");
                if (quantity <= 0 || quantity > (decimal)lot.QuantityAvailable)
                    throw new ArgumentException("Sale quantity must be positive and not exceed the oldest lot's available litres.");
                var sale = await _inventory.SellLotAsync(_farmId, lot.LotId, quantity,
                    price, "IDR", _currentTime, "milk-sale-" + Guid.NewGuid().ToString("N"));
                await RefreshAsync();
                _status = "Sold " + quantity.ToString("0.###", CultureInfo.InvariantCulture) +
                    " L from " + lot.LotId + " for Rp " + sale.TotalPrice.ToString("N0", CultureInfo.InvariantCulture) +
                    ". Inventory and farm finance were committed atomically.";
            }
            catch (Exception ex) { _status = "Milk sale failed: " + ex.Message; }
            finally { _busy = false; }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            string selectedId = _selection?.SelectedAnimal == null ? null : _selection.SelectedAnimal.PersistentAnimalId;
            if (!_busy && _ready && !string.Equals(selectedId, _loadedAnimalId, StringComparison.Ordinal))
                _ = RefreshAsync();

            GUILayout.BeginArea(new Rect(Screen.width - 440, 16, 420, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("DAIRY MILK PRODUCTION  |  SQLITE");
            if (GUILayout.Button("Close", GUILayout.Width(60))) _visible = false;
            GUILayout.EndHorizontal();
            if (!_ready) { GUILayout.Label("Loading selected cattle and milk inventory..."); GUILayout.EndArea(); return; }
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("Farm cash: Rp " + _balance.ToString("N0", CultureInfo.InvariantCulture));
            GUILayout.Label(_animal == null ? "No registered animal selected." :
                "Selected: " + _animal.SpeciesCode.ToUpperInvariant() + " | " + _animal.Id + " | " + _animal.Sex);
            if (_animal != null && _animal.SpeciesCode == "cattle" && _animal.Sex == AnimalSex.Female)
            {
                GUILayout.Label("Measured milking record");
                _calvingHour = Field("Verified calving simulation hour", _calvingHour);
                _lactationNumber = Field("Lactation / parity number", _lactationNumber);
                _quantityLitres = Field("Measured milk quantity (litres)", _quantityLitres);
                _qualityScore = Field("Measured / assessed quality score (0–100)", _qualityScore);
                _notes = Field("Observation notes (optional)", _notes);
                GUILayout.Label("No yield is auto-generated. Calving time and milk quantity must be verified inputs.", GUI.skin.textArea);
                GUI.enabled = !_busy;
                if (GUILayout.Button("Save measured milk record")) RecordMeasuredMilk();
                GUI.enabled = true;
            }
            GUILayout.Space(8);
            GUILayout.Label("Available traceable milk lots");
            foreach (var lot in _milkLots)
                GUILayout.Label(lot.LotId + " | " + lot.QuantityAvailable.ToString("0.###", CultureInfo.InvariantCulture) +
                    " L available | quality " + lot.AverageQuality.ToString("0.##", CultureInfo.InvariantCulture));
            _saleQuantity = Field("Litres to sell from oldest lot", _saleQuantity);
            _unitPrice = Field("Sale price (Rp per litre)", _unitPrice);
            GUI.enabled = !_busy && _milkLots.Count > 0;
            if (GUILayout.Button("Sell quantity from oldest milk lot")) SellSelectedMilkLot();
            GUI.enabled = true;
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static string Field(string label, string value) { GUILayout.Label(label); return GUILayout.TextField(value); }
        private static long ParseLong(string value, string label, long min, long max)
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long n) || n < min || n > max)
                throw new ArgumentException(label + " must be between " + min + " and " + max + ".");
            return n;
        }
        private static double ParsePositive(string value, string label)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ||
                double.IsNaN(n) || double.IsInfinity(n) || n <= 0) throw new ArgumentException(label + " must be greater than zero.");
            return n;
        }
        private static double ParseRange(string value, double min, double max, string label)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ||
                double.IsNaN(n) || double.IsInfinity(n) || n < min || n > max) throw new ArgumentException(label + " must be between " + min + " and " + max + ".");
            return n;
        }
        private static decimal ParseDecimal(string value, string label)
        {
            if (!decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal n) || n <= 0)
                throw new ArgumentException(label + " must be greater than zero.");
            return n;
        }
    }
}
