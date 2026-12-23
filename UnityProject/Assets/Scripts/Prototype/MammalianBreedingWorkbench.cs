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
    /// Starts persisted mammalian gestation cycles after explicit user-configured
    /// breeding policy checks. Biological age, health, kinship and litter settings
    /// are never silently defaulted.
    /// </summary>
    public sealed class MammalianBreedingWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private static readonly string[] SpeciesCodes = { "cattle", "goat", "sheep", "pig", "horse" };
        private static readonly string[] SheepTypes = { "Meat", "Wool" };

        private SqliteAnimalRepository _animals;
        private SqliteAnimalHealthStore _health;
        private SqliteReproductiveCycleStore _cycles;
        private PrototypeAnimalSelectionController _selection;
        private AnimalIdentity[] _farmAnimals = Array.Empty<AnimalIdentity>();
        private PersistedMammalianReproductiveCycle[] _cycleHistory =
            Array.Empty<PersistedMammalianReproductiveCycle>();
        private BreedingPairAssessment _assessment;
        private ReproductionProfile _preparedProfile;
        private BreedingPolicy _preparedPolicy;
        private string _farmId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private int _speciesIndex;
        private int _damIndex;
        private int _sireIndex;
        private int _sheepTypeIndex;
        private string _minimumFemaleAgeDays = "";
        private string _minimumMaleAgeDays = "";
        private string _maximumFemaleAgeDays = "";
        private string _maximumMaleAgeDays = "";
        private string _minimumHealthScore = "";
        private string _maximumRelationship = "";
        private string _recoveryDays = "";
        private string _offspringMinimum = "";
        private string _offspringMaximum = "";
        private bool _visible;
        private bool _ready;
        private bool _refreshing;
        private bool _busy;
        private Vector2 _scroll;
        private string _status = "Configure an explicit species breeding policy.";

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
            _cycles = new SqliteReproductiveCycleStore(database);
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
                _farmAnimals = (await _animals.GetByFarmAsync(_farmId)).ToArray();
                _cycleHistory = (await _cycles.ReadByFarmAsync(_farmId)).ToArray();
                RebuildCandidates();
                _assessment = null;
                _preparedProfile = null;
                _preparedPolicy = null;
                _status = "Loaded " + _farmAnimals.Length + " farm animals and " +
                    _cycleHistory.Length + " gestation record(s).";
            }
            catch (Exception exception)
            {
                _status = "Breeding workbench load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
                _refreshing = false;
            }
        }

        private void RebuildCandidates()
        {
            string species = SpeciesCodes[_speciesIndex];
            var dams = _farmAnimals.Where(x => x.SpeciesCode == species && x.Sex == AnimalSex.Female).ToArray();
            var sires = _farmAnimals.Where(x => x.SpeciesCode == species && x.Sex == AnimalSex.Male).ToArray();
            _damIndex = Math.Min(_damIndex, Math.Max(0, dams.Length - 1));
            _sireIndex = Math.Min(_sireIndex, Math.Max(0, sires.Length - 1));
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 440, 16, 420, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("MAMMAL BREEDING  |  GESTATION CONTROL");
            if (GUILayout.Button("Refresh", GUILayout.Width(64))) _ = RefreshAsync();
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (!_ready)
            {
                GUILayout.Label("Loading animal and reproductive history...");
                GUILayout.EndScrollView();
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("1. Select species and parents");
            int nextSpecies = GUILayout.SelectionGrid(_speciesIndex,
                SpeciesCodes.Select(x => x.ToUpperInvariant()).ToArray(), 3);
            if (nextSpecies != _speciesIndex)
            {
                _speciesIndex = nextSpecies;
                _damIndex = 0;
                _sireIndex = 0;
                _assessment = null;
                RebuildCandidates();
            }

            string species = SpeciesCodes[_speciesIndex];
            if (species == "sheep")
            {
                GUILayout.Label("Sheep production reference");
                _sheepTypeIndex = GUILayout.SelectionGrid(_sheepTypeIndex, SheepTypes, 2);
            }
            else if (species == "cattle")
            {
                GUILayout.Label("Gestation duration uses the beef-cattle reference; dairy-specific policy is not yet modeled.");
            }
            else if (species == "horse")
            {
                GUILayout.Label("Gestation duration uses a general equine reference, not a breed-specific guarantee.");
            }

            var dams = _farmAnimals.Where(x => x.SpeciesCode == species && x.Sex == AnimalSex.Female).ToArray();
            var sires = _farmAnimals.Where(x => x.SpeciesCode == species && x.Sex == AnimalSex.Male).ToArray();
            GUILayout.Label("Female dam (" + dams.Length + ")");
            if (dams.Length == 0) GUILayout.Label("No registered female of this species.");
            else _damIndex = GUILayout.SelectionGrid(_damIndex, dams.Select(AnimalLabel).ToArray(), 1);

            GUILayout.Label("Male sire (" + sires.Length + ")");
            if (sires.Length == 0) GUILayout.Label("No registered male of this species.");
            else _sireIndex = GUILayout.SelectionGrid(_sireIndex, sires.Select(AnimalLabel).ToArray(), 1);

            GUILayout.Space(6);
            GUILayout.Label("2. Configure breeding policy (no hidden biological defaults)");
            _minimumFemaleAgeDays = Field("Minimum female age (days)", _minimumFemaleAgeDays);
            _minimumMaleAgeDays = Field("Minimum male age (days)", _minimumMaleAgeDays);
            _maximumFemaleAgeDays = Field("Maximum female age (days)", _maximumFemaleAgeDays);
            _maximumMaleAgeDays = Field("Maximum male age (days)", _maximumMaleAgeDays);
            _minimumHealthScore = Field("Minimum observed health (0–100)", _minimumHealthScore);
            _maximumRelationship = Field("Maximum pedigree relationship (0–1)", _maximumRelationship);
            _recoveryDays = Field("Postpartum recovery (days)", _recoveryDays);
            _offspringMinimum = Field("Expected offspring minimum", _offspringMinimum);
            _offspringMaximum = Field("Expected offspring maximum", _offspringMaximum);

            GUILayout.Label("Gestation duration is sourced by species; minimum/maximum breeding ages, health threshold, kinship limit, recovery and offspring range are farm policy inputs.");
            GUILayout.Label("Incomplete pedigrees treat unknown ancestors as founders and can underestimate relatedness.");
            GUI.enabled = !_busy && dams.Length > 0 && sires.Length > 0;
            if (GUILayout.Button("Check pair eligibility"))
                CheckEligibility();
            GUI.enabled = !_busy && _assessment != null && _assessment.IsEligible;
            if (GUILayout.Button("Start and persist gestation"))
                StartGestation();
            GUI.enabled = true;

            if (_assessment != null)
                GUILayout.Label((_assessment.IsEligible ? "ELIGIBLE: " : "NOT ELIGIBLE: ") +
                    _assessment.ReasonCode + " — " + _assessment.Explanation +
                    " Pedigree relationship: " +
                    _assessment.RelationshipCoefficient.ToString("0.000", CultureInfo.InvariantCulture),
                    GUI.skin.textArea);

            GUILayout.Space(8);
            GUILayout.Label("3. Active and completed gestation history");
            foreach (var cycle in _cycleHistory.OrderByDescending(x => x.StartedAt.TotalHours).Take(8))
            {
                string state = cycle.Status == ReproductiveCycleStatus.InProgress &&
                    _currentTime >= cycle.DueAt ? "DUE — awaiting birth record" : cycle.Status.ToString();
                GUILayout.Label(cycle.SpeciesCode.ToUpperInvariant() + " | " + state +
                    " | due hour " + cycle.DueAt.TotalHours +
                    " | expected " + cycle.ExpectedOffspringMinimum + "–" +
                    cycle.ExpectedOffspringMaximum);
                if (cycle.PolicySnapshot != null)
                    GUILayout.Label("Eligibility snapshot: female age " +
                        cycle.PolicySnapshot.MinimumFemaleAgeHours / 24 + "–" +
                        cycle.PolicySnapshot.MaximumFemaleAgeHours / 24 + " d; male age " +
                        cycle.PolicySnapshot.MinimumMaleAgeHours / 24 + "–" +
                        cycle.PolicySnapshot.MaximumMaleAgeHours / 24 + " d; health ≥ " +
                        cycle.PolicySnapshot.MinimumHealthScore.ToString("0.##", CultureInfo.InvariantCulture) +
                        "; relationship ≤ " +
                        cycle.PolicySnapshot.MaximumRelationshipCoefficient.ToString("0.###", CultureInfo.InvariantCulture));
                else
                    GUILayout.Label("Legacy cycle: eligibility policy was not captured.");
            }

            GUILayout.Label("Birth delivery is a separate step. Both parents must have persisted genotype records before the current atomic birth-delivery workflow can create offspring.");
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private async void CheckEligibility()
        {
            if (_busy) return;
            _busy = true;
            try
            {
                var dams = _farmAnimals.Where(x => x.SpeciesCode == SpeciesCodes[_speciesIndex] &&
                    x.Sex == AnimalSex.Female).ToArray();
                var sires = _farmAnimals.Where(x => x.SpeciesCode == SpeciesCodes[_speciesIndex] &&
                    x.Sex == AnimalSex.Male).ToArray();
                if (dams.Length == 0 || sires.Length == 0)
                    throw new InvalidOperationException("A female dam and male sire of the selected species are required.");
                if (_damIndex >= dams.Length || _sireIndex >= sires.Length)
                    throw new InvalidOperationException("Select valid parents.");

                _preparedProfile = CreateProfile(SpeciesCodes[_speciesIndex]);
                _preparedPolicy = CreatePolicy(_preparedProfile);

                var damCandidate = await BuildCandidateAsync(dams[_damIndex], true);
                var sireCandidate = await BuildCandidateAsync(sires[_sireIndex], false);
                var pedigree = new PedigreeAnalyzer().Analyze(_farmAnimals.Where(x => x.BirthTimeKnown).ToArray());
                _assessment = new BreedingEligibilityEngine().Assess(
                    damCandidate, sireCandidate, _preparedPolicy, _currentTime, pedigree);
                _status = _assessment.Explanation;
            }
            catch (Exception exception)
            {
                _assessment = null;
                _preparedProfile = null;
                _preparedPolicy = null;
                _status = "Eligibility check failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void StartGestation()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy) return;
            _busy = true;
            try
            {
                await CheckEligibilityAsync();
                if (_assessment == null || !_assessment.IsEligible ||
                    _preparedProfile == null || _preparedPolicy == null)
                    throw new InvalidOperationException("The pair did not pass the configured eligibility checks.");

                var dams = _farmAnimals.Where(x => x.SpeciesCode == SpeciesCodes[_speciesIndex] &&
                    x.Sex == AnimalSex.Female).ToArray();
                var sires = _farmAnimals.Where(x => x.SpeciesCode == SpeciesCodes[_speciesIndex] &&
                    x.Sex == AnimalSex.Male).ToArray();
                var damCandidate = await BuildCandidateAsync(dams[_damIndex], true);
                var sireCandidate = await BuildCandidateAsync(sires[_sireIndex], false);
                var cycle = new ReproductionService().Begin(damCandidate, sireCandidate,
                    _preparedProfile, _currentTime, Guid.NewGuid());
                await _cycles.AppendAsync(_farmId, cycle, _preparedProfile, _preparedPolicy);
                await RefreshAsync();
                _status = "Gestation started. Due at simulation hour " + cycle.DueAt.TotalHours + ".";
            }
            catch (Exception exception)
            {
                _status = "Could not start gestation: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async Task CheckEligibilityAsync()
        {
            var dams = _farmAnimals.Where(x => x.SpeciesCode == SpeciesCodes[_speciesIndex] &&
                x.Sex == AnimalSex.Female).ToArray();
            var sires = _farmAnimals.Where(x => x.SpeciesCode == SpeciesCodes[_speciesIndex] &&
                x.Sex == AnimalSex.Male).ToArray();
            if (dams.Length == 0 || sires.Length == 0)
                throw new InvalidOperationException("A female dam and male sire of the selected species are required.");
            _preparedProfile = CreateProfile(SpeciesCodes[_speciesIndex]);
            _preparedPolicy = CreatePolicy(_preparedProfile);
            var damCandidate = await BuildCandidateAsync(dams[_damIndex], true);
            var sireCandidate = await BuildCandidateAsync(sires[_sireIndex], false);
            var pedigree = new PedigreeAnalyzer().Analyze(_farmAnimals.Where(x => x.BirthTimeKnown).ToArray());
            _assessment = new BreedingEligibilityEngine().Assess(
                damCandidate, sireCandidate, _preparedPolicy, _currentTime, pedigree);
        }

        private async Task<BreedingCandidate> BuildCandidateAsync(AnimalIdentity identity, bool isDam)
        {
            var conditions = await _health.ReadConditionsByAnimalAsync(identity.Id);
            var latest = conditions.Where(x => string.Equals(x.FarmId, _farmId, StringComparison.Ordinal))
                .OrderBy(x => x.ObservedAt.TotalHours).LastOrDefault();
            if (latest == null)
                throw new InvalidOperationException("Record a measured health/condition observation for both parents before breeding.");
            var lifecycle = await _animals.GetLifecycleStatusAsync(identity.Id);
            bool pregnant = isDam &&
                (await _cycles.ReadActiveByDamAsync(_farmId, identity.Id)).Count > 0;
            SimulationTime nextEligible = default;
            var storedNextEligible = await _cycles.ReadNextEligibleAtAsync(_farmId, identity.Id);
            if (storedNextEligible.HasValue) nextEligible = storedNextEligible.Value;
            return new BreedingCandidate(identity, lifecycle, latest.HealthScore, pregnant, nextEligible);
        }

        private BreedingPolicy CreatePolicy(ReproductionProfile profile) =>
            new BreedingPolicy(profile.SpeciesCode, profile.MinimumFemaleAgeHours,
                profile.MinimumMaleAgeHours,
                DaysToHours(ParseLong(_maximumFemaleAgeDays, "Maximum female age", 1)),
                DaysToHours(ParseLong(_maximumMaleAgeDays, "Maximum male age", 1)),
                ParseDouble(_minimumHealthScore, "Minimum health score", 0, 100),
                ParseDouble(_maximumRelationship, "Maximum relationship", 0, 1));

        private ReproductionProfile CreateProfile(string species)
        {
            long minimumFemale = DaysToHours(ParseLong(_minimumFemaleAgeDays, "Minimum female age", 0));
            long minimumMale = DaysToHours(ParseLong(_minimumMaleAgeDays, "Minimum male age", 0));
            long recovery = DaysToHours(ParseLong(_recoveryDays, "Postpartum recovery", 0));
            int offspringMin = checked((int)ParseLong(_offspringMinimum, "Expected offspring minimum", 1));
            int offspringMax = checked((int)ParseLong(_offspringMaximum, "Expected offspring maximum", offspringMin));
            if (offspringMax < offspringMin)
                throw new ArgumentException("Expected offspring maximum must be at least the minimum.");
            if (offspringMax > 50 || offspringMax - offspringMin > 49)
                throw new ArgumentException("Prototype offspring-count selection is limited to 50 per gestation.");

            switch (species)
            {
                case "cattle":
                    return CattleBeefReproductionProfileFactory.CreateGestationProfile(
                        minimumFemale, minimumMale, recovery, offspringMin, offspringMax);
                case "goat":
                    return SmallRuminantReproductionProfileFactory.CreateGoatGestation(
                        minimumFemale, minimumMale, recovery, offspringMin, offspringMax);
                case "sheep":
                    return SmallRuminantReproductionProfileFactory.CreateSheepGestation(
                        (SheepProductionType)_sheepTypeIndex, minimumFemale, minimumMale,
                        recovery, offspringMin, offspringMax);
                case "pig":
                    return PigReproductionProfileFactory.CreateGestation(
                        minimumFemale, minimumMale, recovery, offspringMin, offspringMax);
                case "horse":
                    return HorseReproductionProfileFactory.CreateGestation(
                        minimumFemale, minimumMale, recovery, offspringMin, offspringMax);
                default:
                    throw new ArgumentOutOfRangeException(nameof(species));
            }
        }

        private static string AnimalLabel(AnimalIdentity animal) =>
            animal.BreedId + " | " + animal.Id.ToString().Substring(0, 8);

        private static string Field(string label, string value)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(230));
            value = GUILayout.TextField(value);
            GUILayout.EndHorizontal();
            return value;
        }

        private static long ParseLong(string value, string label, long minimum)
        {
            if (!long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out long parsed) ||
                parsed < minimum)
                throw new ArgumentException(label + " must be a whole number at least " + minimum + ".");
            return parsed;
        }

        private static double ParseDouble(string value, string label, double minimum, double maximum)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) ||
                double.IsNaN(parsed) || double.IsInfinity(parsed) || parsed < minimum || parsed > maximum)
                throw new ArgumentException(label + " must be between " + minimum + " and " + maximum + ".");
            return parsed;
        }

        private static long DaysToHours(long days) => checked(days * 24L);
    }
}
