using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Threading;
using LivestockDynasty.Core;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// First Unity 6 vertical-slice bootstrap. It proves the 3D farm camera, seven
    /// species blockouts, world clock and a temporary economy HUD; production gameplay
    /// and persistent save integration are separate milestones.
    /// </summary>
    public sealed class LivestockDynastyPrototypeBootstrap : MonoBehaviour
    {
        private WorldClock _clock;
        private long _cash = 25000;
        private FarmFinanceLedger _finance;
        private FeedManagementWorkbench _feedWorkbench;
        private UnityFarmDatabaseBootstrap _databaseBootstrap;
        private PrototypeAnimalSelectionController _selectionController;
        private HorseTrainingWorkbench _horseTrainingWorkbench;
        private AvianProductionWorkbench _avianProductionWorkbench;
        private CattleMilkProductionWorkbench _cattleMilkProductionWorkbench;
        private SmallRuminantProductionWorkbench _smallRuminantProductionWorkbench;
        private AvianHatcheryWorkbench _avianHatcheryWorkbench;
        private PoultryPerformanceWorkbench _poultryPerformanceWorkbench;
        private AnimalRegistrationWorkbench _animalRegistrationWorkbench;
        private MammalianBreedingWorkbench _mammalianBreedingWorkbench;
        private AnimalGeneticsWorkbench _animalGeneticsWorkbench;
        private MammalianBirthWorkbench _mammalianBirthWorkbench;
        private PigletNeonatalCareWorkbench _pigletNeonatalCareWorkbench;
        private AstraCareWorkbench _astraCareWorkbench;
        private bool _clockPersistenceReady;
        private bool _farmIoInProgress;
        private readonly SemaphoreSlim _clockSaveSemaphore = new SemaphoreSlim(1, 1);
        private float _clockSaveElapsed;
        private int _economyReference;
        private bool _paused;
        private Vector2 _hudScroll;
        private string _lastAction = "Welcome to the farm.";
         private readonly List<GameObject> _barns = new List<GameObject>();

        private void Start()
        {
            _clock = new WorldClock(new SimulationTime(0), 30.0, 1.0);
            _finance = new FarmFinanceLedger("IDR", 25000m, new SimulationTime(0));
            _feedWorkbench = gameObject.AddComponent<FeedManagementWorkbench>();
            _feedWorkbench.Initialize(_finance);
            _databaseBootstrap = gameObject.AddComponent<UnityFarmDatabaseBootstrap>();
            _selectionController = gameObject.AddComponent<PrototypeAnimalSelectionController>();
            _feedWorkbench.FeedingRecorded += _selectionController.OnFeedingRecorded;
            BuildFarm();
            SpawnSpecies();
            InitializePersistentDatabaseAsync();
            if (Camera.main == null)
            {
                var cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                cameraObject.AddComponent<Camera>();
                cameraObject.transform.position = new Vector3(0, 18, -27);
                cameraObject.transform.rotation = Quaternion.Euler(28, 0, 0);
                cameraObject.AddComponent<PrototypeCameraController>();
            }
        }

        private void Update()
        {
            if (!_paused && _clock != null)
                _clock.AdvanceRealSeconds(Time.deltaTime);
            if (_finance != null) _cash = (long)_finance.Balance;
            if (_feedWorkbench != null && _clock != null)
                _feedWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_horseTrainingWorkbench != null && _clock != null)
                _horseTrainingWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_avianProductionWorkbench != null && _clock != null)
                _avianProductionWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_cattleMilkProductionWorkbench != null && _clock != null)
                _cattleMilkProductionWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_smallRuminantProductionWorkbench != null && _clock != null)
                _smallRuminantProductionWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_avianHatcheryWorkbench != null && _clock != null)
                _avianHatcheryWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_poultryPerformanceWorkbench != null && _clock != null)
                _poultryPerformanceWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_animalRegistrationWorkbench != null && _clock != null)
                _animalRegistrationWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_mammalianBreedingWorkbench != null && _clock != null)
                _mammalianBreedingWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_mammalianBirthWorkbench != null && _clock != null)
                _mammalianBirthWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_pigletNeonatalCareWorkbench != null && _clock != null)
                _pigletNeonatalCareWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_astraCareWorkbench != null && _clock != null)
                _astraCareWorkbench.SetSimulationTime(_clock.CurrentTime);
            if (_astraCareWorkbench != null && _astraCareWorkbench.IsVisible &&
                ((_feedWorkbench != null && _feedWorkbench.IsVisible) ||
                 (_horseTrainingWorkbench != null && _horseTrainingWorkbench.IsVisible) ||
                 (_smallRuminantProductionWorkbench != null && _smallRuminantProductionWorkbench.IsVisible) ||
                 (_avianProductionWorkbench != null && _avianProductionWorkbench.IsVisible) ||
                 (_avianHatcheryWorkbench != null && _avianHatcheryWorkbench.IsVisible) ||
                 (_poultryPerformanceWorkbench != null && _poultryPerformanceWorkbench.IsVisible) ||
                 (_animalRegistrationWorkbench != null && _animalRegistrationWorkbench.IsVisible) ||
                 (_mammalianBreedingWorkbench != null && _mammalianBreedingWorkbench.IsVisible) ||
                 (_animalGeneticsWorkbench != null && _animalGeneticsWorkbench.IsVisible) ||
                 (_mammalianBirthWorkbench != null && _mammalianBirthWorkbench.IsVisible) ||
                 (_pigletNeonatalCareWorkbench != null && _pigletNeonatalCareWorkbench.IsVisible)))
                _astraCareWorkbench.SetVisible(false);
            if (_pigletNeonatalCareWorkbench != null && _pigletNeonatalCareWorkbench.IsVisible &&
                ((_feedWorkbench != null && _feedWorkbench.IsVisible) ||
                 (_horseTrainingWorkbench != null && _horseTrainingWorkbench.IsVisible) ||
                 (_avianProductionWorkbench != null && _avianProductionWorkbench.IsVisible) ||
                 (_cattleMilkProductionWorkbench != null && _cattleMilkProductionWorkbench.IsVisible) ||
                 (_smallRuminantProductionWorkbench != null && _smallRuminantProductionWorkbench.IsVisible) ||
                 (_avianHatcheryWorkbench != null && _avianHatcheryWorkbench.IsVisible) ||
                 (_poultryPerformanceWorkbench != null && _poultryPerformanceWorkbench.IsVisible) ||
                 (_animalRegistrationWorkbench != null && _animalRegistrationWorkbench.IsVisible) ||
                 (_mammalianBreedingWorkbench != null && _mammalianBreedingWorkbench.IsVisible) ||
                 (_animalGeneticsWorkbench != null && _animalGeneticsWorkbench.IsVisible) ||
                 (_mammalianBirthWorkbench != null && _mammalianBirthWorkbench.IsVisible) ||
                 (_astraCareWorkbench != null && _astraCareWorkbench.IsVisible)))
                _pigletNeonatalCareWorkbench.SetVisible(false);
            if (_clockPersistenceReady && !_farmIoInProgress)
            {
                _clockSaveElapsed += Time.unscaledDeltaTime;
                if (_clockSaveElapsed >= 15f)
                {
                    _clockSaveElapsed = 0f;
                    _ = PersistWorldClockAsync();
                }
            }
        }

        private void BuildFarm()
        {
            RenderSettings.ambientLight = new Color(0.58f, 0.62f, 0.68f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Farm ground";
            ground.transform.localScale = new Vector3(12, 1, 12);
            ground.GetComponent<Renderer>().sharedMaterial = MaterialFor(new Color(0.28f, 0.42f, 0.22f));

            CreatePaddock(new Vector3(-2, 0, 6), new Vector3(13, 0, 12));
            CreatePaddock(new Vector3(13, 0, 6), new Vector3(10, 0, 12));
            CreateSilo(new Vector3(-17, 0, -8));
            CreateWaterTrough(new Vector3(0, 0, 4));
            CreateWaterTrough(new Vector3(15, 0, 4));
            CreateTree(new Vector3(-23, 0, 15));
            CreateTree(new Vector3(22, 0, 18));
            CreateTree(new Vector3(23, 0, -15));
        }

        private void SpawnSpecies()
        {
            AnimalPlaceholderFactory.Create("cattle", new Vector3(-6, 0, 6),
                initialSex: AnimalSex.Female);
            AnimalPlaceholderFactory.Create("chicken", new Vector3(11, 0, 3),
                initialSex: AnimalSex.Female, birthTimeKnown: true);
            AnimalPlaceholderFactory.Create("chicken", new Vector3(13, 0, 3),
                initialSex: AnimalSex.Male, birthTimeKnown: true);
            AnimalPlaceholderFactory.Create("goat", new Vector3(-1, 0, 9));
            AnimalPlaceholderFactory.Create("sheep", new Vector3(4, 0, 10));
            AnimalPlaceholderFactory.Create("pig", new Vector3(15, 0, 9));
            AnimalPlaceholderFactory.Create("duck", new Vector3(17, 0, 3),
                initialSex: AnimalSex.Female, birthTimeKnown: true);
            AnimalPlaceholderFactory.Create("duck", new Vector3(19, 0, 3),
                initialSex: AnimalSex.Male, birthTimeKnown: true);
            AnimalPlaceholderFactory.Create("horse", new Vector3(-4, 0, 13));
        }

        private void CreateBarn(Vector3 position, float rotationDegrees = 0f)
        {
            var barn = new GameObject("Farm barn " + (_barns.Count + 1));
            Cube(barn.transform, "Barn walls", new Vector3(0, 2, 0),
                new Vector3(10, 4, 8), new Color(0.48f, 0.25f, 0.16f));
            Cube(barn.transform, "Barn roof", new Vector3(0, 4.35f, 0),
                new Vector3(10.8f, 0.6f, 8.8f), new Color(0.22f, 0.18f, 0.16f));
            Cube(barn.transform, "Barn door", new Vector3(0, 1.25f, -4.05f),
                new Vector3(2.8f, 2.5f, 0.12f), new Color(0.2f, 0.12f, 0.08f));
            barn.transform.position = position;
            barn.transform.rotation = Quaternion.Euler(0, rotationDegrees, 0);
            _barns.Add(barn);
        }

        private static void CreatePaddock(Vector3 center, Vector3 size)
        {
            float halfX = size.x * 0.5f;
            float halfZ = size.z * 0.5f;
            float y = 0.8f;
            Color fence = new Color(0.34f, 0.22f, 0.12f);
            for (int i = 0; i <= 8; i++)
            {
                float x = Mathf.Lerp(-halfX, halfX, i / 8f);
                Cube(null, "Fence post", center + new Vector3(x, y, -halfZ),
                    new Vector3(0.22f, 1.6f, 0.22f), fence);
                Cube(null, "Fence post", center + new Vector3(x, y, halfZ),
                    new Vector3(0.22f, 1.6f, 0.22f), fence);
                float z = Mathf.Lerp(-halfZ, halfZ, i / 8f);
                Cube(null, "Fence post", center + new Vector3(-halfX, y, z),
                    new Vector3(0.22f, 1.6f, 0.22f), fence);
                Cube(null, "Fence post", center + new Vector3(halfX, y, z),
                    new Vector3(0.22f, 1.6f, 0.22f), fence);
            }
            Cube(null, "Fence rail", center + new Vector3(0, 0.55f, -halfZ),
                new Vector3(size.x, 0.14f, 0.14f), fence);
            Cube(null, "Fence rail", center + new Vector3(0, 0.55f, halfZ),
                new Vector3(size.x, 0.14f, 0.14f), fence);
            Cube(null, "Fence rail", center + new Vector3(-halfX, 0.55f, 0),
                new Vector3(0.14f, 0.14f, size.z), fence);
            Cube(null, "Fence rail", center + new Vector3(halfX, 0.55f, 0),
                new Vector3(0.14f, 0.14f, size.z), fence);
        }

        private static void CreateSilo(Vector3 position)
        {
            var silo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            silo.name = "Feed silo";
            silo.transform.position = position + new Vector3(0, 3, 0);
            silo.transform.localScale = new Vector3(3, 3, 3);
            silo.GetComponent<Renderer>().sharedMaterial = MaterialFor(new Color(0.65f, 0.67f, 0.68f));
            var roof = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            roof.name = "Silo cap";
            roof.transform.position = position + new Vector3(0, 6.2f, 0);
            roof.transform.localScale = new Vector3(3.3f, 0.2f, 3.3f);
            roof.GetComponent<Renderer>().sharedMaterial = MaterialFor(new Color(0.3f, 0.32f, 0.34f));
        }

        private static void CreateWaterTrough(Vector3 position)
        {
            Cube(null, "Water trough", position + new Vector3(0, 0.35f, 0),
                new Vector3(2.5f, 0.7f, 1.0f), new Color(0.25f, 0.42f, 0.58f));
        }

        private static void CreateTree(Vector3 position)
        {
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Tree trunk";
            trunk.transform.position = position + new Vector3(0, 1.5f, 0);
            trunk.transform.localScale = new Vector3(0.55f, 1.5f, 0.55f);
            trunk.GetComponent<Renderer>().sharedMaterial = MaterialFor(new Color(0.28f, 0.17f, 0.1f));
            var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Tree crown";
            crown.transform.position = position + new Vector3(0, 4, 0);
            crown.transform.localScale = new Vector3(4, 4, 4);
            crown.GetComponent<Renderer>().sharedMaterial = MaterialFor(new Color(0.18f, 0.35f, 0.17f));
        }

        private static GameObject Cube(Transform parent, string name, Vector3 position,
            Vector3 scale, Color color)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            if (parent != null)
            {
                cube.transform.SetParent(parent, false);
                cube.transform.localPosition = position;
            }
            else cube.transform.position = position;
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            return cube;
        }

        private static readonly Dictionary<Color, Material> EnvironmentMaterials =
            new Dictionary<Color, Material>();

        private static Material MaterialFor(Color color)
        {
            if (EnvironmentMaterials.TryGetValue(color, out var cached) && cached != null)
                return cached;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                         Shader.Find("Standard") ?? Shader.Find("Hidden/InternalErrorShader");
            if (shader == null)
                throw new InvalidOperationException("No supported shader is available for farm environment visuals.");

            var material = new Material(shader)
            {
                name = "LD_Runtime_FarmEnvironment_Material",
                color = color
            };
            EnvironmentMaterials[color] = material;
            return material;
        }

        private void OnApplicationQuit()
        {
            foreach (var material in EnvironmentMaterials.Values)
            {
                if (material == null) continue;
                if (Application.isPlaying)
                    Destroy(material);
                else
                    DestroyImmediate(material);
            }
            EnvironmentMaterials.Clear();
        }



        private async void InitializePersistentDatabaseAsync()
        {
            await _databaseBootstrap.InitializeAsync();
            if (!_databaseBootstrap.IsReady)
            {
                if (_barns.Count == 0) CreateBarn(new Vector3(-12, 0, 8));
                _lastAction = "SQLite unavailable; running the non-persistent prototype fallback.";
                return;
            }

            try
            {
                var persistedBuildings = await _databaseBootstrap.PrototypeBuildings.ReadByFarmAsync(
                    UnityFarmDatabaseBootstrap.PlayerFarmId);
                foreach (var building in persistedBuildings)
                    CreateBarn(new Vector3((float)building.PositionX, (float)building.PositionY,
                        (float)building.PositionZ), (float)building.RotationDegrees);

                WorldClockSnapshot savedClock = await _databaseBootstrap.WorldClockStore.LoadAsync();
                if (savedClock != null)
                    _clock = savedClock.Restore(30.0);
                else
                    // The first prototype farm starts with mature 180-day starter layers.
                    // This is a vertical-slice scenario setup, not a universal flock-age rule.
                    _clock = new WorldClock(new SimulationTime(180 * 24), 30.0, 1.0);

                var financeHistory = await _databaseBootstrap.FinanceStore.ReadAsync(
                    UnityFarmDatabaseBootstrap.PlayerFarmId);
                if (financeHistory.Count > 0 &&
                    _clock.CurrentTime.TotalHours < financeHistory[financeHistory.Count - 1].RecordedAt.TotalHours)
                    _clock = new WorldClock(financeHistory[financeHistory.Count - 1].RecordedAt, 30.0, 1.0);

                await _databaseBootstrap.WorldClockStore.SaveAsync(
                    WorldClockSnapshot.Capture(_clock, DateTimeOffset.UtcNow));

                var firstAnimal = FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None)
                    .FirstOrDefault(actor => !string.IsNullOrWhiteSpace(actor.PersistentAnimalId));
                _feedWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, firstAnimal?.PersistentAnimalId, "IDR", PersistWorldClockAsync,
                    _databaseBootstrap.AnimalProductionClassificationStore,
                    _databaseBootstrap.NutrientRequirementProfileCatalog);
                _horseTrainingWorkbench = gameObject.AddComponent<HorseTrainingWorkbench>();
                _horseTrainingWorkbench.TrainingSessionRecorded += _selectionController.OnHorseTrainingSessionRecorded;
                _horseTrainingWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _horseTrainingWorkbench.SetSimulationTime(_clock.CurrentTime);
                _avianProductionWorkbench = gameObject.AddComponent<AvianProductionWorkbench>();
                _avianProductionWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController,
                    async () =>
                    {
                        if (_feedWorkbench != null && _feedWorkbench.IsPersistentReady)
                            await _feedWorkbench.RefreshPersistentStateAsync();
                    });
                _avianProductionWorkbench.SetSimulationTime(_clock.CurrentTime);
                _cattleMilkProductionWorkbench = gameObject.AddComponent<CattleMilkProductionWorkbench>();
                _cattleMilkProductionWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _cattleMilkProductionWorkbench.SetSimulationTime(_clock.CurrentTime);
                _smallRuminantProductionWorkbench = gameObject.AddComponent<SmallRuminantProductionWorkbench>();
                _smallRuminantProductionWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _smallRuminantProductionWorkbench.SetSimulationTime(_clock.CurrentTime);
                _avianHatcheryWorkbench = gameObject.AddComponent<AvianHatcheryWorkbench>();
                _avianHatcheryWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController, 41027);
                _avianHatcheryWorkbench.SetSimulationTime(_clock.CurrentTime);
                _poultryPerformanceWorkbench = gameObject.AddComponent<PoultryPerformanceWorkbench>();
                _poultryPerformanceWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _poultryPerformanceWorkbench.SetSimulationTime(_clock.CurrentTime);
                _animalRegistrationWorkbench = gameObject.AddComponent<AnimalRegistrationWorkbench>();
                _animalRegistrationWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _animalRegistrationWorkbench.SetSimulationTime(_clock.CurrentTime);
                _mammalianBreedingWorkbench = gameObject.AddComponent<MammalianBreedingWorkbench>();
                _mammalianBreedingWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _mammalianBreedingWorkbench.SetSimulationTime(_clock.CurrentTime);
                _animalGeneticsWorkbench = gameObject.AddComponent<AnimalGeneticsWorkbench>();
                _animalGeneticsWorkbench.InitializePersistent(_databaseBootstrap.Database, _selectionController);
                _mammalianBirthWorkbench = gameObject.AddComponent<MammalianBirthWorkbench>();
                _mammalianBirthWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController);
                _mammalianBirthWorkbench.SetSimulationTime(_clock.CurrentTime);
                _pigletNeonatalCareWorkbench = gameObject.AddComponent<PigletNeonatalCareWorkbench>();
                _pigletNeonatalCareWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId);
                _pigletNeonatalCareWorkbench.SetSimulationTime(_clock.CurrentTime);
                _astraCareWorkbench = gameObject.AddComponent<AstraCareWorkbench>();
                _astraCareWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, _selectionController,
                    _databaseBootstrap.AstraCareAssessmentStore);
                _astraCareWorkbench.SetSimulationTime(_clock.CurrentTime);
                _clockPersistenceReady = true;
                _lastAction = savedClock == null
                    ? "SQLite farm initialized; world clock persistence enabled."
                    : "SQLite farm and world clock restored.";
            }
            catch (Exception exception)
            {
                _lastAction = "World clock restore failed: " + exception.Message;
            }
        }

        private async System.Threading.Tasks.Task PersistWorldClockAsync(bool allowDuringFarmIo = false)
        {
            // Lifecycle callbacks (pause/quit) can fire while a farm snapshot is being
            // captured or restored. Only the explicit save/restore drain may write then.
            if ((_farmIoInProgress && !allowDuringFarmIo) || !_clockPersistenceReady ||
                _databaseBootstrap == null || !_databaseBootstrap.IsReady || _clock == null)
                return;

            await _clockSaveSemaphore.WaitAsync();
            try
            {
                await _databaseBootstrap.WorldClockStore.SaveAsync(
                    WorldClockSnapshot.Capture(_clock, DateTimeOffset.UtcNow));
            }
            catch (Exception exception)
            {
                _lastAction = "World clock save failed: " + exception.Message;
            }
            finally
            {
                _clockSaveSemaphore.Release();
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) _ = PersistWorldClockAsync();
        }

        private void OnApplicationQuit()
        {
            _ = PersistWorldClockAsync();
        }


        private async void BuildExtraBarn()
        {
            Vector3 position = new Vector3(-12 + _barns.Count * 3, 0, -4);
            try
            {
                if (_databaseBootstrap != null && _databaseBootstrap.IsReady)
                {
                    using var mutationLease = await _databaseBootstrap.Database.Operations.EnterMutationAsync();
                    SimulationTime transactionTime = _clock.CurrentTime;
                    await PersistWorldClockAsync();
                    var building = await _databaseBootstrap.PrototypeBuildings.PlacePurchasedBarnAsync(
                        UnityFarmDatabaseBootstrap.PlayerFarmId, position.x, position.y, position.z,
                        0, transactionTime, 5000m, "IDR",
                        "prototype-barn-" + Guid.NewGuid().ToString("N"));
                    CreateBarn(new Vector3((float)building.PositionX, (float)building.PositionY,
                        (float)building.PositionZ), (float)building.RotationDegrees);
                    if (_feedWorkbench != null && _feedWorkbench.IsPersistentReady)
                        await _feedWorkbench.RefreshPersistentStateAsync();
                    _lastAction = "Prototype barn placement and Rp 5,000 debit committed together in SQLite.";
                }
                else
                {
                    _finance.Spend(_clock.CurrentTime, FinanceTransactionType.Construction,
                        5000m, "Prototype barn construction", "prototype-barn-" + (++_economyReference));
                    CreateBarn(position);
                    _lastAction = "Prototype barn placed and construction cost booked in temporary memory.";
                }
            }
            catch (Exception exception)
            {
                _lastAction = "Barn purchase failed: " + exception.Message;
            }
        }

        private async void SaveCurrentFarm()
        {
            if (_farmIoInProgress)
            {
                _lastAction = "Farm save/load is already in progress.";
                return;
            }
            if (_databaseBootstrap == null || !_databaseBootstrap.IsReady ||
                _databaseBootstrap.SaveSlots == null)
            {
                _lastAction = "Save unavailable: persistent SQLite is not ready.";
                return;
            }

            _farmIoInProgress = true;
            bool wasPaused = _paused;
            _paused = true;
            try
            {
                await PersistWorldClockAsync(allowDuringFarmIo: true);
                using var exclusiveLease = await _databaseBootstrap.Database.Operations.EnterExclusiveAsync();
                var actors = FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None);
                var snapshot = new UnityPrototypeSaveService.FarmSnapshot
                {
                    simulationHours = (float)_clock.CurrentTime.TotalHours,
                    cash = (long)_feedWorkbench.Balance,
                    animals = new UnityPrototypeSaveService.AnimalSnapshot[actors.Length],
                    barns = new UnityPrototypeSaveService.BuildingSnapshot[_barns.Count]
                };

                for (int i = 0; i < actors.Length; i++)
                {
                    snapshot.animals[i] = new UnityPrototypeSaveService.AnimalSnapshot
                    {
                        species = actors[i].Species,
                        prototypeId = actors[i].PrototypeId,
                        persistentAnimalId = actors[i].PersistentAnimalId,
                        birthTimeKnown = actors[i].BirthTimeKnown,
                        initialSexCode = actors[i].InitialSex.HasValue ? actors[i].InitialSex.Value.ToString() : null,
                        position = actors[i].transform.position,
                        rotation = actors[i].transform.rotation,
                        needsAttention = actors[i].NeedsAttention
                    };
                }

                for (int i = 0; i < _barns.Count; i++)
                {
                    snapshot.barns[i] = new UnityPrototypeSaveService.BuildingSnapshot
                    {
                        position = _barns[i].transform.position,
                        rotation = _barns[i].transform.rotation
                    };
                }

                // Capture the authoritative SQLite generation first, then stamp the
                // scene sidecar with its exact creation time. A crash between these writes
                // leaves a detectable mismatch instead of silently mixing two farm states.
                SaveSlotInfo slot = await _databaseBootstrap.SaveSlots.SaveUnderExclusiveLeaseAsync(
                    "main", "Main Farm", exclusiveLease);
                snapshot.saveSlotCreatedAtUtc = slot.CreatedAtUtc.ToString("O");
                UnityPrototypeSaveService.Save(snapshot);
                _clockSaveElapsed = 0f;
                _lastAction = "Main Farm saved — SQLite slot verified (" +
                    slot.SchemaMigrationCount + " migrations) and scene snapshot paired.";
            }
            catch (Exception exception)
            {
                _lastAction = "Farm save failed: " + exception.Message;
            }
            finally
            {
                _paused = wasPaused;
                _farmIoInProgress = false;
            }
        }

        private async void LoadSavedFarm()
        {
            if (_farmIoInProgress)
            {
                _lastAction = "Farm save/load is already in progress.";
                return;
            }
            if (_databaseBootstrap == null || !_databaseBootstrap.IsReady ||
                _databaseBootstrap.SaveSlots == null)
            {
                _lastAction = "Load unavailable: persistent SQLite is not ready.";
                return;
            }

            _farmIoInProgress = true;
            bool wasPaused = _paused;
            _paused = true;
            try
            {
                // Drain any clock write that began before the operation guard was set.
                // Lifecycle callbacks and periodic writes are blocked until restore completes.
                await PersistWorldClockAsync(allowDuringFarmIo: true);
                // Hide workbenches immediately before acquiring exclusivity. Any operation
                // already in flight is drained by the coordinator before the scene is touched.
                if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.SetVisible(false);
                if (_astraCareWorkbench != null) _astraCareWorkbench.SetVisible(false);
                using var exclusiveLease = await _databaseBootstrap.Database.Operations.EnterExclusiveAsync();

                // Validate the exact SQLite/sidecar generation while no farm mutation
                // or save-slot replacement can race this check.
                var slots = await _databaseBootstrap.SaveSlots.ListSlotsAsync();
                SaveSlotInfo mainSlot = slots.FirstOrDefault(slot => slot.SlotId == "main");
                if (mainSlot == null)
                    throw new FileNotFoundException("The Main Farm SQLite save slot does not exist.");
                var snapshot = UnityPrototypeSaveService.Load();
                DateTimeOffset sidecarGeneration = DateTimeOffset.Parse(
                    snapshot.saveSlotCreatedAtUtc, System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None);
                if (sidecarGeneration != mainSlot.CreatedAtUtc)
                    throw new InvalidDataException(
                        "Main Farm save files do not match. Save again before loading to create a consistent pair.");

                await _databaseBootstrap.SaveSlots.RestoreUnderExclusiveLeaseAsync("main", exclusiveLease);

                if (_selectionController != null) _selectionController.ClearSelection();
                foreach (var actor in FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None))
                {
                    actor.gameObject.SetActive(false);
                    Destroy(actor.gameObject);
                }
                foreach (var barn in _barns)
                    if (barn != null) Destroy(barn);
                _barns.Clear();

                foreach (var animal in snapshot.animals)
                {
                    GameObject restored = AnimalPlaceholderFactory.Create(
                        animal.species, animal.position, animal.prototypeId, animal.needsAttention,
                        animal.persistentAnimalId, animal.birthTimeKnown,
                        UnityPrototypeSaveService.ParseInitialSex(animal.initialSexCode));
                    restored.transform.rotation = animal.rotation;
                }

                var persistedBuildings = await _databaseBootstrap.PrototypeBuildings.ReadByFarmAsync(
                    UnityFarmDatabaseBootstrap.PlayerFarmId);
                foreach (var building in persistedBuildings)
                    CreateBarn(new Vector3((float)building.PositionX, (float)building.PositionY,
                        (float)building.PositionZ), (float)building.RotationDegrees);

                WorldClockSnapshot savedClock = await _databaseBootstrap.WorldClockStore.LoadAsync();
                _clock = savedClock == null
                    ? new WorldClock(new SimulationTime((long)snapshot.simulationHours), 30.0, 1.0)
                    : savedClock.Restore(30.0);

                await _databaseBootstrap.RegisterSceneAnimalsUnderExclusiveLeaseAsync(exclusiveLease);
                if (_horseTrainingWorkbench != null)
                    await _horseTrainingWorkbench.RefreshAsync();
                if (_poultryPerformanceWorkbench != null)
                    await _poultryPerformanceWorkbench.RefreshAsync();
                if (_feedWorkbench != null) Destroy(_feedWorkbench);
                _feedWorkbench = gameObject.AddComponent<FeedManagementWorkbench>();
                _finance = new FarmFinanceLedger("IDR", snapshot.cash, _clock.CurrentTime);
                _feedWorkbench.Initialize(_finance);
                var firstAnimal = FindObjectsByType<PrototypeAnimalActor>(FindObjectsSortMode.None)
                    .FirstOrDefault(actor => !string.IsNullOrWhiteSpace(actor.PersistentAnimalId));
                _feedWorkbench.InitializePersistent(_databaseBootstrap.Database,
                    UnityFarmDatabaseBootstrap.PlayerFarmId, firstAnimal?.PersistentAnimalId,
                    "IDR", PersistWorldClockAsync);
                await _feedWorkbench.RefreshPersistentStateAsync();
                _cash = (long)_feedWorkbench.Balance;
                _clockPersistenceReady = true;
                _clockSaveElapsed = 0f;
                _lastAction = "Main Farm restored from named SQLite save slot; scene, clock, cash and feed state reloaded.";
            }
            catch (Exception exception)
            {
                _lastAction = "Farm load failed: " + exception.Message;
            }
            finally
            {
                _paused = wasPaused;
                _farmIoInProgress = false;
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, 480, 610), GUI.skin.box);
            _hudScroll = GUILayout.BeginScrollView(_hudScroll);
            GUILayout.Label("LIVESTOCK DYNASTY  |  UNITY 6 PROTOTYPE");
            GUILayout.Label("Day " + (_clock.CurrentTime.TotalDays + 1) +
                "  |  " + _clock.CurrentTime.HourOfDay.ToString("00") + ":00");
            GUILayout.Label(_feedWorkbench != null && _feedWorkbench.IsPersistentReady
                ? "Farm cash: Rp " + _feedWorkbench.Balance.ToString("N0")
                : "Prototype cash: Rp " + _cash.ToString("N0"));
            GUILayout.Label("SQLite: " + (_databaseBootstrap == null ? "not started" : _databaseBootstrap.Status));
            if (_databaseBootstrap != null && _databaseBootstrap.IsReady && _feedWorkbench != null && _feedWorkbench.IsPersistentReady)
                GUILayout.Label("SQLite cash is authoritative; feed, measured production, sales and barns persist.");
            GUILayout.Label("Animals: 7 species / 7 visual placeholders");
            GUILayout.Label("Buildings: " + _barns.Count + " prototype barn blockouts");
            GUILayout.Space(8);
            if (GUILayout.Button(_paused ? "Resume simulation" : "Pause simulation"))
                _paused = !_paused;
            if (GUILayout.Button("Advance 24 in-game hours"))
                _clock.AdvanceHours(24);
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null &&
                _databaseBootstrap.IsReady && _feedWorkbench != null && _feedWorkbench.IsPersistentReady;
            if (GUILayout.Button(_farmIoInProgress ? "Saving / loading farm..." : "Save farm"))
                SaveCurrentFarm();
            if (GUILayout.Button("Load saved farm"))
                LoadSavedFarm();
            GUI.enabled = !_farmIoInProgress && true;
            if (GUILayout.Button(_feedWorkbench.IsVisible ? "Hide feed workbench" : "Open feed workbench"))
            {
                _feedWorkbench.Toggle();
                if (_feedWorkbench.IsVisible && _horseTrainingWorkbench != null)
                    _horseTrainingWorkbench.SetVisible(false);
                if (_feedWorkbench.IsVisible && _avianProductionWorkbench != null)
                    _avianProductionWorkbench.SetVisible(false);
                if (_feedWorkbench.IsVisible && _avianHatcheryWorkbench != null)
                    _avianHatcheryWorkbench.SetVisible(false);
                if (_feedWorkbench.IsVisible && _poultryPerformanceWorkbench != null)
                    _poultryPerformanceWorkbench.SetVisible(false);
                if (_feedWorkbench.IsVisible && _animalRegistrationWorkbench != null)
                    _animalRegistrationWorkbench.SetVisible(false);
                if (_feedWorkbench.IsVisible && _mammalianBreedingWorkbench != null)
                    _mammalianBreedingWorkbench.SetVisible(false);
                _lastAction = "Feed workbench uses the same prototype farm cash ledger.";
            }
            GUI.enabled = !_farmIoInProgress && _astraCareWorkbench != null && _databaseBootstrap != null && _databaseBootstrap.IsReady;
            if (GUILayout.Button(_astraCareWorkbench != null && _astraCareWorkbench.IsVisible
                ? "Hide Astra care queue" : "Open Astra care queue"))
            {
                if (_astraCareWorkbench != null) _astraCareWorkbench.Toggle();
                if (_astraCareWorkbench != null && _astraCareWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                    if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.SetVisible(false);
                    if (_pigletNeonatalCareWorkbench != null) _pigletNeonatalCareWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _horseTrainingWorkbench != null && _databaseBootstrap != null && _databaseBootstrap.IsReady;
            if (GUILayout.Button(_horseTrainingWorkbench != null && _horseTrainingWorkbench.IsVisible
                ? "Horse training workbench is open" : "Open horse training workbench"))
            {
                if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                if (_horseTrainingWorkbench != null && !_horseTrainingWorkbench.IsVisible)
                    _horseTrainingWorkbench.Toggle();
                if (_horseTrainingWorkbench != null && _horseTrainingWorkbench.IsVisible)
                {
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                    if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _avianProductionWorkbench != null;
            if (GUILayout.Button(_avianProductionWorkbench != null && _avianProductionWorkbench.IsVisible
                ? "Hide poultry production workbench" : "Open poultry production workbench"))
            {
                if (_avianProductionWorkbench != null) _avianProductionWorkbench.Toggle();
                if (_avianProductionWorkbench != null && _avianProductionWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _cattleMilkProductionWorkbench != null;
            if (GUILayout.Button(_cattleMilkProductionWorkbench != null && _cattleMilkProductionWorkbench.IsVisible
                ? "Hide dairy milk production" : "Open dairy milk production"))
            {
                if (_cattleMilkProductionWorkbench != null) _cattleMilkProductionWorkbench.Toggle();
                if (_cattleMilkProductionWorkbench != null && _cattleMilkProductionWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                    if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.SetVisible(false);
                    if (_astraCareWorkbench != null) _astraCareWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _smallRuminantProductionWorkbench != null;
            if (GUILayout.Button(_smallRuminantProductionWorkbench != null && _smallRuminantProductionWorkbench.IsVisible
                ? "Hide goat milk & sheep wool" : "Open goat milk & sheep wool"))
            {
                if (_smallRuminantProductionWorkbench != null) _smallRuminantProductionWorkbench.Toggle();
                if (_smallRuminantProductionWorkbench != null && _smallRuminantProductionWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_cattleMilkProductionWorkbench != null) _cattleMilkProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                    if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.SetVisible(false);
                    if (_astraCareWorkbench != null) _astraCareWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _avianHatcheryWorkbench != null;
            if (GUILayout.Button(_avianHatcheryWorkbench != null && _avianHatcheryWorkbench.IsVisible
                ? "Hide avian hatchery workbench" : "Open mating & hatchery workbench"))
            {
                if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.Toggle();
                if (_avianHatcheryWorkbench != null && _avianHatcheryWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _poultryPerformanceWorkbench != null;
            if (GUILayout.Button(_poultryPerformanceWorkbench != null && _poultryPerformanceWorkbench.IsVisible
                ? "Hide animal condition workbench" : "Open animal condition workbench"))
            {
                if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.Toggle();
                if (_poultryPerformanceWorkbench != null && _poultryPerformanceWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _animalRegistrationWorkbench != null;
            if (GUILayout.Button(_animalRegistrationWorkbench != null && _animalRegistrationWorkbench.IsVisible
                ? "Hide animal registration" : "Open animal registration"))
            {
                if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.Toggle();
                if (_animalRegistrationWorkbench != null && _animalRegistrationWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _mammalianBreedingWorkbench != null;
            if (GUILayout.Button(_mammalianBreedingWorkbench != null && _mammalianBreedingWorkbench.IsVisible
                ? "Hide mammalian breeding" : "Open mammalian breeding"))
            {
                if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.Toggle();
                if (_mammalianBreedingWorkbench != null && _mammalianBreedingWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _animalGeneticsWorkbench != null;
            if (GUILayout.Button(_animalGeneticsWorkbench != null && _animalGeneticsWorkbench.IsVisible
                ? "Hide animal genetics" : "Open animal genetics"))
            {
                if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.Toggle();
                if (_animalGeneticsWorkbench != null && _animalGeneticsWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _mammalianBirthWorkbench != null;
            if (GUILayout.Button(_mammalianBirthWorkbench != null && _mammalianBirthWorkbench.IsVisible
                ? "Hide mammalian birth delivery" : "Open mammalian birth delivery"))
            {
                if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.Toggle();
                if (_mammalianBirthWorkbench != null && _mammalianBirthWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && _databaseBootstrap != null && _databaseBootstrap.IsReady &&
                _pigletNeonatalCareWorkbench != null;
            if (GUILayout.Button(_pigletNeonatalCareWorkbench != null && _pigletNeonatalCareWorkbench.IsVisible
                ? "Hide piglet neonatal care" : "Open piglet neonatal care"))
            {
                if (_pigletNeonatalCareWorkbench != null) _pigletNeonatalCareWorkbench.Toggle();
                if (_pigletNeonatalCareWorkbench != null && _pigletNeonatalCareWorkbench.IsVisible)
                {
                    if (_feedWorkbench != null) _feedWorkbench.SetVisible(false);
                    if (_horseTrainingWorkbench != null) _horseTrainingWorkbench.SetVisible(false);
                    if (_avianProductionWorkbench != null) _avianProductionWorkbench.SetVisible(false);
                    if (_cattleMilkProductionWorkbench != null) _cattleMilkProductionWorkbench.SetVisible(false);
                    if (_smallRuminantProductionWorkbench != null) _smallRuminantProductionWorkbench.SetVisible(false);
                    if (_avianHatcheryWorkbench != null) _avianHatcheryWorkbench.SetVisible(false);
                    if (_poultryPerformanceWorkbench != null) _poultryPerformanceWorkbench.SetVisible(false);
                    if (_animalRegistrationWorkbench != null) _animalRegistrationWorkbench.SetVisible(false);
                    if (_mammalianBreedingWorkbench != null) _mammalianBreedingWorkbench.SetVisible(false);
                    if (_animalGeneticsWorkbench != null) _animalGeneticsWorkbench.SetVisible(false);
                    if (_mammalianBirthWorkbench != null) _mammalianBirthWorkbench.SetVisible(false);
                    if (_astraCareWorkbench != null) _astraCareWorkbench.SetVisible(false);
                }
            }
            GUI.enabled = !_farmIoInProgress && true;
            GUI.enabled = !_farmIoInProgress && _feedWorkbench != null && _feedWorkbench.IsPersistentReady;
            if (GUILayout.Button("Build extra barn  (-Rp 5,000)"))
                BuildExtraBarn();
            GUI.enabled = !_farmIoInProgress && true;
            GUILayout.Space(6);
            GUILayout.Label(_lastAction, GUI.skin.textArea);
            GUILayout.Label("WASD + right mouse: move / look");
            GUILayout.Label("Named SQLite slot: Main Farm. Scene transforms use a prototype sidecar.");
            GUILayout.Label("Measured milk records, lot inventory, sales and barn placements are stored in SQLite.");
            GUILayout.Label("Visual blockout only — animal meshes and gameplay are not final.");
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
    }
}