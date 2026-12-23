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
        private readonly AvianFertilizationService _fertilization = new AvianFertilizationService();
        private SqliteAnimalRepository _animals;
        private SqliteAvianEggStore _eggs;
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
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private SimulationTime _currentTime = new SimulationTime(0);
        private long _worldSeed = 41027;
        private string _status = "Select a female chicken or domestic duck to record mating and manage eggs.";
        private Vector2 _scrollPosition;

        public bool IsVisible => _visible;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection, long worldSeed = 41027)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _animals = new SqliteAnimalRepository(database);
            _eggs = new SqliteAvianEggStore(database);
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
            if (_animals == null) return;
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
                if (_selectedEgg == null && _farmEggs.Count > 0)
                {
                    _selectedEgg = _farmEggs[0];
                    _selectedEggId = _selectedEgg.EggId.ToString("D");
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
                _status = "Mating exposure recorded for dam " + dam.Id +
                    " and sire " + sire.Id + " at simulation hour " + _currentTime.TotalHours + ".";
                await RefreshAsync();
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
                _status = result.Fertilized
                    ? "Egg fertilized. Recorded sire: " + result.SireId.Value + "."
                    : "Egg classified infertile: " + result.OutcomeReason + ".";
                await RefreshAsync();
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
                _status = "Incubation started. Configured duration: " +
                    (durationHours / 24) + " days; expected hatch hour: " + egg.DueAt.Value.TotalHours + ".";
                await RefreshAsync();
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
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var persisted = GetSelectedEgg();
                if (persisted == null) throw new InvalidOperationException("Select an egg first.");
                var egg = RestoreEgg(persisted);
                egg.RecordCandling(_currentTime, _candlingViable);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                _status = _candlingViable
                    ? "Candling observation saved: embryo assessed viable at hour " + _currentTime.TotalHours + "."
                    : "Candling observation saved: non-viable embryo; egg marked failed.";
                await RefreshAsync();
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

        private PersistedAvianEgg GetSelectedEgg() =>
            _farmEggs.FirstOrDefault(x => x.EggId.ToString("D") == _selectedEggId);

        private static AvianEgg RestoreEgg(PersistedAvianEgg egg) =>
            AvianEgg.Restore(egg.EggId, egg.DamId, egg.SpeciesCode, egg.LaidAt,
                egg.SireId, egg.Status, egg.IncubationStartedAt, egg.DueAt,
                egg.LastCandledAt, egg.LastEmbryoViability, egg.HatchlingId, egg.OutcomeReason);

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
                if (selectedEgg.Status == AvianEggStatus.Incubating)
                {
                    GUILayout.Label("Incubation started: h" + selectedEgg.IncubationStartedAt.Value.TotalHours +
                        "  |  due: h" + selectedEgg.DueAt.Value.TotalHours);
                    _candlingViable = GUILayout.Toggle(_candlingViable, "Embryo assessed viable at candling");
                    GUI.enabled = !_busy && _currentTime >= selectedEgg.IncubationStartedAt.Value &&
                        _currentTime <= selectedEgg.DueAt.Value;
                    if (GUILayout.Button("Record candling observation")) RecordCandling();
                    GUI.enabled = true;
                    if (_currentTime >= selectedEgg.DueAt.Value)
                        GUILayout.Label("Hatch time reached. Permanent hatchling registration requires recorded parental genotypes and is the next integration step.");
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
