using System;
using System.Linq;
using System.Threading.Tasks;
using LivestockDynasty.Core;
using LivestockDynasty.Persistence;
using LivestockDynasty.Species;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Delivers due mammalian gestations through the atomic persistence store.
    /// Offspring sex and registered breed are explicit player inputs; genotype
    /// inheritance is deterministic from the cycle ID and delivery simulation hour.
    /// </summary>
    public sealed class MammalianBirthWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private static readonly string[] SexLabels = { "Female", "Male" };

        private SqliteReproductiveCycleStore _cycles;
        private SqliteMammalianBirthStore _births;
        private SqliteAnimalGeneticsStore _genetics;
        private LivestockBreedCatalog _breedCatalog;
        private PrototypeAnimalSelectionController _selection;
        private PersistedMammalianReproductiveCycle[] _history =
            Array.Empty<PersistedMammalianReproductiveCycle>();
        private PersistedMammalianReproductiveCycle[] _dueCycles =
            Array.Empty<PersistedMammalianReproductiveCycle>();
        private LivestockBreedDefinition[] _offspringBreeds = Array.Empty<LivestockBreedDefinition>();
        private GenotypeProfile _damGenotype;
        private GenotypeProfile _sireGenotype;
        private string _farmId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private int _cycleIndex;
        private int _breedIndex;
        private int _offspringCountIndex = -1;
        private Guid? _selectedCycleId;
        private int[] _offspringSexIndices = Array.Empty<int>();
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private bool _refreshing;
        private string _status = "Waiting for a due mammalian gestation.";
        private string _lastBirthSummary = "";
        private Vector2 _scroll;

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
            _cycles = new SqliteReproductiveCycleStore(database);
            _births = new SqliteMammalianBirthStore(database);
            _genetics = new SqliteAnimalGeneticsStore(database);
            _breedCatalog = DefaultLivestockBreedCatalog.Create();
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
            if (_visible) _ = RefreshAsync();
        }

        private async Task RefreshAsync()
        {
            if (_cycles == null || _busy || _refreshing) return;
            _refreshing = true;
            _ready = false;
            try
            {
                _history = (await _cycles.ReadByFarmAsync(_farmId)).ToArray();
                _dueCycles = _history.Where(x => x.Status == ReproductiveCycleStatus.InProgress &&
                    _currentTime >= x.DueAt).OrderBy(x => x.DueAt.TotalHours).ToArray();
                _cycleIndex = Math.Min(_cycleIndex, Math.Max(0, _dueCycles.Length - 1));
                await LoadSelectedCycleAsync();
                if (_dueCycles.Length == 0)
                {
                    var next = _history.Where(x => x.Status == ReproductiveCycleStatus.InProgress)
                        .OrderBy(x => x.DueAt.TotalHours).FirstOrDefault();
                    _status = next == null
                        ? "No active mammalian gestation is waiting for delivery."
                        : "Next gestation is due at simulation hour " + next.DueAt.TotalHours + ".";
                }
                else
                {
                    _status = "Loaded " + _dueCycles.Length + " due gestation cycle(s).";
                }
            }
            catch (Exception exception)
            {
                _status = "Birth workbench load failed: " + exception.Message;
            }
            finally
            {
                _ready = true;
                _refreshing = false;
            }
        }

        private async Task LoadSelectedCycleAsync()
        {
            _damGenotype = null;
            _sireGenotype = null;
            _offspringBreeds = Array.Empty<LivestockBreedDefinition>();
            if (_dueCycles.Length == 0)
            {
                _selectedCycleId = null;
                _breedIndex = -1;
                _offspringCountIndex = -1;
                _offspringSexIndices = Array.Empty<int>();
                return;
            }

            var cycle = _dueCycles[_cycleIndex];
            if (!_selectedCycleId.HasValue || _selectedCycleId.Value != cycle.CycleId)
            {
                _selectedCycleId = cycle.CycleId;
                _breedIndex = -1;
                _offspringCountIndex = -1;
                _offspringSexIndices = Array.Empty<int>();
            }
            Guid loadingCycleId = cycle.CycleId;
            try
            {
                _offspringBreeds = _breedCatalog.GetBySpecies(cycle.SpeciesCode).ToArray();
                if (_breedIndex >= _offspringBreeds.Length) _breedIndex = -1;
                var damGenotype = await _genetics.LoadGenotypeAsync(cycle.DamId);
                var sireGenotype = await _genetics.LoadGenotypeAsync(cycle.SireId);
                if (!_selectedCycleId.HasValue || _selectedCycleId.Value != loadingCycleId) return;
                _damGenotype = damGenotype;
                _sireGenotype = sireGenotype;
                int min = cycle.ExpectedOffspringMinimum;
                int max = cycle.ExpectedOffspringMaximum;
                if (_offspringCountIndex >= 0)
                {
                    _offspringCountIndex = Math.Min(_offspringCountIndex, Math.Max(0, max - min));
                    ResizeSexIndices(min + _offspringCountIndex);
                }
            }
            catch (Exception exception)
            {
                if (_selectedCycleId.HasValue && _selectedCycleId.Value == loadingCycleId)
                    _status = "Could not load parent genotypes: " + exception.Message;
            }
        }

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 440, 16, 420, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("MAMMAL BIRTH  |  DELIVERY RECORD");
            if (GUILayout.Button("Refresh", GUILayout.Width(64))) _ = RefreshAsync();
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            _scroll = GUILayout.BeginScrollView(_scroll);
            if (!_ready)
            {
                GUILayout.Label("Loading due gestation and parent genotype records...");
            }
            else if (_dueCycles.Length == 0)
            {
                GUILayout.Label(_status);
                GUILayout.Label("A gestation becomes deliverable only at or after its persisted due hour.");
            }
            else
            {
                GUILayout.Label("1. Select due gestation");
                string[] cycleLabels = _dueCycles.Select(x =>
                    x.SpeciesCode.ToUpperInvariant() + " | dam " + ShortId(x.DamId) +
                    " | sire " + ShortId(x.SireId) + " | due " + x.DueAt.TotalHours).ToArray();
                int nextCycle = GUILayout.SelectionGrid(_cycleIndex, cycleLabels, 1);
                if (nextCycle != _cycleIndex)
                {
                    _cycleIndex = nextCycle;
                    _ = LoadSelectedCycleAsync();
                }

                var cycle = _dueCycles[_cycleIndex];
                GUILayout.Label("Expected offspring: " + cycle.ExpectedOffspringMinimum + "–" +
                    cycle.ExpectedOffspringMaximum);
                if (cycle.PolicySnapshot != null)
                    GUILayout.Label("Eligibility snapshot: health ≥ " +
                        cycle.PolicySnapshot.MinimumHealthScore.ToString("0.##") +
                        "; pedigree relationship ≤ " +
                        cycle.PolicySnapshot.MaximumRelationshipCoefficient.ToString("0.###") + ".");
                else
                    GUILayout.Label("Legacy gestation: eligibility thresholds were not captured.");
                GUILayout.Label("Dam genotype: " + (_damGenotype == null ? "MISSING" : _damGenotype.Loci.Count + " loci"));
                GUILayout.Label("Sire genotype: " + (_sireGenotype == null ? "MISSING" : _sireGenotype.Loci.Count + " loci"));

                GUILayout.Space(5);
                GUILayout.Label("2. Choose registered offspring breed / line");
                if (_offspringBreeds.Length > 0)
                    _breedIndex = GUILayout.SelectionGrid(_breedIndex,
                        _offspringBreeds.Select(x => x.DisplayName).ToArray(), 2);
                else
                    GUILayout.Label("No registered breed/line exists for this species.");

                GUILayout.Space(5);
                GUILayout.Label("3. Record observed litter / foal count and sex");
                int minCount = cycle.ExpectedOffspringMinimum;
                int maxCount = cycle.ExpectedOffspringMaximum;
                string[] countOptions = Enumerable.Range(minCount, maxCount - minCount + 1)
                    .Select(x => x.ToString()).ToArray();
                _offspringCountIndex = GUILayout.SelectionGrid(
                    _offspringCountIndex < 0 ? -1 : Math.Min(_offspringCountIndex, countOptions.Length - 1),
                    countOptions, 4);
                int offspringCount = _offspringCountIndex < 0 ? 0 : minCount + _offspringCountIndex;
                if (offspringCount == 0)
                    GUILayout.Label("Choose the observed offspring count before delivery.");
                ResizeSexIndices(offspringCount);
                for (int i = 0; i < offspringCount; i++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label("Offspring " + (i + 1), GUILayout.Width(100));
                    _offspringSexIndices[i] = GUILayout.SelectionGrid(
                        _offspringSexIndices[i], SexLabels, 2);
                    GUILayout.EndHorizontal();
                }

                GUILayout.Label("Sex and offspring breed are player-observed inputs. Genotypes are inherited deterministically from the two stored parent records; unverified parent alleles remain unverified.");
                bool sexesRecorded = offspringCount > 0 &&
                    _offspringSexIndices.Take(offspringCount).All(x => x >= 0 && x < SexLabels.Length);
                GUI.enabled = !_busy && _offspringBreeds.Length > 0 &&
                    _breedIndex >= 0 && _breedIndex < _offspringBreeds.Length &&
                    _offspringCountIndex >= 0 && sexesRecorded &&
                    _damGenotype != null && _sireGenotype != null;
                if (GUILayout.Button("Deliver and save all offspring atomically"))
                    Deliver();
                GUI.enabled = true;
            }

            if (!string.IsNullOrWhiteSpace(_lastBirthSummary))
                GUILayout.Label(_lastBirthSummary, GUI.skin.textArea);
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        private async void Deliver()
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || _dueCycles.Length == 0) return;
            _busy = true;
            try
            {
                var cycle = _dueCycles[_cycleIndex];
                if (_damGenotype == null || _sireGenotype == null)
                    throw new InvalidOperationException("Both parents must have persisted genotype records. Use Animal Genetics first.");
                if (_offspringBreeds.Length == 0)
                    throw new InvalidOperationException("A registered offspring breed/line is required.");

                if (_breedIndex < 0 || _breedIndex >= _offspringBreeds.Length)
                    throw new InvalidOperationException("Select the offspring breed/line explicitly.");
                if (_offspringCountIndex < 0)
                    throw new InvalidOperationException("Select the observed offspring count explicitly.");
                int count = cycle.ExpectedOffspringMinimum + _offspringCountIndex;
                if (_offspringSexIndices.Take(count).Any(x => x < 0 || x >= SexLabels.Length))
                    throw new InvalidOperationException("Record the observed sex of every offspring.");
                var sexes = _offspringSexIndices.Take(count)
                    .Select(x => x == 0 ? AnimalSex.Female : AnimalSex.Male).ToArray();
                long seed = BitConverter.ToInt64(cycle.CycleId.ToByteArray(), 0) ^ _currentTime.TotalHours;
                var birth = await _births.DeliverAsync(_farmId, cycle.CycleId,
                    _offspringBreeds[_breedIndex].BreedId, sexes, _currentTime,
                    new SeededAlleleRandomSource(seed));

                string[] ids = birth.Offspring.Select(x => ShortId(x.Id)).ToArray();
                _lastBirthSummary = "Delivered " + birth.Offspring.Count + " offspring: " +
                    string.Join(", ", ids) + ". Inherited loci per offspring: " +
                    (birth.OffspringGenotypes.Count == 0 ? "none" :
                        birth.OffspringGenotypes[0].Loci.Count.ToString()) + ".";

                string deliveryStatus;
                try
                {
                    SpawnOffspring(cycle, birth);
                    deliveryStatus = "Birth and all offspring records saved. Postpartum recovery is now active.";
                }
                catch (Exception sceneException)
                {
                    deliveryStatus = "Birth records saved successfully, but scene spawning needs refresh: " +
                        sceneException.Message;
                }

                _busy = false;
                await RefreshAsync();
                _status = deliveryStatus;
            }
            catch (Exception exception)
            {
                _status = "Birth delivery failed; no partial offspring or cycle completion was committed: " +
                    exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private void SpawnOffspring(PersistedMammalianReproductiveCycle cycle, MammalianBirthRecord birth)
        {
            var damActor = FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None)
                .FirstOrDefault(x => string.Equals(x.PersistentAnimalId, cycle.DamId.ToString(),
                    StringComparison.Ordinal));
            Vector3 origin = damActor == null ? new Vector3(0, 0, 0) : damActor.transform.position;
            PrototypeAnimalActor first = null;
            for (int i = 0; i < birth.Offspring.Count; i++)
            {
                var offspring = birth.Offspring[i];
                Vector3 position = origin + new Vector3((i % 3) * 1.25f, 0, (i / 3) * 1.25f);
                var gameObject = AnimalPlaceholderFactory.Create(offspring.SpeciesCode,
                    position, null, false, offspring.Id.ToString(), true, offspring.Sex);
                var actor = gameObject.GetComponent<PrototypeAnimalActor>();
                if (first == null) first = actor;
            }
            if (first != null) _selection.SelectAnimal(first);
        }

        private void ResizeSexIndices(int count)
        {
            if (_offspringSexIndices.Length == count) return;
            var resized = Enumerable.Repeat(-1, count).ToArray();
            Array.Copy(_offspringSexIndices, resized, Math.Min(_offspringSexIndices.Length, count));
            _offspringSexIndices = resized;
        }

        private static string ShortId(AnimalId id)
        {
            string value = id.ToString();
            return value.Length > 8 ? value.Substring(0, 8) : value;
        }
    }
}
