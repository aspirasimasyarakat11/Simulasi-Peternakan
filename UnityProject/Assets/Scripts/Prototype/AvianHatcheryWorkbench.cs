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
    /// Player-facing mating, egg fertility and incubation lifecycle workbench.
    /// All observations are explicit player actions; no fertility or hatch result is assumed.
    /// </summary>
    public sealed class AvianHatcheryWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private readonly AvianFertilizationService _fertilization = new AvianFertilizationService();
        private readonly AvianHatchlingCreationService _hatchlingCreation = new AvianHatchlingCreationService();
        private SqliteAnimalRepository _animals;
        private SqliteAnimalGeneticsStore _genetics;
        private SqliteAvianEggStore _eggs;
        private SqliteAvianHatchlingStore _hatchlings;
        private SqliteAvianMatingStore _matings;
        private PrototypeAnimalSelectionController _selection;
        private string _farmId;
        private List<AnimalIdentity> _farmAnimals = new List<AnimalIdentity>();
        private List<AnimalIdentity> _eligibleSires = new List<AnimalIdentity>();
        private List<PersistedAvianEgg> _farmEggs = new List<PersistedAvianEgg>();
        private PersistedAvianEgg _selectedEgg;
        private string _selectedDamId;
        private string _selectedSireId;
        private string _selectedEggId;
        private string _spermWindowHours = "168";
        private string _fertilityProbabilityPercent = "85";
        private bool _muscovyDuck;
        private bool _candlingViable = true;
        private GenotypeProfile _damGenotype;
        private GenotypeProfile _sireGenotype;
        private string _damGenotypeInput = "";
        private string _sireGenotypeInput = "";
        private string _genotypeInputHelp = "marker-1|A|a";
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private string _loadedEggId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private long _worldSeed = 41027;
        private string _status = "Select a female chicken or domestic duck to record mating and manage eggs.";
        private Vector2 _scrollPosition;

        public bool IsVisible => _visible;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection, long worldSeed = 41027)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _animals = new SqliteAnimalRepository(database);
            _eggs = new SqliteAvianEggStore(database);
            _hatchlings = new SqliteAvianHatchlingStore(database);
            _genetics = new SqliteAnimalGeneticsStore(database);
            _matings = new SqliteAvianMatingStore(database);
            _worldSeed = worldSeed;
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
                _farmAnimals = (await _animals.GetByFarmAsync(_farmId)).ToList();
                _farmEggs = (await _eggs.ReadByFarmAsync(_farmId)).ToList();

                var actor = _selection == null ? null : _selection.SelectedAnimal;
                var selectedId = actor == null ? null : actor.PersistentAnimalId;
                if (!string.Equals(selectedId, _selectedDamId, StringComparison.Ordinal))
                {
                    _selectedDamId = selectedId;
                    _selectedSireId = null;
                }

                _eligibleSires.Clear();
                var dam = FindSelectedDam();
                if (dam != null && (dam.SpeciesCode == "chicken" || dam.SpeciesCode == "duck"))
                    _eligibleSires = _farmAnimals.Where(x => x.SpeciesCode == dam.SpeciesCode &&
                        x.Sex == AnimalSex.Male && x.BirthTimeKnown && x.Id != dam.Id)
                        .OrderBy(x => x.BirthTime.TotalHours).ThenBy(x => x.Id.ToString(), StringComparer.Ordinal)
                        .ToList();

                _selectedEgg = _farmEggs.FirstOrDefault(x => x.EggId.ToString("D") == _selectedEggId);
                if (!string.Equals(_loadedEggId, _selectedEggId, StringComparison.Ordinal))
                {
                    _damGenotypeInput = "";
                    _sireGenotypeInput = "";
                    _loadedEggId = _selectedEggId;
                }
                if (_selectedEgg == null && _farmEggs.Count > 0)
                {
                    _selectedEgg = _farmEggs[0];
                    _selectedEggId = _selectedEgg.EggId.ToString("D");
                }
                _damGenotype = null;
                _sireGenotype = null;
                if (_selectedEgg != null)
                {
                    _damGenotype = await _genetics.LoadGenotypeAsync(_selectedEgg.DamId);
                    if (_selectedEgg.SireId.HasValue)
                        _sireGenotype = await _genetics.LoadGenotypeAsync(_selectedEgg.SireId.Value);
                }
                _status = _selectedEgg == null
                    ? "No persisted eggs yet. Record mating before the next laying event to allow fertility assessment."
                    : "Loaded " + _farmEggs.Count + " individual egg record(s) from SQLite.";
            }
            catch (Exception exception)
            {
                _status = "Hatchery load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
                _refreshing = false;
            }
        }

        private AnimalIdentity FindSelectedDam()
        {
            if (string.IsNullOrWhiteSpace(_selectedDamId) ||
                !AnimalId.TryParse(_selectedDamId, out var id)) return null;
            return _farmAnimals.FirstOrDefault(x => x.Id == id);
        }

        private AnimalIdentity FindSelectedSire()
        {
            if (string.IsNullOrWhiteSpace(_selectedSireId) ||
                !AnimalId.TryParse(_selectedSireId, out var id)) return null;
            return _eligibleSires.FirstOrDefault(x => x.Id == id);
        }

        private async void RecordMating()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var dam = FindSelectedDam();
                var sire = FindSelectedSire();
                if (dam == null || sire == null)
                    throw new InvalidOperationException("Select a known-age female bird and a known-age male of the same species.");
                if (_currentTime < dam.BirthTime || _currentTime < sire.BirthTime)
                    throw new InvalidOperationException("Mating time cannot precede either parent's birth.");
                var damStatus = await _animals.GetLifecycleStatusAsync(dam.Id);
                var sireStatus = await _animals.GetLifecycleStatusAsync(sire.Id);
                var mating = new AvianMatingRecord(dam, damStatus, sire, sireStatus, _currentTime);
                await _matings.AppendAsync(_farmId, mating);
                string successMessage = "Mating exposure recorded for dam " + dam.Id +
                    " and sire " + sire.Id + " at simulation hour " + _currentTime.TotalHours + ".";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Mating record failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void AssessFertility()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var persisted = GetSelectedEgg();
                if (persisted == null) throw new InvalidOperationException("Select an egg first.");
                var egg = RestoreEgg(persisted);
                if (!long.TryParse(_spermWindowHours, NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out long window) || window < 1 || window > 24 * 30)
                    throw new ArgumentException("Sperm storage window must be between 1 and 720 hours.");
                if (!double.TryParse(_fertilityProbabilityPercent, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double probabilityPercent) ||
                    double.IsNaN(probabilityPercent) || double.IsInfinity(probabilityPercent) ||
                    probabilityPercent < 0 || probabilityPercent > 100)
                    throw new ArgumentException("Fertilization probability must be between 0 and 100 percent.");

                var matingHistory = await _matings.ReadByDamAsync(_farmId, egg.DamId);
                var profile = new AvianFertilityProfile(egg.SpeciesCode, window, probabilityPercent / 100d);
                var result = _fertilization.Assess(egg, matingHistory, profile, _worldSeed);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                string successMessage = result.Fertilized
                    ? "Egg fertilized. Recorded sire: " + result.SireId.Value + "."
                    : "Egg classified infertile: " + result.OutcomeReason + ".";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Fertility assessment failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void StartIncubation()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var persisted = GetSelectedEgg();
                if (persisted == null) throw new InvalidOperationException("Select an egg first.");
                var egg = RestoreEgg(persisted);
                var profile = egg.SpeciesCode == "chicken"
                    ? ChickenBiologyProfileFactory.Create()
                    : DuckBiologyProfileFactory.Create();
                long durationHours = AvianIncubationDurationResolver.ResolveHours(profile,
                    egg.SpeciesCode == "duck" && _muscovyDuck ? "muscovy" : null);
                egg.BeginIncubation(_currentTime, durationHours);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                string successMessage = "Incubation started. Configured duration: " +
                    (durationHours / 24) + " days; expected hatch hour: " + egg.DueAt.Value.TotalHours + ".";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Incubation start failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void RecordCandling()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var persisted = GetSelectedEgg();
                if (persisted == null) throw new InvalidOperationException("Select an egg first.");
                var egg = RestoreEgg(persisted);
                egg.RecordCandling(_currentTime, _candlingViable);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                string successMessage = _candlingViable
                    ? "Candling observation saved: embryo assessed viable at hour " + _currentTime.TotalHours + "."
                    : "Candling observation saved: non-viable embryo; egg marked failed.";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Candling failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void SaveParentGenotype(bool damParent)
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var egg = GetSelectedEgg();
                if (egg == null || !egg.SireId.HasValue)
                    throw new InvalidOperationException("Select an egg with recorded dam and sire identities.");
                var parentId = damParent ? egg.DamId : egg.SireId.Value;
                if (await _genetics.LoadGenotypeAsync(parentId) != null)
                    throw new InvalidOperationException("Inherited genotype is immutable once recorded.");
                string source = damParent ? _damGenotypeInput : _sireGenotypeInput;
                var loci = ParseLoci(source);
                var identity = await _animals.GetAsync(parentId);
                if (identity == null) throw new InvalidOperationException("Parent identity was not found.");
                await _genetics.SaveGenotypeAsync(new GenotypeProfile(parentId, identity.SpeciesCode, loci));
                string successMessage = (damParent ? "Dam" : "Sire") + " genotype saved with " + loci.Count +
                    " player-defined marker(s). These markers have no phenotype effect until linked to validated trait evidence.";
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Genotype save failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private static List<LocusGenotype> ParseLoci(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                throw new ArgumentException("Enter at least one marker row as locus|maternal allele|paternal allele.");
            var loci = new List<LocusGenotype>();
            foreach (var rawLine in input.Split(new[] { '\\r', '\\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = rawLine.Split('|');
                if (parts.Length != 3)
                    throw new ArgumentException("Each marker row must contain exactly three fields separated by |.");
                loci.Add(new LocusGenotype(parts[0].Trim(), parts[1].Trim(), parts[2].Trim()));
                if (loci.Count > 64)
                    throw new ArgumentException("A maximum of 64 player-defined marker loci is allowed per parent.");
            }
            return loci;
        }

        private async void HatchAndRegister()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var saved = GetSelectedEgg();
                if (saved == null || saved.Status != AvianEggStatus.Incubating)
                    throw new InvalidOperationException("Select an incubating egg first.");
                if (!saved.DueAt.HasValue || _currentTime < saved.DueAt.Value)
                    throw new InvalidOperationException("The configured incubation due time has not been reached.");
                if (saved.LastEmbryoViability == false)
                    throw new InvalidOperationException("A non-viable embryo cannot hatch.");

                var dam = await _animals.GetAsync(saved.DamId);
                var sire = saved.SireId.HasValue ? await _animals.GetAsync(saved.SireId.Value) : null;
                if (dam == null || sire == null)
                    throw new InvalidOperationException("Verified dam and sire identities are required.");
                if (!string.Equals(dam.BreedId, sire.BreedId, StringComparison.Ordinal))
                    throw new InvalidOperationException("Cross-breed offspring registration is not yet enabled. Parents must share a registered breed until crossbreed registry support is added.");

                var damGenotype = await _genetics.LoadGenotypeAsync(dam.Id);
                var sireGenotype = await _genetics.LoadGenotypeAsync(sire.Id);
                if (damGenotype == null || sireGenotype == null)
                    throw new InvalidOperationException("Record an inherited marker genotype for both parents before hatchling registration.");
                var egg = RestoreEgg(saved);
                byte[] eggBytes = egg.EggId.ToByteArray();
                int inheritanceSeed = BitConverter.ToInt32(eggBytes, 0) ^ unchecked((int)_worldSeed);
                var hatchling = _hatchlingCreation.Hatch(egg, dam, damGenotype,
                    sire, sireGenotype, _farmId, dam.BreedId, _currentTime,
                    new SeededAlleleRandomSource(inheritanceSeed), AnimalSex.Unknown);

                await _hatchlings.SaveHatchlingAsync(_farmId, hatchling, _currentTime);

                string visualWarning = null;
                try
                {
                    var selectedActor = _selection == null ? null : _selection.SelectedAnimal;
                    Vector3 spawnAt = selectedActor != null &&
                        string.Equals(selectedActor.PersistentAnimalId, dam.Id.ToString(), StringComparison.Ordinal)
                        ? selectedActor.transform.position + new Vector3(1.5f, 0, 0)
                        : new Vector3(0, 0, 0);
                    AnimalPlaceholderFactory.Create(saved.SpeciesCode, spawnAt,
                        persistentAnimalId: hatchling.Identity.Id.ToString(),
                        birthTimeKnown: true, initialSex: AnimalSex.Unknown);
                }
                catch (Exception visualException)
                {
                    visualWarning = " The animal is saved, but its scene visual could not be spawned: " + visualException.Message;
                }

                string successMessage = "Hatched and registered " + saved.SpeciesCode + " " +
                    hatchling.Identity.Id + ". Parentage, inherited genotype and egg outcome were committed atomically." +
                    (visualWarning ?? string.Empty);
                await RefreshAsync();
                _status = successMessage;
            }
            catch (Exception exception)
            {
                _status = "Hatching failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private PersistedAvianEgg GetSelectedEgg() =>
            _farmEggs.FirstOrDefault(x => x.EggId.ToString("D") == _selectedEggId);

        private static AvianEgg RestoreEgg(PersistedAvianEgg egg) =>
            AvianEgg.Restore(egg.EggId, egg.DamId, egg.SpeciesCode, egg.LaidAt,
                egg.Status, egg.SireId, egg.IncubationStartedAt, egg.DueAt,
                egg.LastCandledAt, egg.LastEmbryoViability, egg.HatchlingId,
                egg.OutcomeReason, egg.LastEventAt);

        private void OnGUI()
        {
            if (!_visible) return;
            var actor = _selection == null ? null : _selection.SelectedAnimal;
            var selectedId = actor == null ? null : actor.PersistentAnimalId;
            if (!_busy && _ready && !string.Equals(selectedId, _selectedDamId, StringComparison.Ordinal))
                _ = RefreshAsync();

            GUILayout.BeginArea(new Rect(Screen.width - 430, 16, 410, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("AVIAN HATCHERY  |  MATING & INCUBATION");
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();
            if (!_ready)
            {
                GUILayout.Label("Loading animal and egg history...");
                GUILayout.EndArea();
                return;
            }

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            var dam = FindSelectedDam();
            if (dam == null || (dam.SpeciesCode != "chicken" && dam.SpeciesCode != "duck") ||
                dam.Sex != AnimalSex.Female || !dam.BirthTimeKnown)
            {
                GUILayout.Label("Select a known-age female chicken or domestic duck in the 3D farm to manage mating.");
            }
            else
            {
                GUILayout.Label("Dam: " + dam.SpeciesCode.ToUpperInvariant() + "  |  " + dam.Id);
                GUILayout.Label("Known-age males in this farm: " + _eligibleSires.Count);
                foreach (var sire in _eligibleSires)
                {
                    bool selected = sire.Id.ToString() == _selectedSireId;
                    if (GUILayout.Button((selected ? "[SELECTED] " : "Select ") + sire.Id))
                        _selectedSireId = sire.Id.ToString();
                }
                GUI.enabled = !_busy && FindSelectedSire() != null;
                if (GUILayout.Button("Record mating exposure now")) RecordMating();
                GUI.enabled = true;
            }

            GUILayout.Space(8);
            GUILayout.Label("Egg fertility and incubation");
            if (_farmEggs.Count == 0)
                GUILayout.Label("No eggs recorded yet.");
            foreach (var egg in _farmEggs)
            {
                string label = egg.SpeciesCode.ToUpperInvariant() + " | " +
                    egg.EggId.ToString("N").Substring(0, 8) + " | " + egg.Status +
                    " | laid h" + egg.LaidAt.TotalHours;
                if (egg.DueAt.HasValue) label += " | due h" + egg.DueAt.Value.TotalHours;
                if (GUILayout.Button((egg.EggId.ToString("D") == _selectedEggId ? "▶ " : "") + label))
                {
                    _selectedEggId = egg.EggId.ToString("D");
                    _selectedEgg = egg;
                    _ = RefreshAsync();
                }
            }

            var selectedEgg = GetSelectedEgg();
            if (selectedEgg != null)
            {
                GUILayout.Label("Selected egg: " + selectedEgg.EggId);
                GUILayout.Label("Dam: " + selectedEgg.DamId + "  |  Status: " + selectedEgg.Status);
                if (selectedEgg.Status == AvianEggStatus.Laid)
                {
                    _spermWindowHours = Field("Sperm storage window (hours)", _spermWindowHours);
                    _fertilityProbabilityPercent = Field("Fertilization probability (%)", _fertilityProbabilityPercent);
                    GUI.enabled = !_busy;
                    if (GUILayout.Button("Assess fertility from recorded mating history")) AssessFertility();
                    GUI.enabled = true;
                }
                if (selectedEgg.Status == AvianEggStatus.Fertilized)
                {
                    if (selectedEgg.SpeciesCode == "duck")
                        _muscovyDuck = GUILayout.Toggle(_muscovyDuck, "Use Muscovy 35-day incubation profile");
                    GUI.enabled = !_busy;
                    if (GUILayout.Button("Start incubation")) StartIncubation();
                    GUI.enabled = true;
                }
                bool genotypeSchemasMatch = _damGenotype != null && _sireGenotype != null &&
                    _damGenotype.Loci.Keys.OrderBy(x => x, StringComparer.Ordinal)
                        .SequenceEqual(_sireGenotype.Loci.Keys.OrderBy(x => x, StringComparer.Ordinal), StringComparer.Ordinal);
                if (selectedEgg.SireId.HasValue)
                {
                    GUILayout.Space(6);
                    GUILayout.Label("Inherited genotype records");
                    GUILayout.Label("Marker format: locus|maternal allele|paternal allele. Example: " + _genotypeInputHelp);
                    GUILayout.Label("Markers are player-defined and do not predict appearance or production until a sourced trait mapping exists.");
                    GUILayout.Label("Dam: " + (_damGenotype == null ? "not recorded" : _damGenotype.Loci.Count + " immutable marker(s)"));
                    if (_damGenotype == null)
                    {
                        _damGenotypeInput = GUILayout.TextArea(_damGenotypeInput, GUILayout.MinHeight(54));
                        GUI.enabled = !_busy;
                        if (GUILayout.Button("Save dam marker genotype")) SaveParentGenotype(true);
                        GUI.enabled = true;
                    }
                    GUILayout.Label("Sire: " + (_sireGenotype == null ? "not recorded" : _sireGenotype.Loci.Count + " immutable marker(s)"));
                    if (_sireGenotype == null)
                    {
                        _sireGenotypeInput = GUILayout.TextArea(_sireGenotypeInput, GUILayout.MinHeight(54));
                        GUI.enabled = !_busy;
                        if (GUILayout.Button("Save sire marker genotype")) SaveParentGenotype(false);
                        GUI.enabled = true;
                    }
                    if (_damGenotype != null && _sireGenotype != null && !genotypeSchemasMatch)
                        GUILayout.Label("Marker schemas differ. Both parents must use the same locus IDs.");
                }
                if (selectedEgg.Status == AvianEggStatus.Incubating)
                {
                    GUILayout.Label("Incubation started: h" + selectedEgg.IncubationStartedAt.Value.TotalHours +
                        "  |  due: h" + selectedEgg.DueAt.Value.TotalHours);
                    _candlingViable = GUILayout.Toggle(_candlingViable, "Embryo assessed viable at candling");
                    GUI.enabled = !_busy && _currentTime >= selectedEgg.IncubationStartedAt.Value &&
                        _currentTime <= selectedEgg.DueAt.Value;
                    if (GUILayout.Button("Record candling observation")) RecordCandling();
                    var damForEgg = _farmAnimals.FirstOrDefault(x => x.Id == selectedEgg.DamId);
                    var sireForEgg = selectedEgg.SireId.HasValue
                        ? _farmAnimals.FirstOrDefault(x => x.Id == selectedEgg.SireId.Value) : null;
                    bool sameRegisteredBreed = damForEgg != null && sireForEgg != null &&
                        string.Equals(damForEgg.BreedId, sireForEgg.BreedId, StringComparison.Ordinal);
                    if (!sameRegisteredBreed)
                        GUILayout.Label("Cross-breed hatchling registration is not enabled yet; parents must share a registered breed.");
                    GUI.enabled = !_busy && _currentTime >= selectedEgg.DueAt.Value &&
                        genotypeSchemasMatch && sameRegisteredBreed;
                    if (GUILayout.Button("Hatch & register offspring with inherited genotype")) HatchAndRegister();
                    GUI.enabled = true;
                }
                if (selectedEgg.Status == AvianEggStatus.Hatched)
                    GUILayout.Label("Hatchling ID: " + selectedEgg.HatchlingId.Value);
                if (selectedEgg.Status == AvianEggStatus.Infertile || selectedEgg.Status == AvianEggStatus.Failed)
                    GUILayout.Label("Outcome: " + selectedEgg.OutcomeReason);
            }
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private static string Field(string label, string value)
        {
            GUILayout.Label(label);
            return GUILayout.TextField(value);
        }
    }
}
