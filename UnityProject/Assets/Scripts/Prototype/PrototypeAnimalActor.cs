using System;
using System.Collections;
using System.Collections.Generic;
using LivestockDynasty.Core;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    public enum AnimalPresentationActivity
    {
        Idle = 0,
        Graze = 1,
        Walk = 2,
        Trot = 3
    }

    /// <summary>
    /// Presentation actor for a temporary visual blockout, linked to a permanent
    /// database AnimalId once the Unity farm database has initialized. Biology is stored separately.
    /// </summary>
    public sealed class PrototypeAnimalActor : MonoBehaviour
    {
        private static readonly Dictionary<string, PrototypeAnimalActor> ActorsByPersistentId =
            new Dictionary<string, PrototypeAnimalActor>(StringComparer.OrdinalIgnoreCase);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetActorRegistry()
        {
            ActorsByPersistentId.Clear();
        }

        public static bool TryFindByPersistentId(string animalId, out PrototypeAnimalActor actor)
        {
            actor = null;
            if (string.IsNullOrWhiteSpace(animalId) ||
                !ActorsByPersistentId.TryGetValue(animalId, out var registered) || registered == null)
            {
                if (!string.IsNullOrWhiteSpace(animalId))
                    ActorsByPersistentId.Remove(animalId);
                return false;
            }

            actor = registered;
            return true;
        }

        private void OnEnable()
        {
            RegisterPersistentIdentity();
        }

        private void OnDisable()
        {
            UnregisterPersistentIdentity();
        }

        private void RegisterPersistentIdentity()
        {
            if (!string.IsNullOrWhiteSpace(PersistentAnimalId))
                ActorsByPersistentId[PersistentAnimalId] = this;
        }

        private void UnregisterPersistentIdentity()
        {
            if (string.IsNullOrWhiteSpace(PersistentAnimalId))
                return;
            if (ActorsByPersistentId.TryGetValue(PersistentAnimalId, out var registered) && registered == this)
                ActorsByPersistentId.Remove(PersistentAnimalId);
        }
        private static Material _sharedSelectionMarkerMaterial;
        private GameObject _selectionMarker;
        private Animator _presentationAnimator;
        private Coroutine _presentationCueRoutine;
        private static readonly int ActivityParameter = Animator.StringToHash("Activity");

        public string Species { get; private set; }
        public string PrototypeId { get; private set; }
        public string PersistentAnimalId { get; private set; }
        public bool BirthTimeKnown { get; private set; }
        public bool NeedsAttention { get; private set; }
        public bool HasPresentationAnimator => _presentationAnimator != null &&
            _presentationAnimator.runtimeAnimatorController != null;
        public AnimalSex? InitialSex { get; private set; }

        public void Initialize(string species, string prototypeId, bool needsAttention = false,
            AnimalSex? initialSex = null, bool birthTimeKnown = false)
        {
            Species = species;
            PrototypeId = prototypeId;
            InitialSex = initialSex;
            BirthTimeKnown = birthTimeKnown;
            _presentationAnimator = GetComponentInChildren<Animator>(true);

            _selectionMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _selectionMarker.name = "Selection marker";
            _selectionMarker.transform.SetParent(transform, false);
            _selectionMarker.transform.localPosition = new Vector3(0, 0.035f, 0);
            _selectionMarker.transform.localScale = new Vector3(1.45f, 0.025f, 1.8f);
            var collider = _selectionMarker.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = _selectionMarker.GetComponent<Renderer>();
            renderer.sharedMaterial = GetSharedSelectionMarkerMaterial();
            _selectionMarker.SetActive(false);
            NeedsAttention = needsAttention;
        }

        private static Material GetSharedSelectionMarkerMaterial()
        {
            if (_sharedSelectionMarkerMaterial != null)
                return _sharedSelectionMarkerMaterial;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                         Shader.Find("Standard") ?? Shader.Find("Hidden/InternalErrorShader");
            if (shader == null)
                throw new InvalidOperationException("No supported shader is available for animal selection markers.");

            _sharedSelectionMarkerMaterial = new Material(shader)
            {
                name = "LD_Runtime_SharedSelectionMarker_Material",
                color = new Color(1f, 0.78f, 0.12f)
            };
            return _sharedSelectionMarkerMaterial;
        }

        private void OnApplicationQuit()
        {
            if (_sharedSelectionMarkerMaterial == null)
                return;

            Destroy(_sharedSelectionMarkerMaterial);
            _sharedSelectionMarkerMaterial = null;
        }

        public void SetPersistentAnimalId(string animalId, bool birthTimeKnown = false)
        {
            if (!AnimalId.TryParse(animalId, out _))
                throw new System.ArgumentException("A valid permanent AnimalId is required.", nameof(animalId));
            UnregisterPersistentIdentity();
            PersistentAnimalId = animalId;
            BirthTimeKnown = birthTimeKnown;
            RegisterPersistentIdentity();
        }

        public void SetSelected(bool selected)
        {
            if (_selectionMarker != null)
                _selectionMarker.SetActive(selected);
        }

        /// <summary>Sets an authored presentation state. Simulation state remains owned by the domain.</summary>
        public void SetPresentationActivity(AnimalPresentationActivity activity)
        {
            if (_presentationCueRoutine != null)
            {
                StopCoroutine(_presentationCueRoutine);
                _presentationCueRoutine = null;
            }
            ApplyPresentationActivity(activity);
        }

        /// <summary>
        /// Plays a short visual cue for a recorded event. The cue is presentation-only:
        /// its duration never changes simulated feeding, welfare, or animal behaviour.
        /// </summary>
        public void PlayPresentationCue(AnimalPresentationActivity activity, float durationSeconds)
        {
            if (_presentationAnimator == null || _presentationAnimator.runtimeAnimatorController == null)
                return;

            if (_presentationCueRoutine != null)
                StopCoroutine(_presentationCueRoutine);

            if (durationSeconds <= 0f)
            {
                ApplyPresentationActivity(AnimalPresentationActivity.Idle);
                _presentationCueRoutine = null;
                return;
            }

            ApplyPresentationActivity(activity);
            _presentationCueRoutine = StartCoroutine(ResetPresentationCueAfter(durationSeconds));
        }

        private IEnumerator ResetPresentationCueAfter(float durationSeconds)
        {
            yield return new WaitForSeconds(durationSeconds);
            ApplyPresentationActivity(AnimalPresentationActivity.Idle);
            _presentationCueRoutine = null;
        }

        private void ApplyPresentationActivity(AnimalPresentationActivity activity)
        {
            if (_presentationAnimator != null && _presentationAnimator.runtimeAnimatorController != null)
                _presentationAnimator.SetInteger(ActivityParameter, (int)activity);
        }

        public void MarkForCare()
        {
            NeedsAttention = true;
        }

        public void ClearCareFlag()
        {
            NeedsAttention = false;
        }
    }
}