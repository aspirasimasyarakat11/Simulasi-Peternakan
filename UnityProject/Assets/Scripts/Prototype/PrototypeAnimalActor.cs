using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// Lightweight scene identity for a temporary animal blockout.
    /// This is presentation-layer prototype data, not a persisted animal record.
    /// </summary>
    public sealed class PrototypeAnimalActor : MonoBehaviour
    {
        public string Species { get; private set; }
        public string PrototypeId { get; private set; }
        public bool NeedsAttention { get; private set; }

        public void Initialize(string species, string prototypeId)
        {
            Species = species;
            PrototypeId = prototypeId;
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