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
    /// Individual feed workbench. In persistent mode, ingredient profiles, stock,
    /// feed events and cash settlement are stored in SQLite.
    /// Composition must come from a real label or laboratory analysis.
    /// </summary>
    public sealed class FeedManagementWorkbench : MonoBehaviour
    {
        private readonly FeedInventory _inventory = new FeedInventory();
        private readonly Dictionary<string, FeedIngredient> _ingredients =
            new Dictionary<string, FeedIngredient>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RationLine> _ration = new List<RationLine>();
        private readonly IndividualFeedConsumptionService _feeding = new IndividualFeedConsumptionService();
        private readonly List<FeedStock> _persistedStocks = new List<FeedStock>();
        private FarmFinanceLedger _finance;
        private SqliteDatabase _database;
        private SqliteFeedIngredientStore _ingredientStore;
        private SqliteFeedInventoryStore _inventoryStore;
        private SqliteFeedConsumptionSettlementStore _settlementStore;
        private SqliteFarmFinanceStore _financeStore;
        private SqliteAnimalProductionClassificationStore _classificationStore;
        private SqliteAnimalRepository _animalRepository;
        private SqliteAnimalOwnershipStore _ownershipStore;
        private SpeciesNutrientRequirementProfileCatalog _nutrientProfileCatalog;
        private SqliteAnimalFeedingGrowthReportService _growthReportService;
        private string _growthReportStatus = "No measured growth/feed report loaded.";
        private bool _growthReportInProgress;
        private string _classificationStatus = "Select an animal to inspect its recorded production scope.";
        private string _rationAssessmentStatus = "Draft ration has not been assessed.";
        private bool _rationAssessmentInProgress;
        private long _lastClassificationHour = -1;
        private bool _classificationLookupInProgress;
        private Func<Task> _beforeSettlement;
        private string _farmId;
        private string _currencyCode = "IDR";
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible = true;
        private bool _persistentMode;
        private bool _persistentReady;
        private decimal _persistedBalance;
        private string _animalId = "";
        private string _ingredientId = "";
        private string _dryMatter = "";
        private string _energy = "";
        private string _protein = "";
        private string _fiber = "";
        private string _calcium = "";
        private string _phosphorus = "";
        private string _cost = "";
        private string _sourceReference = "";
        private string _stockQuantity = "10";
        private string _rationQuantity = "1";
        private string _status = "Register feed composition from a real label or laboratory analysis.";
        private int _eventNumber;
        private bool _feedingInProgress;

        public decimal Balance => _persistentMode ? _persistedBalance : (_finance == null ? 0m : _finance.Balance);
        public bool IsVisible => _visible;
        public bool IsPersistent => _persistentMode;
        public bool IsPersistentReady => _persistentReady;
        public event Action<string> FeedingRecorded;

        public void Initialize(FarmFinanceLedger finance)
        {
            _persistentMode = false;
            _persistentReady = false;
            _finance = finance ?? throw new ArgumentNullException(nameof(finance));
            _status = "Prototype session mode — data is not durable.";
        }

        public void InitializePersistent(SqliteDatabase database, string farmId,
            string animalId, string currencyCode, Func<Task> beforeSettlement = null,
            SqliteAnimalProductionClassificationStore classificationStore = null,
            SpeciesNutrientRequirementProfileCatalog nutrientProfileCatalog = null)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (string.IsNullOrWhiteSpace(farmId)) throw new ArgumentException("Farm ID is required.", nameof(farmId));
            if (string.IsNullOrWhiteSpace(currencyCode) || currencyCode.Trim().Length != 3)
                throw new ArgumentException("A three-letter currency code is required.", nameof(currencyCode));

            _persistentMode = true;
            _persistentReady = false;
            _database = database;
            _finance = null;
            _farmId = farmId.Trim();
            _currencyCode = currencyCode.Trim().ToUpperInvariant();
            if (!string.IsNullOrWhiteSpace(animalId)) _animalId = animalId.Trim();
            _ingredientStore = new SqliteFeedIngredientStore(database);
            _inventoryStore = new SqliteFeedInventoryStore(database);
            _settlementStore = new SqliteFeedConsumptionSettlementStore(database);
            _financeStore = new SqliteFarmFinanceStore(database);
            _classificationStore = classificationStore ?? new SqliteAnimalProductionClassificationStore(database);
            _animalRepository = new SqliteAnimalRepository(database);
            _ownershipStore = new SqliteAnimalOwnershipStore(database);
            _nutrientProfileCatalog = nutrientProfileCatalog;
            _growthReportService = new SqliteAnimalFeedingGrowthReportService(
                new SqliteAnimalHealthStore(database), new SqliteAnimalFeedConsumptionStore(database),
                new SqliteAnimalFeedDisappearanceStore(database));
            _beforeSettlement = beforeSettlement;
            _status = "Loading saved ingredient analyses and feed stock...";
            _ = LoadPersistentStateAsync();
        }

        public void SetAnimalId(string animalId)
        {
            // Selection is authoritative: clearing selection must not leave a stale
            // animal ID in the feeding workbench.
            _animalId = string.IsNullOrWhiteSpace(animalId) ? string.Empty : animalId.Trim();
            _lastClassificationHour = -1;
            _rationAssessmentStatus = "Animal selection changed; assess the draft again.";
            if (_persistentMode && _persistentReady) _ = RefreshClassificationStatusAsync();
        }

        public void SetSimulationTime(SimulationTime currentTime)
        {
            bool hourChanged = currentTime.TotalHours != _currentTime.TotalHours;
            _currentTime = currentTime;
            if (hourChanged)
                _rationAssessmentStatus = "Simulation time changed; assess the draft again.";
            if (_persistentMode && _persistentReady && currentTime.TotalHours != _lastClassificationHour)
                _ = RefreshClassificationStatusAsync();
        }
        public void SetVisible(bool visible) => _visible = visible;
        public void Toggle() => _visible = !_visible;

        private void OnGUI()
        {
            if (!_visible) return;
            if (!_persistentMode && _finance == null) return;

            GUILayout.BeginArea(new Rect(Screen.width - 430, 16, 410, Screen.height - 32), GUI.skin.box);
            GUILayout.Label(_persistentMode ? "FEED MANAGEMENT  |  SQLITE" : "FEED MANAGEMENT  |  PROTOTYPE");
            if (_persistentMode && !_persistentReady)
            {
                GUILayout.Label(_status, GUI.skin.textArea);
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label((_persistentMode ? "Persistent farm cash: Rp " : "Prototype farm cash: Rp ") +
                Balance.ToString("N0", CultureInfo.InvariantCulture));
            GUILayout.Label("Animal permanent ID");
            string editedAnimalId = GUILayout.TextField(_animalId);
            if (!string.Equals(editedAnimalId, _animalId, StringComparison.Ordinal))
            {
                _animalId = editedAnimalId;
                _lastClassificationHour = -1;
                _ = RefreshClassificationStatusAsync();
            }
            GUILayout.Label("Production classification: " + _classificationStatus, GUI.skin.textArea);
            GUI.enabled = _persistentMode && _persistentReady && !_growthReportInProgress;
            if (GUILayout.Button(_growthReportInProgress ? "Building measured report..." : "Build measured growth & feed report"))
                BuildGrowthReport();
            GUI.enabled = true;
            GUILayout.Label("Measured growth/feed report: " + _growthReportStatus, GUI.skin.textArea);
            GUILayout.Space(5);
            GUILayout.Label("1. Feed composition (measured values per kg dry matter)");
            _ingredientId = Field("Ingredient ID", _ingredientId);
            _dryMatter = Field("Dry matter fraction (0-1)", _dryMatter);
            _energy = Field("ME (MJ/kg DM)", _energy);
            _protein = Field("Crude protein (g/kg DM)", _protein);
            _fiber = Field("Crude fiber (g/kg DM)", _fiber);
            _calcium = Field("Calcium (g/kg DM)", _calcium);
            _phosphorus = Field("Phosphorus (g/kg DM)", _phosphorus);
            _cost = Field("Cost (Rp/kg as-fed)", _cost);
            _sourceReference = Field("Label / lab source reference", _sourceReference);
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
            if (GUILayout.Button("Clear ration"))
            {
                _ration.Clear();
                _rationAssessmentStatus = "Draft ration cleared.";
            }
            GUI.enabled = _persistentMode && _persistentReady && !_rationAssessmentInProgress && !_feedingInProgress;
            if (GUILayout.Button(_rationAssessmentInProgress ? "Assessing draft ration..." : "Assess draft ration (read-only)"))
                AssessDraftRation();
            GUI.enabled = true;
            GUILayout.Label("Ration preflight: " + _rationAssessmentStatus, GUI.skin.textArea);
            GUI.enabled = !_feedingInProgress;
            if (GUILayout.Button(_feedingInProgress ? "Recording feeding..." :
                (_persistentMode ? "Feed animal — settle in SQLite" : "Feed animal and book prototype cost")))
                FeedAnimal();
            GUI.enabled = true;

            GUILayout.Space(7);
            GUILayout.Label("Stock on hand");
            if (_persistentMode)
            {
                foreach (var stock in _persistedStocks.OrderBy(x => x.IngredientId))
                    GUILayout.Label(stock.IngredientId + ": " +
                        stock.QuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) + " kg");
            }
            else
            {
                foreach (var stock in _inventory.Stocks.OrderBy(x => x.IngredientId))
                    GUILayout.Label(stock.IngredientId + ": " +
                        stock.QuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) + " kg");
            }
            GUILayout.Label("Recent action: " + _status, GUI.skin.textArea);
            GUILayout.Label(_persistentMode
                ? "Ingredient analysis, stock, feed history and feed cash settlement are saved in SQLite."
                : "Prototype session only: inventory and feed events are not saved to SQLite.");
            GUILayout.Label("Nutrient adequacy is not certified until an approved species/stage profile is connected.");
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

        private async Task LoadPersistentStateAsync()
        {
            try
            {
                var profiles = await _ingredientStore.ReadAllAsync(_farmId);
                _ingredients.Clear();
                foreach (var profile in profiles)
                {
                    if (!string.Equals(profile.CurrencyCode, _currencyCode, StringComparison.Ordinal))
                        throw new InvalidOperationException("Saved ingredient currency does not match the farm ledger.");
                    _ingredients[profile.Ingredient.IngredientId] = profile.Ingredient;
                }
                await RefreshPersistentStateAsync();
                _persistentReady = true;
                _status = "SQLite workbench ready. Loaded " + _ingredients.Count +
                    " ingredient profiles and " + _persistedStocks.Count + " stock lines.";
                await RefreshClassificationStatusAsync();
            }
            catch (Exception exception)
            {
                _persistentReady = false;
                _status = "SQLite feed workbench failed to load: " + exception.Message;
                Debug.LogError(_status);
            }
        }

        private async Task RefreshClassificationStatusAsync()
        {
            if (!_persistentMode || !_persistentReady || _classificationLookupInProgress) return;
            string targetId = _animalId;
            long simulationHour = _currentTime.TotalHours;
            _lastClassificationHour = simulationHour;
            if (!AnimalId.TryParse(targetId, out var animalId))
            {
                _classificationStatus = "No valid animal selected; nutrient assessment is unavailable.";
                return;
            }

            _classificationLookupInProgress = true;
            try
            {
                var identity = await _animalRepository.GetAsync(animalId);
                if (identity == null)
                {
                    _classificationStatus = "Animal identity not found; nutrient assessment is unavailable.";
                    return;
                }

                string currentOwner = await _ownershipStore.GetCurrentOwnerAsync(animalId);
                if (!string.Equals(currentOwner, _farmId, StringComparison.Ordinal))
                {
                    _classificationStatus = "Animal is not currently owned by this farm; classification is unavailable.";
                    return;
                }

                var history = await _classificationStore.ReadByFarmAsync(_farmId);
                var active = history.Where(record => record.AnimalId == animalId &&
                        record.EffectiveSimulationHour <= simulationHour)
                    .OrderByDescending(record => record.EffectiveSimulationHour)
                    .FirstOrDefault();
                if (active == null)
                {
                    _classificationStatus = identity.SpeciesCode + " / " + identity.BreedId +
                        ": no explicit classification recorded for this farm and simulation hour.";
                    return;
                }

                bool hasApprovedProfile = _nutrientProfileCatalog != null &&
                    _nutrientProfileCatalog.TryFindApproved(identity.SpeciesCode, identity.BreedId,
                        active.AnimalClass, active.ProductionStage, out _);
                _classificationStatus = identity.SpeciesCode + " / " + identity.BreedId + " / " +
                    active.AnimalClass + " / " + active.ProductionStage +
                    (hasApprovedProfile ? " — approved nutrient profile available." :
                    " — no approved nutrient profile; adequacy assessment remains disabled.");
            }
            catch (Exception exception)
            {
                _classificationStatus = "Classification lookup failed: " + exception.Message;
            }
            finally
            {
                _classificationLookupInProgress = false;
                if (!string.Equals(targetId, _animalId, StringComparison.Ordinal) ||
                    simulationHour != _currentTime.TotalHours)
                {
                    _lastClassificationHour = -1;
                    _ = RefreshClassificationStatusAsync();
                }
            }
        }

        private async void AssessDraftRation()
        {
            if (_rationAssessmentInProgress) return;
            if (!_persistentMode || !_persistentReady)
            {
                _rationAssessmentStatus = "Persistent feed workbench is not ready.";
                return;
            }

            string targetId = _animalId;
            long simulationHour = _currentTime.TotalHours;
            RationLine[] rationSnapshot = _ration.ToArray();
            if (!AnimalId.TryParse(targetId, out var animalId) || rationSnapshot.Length == 0)
            {
                _rationAssessmentStatus = "Select a valid animal and add at least one ration line.";
                return;
            }

            _rationAssessmentInProgress = true;
            _rationAssessmentStatus = "Checking current ownership, classification, approved profile and stock...";
            try
            {
                var identity = await _animalRepository.GetAsync(animalId);
                if (identity == null)
                    throw new InvalidOperationException("Animal identity was not found.");

                string currentOwner = await _ownershipStore.GetCurrentOwnerAsync(animalId);
                if (!string.Equals(currentOwner, _farmId, StringComparison.Ordinal))
                    throw new InvalidOperationException("Animal is not currently owned by this farm.");

                var history = await _classificationStore.ReadByFarmAsync(_farmId);
                var active = history.Where(record => record.AnimalId == animalId &&
                        record.EffectiveSimulationHour <= simulationHour)
                    .OrderByDescending(record => record.EffectiveSimulationHour)
                    .FirstOrDefault();
                if (active == null)
                    throw new InvalidOperationException("No explicit production classification exists at this simulation hour.");

                if (_nutrientProfileCatalog == null)
                    throw new InvalidOperationException("No reviewed nutrient profile catalog is loaded.");

                await RefreshPersistentStateAsync();
                var stockSnapshot = new FeedInventory();
                foreach (var stock in _persistedStocks)
                    stockSnapshot.Receive(stock.IngredientId, stock.QuantityKgAsFed);

                var plan = new FeedRationPlanAssessmentEngine().Assess(identity.SpeciesCode,
                    identity.BreedId, active.AnimalClass, active.ProductionStage,
                    rationSnapshot, _nutrientProfileCatalog, stockSnapshot, _currencyCode);

                string nutrientStatus = plan.NutrientEvaluation.MeetsRequirements
                    ? "nutrient targets met"
                    : "nutrient gaps: " + string.Join("; ", plan.NutrientEvaluation.Issues);
                string stockStatus = plan.HasSufficientStock
                    ? "stock sufficient"
                    : "stock shortfalls: " + string.Join("; ", plan.StockShortfalls.Select(item =>
                        item.IngredientId + " missing " +
                        item.MissingKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) + " kg"));
                _rationAssessmentStatus = (plan.IsExecutable ? "READY" : "NOT READY") +
                    " — " + plan.SpeciesCode + " / " + plan.Breed + " / " +
                    plan.AnimalClass + " / " + plan.ProductionStage +
                    "; " + plan.TotalQuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                    " kg; estimated " + plan.CurrencyCode + " " +
                    plan.EstimatedCost.ToString("N0", CultureInfo.InvariantCulture) +
                    "; " + nutrientStatus + "; " + stockStatus +
                    ". Read-only preview: stock and farm balance were not changed.";
            }
            catch (Exception exception)
            {
                _rationAssessmentStatus = "Assessment unavailable: " + exception.Message;
            }
            finally
            {
                _rationAssessmentInProgress = false;
                if (!string.Equals(targetId, _animalId, StringComparison.Ordinal) ||
                    simulationHour != _currentTime.TotalHours)
                    _rationAssessmentStatus = "Animal or simulation time changed during assessment; run the preview again.";
            }
        }

        public async Task RefreshPersistentStateAsync()
        {
            _persistedStocks.Clear();
            _persistedStocks.AddRange(await _inventoryStore.GetAllAsync(_farmId));
            _persistedBalance = await _financeStore.GetBalanceAsync(_farmId);
        }

        private async void RegisterIngredient()
        {
            if (string.IsNullOrWhiteSpace(_ingredientId) ||
                !TryDouble(_dryMatter, out var dm) || !TryDouble(_energy, out var energy) ||
                !TryDouble(_protein, out var protein) || !TryDouble(_fiber, out var fiber) ||
                !TryDouble(_calcium, out var calcium) || !TryDouble(_phosphorus, out var phosphorus) ||
                !decimal.TryParse(_cost, NumberStyles.Number, CultureInfo.InvariantCulture, out var cost) ||
                string.IsNullOrWhiteSpace(_sourceReference))
            {
                _status = "Composition, cost and a label/laboratory source reference are required.";
                return;
            }

            try
            {
                var ingredient = new FeedIngredient(_ingredientId.Trim(), dm, energy, protein,
                    fiber, calcium, phosphorus, cost);
                if (_persistentMode)
                {
                    if (!_persistentReady) throw new InvalidOperationException("SQLite feed workbench is not ready.");
                    using var mutationLease = await _database.Operations.EnterMutationAsync();
                    await _ingredientStore.UpsertAsync(_farmId, ingredient, _currencyCode,
                        _sourceReference.Trim(), DateTimeOffset.UtcNow);
                }
                _ingredients[ingredient.IngredientId] = ingredient;
                _status = "Ingredient analysis saved: " + ingredient.IngredientId +
                    " (source: " + _sourceReference.Trim() + ")";
            }
            catch (Exception exception)
            {
                _status = "Invalid or unsaved ingredient: " + exception.Message;
            }
        }

        private async void ReceiveStock()
        {
            if (!_ingredients.ContainsKey(_ingredientId.Trim()) ||
                !TryDouble(_stockQuantity, out var quantity) || quantity <= 0)
            {
                _status = "Register the ingredient and enter a positive stock quantity first.";
                return;
            }
            try
            {
                if (_persistentMode)
                {
                    if (!_persistentReady) throw new InvalidOperationException("SQLite feed workbench is not ready.");
                    using var mutationLease = await _database.Operations.EnterMutationAsync();
                    await _inventoryStore.ReceiveAsync(_farmId, _ingredientId.Trim(), quantity);
                    await RefreshPersistentStateAsync();
                }
                else
                {
                    _inventory.Receive(_ingredientId.Trim(), quantity);
                }
                _rationAssessmentStatus = "Feed stock changed; assess the draft again.";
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
            _rationAssessmentStatus = "Draft changed; assess the ration again.";
            _status = "Added " + ingredient.IngredientId + " to the draft ration.";
        }

        private async void BuildGrowthReport()
        {
            if (_growthReportInProgress) return;
            string targetAnimalId = string.IsNullOrWhiteSpace(_animalId) ? string.Empty : _animalId.Trim();
            if (!AnimalId.TryParse(targetAnimalId, out var permanentId))
            {
                _growthReportStatus = "Select a valid permanent animal ID first.";
                return;
            }

            _growthReportInProgress = true;
            _growthReportStatus = "Reading measured condition and farm-scoped feed histories...";
            try
            {
                var identity = await _animalRepository.GetAsync(permanentId);
                if (identity == null)
                    throw new InvalidOperationException("Animal identity was not found.");
                string currentOwner = await _ownershipStore.GetCurrentOwnerAsync(permanentId);
                if (!string.Equals(currentOwner, _farmId, StringComparison.Ordinal))
                    throw new InvalidOperationException("This farm no longer owns the selected animal.");

                var report = await _growthReportService.BuildLatestAsync(identity, _farmId);
                if (!string.Equals(_animalId == null ? string.Empty : _animalId.Trim(),
                    targetAnimalId, StringComparison.Ordinal))
                {
                    _growthReportStatus = "Animal selection changed while the report was loading; run it again.";
                    return;
                }

                var growth = report.GrowthTrend;
                string summary = "Observed window " + report.WindowStartHour + "–" + report.WindowEndHour +
                    " h | measured weight " + growth.PreviousWeightKg.ToString("0.##", CultureInfo.InvariantCulture) +
                    " → " + growth.CurrentWeightKg.ToString("0.##", CultureInfo.InvariantCulture) + " kg | change " +
                    growth.WeightChangeKg.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture) + " kg (" +
                    growth.WeightChangePercent.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture) +
                    "%) | observed average daily change " +
                    growth.AverageDailyGainKg.ToString("+0.###;-0.###;0", CultureInfo.InvariantCulture) +
                    " kg/day. Offered feed: " + report.FeedingEventCount + " event(s), " +
                    report.TotalOfferedKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                    " kg as-fed; cost " + (report.CurrencyCode ?? _currencyCode) + " " +
                    report.TotalOfferedFeedCost.ToString("N0", CultureInfo.InvariantCulture) + ".";

                if (report.DisappearanceEventCount > 0 && report.AllDisappearanceLossesMeasured)
                {
                    summary += " Measured apparent disappearance: " +
                        report.TotalApparentDisappearanceKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                        " kg as-fed (" +
                        report.TotalApparentDryMatterDisappearanceKg.ToString("0.###", CultureInfo.InvariantCulture) +
                        " kg dry matter); all losses measured in " +
                        report.FullyMeasuredDisappearanceEventCount + "/" +
                        report.DisappearanceEventCount + " event(s). This is not a direct intake or FCR measurement.";
                }
                else
                {
                    summary += " Apparent disappearance per gain was not calculated because refusal/spillage coverage is incomplete or absent; this report does not claim voluntary intake or FCR.";
                }

                if (report.OfferedFeedCostPerObservedKgGain.HasValue)
                    summary += " Offered-feed cost per observed kg gain: " +
                        (report.CurrencyCode ?? _currencyCode) + " " +
                        report.OfferedFeedCostPerObservedKgGain.Value.ToString("N0", CultureInfo.InvariantCulture) + ".";
                _growthReportStatus = summary;
            }
            catch (Exception exception)
            {
                _growthReportStatus = "Report unavailable: " + exception.Message;
            }
            finally
            {
                _growthReportInProgress = false;
            }
        }

        private async void FeedAnimal()
        {
            if (_feedingInProgress) return;
            string targetAnimalId = string.IsNullOrWhiteSpace(_animalId) ? "" : _animalId.Trim();
            RationLine[] rationSnapshot = _ration.ToArray();
            SimulationTime feedingAt = _currentTime;
            if (string.IsNullOrWhiteSpace(targetAnimalId) || rationSnapshot.Length == 0)
            {
                _status = "Permanent Animal ID and at least one ration line are required.";
                return;
            }

            _feedingInProgress = true;
            try
            {
                string recordedAnimalId;
                if (_persistentMode)
                {
                    if (!_persistentReady) throw new InvalidOperationException("SQLite feed workbench is not ready.");
                    using var mutationLease = await _database.Operations.EnterMutationAsync();
                    if (!AnimalId.TryParse(targetAnimalId, out var permanentId))
                        throw new InvalidOperationException("Enter a valid permanent AnimalId from the inspection panel.");
                    if (_beforeSettlement != null)
                        await _beforeSettlement();
                    var result = await _settlementStore.RecordFeedingAsync(_farmId,
                        permanentId.ToString(), feedingAt, rationSnapshot, _currencyCode,
                        "unity-feed-" + Guid.NewGuid().ToString("N"), DateTimeOffset.UtcNow);
                    recordedAnimalId = result.AnimalId;
                    _persistedBalance = result.FarmBalanceAfter;
                    await RefreshPersistentStateAsync();
                    _status = "Persisted feeding for " + result.AnimalId + ": " +
                        result.TotalQuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                        " kg; debited Rp " + result.TotalCost.ToString("N0", CultureInfo.InvariantCulture);
                }
                else
                {
                    var record = _feeding.RecordFeeding(targetAnimalId, feedingAt, rationSnapshot,
                        _inventory, _finance, "unity-feed-" + (++_eventNumber).ToString(CultureInfo.InvariantCulture));
                    recordedAnimalId = record.AnimalId;
                    _status = "Fed " + record.AnimalId + ": " +
                        record.TotalQuantityKgAsFed.ToString("0.###", CultureInfo.InvariantCulture) +
                        " kg; booked Rp " + record.TotalCost.ToString("N0", CultureInfo.InvariantCulture);
                }
                PublishFeedingRecorded(recordedAnimalId);
                foreach (var submittedLine in rationSnapshot)
                    _ration.Remove(submittedLine);
            }
            catch (Exception exception)
            {
                _status = "Feeding not recorded: " + exception.Message;
            }
            finally
            {
                _feedingInProgress = false;
            }
        }

        private void PublishFeedingRecorded(string animalId)
        {
            try
            {
                FeedingRecorded?.Invoke(animalId);
            }
            catch (Exception exception)
            {
                // Presentation listeners must never turn a committed feeding record into a false failure.
                Debug.LogWarning("Feeding was recorded, but a presentation listener failed: " + exception.Message);
            }
        }

        private static bool TryDouble(string value, out double parsed)
        {
            return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) &&
                   !double.IsNaN(parsed) && !double.IsInfinity(parsed);
        }
    }
}