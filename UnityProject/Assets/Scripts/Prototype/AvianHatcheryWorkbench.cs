using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Player-facing hatchery ledger for fertility records, incubation, candling,
    /// failure outcomes, and atomic hatchling registration.
    /// </summary>
    public sealed class AvianHatcheryWorkbench : MonoBehaviour
    {
        private SqliteAvianEggStore _eggs;
        private SqliteAnimalRepository _animals;
        private readonly List<PersistedAvianEgg> _farmEggs = new List<PersistedAvianEgg>();
        private readonly List<AnimalIdentity> _maleBirds = new List<AnimalIdentity>();
        private string _farmId;
        private string _selectedEggId;
        private string _selectedSireId;
        private string _failureReason = "Incubation failed";
        private string _status = "No egg selected.";
        private string _incubationHours = "504";
        private SimulationTime _currentTime = new SimulationTime(0);
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private Vector2 _scrollPosition;

        public bool IsVisible => _visible;
        public bool IsReady => _ready;

        public void InitializePersistent(SqliteDatabase database, string farmId)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _farmId = farmId.Trim();
            _eggs = new SqliteAvianEggStore(database);
            _animals = new SqliteAnimalRepository(database);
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
            if (_eggs == null || _animals == null || _refreshing) return;
            _refreshing = true;
            _ready = false;
            try
            {
                _farmEggs.Clear();
                var clutches = await _eggs.ReadClutchesByFarmAsync(_farmId);
                foreach (var clutch in clutches)
                    _farmEggs.AddRange(clutch.Eggs);

                _maleBirds.Clear();
                foreach (var animal in await _animals.GetByFarmAsync(_farmId))
                    if (animal.Sex == AnimalSex.Male &&
                        (animal.SpeciesCode == "chicken" || animal.SpeciesCode == "duck"))
                        _maleBirds.Add(animal);

                _farmEggs.Sort((a, b) => b.LaidAt.CompareTo(a.LaidAt));
                if (!Guid.TryParse(_selectedEggId, out var selectedId) ||
                    !_farmEggs.Any(egg => egg.EggId == selectedId))
                {
                    _selectedEggId = _farmEggs.Count > 0 ? _farmEggs[0].EggId.ToString("D") : null;
                    _selectedSireId = null;
                    _incubationHours = _farmEggs.Count > 0 && _farmEggs[0].SpeciesCode == "duck" ? "672" : "504";
                }
                _status = _farmEggs.Count == 0
                    ? "No eggs have been laid yet. Use the poultry production workbench first."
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

        private PersistedAvianEgg SelectedEgg
        {
            get
            {
                if (!Guid.TryParse(_selectedEggId, out var id)) return null;
                return _farmEggs.FirstOrDefault(egg => egg.EggId == id);
            }
        }

        private AnimalIdentity SelectedSire
        {
            get
            {
                if (!AnimalId.TryParse(_selectedSireId, out var id)) return null;
                return _maleBirds.FirstOrDefault(animal => animal.Id == id);
            }
        }

        private async void RecordFertilization()
        {
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var saved = SelectedEgg;
                var sire = SelectedSire;
                if (saved == null || saved.Status != AvianEggStatus.Laid)
                    throw new InvalidOperationException("Select a laid egg first.");
                if (sire == null || sire.SpeciesCode != saved.SpeciesCode)
                    throw new InvalidOperationException("Select a male of the same species and farm.");
                var egg = Restore(saved);
                egg.MarkFertilized(sire.Id);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                await RefreshAsync();
                _status = "Fertilization and sire recorded for egg " + saved.EggId.ToString("N").Substring(0, 8) + ". This is a player-confirmed breeding record, not an automatic fertility prediction.";
            }
            catch (Exception exception)
            {
                _status = "Fertilization record failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void RecordInfertile()
        {
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var saved = SelectedEgg;
                if (saved == null || saved.Status != AvianEggStatus.Laid)
                    throw new InvalidOperationException("Only a laid egg can be recorded as infertile.");
                var egg = Restore(saved);
                egg.MarkInfertile("Confirmed infertile before incubation");
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                await RefreshAsync();
                _status = "Egg recorded as infertile and removed from the incubation queue.";
            }
            catch (Exception exception)
            {
                _status = "Infertility record failed: " + exception.Message;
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
                var saved = SelectedEgg;
                if (saved == null || saved.Status != AvianEggStatus.Fertilized)
                    throw new InvalidOperationException("Only a fertilized egg can enter incubation.");
                long hours = ParsePositiveHours(_incubationHours);
                if (_currentTime < saved.LaidAt)
                    throw new InvalidOperationException("Incubation cannot start before the egg was laid.");
                var egg = Restore(saved);
                egg.BeginIncubation(_currentTime, hours);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                await RefreshAsync();
                _status = "Incubation started. Target hatch hour: " + egg.DueAt.Value.TotalHours +
                    " (" + hours / 24.0 + " days).";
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

        private async void RecordCandling(bool viable)
        {
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var saved = SelectedEgg;
                if (saved == null || saved.Status != AvianEggStatus.Incubating)
                    throw new InvalidOperationException("Select an incubating egg to candle.");
                var egg = Restore(saved);
                egg.RecordCandling(_currentTime, viable);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                await RefreshAsync();
                _status = viable
                    ? "Embryo viability recorded as observed viable."
                    : "Embryo recorded non-viable; the egg is now failed and cannot hatch.";
            }
            catch (Exception exception)
            {
                _status = "Candling record failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void RecordFailure()
        {
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var saved = SelectedEgg;
                if (saved == null || saved.Status != AvianEggStatus.Incubating)
                    throw new InvalidOperationException("Only an incubating egg can be recorded as failed.");
                if (string.IsNullOrWhiteSpace(_failureReason))
                    throw new ArgumentException("A failure reason is required.");
                var egg = Restore(saved);
                egg.Fail(_failureReason);
                await _eggs.SaveEggStateAsync(_farmId, egg, _currentTime);
                await RefreshAsync();
                _status = "Incubation failure recorded. The egg remains in the permanent lifecycle history.";
            }
            catch (Exception exception)
            {
                _status = "Failure record failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private async void HatchAndRegister()
        {
            if (_busy || !_ready) return;
            _busy = true;
            try
            {
                var saved = SelectedEgg;
                if (saved == null || saved.Status != AvianEggStatus.Incubating)
                    throw new InvalidOperationException("Select an incubating egg first.");
                if (!saved.DueAt.HasValue || _currentTime < saved.DueAt.Value)
                    throw new InvalidOperationException("The configured incubation due time has not been reached.");
                if (saved.LastEmbryoViability == false)
                    throw new InvalidOperationException("A non-viable embryo cannot hatch.");

                var dam = await _animals.GetAsync(saved.DamId);
                if (dam == null || !saved.SireId.HasValue)
                    throw new InvalidOperationException("Verified dam and sire identities are required to register a hatchling.");
                var egg = Restore(saved);
                var hatchling = new AnimalIdentity(AnimalId.NewId(), saved.SpeciesCode,
                    dam.BreedId, _farmId, AnimalSex.Unknown, _currentTime,
                    damId: saved.DamId, sireId: saved.SireId);
                egg.Hatch(_currentTime, hatchling.Id);
                await _eggs.HatchWithHatchlingAsync(_farmId, egg, hatchling, _currentTime);
                await RefreshAsync();
                _status = "Hatched and registered new " + saved.SpeciesCode +
                    " individual " + hatchling.Id + ". Parentage and birth time are saved atomically.";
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

        private static AvianEgg Restore(PersistedAvianEgg saved)
        {
            return AvianEgg.Restore(saved.EggId, saved.DamId, saved.SpeciesCode,
                saved.LaidAt, saved.Status, saved.SireId, saved.IncubationStartedAt,
                saved.DueAt, saved.LastCandledAt, saved.LastEmbryoViability,
                saved.HatchlingId, saved.OutcomeReason, saved.LastEventAt);
        }

        private static long ParsePositiveHours(string value)
        {
            if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long hours) ||
                hours < 1 || hours > 24 * 60)
                throw new ArgumentException("Incubation duration must be between 1 and 1440 hours.");
            return hours;
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 470, 16, 450, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("AVIAN HATCHERY  |  SQLITE");
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            if (!_ready)
            {
                GUILayout.Label("Loading clutch and egg lifecycle history...", GUI.skin.textArea);
                GUILayout.EndArea();
                return;
            }

            _scrollPosition = GUILayout.BeginScrollView(_scrollPosition);
            GUILayout.Label("Farm eggs: " + _farmEggs.Count + "  |  Male birds available: " + _maleBirds.Count);
            GUILayout.Label("Select an individual egg");
            foreach (var item in _farmEggs)
            {
                string marker = item.EggId.ToString("D") == _selectedEggId ? "▶ " : "";
                string label = marker + item.SpeciesCode.ToUpperInvariant() + "  " +
                    item.EggId.ToString("N").Substring(0, 8) + "  |  " + item.Status +
                    "  |  laid h" + item.LaidAt.TotalHours;
                if (GUILayout.Button(label))
                {
                    _selectedEggId = item.EggId.ToString("D");
                    _selectedSireId = null;
                    _incubationHours = item.SpeciesCode == "duck" ? "672" : "504";
                }
            }

            var selected = SelectedEgg;
            if (selected != null)
            {
                GUILayout.Space(8);
                GUILayout.Label("Selected egg: " + selected.EggId);
                GUILayout.Label("Species: " + selected.SpeciesCode + "  |  Status: " + selected.Status);
                GUILayout.Label("Dam: " + selected.DamId + "  |  Sire: " +
                    (selected.SireId.HasValue ? selected.SireId.Value.ToString() : "not recorded"));
                GUILayout.Label("Laid: hour " + selected.LaidAt.TotalHours);
                if (selected.DueAt.HasValue)
                {
                    double duration = selected.DueAt.Value.TotalHours -
                        selected.IncubationStartedAt.Value.TotalHours;
                    double elapsed = Math.Max(0, Math.Min(duration,
                        _currentTime.TotalHours - selected.IncubationStartedAt.Value.TotalHours));
                    GUILayout.Label("Incubation due: hour " + selected.DueAt.Value.TotalHours +
                        "  |  progress: " + (100.0 * elapsed / duration).ToString("0.0") + "%");
                }
                if (selected.LastCandledAt.HasValue)
                    GUILayout.Label("Last candling: hour " + selected.LastCandledAt.Value.TotalHours +
                        "  |  viable: " + selected.LastEmbryoViability);

                if (selected.Status == AvianEggStatus.Laid)
                {
                    GUILayout.Label("Choose a same-species male recorded as the sire after confirmed mating:");
                    foreach (var male in _maleBirds.Where(x => x.SpeciesCode == selected.SpeciesCode))
                    {
                        bool isSelected = male.Id.ToString() == _selectedSireId;
                        if (GUILayout.Button((isSelected ? "✓ " : "") + male.SpeciesCode +
                            "  |  " + male.Id))
                            _selectedSireId = male.Id.ToString();
                    }
                    GUI.enabled = !_busy && SelectedSire != null;
                    if (GUILayout.Button("Record fertilization and sire")) RecordFertilization();
                    GUI.enabled = !_busy;
                    if (GUILayout.Button("Confirm infertile egg")) RecordInfertile();
                    GUI.enabled = true;
                }
                else if (selected.Status == AvianEggStatus.Fertilized)
                {
                    GUILayout.Label("Reference durations: chicken 504 h (21 days), standard domestic duck 672 h (28 days), Muscovy duck 840 h (35 days).");
                    if (_currentTime.TotalHours - selected.LaidAt.TotalHours > 72)
                        GUILayout.Label("Storage note: this egg is over 3 days old. Fresh setting is preferred; hatchability may decline with storage time.", GUI.skin.textArea);
                    _incubationHours = GUILayout.TextField(_incubationHours);
                    if (GUILayout.Button("Start incubation with this duration")) StartIncubation();
                }
                else if (selected.Status == AvianEggStatus.Incubating)
                {
                    GUI.enabled = !_busy && _currentTime >= selected.IncubationStartedAt.Value &&
                        _currentTime <= selected.DueAt.Value;
                    if (GUILayout.Button("Record candling: embryo viable")) RecordCandling(true);
                    if (GUILayout.Button("Record candling: embryo non-viable")) RecordCandling(false);
                    GUI.enabled = !_busy;
                    _failureReason = GUILayout.TextField(_failureReason);
                    if (GUILayout.Button("Record other incubation failure")) RecordFailure();
                    GUI.enabled = !_busy && _currentTime >= selected.DueAt.Value;
                    if (GUILayout.Button("Hatch and register new animal")) HatchAndRegister();
                    GUI.enabled = true;
                }
                else if (selected.Status == AvianEggStatus.Hatched)
                {
                    GUILayout.Label("Hatchling ID: " + selected.HatchlingId);
                }
                else
                {
                    GUILayout.Label("Outcome: " + selected.OutcomeReason);
                }
            }
            GUILayout.Label("Fertility, candling, and failure are manual player-recorded observations. This panel does not infer embryo viability from time or appearance.");
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}
