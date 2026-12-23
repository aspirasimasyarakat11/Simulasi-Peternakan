using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using LivestockDynasty.Core;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Playable prototype feed workbench. Uses the shared in-memory farm cash ledger
    /// and feed inventory; it is intentionally not presented as durable save integration.
    /// Ingredient composition must be entered from a feed label or laboratory analysis.
    /// </summary>
    public sealed class FeedManagementWorkbench : MonoBehaviour
    {
        private readonly FeedInventory _inventory = new FeedInventory();
        private readonly Dictionary<string, FeedIngredient> _ingredients =
            new Dictionary<string, FeedIngredient>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RationLine> _ration = new List<RationLine>();
        private readonly IndividualFeedConsumptionService _feeding = new IndividualFeedConsumptionService();
        private FarmFinanceLedger _finance;
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible = true;
        private string _animalId = "animal-001";
        private string _ingredientId = "";
        private string _dryMatter = "";
        private string _energy = "";
        private string _protein = "";
        private string _fiber = "";
        private string _calcium = "";
        private string _phosphorus = "";
        private string _cost = "";
        private string _stockQuantity = "10";
        private string _rationQuantity = "1";
        private string _status = "Register feed composition from a real label or laboratory analysis.";
        private int _eventNumber;

        public decimal Balance => _finance == null ? 0m : _finance.Balance;
        public bool IsVisible => _visible;

        public void Initialize(FarmFinanceLedger finance)
        {
            _finance = finance ?? throw new ArgumentNullException(nameof(finance));
        }

        public void SetSimulationTime(SimulationTime currentTime) => _currentTime = currentTime;
        public void SetVisible(bool visible) => _visible = visible;
        public void Toggle() => _visible = !_visible;

        private void OnGUI()
        {
            if (!_visible || _finance == null) return;
            GUILayout.BeginArea(new Rect(Screen.width - 420, 16, 400, Screen.height - 32), GUI.skin.box);
            GUILayout.Label("FEED MANAGEMENT  |  PROTOTYPE");
            GUILayout.Label("Farm cash: Rp " + _finance.Balance.ToString("N0", CultureInfo.InvariantCulture));
            GUILayout.Label("Animal ID");
            _animalId = GUILayout.TextField(_animalId);
            GUILayout.Space(5);
            GUILayout.Label("1. Feed composition (enter measured values per kg dry matter)");
            _ingredientId = Field("Ingredient ID", _ingredientId);
            _dryMatter = Field("Dry matter fraction (0-1)", _dryMatter);
            _energy = Field("ME (MJ/kg DM)", _energy);
            _protein = Field("Crude protein (g/kg DM)", _protein);
            _fiber = Field("Crude fiber (g/kg DM)", _fiber);
            _calcium = Field("Calcium (g/kg DM)", _calcium);
            _phosphorus = Field("Phosphorus (g/kg DM)", _phosphorus);
            _cost = Field("Cost (Rp/kg as-fed)", _cost);
            if (GUILayout.Button("Register / update ingredient analysis")) RegisterIngredient();

            GUILayout.Space(7);
            GUILayout.Label("2. Receive feed stock");
            _stockQuantity = Field("Quantity received (kg as-fed)", _stockQuantity);
            if (GUILayout.Button("Receive stock")) ReceiveStock();

            GUILayout.Space(7);
            GUILayout.Label("3. Build an individual ration");
            _rationQuantity = Field("Quantity in ration (kg as-fed)", _rationQuantity);
            if (GUILayout.Button("Add ingredient to ration")) AddRationLine();
            foreach (var line in _ration)
                GUILayout.Label(line.Ingredient.IngredientId + "  |  " +
                    line.QuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) + " kg");
            if (GUILayout.Button("Clear ration")) _ration.Clear();
            if (GUILayout.Button("Feed selected animal and book cost")) FeedAnimal();

            GUILayout.Space(7);
            GUILayout.Label("Stock on hand");
            foreach (var stock in _inventory.Stocks.OrderBy(x => x.IngredientId))
                GUILayout.Label(stock.IngredientId + ": " +
                    stock.QuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) + " kg");
            GUILayout.Label("Recent action: " + _status, GUI.skin.textArea);
            GUILayout.Label("Prototype session only: inventory and feed events are not yet saved to SQLite.");
            GUILayout.Label("Nutrient adequacy is not certified here until an approved species/stage profile is connected.");
            GUILayout.EndArea();
        }

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(205));
            value = GUILayout.TextField(value);
            GUILayout.EndHorizontal();
            return value;
        }

        private void RegisterIngredient()
        {
            if (string.IsNullOrWhiteSpace(_ingredientId) ||
                !TryDouble(_dryMatter, out var dm) || !TryDouble(_energy, out var energy) ||
                !TryDouble(_protein, out var protein) || !TryDouble(_fiber, out var fiber) ||
                !TryDouble(_calcium, out var calcium) || !TryDouble(_phosphorus, out var phosphorus) ||
                !decimal.TryParse(_cost, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost))
            {
                _status = "Incomplete composition or cost. Use numeric values from feed analysis.";
                return;
            }

            try
            {
                var ingredient = new FeedIngredient(_ingredientId.Trim(), dm, energy, protein,
                    fiber, calcium, phosphorus, cost);
                _ingredients[ingredient.IngredientId] = ingredient;
                _status = "Ingredient analysis registered: " + ingredient.IngredientId;
            }
            catch (Exception exception)
            {
                _status = "Invalid ingredient: " + exception.Message;
            }
        }

        private void ReceiveStock()
        {
            if (!_ingredients.ContainsKey(_ingredientId.Trim()) ||
                !TryDouble(_stockQuantity, out var quantity) || quantity <= 0)
            {
                _status = "Register the ingredient and enter a positive stock quantity first.";
                return;
            }
            try
            {
                _inventory.Receive(_ingredientId.Trim(), quantity);
                _status = "Received " + quantity.ToString("0.###", CultureInfo.InvariantCulture) +
                    " kg of " + _ingredientId.Trim() + ". Feed cost is booked when consumed.";
            }
            catch (Exception exception)
            {
                _status = "Stock receipt failed: " + exception.Message;
            }
        }

        private void AddRationLine()
        {
            if (!_ingredients.TryGetValue(_ingredientId.Trim(), out var ingredient) ||
                !TryDouble(_rationQuantity, out var quantity) || quantity <= 0)
            {
                _status = "Select a registered ingredient and enter a positive ration quantity.";
                return;
            }
            _ration.Add(new RationLine(ingredient, quantity));
            _status = "Added " + ingredient.IngredientId + " to the draft ration.";
        }

        private void FeedAnimal()
        {
            if (string.IsNullOrWhiteSpace(_animalId) || _ration.Count == 0)
            {
                _status = "Animal ID and at least one ration line are required.";
                return;
            }
            try
            {
                var record = _feeding.RecordFeeding(_animalId.Trim(), _currentTime, _ration,
                    _inventory, _finance, "unity-feed-" + (++_eventNumber).ToString(CultureInfo.InvariantCulture));
                _status = "Fed " + record.AnimalId + ": " +
                    record.TotalQuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                    " kg; booked Rp " + record.TotalCost.ToString("N0", CultureInfo.InvariantCulture);
                _ration.Clear();
            }
            catch (Exception exception)
            {
                _status = "Feeding not recorded: " + exception.Message;
            }
        }

        private static bool TryDouble(string value, out double parsed)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                   !double.IsNaN(parsed) && !double.IsInfinity(parsed);
        }
    }
}