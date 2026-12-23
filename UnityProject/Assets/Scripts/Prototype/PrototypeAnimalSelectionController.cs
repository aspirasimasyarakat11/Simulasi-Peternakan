using UnityEngine;

namespace LivestockDynasty.UnityPrototype
{
    /// <summary>
    /// First player-facing animal interaction: click a visible animal to inspect its
    /// scene identity, then flag it for a care check. Flags are session-only prototype
    /// state and are not a substitute for health simulation or persistent records.
    /// </summary>
    public sealed class PrototypeAnimalSelectionController : MonoBehaviour
    {
        private PrototypeAnimalActor _selected;
        private string _message = "Click an animal to inspect it.";

        private void Update()
        {
            if (!Input.GetMouseButtonDown(0) || Camera.main == null)
                return;

            var ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out var hit, 1000f))
            {
                var actor = hit.collider.GetComponentInParent<PrototypeAnimalActor>();
                if (actor != null)
                {
                    _selected = actor;
                    _message = "Selected " + actor.Species + ".";
                }
            }
        }

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 340, 370, 190), GUI.skin.box);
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
                GUILayout.Label("Care flag: " + (_selected.NeedsAttention ? "Needs attention" : "No flag"));
                GUILayout.Label("Breed, age and health: not assessed in this blockout.");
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
            }
            GUILayout.Label(_message, GUI.skin.textArea);
            GUILayout.EndArea();
        }
    }
}