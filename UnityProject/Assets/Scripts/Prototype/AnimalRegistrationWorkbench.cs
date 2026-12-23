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
    /// Registers a real animal identity from the sourced breed catalogue, persists it
    /// to SQLite and spawns the corresponding temporary scene blockout. No breed,
    /// age or sex is inferred from appearance.
    /// </summary>
    public sealed class AnimalRegistrationWorkbench : MonoBehaviour
    {
        private SqliteDatabase _database;
        private static readonly string[] SpeciesCodes =
            { "cattle", "chicken", "goat", "sheep", "pig", "duck", "horse" };
        private static readonly string[] SexLabels = { "Unknown", "Female", "Male" };

        private SqliteAnimalRepository _animals;
        private LivestockBreedCatalog _catalog;
        private PrototypeAnimalSelectionController _selection;
        private string _farmId;
        private SimulationTime _currentTime = new SimulationTime(0);
        private int _speciesIndex;
        private int _breedIndex;
        private int _sexIndex;
        private string _ageDays = "0";
        private bool _birthTimeKnown = true;
        private bool _visible;
        private bool _ready;
        private bool _busy;
        private Vector2 _breedScroll;
        private string _status = "Loading sourced breed catalogue...";

        public bool IsVisible => _visible;
        public bool IsReady => _ready;

        public void InitializePersistent(SqliteDatabase database, string farmId,
            PrototypeAnimalSelectionController selection)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            _database = database;
            if (string.IsNullOrWhiteSpace(farmId))
                throw new ArgumentException("Farm ID is required.", nameof(farmId));
            _animals = new SqliteAnimalRepository(database);
            _farmId = farmId.Trim();
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _catalog = DefaultLivestockBreedCatalog.Create();
            _ready = true;
            _status = "Breed catalogue ready: " + _catalog.Count + " sourced breed/line entries.";
        }

        public void SetSimulationTime(SimulationTime time) => _currentTime = time;

        public void Toggle()
        {
            _visible = !_visible;
        }

        public void SetVisible(bool visible) => _visible = visible;

        private void OnGUI()
        {
            if (!_visible) return;
            GUILayout.BeginArea(new Rect(Screen.width - 430, 16, 410, Screen.height - 32), GUI.skin.box);
            GUILayout.BeginHorizontal();
            GUILayout.Label("ANIMAL REGISTRATION  |  SOURCED BREED CATALOG");
            if (GUILayout.Button("Close", GUILayout.Width(64))) _visible = false;
            GUILayout.EndHorizontal();

            if (!_ready)
            {
                GUILayout.Label(_status);
                GUILayout.EndArea();
                return;
            }

            GUILayout.Label("1. Select species");
            int nextSpecies = GUILayout.SelectionGrid(_speciesIndex,
                SpeciesCodes.Select(x => x.ToUpperInvariant()).ToArray(), 4);
            if (nextSpecies != _speciesIndex)
            {
                _speciesIndex = nextSpecies;
                _breedIndex = 0;
            }

            string species = SpeciesCodes[_speciesIndex];
            var breeds = _catalog.GetBySpecies(species);
            GUILayout.Space(5);
            GUILayout.Label("2. Select registered breed / line (" + breeds.Count + ")");
            string[] breedNames = breeds.Select(x => x.DisplayName).ToArray();
            _breedScroll = GUILayout.BeginScrollView(_breedScroll, GUILayout.Height(145));
            _breedIndex = GUILayout.SelectionGrid(
                Math.Min(_breedIndex, Math.Max(0, breedNames.Length - 1)),
                breedNames, 2);
            GUILayout.EndScrollView();

            if (breeds.Count > 0)
            {
                var selectedBreed = breeds[_breedIndex];
                GUILayout.Label("Purpose: " + string.Join(", ", selectedBreed.ProductionPurposes));
                GUILayout.Label("Evidence: " + selectedBreed.EvidenceGrade + " | " +
                    selectedBreed.SourcePublisher);
                if (!string.IsNullOrWhiteSpace(selectedBreed.Notes))
                    GUILayout.Label(selectedBreed.Notes, GUI.skin.textArea);
            }

            GUILayout.Space(5);
            GUILayout.Label("3. Record identity facts");
            _sexIndex = GUILayout.SelectionGrid(_sexIndex, SexLabels, 3);
            _birthTimeKnown = GUILayout.Toggle(_birthTimeKnown, "Birth time / age is known");
            if (_birthTimeKnown)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Age at registration (days)", GUILayout.Width(205));
                _ageDays = GUILayout.TextField(_ageDays);
                GUILayout.EndHorizontal();
                GUILayout.Label("Current simulation age limit: " +
                    (_currentTime.TotalHours / 24) + " days.");
            }
            else
            {
                GUILayout.Label("Age remains unknown; age-based breeding and growth checks will be withheld.");
            }

            GUI.enabled = !_busy && breeds.Count > 0;
            if (GUILayout.Button("Register animal and add to farm"))
                RegisterAnimal(breeds[_breedIndex]);
            GUI.enabled = true;

            GUILayout.Space(8);
            GUILayout.Label(_status, GUI.skin.textArea);
            GUILayout.Label("Breed source identifies the line; it does not imply complete genetic or performance data.");
            GUILayout.EndArea();
        }

        private async void RegisterAnimal(LivestockBreedDefinition breed)
        {
            using var mutationLease = await _database.Operations.EnterMutationAsync();
            if (_busy || !_ready || breed == null) return;
            _busy = true;
            GameObject actorObject = null;
            try
            {
                long birthHour = 0;
                if (_birthTimeKnown)
                {
                    if (!int.TryParse(_ageDays, NumberStyles.None,
                        CultureInfo.InvariantCulture, out int ageDays) || ageDays < 0)
                        throw new ArgumentException("Age must be a whole number of days greater than or equal to zero.");
                    long ageHours = checked((long)ageDays * 24L);
                    if (ageHours > _currentTime.TotalHours)
                        throw new ArgumentException("Animal age cannot exceed the current simulation age.");
                    birthHour = _currentTime.TotalHours - ageHours;
                }

                AnimalSex sex = (AnimalSex)_sexIndex;
                var identity = new AnimalIdentity(AnimalId.NewId(), breed.SpeciesCode,
                    breed.BreedId, _farmId, sex, new SimulationTime(birthHour),
                    birthTimeKnown: _birthTimeKnown);

                Vector3 position = NextSpawnPosition(breed.SpeciesCode);
                actorObject = AnimalPlaceholderFactory.Create(breed.SpeciesCode, position,
                    null, false, identity.Id.ToString(), identity.BirthTimeKnown, sex);
                await _animals.AddAsync(identity);
                var actor = actorObject.GetComponent<PrototypeAnimalActor>();
                _selection.SelectAnimal(actor);

                _status = "Registered " + breed.DisplayName + " (" + sex + "), ID " +
                    identity.Id + (_birthTimeKnown
                        ? ", age " + (_currentTime.TotalHours - birthHour) / 24 + " days."
                        : ", birth time unknown.");
                _ageDays = "0";
            }
            catch (Exception exception)
            {
                if (actorObject != null) Destroy(actorObject);
                _status = "Animal registration failed: " + exception.Message;
            }
            finally
            {
                _busy = false;
            }
        }

        private static Vector3 NextSpawnPosition(string species)
        {
            int count = FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None)
                .Count(actor => actor.Species == species);
            int column = count % 5;
            int row = count / 5;
            switch (species)
            {
                case "cattle": return new Vector3(-8 + column * 1.5f, 0, 6 + row * 1.5f);
                case "chicken": return new Vector3(10 + column * 1.0f, 0, 3 + row * 1.0f);
                case "goat": return new Vector3(-2 + column * 1.3f, 0, 10 + row * 1.3f);
                case "sheep": return new Vector3(3 + column * 1.3f, 0, 11 + row * 1.3f);
                case "pig": return new Vector3(14 + column * 1.3f, 0, 10 + row * 1.3f);
                case "duck": return new Vector3(17 + column * 1.0f, 0, 3 + row * 1.0f);
                case "horse": return new Vector3(-5 + column * 1.6f, 0, 14 + row * 1.6f);
                default: throw new ArgumentOutOfRangeException(nameof(species));
            }
        }
    }
}
