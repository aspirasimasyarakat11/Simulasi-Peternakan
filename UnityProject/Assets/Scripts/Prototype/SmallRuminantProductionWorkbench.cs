using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Records measured goat milk and sheep fleece for the currently selected individual,
    /// then sells traceable lots through the shared production inventory and farm ledger.
    /// No production quantity is synthesized.
    /// </summary>
    public sealed class SmallRuminantProductionWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private SqliteAnimalRepository _animals;
        private SqliteAnimalProductionStore _production;
        private SqliteProductionInventoryStore _inventory;
        private SqliteFarmFinanceStore _finance;
        private PrototypeAnimalSelectionController _selection;
        private readonly List<ProductionLotInventory> _lots = new List<ProductionLotInventory>();
        private AnimalIdentity _animal;
        private string _farmId;
        private string _loadedAnimalId;
        private string _kiddingHour = "";
        private string _lactationNumber = "";
        private string _measuredQuantity = "";
        private string _qualityScore = "";
        private string _fleeceType = "annual_shearing";
        private string _saleQuantity = "";
        private string _unitPrice = "2500";
        private string _notes = "";
        private string _status = "Select a registered female goat or a sheep.";
        private decimal _balance;
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private Vector2 _scroll;

        public bool IsVisible => _visible;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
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
                    _loadedAnimalId = actor == null ? null : actor.PersistentAnimalId;
                    _status = "Select a registered goat or sheep in the farm.";
                }
                else
                {
                    string idText = id.ToString();
                    if (!string.Equals(_loadedAnimalId, idText, StringComparison.Ordinal))
                    {
                        _measuredQuantity = "";
                        _qualityScore = "";
                        _notes = "";
                    }
                    _loadedAnimalId = idText;
                    _animal = await _animals.GetAsync(id);
                    if (_animal == null)
                        throw new InvalidOperationException("Selected animal was not found in the farm database.");
                    if (_animal.SpeciesCode == "goat" && _animal.Sex == AnimalSex.Female)
                        _status = "Ready to record measured goat milk. Enter a verified kidding hour and lactation number.";
                    else if (_animal.SpeciesCode == "sheep")
                        _status = "Ready to record measured sheep fleece at a shearing event.";
                    else
                        _status = "Goat milk requires a female goat; fleece recording requires a sheep.";
                }

                _lots.Clear();
                ProductionOutputType output = _animal != null && _animal.SpeciesCode == "sheep"
                    ? ProductionOutputType.Wool : ProductionOutputType.Milk;
                string unit = output == ProductionOutputType.Wool ? "kg" : "litre";
                foreach (var lot in await _inventory.GetLotsByFarmAsync(_farmId))
                    if (lot.OutputType == output && string.Equals(lot.UnitCode, unit, StringComparison.OrdinalIgnoreCase) &&
                        lot.QuantityAvailable > 0)
                        _lots.Add(lot);
                _lots.Sort((a, b) => a.FirstRecordedHour.CompareTo(b.FirstRecordedHour));
                _balance = await _finance.GetBalanceAsync(_farmId);
            }
            catch (Exception ex) { _status = "Small-ruminant production load failed: " + ex.Message; }
            finally { _ready = true; _refreshing = false; }
        }

        private async void RecordMeasuredOutput()
        {
            using var lease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_animal == null)
                    throw new InvalidOperationException("Select a registered goat or sheep first.");
                double quantity = ParsePositive(_measuredQuantity, "measured production quantity");
                double quality = ParseRange(_qualityScore, 0, 100, "quality score");
                string lotId;
                AnimalProductionRecord record;
                if (_animal.SpeciesCode == "goat" && _animal.Sex == AnimalSex.Female)
                {
                    if (!_animal.BirthTimeKnown)
                        throw new InvalidOperationException("Goat birth time must be verified before lactation recording.");
                    long kiddingHour = ParseLong(_kiddingHour, "verified kidding hour", 0, _currentTime.TotalHours);
                    int parity = (int)ParseLong(_lactationNumber, "lactation number", 1, 30);
                    var kiddingAt = new SimulationTime(kiddingHour);
                    if (kiddingAt < _animal.BirthTime)
                        throw new InvalidOperationException("Kidding hour cannot precede the goat's verified birth time.");
                    if (_currentTime < kiddingAt)
                        throw new InvalidOperationException("Kidding hour cannot be later than current simulation time.");
                    lotId = "goat-milk-" + Guid.NewGuid().ToString("N");
                    var ledger = new AnimalProductionLedger(_animal.Id);
                    record = new GoatMilkRecordingService().RecordMeasuredMilk(
                        _animal, ledger, kiddingAt, _currentTime, parity, quantity, quality,
                        lotId, string.IsNullOrWhiteSpace(_notes) ? "Measured goat milking event." : _notes.Trim());
                }
                else if (_animal.SpeciesCode == "sheep")
                {
                    if (!_animal.BirthTimeKnown || _currentTime < _animal.BirthTime)
                        throw new InvalidOperationException("A verified sheep birth time and a later shearing time are required.");
                    if (string.IsNullOrWhiteSpace(_fleeceType))
                        throw new InvalidOperationException("Fleece type / shearing event is required.");
                    lotId = "sheep-wool-" + Guid.NewGuid().ToString("N");
                    var ledger = new AnimalProductionLedger(_animal.Id);
                    record = new SheepWoolRecordingService().RecordShearing(
                        _animal, ledger, _currentTime, quantity, quality, lotId, _fleeceType.Trim(),
                        string.IsNullOrWhiteSpace(_notes) ? "Measured fleece weight at shearing." : _notes.Trim());
                }
                else
                    throw new InvalidOperationException("Select a female goat or a sheep to record this output.");

                await _production.AppendAsync(_farmId, record);
                await RefreshAsync();
                _status = "Saved measured " + record.OutputType + " output: " +
                    quantity.ToString("0.###", CultureInfo.InvariantCulture) + " " + record.UnitCode +
                    " | " + _animal.Id + " | lot " + lotId +
                    ". Quantity is player-measured input, not a generated estimate.";
            }
            catch (Exception ex) { _status = "Production recording failed: " + ex.Message; }
            finally { _busy = false; }
        }

        private async void SellOldestLot()
        {
            using var lease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                if (_lots.Count == 0)
                    throw new InvalidOperationException("No available measured production lot of this type.");
                var lot = _lots[0];
                decimal quantity = ParseDecimal(_saleQuantity, "sale quantity");
                decimal price = ParseDecimal(_unitPrice, "unit sale price");
                if (quantity <= 0 || quantity > (decimal)lot.QuantityAvailable)
                    throw new ArgumentException("Sale quantity must be positive and cannot exceed the oldest lot's available stock.");
                var sale = await _inventory.SellLotAsync(_farmId, lot.LotId, quantity,
                    price, "IDR", _currentTime, "small-ruminant-sale-" + Guid.NewGuid().ToString("N"));
                await RefreshAsync();
                _status = "Sold " + quantity.ToString("0.###", CultureInfo.InvariantCulture) +
                    " from " + lot.LotId + " for Rp " +
                    sale.TotalPrice.ToString("N0", CultureInfo.InvariantCulture) +
                    ". Inventory and farm finance were committed atomically.";
            }
            catch (Exception ex) { _status = "Production sale failed: " + ex.Message; }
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
            GUILayout.Label("GOAT MILK & SHEEP WOOL  |  SQLITE");
            if (GUILayout.Button("Close", GUILayout.Width(60))) _visible = false;
            GUILayout.EndHorizontal();
            if (!_ready) { GUILayout.Label("Loading selected animal and production lots..."); GUILayout.EndArea(); return; }
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label("Farm cash: Rp " + _balance.ToString("N0", CultureInfo.InvariantCulture));
            GUILayout.Label(_animal == null ? "No registered animal selected." :
                "Selected: " + _animal.SpeciesCode.ToUpperInvariant() + " | " + _animal.Id + " | " + _animal.Sex);
            if (_animal != null && _animal.SpeciesCode == "goat" && _animal.Sex == AnimalSex.Female)
            {
                GUILayout.Label("Measured goat milk");
                _kiddingHour = Field("Verified kidding simulation hour", _kiddingHour);
                _lactationNumber = Field("Lactation number", _lactationNumber);
                _measuredQuantity = Field("Measured milk quantity (litres)", _measuredQuantity);
                _qualityScore = Field("Milk quality score (0–100)", _qualityScore);
            }
            else if (_animal != null && _animal.SpeciesCode == "sheep")
            {
                GUILayout.Label("Measured sheep fleece / shearing");
                _fleeceType = Field("Fleece type / shearing event", _fleeceType);
                _measuredQuantity = Field("Measured fleece weight (kg)", _measuredQuantity);
                _qualityScore = Field("Fleece quality score (0–100)", _qualityScore);
            }
            if (_animal != null && ((_animal.SpeciesCode == "goat" && _animal.Sex == AnimalSex.Female) ||
                _animal.SpeciesCode == "sheep"))
            {
                _notes = Field("Notes (optional)", _notes);
                GUILayout.Label("No milk or fleece quantity is auto-generated. Enter measured output only.", GUI.skin.textArea);
                GUI.enabled = !_busy;
                if (GUILayout.Button("Save measured production")) RecordMeasuredOutput();
                GUI.enabled = true;
            }
            GUILayout.Space(8);
            GUILayout.Label("Available traceable lots");
            foreach (var lot in _lots)
                GUILayout.Label(lot.LotId + " | " + lot.QuantityAvailable.ToString("0.###", CultureInfo.InvariantCulture) +
                    " " + lot.UnitCode + " available | quality " + lot.AverageQuality.ToString("0.##", CultureInfo.InvariantCulture));
            _saleQuantity = Field("Quantity to sell from oldest lot", _saleQuantity);
            _unitPrice = Field("Sale price (Rp per unit)", _unitPrice);
            GUI.enabled = !_busy && _lots.Count > 0;
            if (GUILayout.Button("Sell quantity from oldest lot")) SellOldestLot();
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
                double.IsNaN(n) || double.IsInfinity(n) || n <= 0)
                throw new ArgumentException(label + " must be greater than zero.");
            return n;
        }
        private static double ParseRange(string value, double min, double max, string label)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ||
                double.IsNaN(n) || double.IsInfinity(n) || n < min || n > max)
                throw new ArgumentException(label + " must be between " + min + " and " + max + ".");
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