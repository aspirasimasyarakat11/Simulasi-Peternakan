#!/usr/bin/env python3
"""Static validation for the Unity 6 project scaffold (does not replace Unity Editor compilation)."""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UNITY = ROOT / "UnityProject"

def read_json(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))

manifest = read_json(UNITY / "Packages" / "manifest.json")
dependencies = manifest.get("dependencies", {})
expected = {
    "com.livestockdynasty.core": ("../src/LD.Core", "LivestockDynasty.Core", "LD.Core.asmdef"),
    "com.livestockdynasty.species": ("../src/LD.Species", "LivestockDynasty.Species", "LD.Species.asmdef"),
}
for package_name, (relative_path, assembly_name, assembly_file) in expected.items():
    assert dependencies.get(package_name) == "file:" + relative_path, package_name
    package_dir = (UNITY / relative_path).resolve()
    package = read_json(package_dir / "package.json")
    assembly = read_json(package_dir / assembly_file)
    assert package["name"] == package_name
    assert assembly["name"] == assembly_name

species_package = read_json(ROOT / "src" / "LD.Species" / "package.json")
assert species_package["dependencies"]["com.livestockdynasty.core"] == "0.1.0"

version = (UNITY / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
assert "m_EditorVersion: 6000.0.0f1" in version

required_files = [
    UNITY / "Assets" / "Editor" / "LivestockDynastySceneBuilder.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "LivestockDynastyPrototypeBootstrap.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeCameraController.cs",
    UNITY / "Assets" / "Scripts" / "Prototype" / "UnityPrototypeSaveService.cs",
]
for path in required_files:
    assert path.is_file(), f"Missing Unity prototype source: {path}"

animal_factory = (UNITY / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs").read_text(encoding="utf-8")
assert "CreatePrototypeId(species)" in animal_factory
assert "_nextPrototypeSequence++" in animal_factory
assert '"-P"' in animal_factory
assert '"-001"' not in animal_factory, "Prototype animal IDs must not be hard-coded per species."


animal_actor = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs").read_text(encoding="utf-8")
selection_controller = (UNITY / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalSelectionController.cs").read_text(encoding="utf-8")
assert "SetSelected(bool selected)" in animal_actor
assert "_selectionMarker.SetActive(selected)" in animal_actor
assert "KeyCode.Escape" in selection_controller
assert "ClearSelection();" in selection_controller
assert "Close inspection" in selection_controller

save_service = (UNITY / "Assets" / "Scripts" / "Prototype" / "UnityPrototypeSaveService.cs").read_text(encoding="utf-8")
bootstrap = (UNITY / "Assets" / "Scripts" / "Prototype" / "LivestockDynastyPrototypeBootstrap.cs").read_text(encoding="utf-8")
assert "CurrentSchemaVersion" in save_service
assert "File.Replace(temporary, destination, null)" in save_service
assert "File.Move(temporary, destination)" in save_service
assert "SaveCurrentFarm()" in bootstrap and "LoadSavedFarm()" in bootstrap
assert "prototypeId = actors[i].PrototypeId" in bootstrap
assert "needsAttention = actors[i].NeedsAttention" in bootstrap
assert "Feed inventory and transaction history start fresh" in bootstrap

print("Unity scaffold validation passed: Unity 6 metadata, local packages, animal inspection, and prototype save/load wiring.")
print("Note: this is static repository validation; opening/compiling in Unity Editor is still required.")
