using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Player-facing inspection interaction for the seven temporary animal blockouts.
    /// Selection feedback and care flags are session-only prototype state.
    /// </summary>
    public sealed class PrototypeAnimalSelectionController : MonoBehaviour
    {
        private PrototypeAnimalActor _selected;
        private string _message = "Click an animal to inspect it.";
        private FeedManagementWorkbench _feedWorkbench;
        private HorseTrainingWorkbench _trainingWorkbench;
        private AvianProductionWorkbench _poultryWorkbench;
        private SmallRuminantProductionWorkbench _smallRuminantWorkbench;
        private AvianHatcheryWorkbench _hatcheryWorkbench;
        private PoultryPerformanceWorkbench _performanceWorkbench;
        private AnimalRegistrationWorkbench _registrationWorkbench;
        private MammalianBreedingWorkbench _mammalianBreedingWorkbench;
        private AnimalGeneticsWorkbench _geneticsWorkbench;
        private MammalianBirthWorkbench _mammalianBirthWorkbench;
        private PigletNeonatalCareWorkbench _pigletCareWorkbench;
        private AstraCareWorkbench _astraCareWorkbench;

        public PrototypeAnimalActor SelectedAnimal => _selected;

        private void OnDisable()
        {
            ClearSelection();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ClearSelection();
                _message = "Selection cleared.";
                return;
            }

            if (!Input.GetMouseButtonDown(0) || Camera.main == null || IsPointerOverPrototypeGui())
                return;

            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit, 1000f))
            {
                var actor = hit.collider.GetComponentInParent<PrototypeAnimalActor>();
                if (actor != null)
                {
                    Select(actor);
                    return;
                }
            }

            ClearSelection();
            _message = "No animal selected. Click an animal to inspect it.";
        }

        private bool IsPointerOverPrototypeGui()
        {
            float guiY = Screen.height - Input.mousePosition.y;
            if (Input.mousePosition.x <= 496 && guiY <= 626) return true;
            if (Input.mousePosition.x <= 386 && guiY >= Screen.height - 240) return true;
            if (Input.mousePosition.x >= Screen.width - 430)
            {
                var feed = GetOrFindWorkbench(ref _feedWorkbench);
                var training = GetOrFindWorkbench(ref _trainingWorkbench);
                var poultry = GetOrFindWorkbench(ref _poultryWorkbench);
                var smallRuminants = GetOrFindWorkbench(ref _smallRuminantWorkbench);
                var hatchery = GetOrFindWorkbench(ref _hatcheryWorkbench);
                var performance = GetOrFindWorkbench(ref _performanceWorkbench);
                var registration = GetOrFindWorkbench(ref _registrationWorkbench);
                var mammalianBreeding = GetOrFindWorkbench(ref _mammalianBreedingWorkbench);
                var genetics = GetOrFindWorkbench(ref _geneticsWorkbench);
                var mammalianBirth = GetOrFindWorkbench(ref _mammalianBirthWorkbench);
                var pigletCare = GetOrFindWorkbench(ref _pigletCareWorkbench);
                var astraCare = GetOrFindWorkbench(ref _astraCareWorkbench);
                return (feed != null && feed.IsVisible) || (training != null && training.IsVisible) ||
                    (poultry != null && poultry.IsVisible) ||
                    (smallRuminants != null && smallRuminants.IsVisible) ||
                    (hatchery != null && hatchery.IsVisible) ||
                    (performance != null && performance.IsVisible) ||
                    (registration != null && registration.IsVisible) ||
                    (mammalianBreeding != null && mammalianBreeding.IsVisible) ||
                    (genetics != null && genetics.IsVisible) ||
                    (mammalianBirth != null && mammalianBirth.IsVisible) ||
                    (pigletCare != null && pigletCare.IsVisible) ||
                    (astraCare != null && astraCare.IsVisible);
            }
            return false;
        }

        private static T GetOrFindWorkbench<T>(ref T cached) where T : Component
        {
            if (cached == null)
                cached = FindFirstObjectByType<T>();
            return cached;
        }

        public void OnHorseTrainingSessionRecorded(string horseId)
        {
            if (string.IsNullOrWhiteSpace(horseId)) return;
            if (PrototypeAnimalActor.TryFindByPersistentId(horseId, out var actor) && _selected == actor)
                _message = "Training session recorded for this horse. Session data is saved; no gait animation is inferred from the training log.";
        }

        public void OnFeedingRecorded(string animalId)
        {
            if (string.IsNullOrWhiteSpace(animalId)) return;
            if (PrototypeAnimalActor.TryFindByPersistentId(animalId, out var actor))
            {
                actor.PlayPresentationCue(AnimalPresentationActivity.Graze, 3f);
                if (_selected == actor)
                    _message = "Feeding recorded. Showing a short feeding animation cue; simulation record is saved separately.";
            }
        }

        public void SelectAnimal(PrototypeAnimalActor actor)
        {
            if (actor == null) throw new System.ArgumentNullException(nameof(actor));
            Select(actor);
        }

        private void Select(PrototypeAnimalActor actor)
        {
            if (_selected != null && _selected != actor)
                _selected.SetSelected(false);

            _selected = actor;
            _selected.SetSelected(true);
            GetOrFindWorkbench(ref _feedWorkbench)?.SetAnimalId(actor.PersistentAnimalId);
            _message = "Selected " + actor.Species + ".";
        }

        private void PreviewActivity(AnimalPresentationActivity activity)
        {
            if (_selected == null) return;
            _selected.SetPresentationActivity(activity);
            _message = "Animation preview: " + activity + ". This does not change simulation behaviour.";
        }

        public void ClearSelection()
        {
            if (_selected != null)
                _selected.SetSelected(false);
            _selected = null;
            GetOrFindWorkbench(ref _feedWorkbench)?.SetAnimalId(null);
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, Screen.height - 240, 370, 220), GUI.skin.box);
            GUILayout.Label("ANIMAL INSPECTION");
            if (_selected == null)
            {
                GUILayout.Label(_message);
                GUILayout.Label("Aim at an animal and click to select it.");
            }
            else
            {
                GUILayout.Label("Species: " + _selected.Species.ToUpperInvariant());
                GUILayout.Label("Scene ID: " + _selected.PrototypeId);
                GUILayout.Label("Permanent Animal ID: " +
                    (string.IsNullOrWhiteSpace(_selected.PersistentAnimalId) ? "Registering..." : _selected.PersistentAnimalId));
                GUILayout.Label("Birth time: " + (_selected.BirthTimeKnown ? "Recorded" : "Unknown — age not calculated"));
                GUILayout.Label("Care flag: " + (_selected.NeedsAttention ? "Needs attention" : "No flag"));
                GUILayout.Label("Breed and health: not assessed in this blockout.");

                if (_selected.HasPresentationAnimator)
                {
                    GUILayout.Label("ANIMATION PREVIEW — presentation only");
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Idle")) PreviewActivity(AnimalPresentationActivity.Idle);
                    if (GUILayout.Button("Graze")) PreviewActivity(AnimalPresentationActivity.Graze);
                    GUILayout.EndHorizontal();
                    GUILayout.BeginHorizontal();
                    if (GUILayout.Button("Walk")) PreviewActivity(AnimalPresentationActivity.Walk);
                    if (GUILayout.Button("Trot")) PreviewActivity(AnimalPresentationActivity.Trot);
                    GUILayout.EndHorizontal();
                }

                if (_selected.NeedsAttention)
                {
                    if (GUILayout.Button("Clear care flag"))
                    {
                        _selected.ClearCareFlag();
                        _message = "Care flag cleared for this session.";
                    }
                }
                else if (GUILayout.Button("Flag for care check"))
                {
                    _selected.MarkForCare();
                    _message = "Animal flagged for a care check.";
                }

                if (GUILayout.Button("Close inspection"))
                {
                    ClearSelection();
                    _message = "Inspection closed.";
                }
            }
            GUILayout.Label(_message, GUI.skin.textArea);
            GUILayout.EndArea();
        }
    }
}