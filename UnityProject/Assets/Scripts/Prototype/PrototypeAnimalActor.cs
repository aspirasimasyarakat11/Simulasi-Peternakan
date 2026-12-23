using LivestockDynasty.Core;
using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Presentation actor for a temporary visual blockout, linked to a permanent
    /// database AnimalId once the Unity farm database has initialized. Biology is stored separately.
    /// </summary>
    public sealed class PrototypeAnimalActor : MonoBehaviour
    {
        private GameObject _selectionMarker;

        public string Species { get; private set; }
        public string PrototypeId { get; private set; }
        public string PersistentAnimalId { get; private set; }
        public bool BirthTimeKnown { get; private set; }
        public bool NeedsAttention { get; private set; }
        public AnimalSex? InitialSex { get; private set; }
        public bool InitialBirthTimeKnown { get; private set; }

        public void Initialize(string species, string prototypeId, bool needsAttention = false,
            AnimalSex? initialSex = null, bool birthTimeKnown = false)
        {
            Species = species;
            PrototypeId = prototypeId;
            InitialSex = initialSex;
            InitialBirthTimeKnown = birthTimeKnown;

            _selectionMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _selectionMarker.name = "Selection marker";
            _selectionMarker.transform.SetParent(transform, false);
            _selectionMarker.transform.localPosition = new Vector3(0, 0.035f, 0);
            _selectionMarker.transform.localScale = new Vector3(1.45f, 0.025f, 1.8f);
            var collider = _selectionMarker.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            var renderer = _selectionMarker.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                         Shader.Find("Standard") ?? Shader.Find("Hidden/InternalErrorShader");
            var material = new Material(shader);
            material.color = new Color(1f, 0.78f, 0.12f);
            renderer.sharedMaterial = material;
            _selectionMarker.SetActive(false);
            NeedsAttention = needsAttention;
        }

        public void SetPersistentAnimalId(string animalId, bool birthTimeKnown = false)
        {
            if (!AnimalId.TryParse(animalId, out _))
                throw new System.ArgumentException("A valid permanent AnimalId is required.", nameof(animalId));
            PersistentAnimalId = animalId;
            BirthTimeKnown = birthTimeKnown;
        }

        public void SetSelected(bool selected)
        {
            if (_selectionMarker != null)
                _selectionMarker.SetActive(selected);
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