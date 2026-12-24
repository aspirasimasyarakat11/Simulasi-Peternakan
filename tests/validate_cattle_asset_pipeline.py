#!/usr/bin/env python3
"""Static checks for the reproducible cattle asset ingestion pipeline (Blender is not required)."""
import ast
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
SCRIPT = ROOT / "tools" / "blender" / "import_cc0_cattle_vertical_slice.py"
MANIFEST = ROOT / "docs" / "assets" / "cattle_dairy_source_unassigned_v2.json"
README = ROOT / "docs" / "assets" / "CATTLE_VERTICAL_SLICE_SOURCE.md"
PREFAB_BUILDER = ROOT / "UnityProject" / "Assets" / "Editor" / "CattleVerticalSlicePrefabBuilder.cs"
BATCH_VALIDATOR = ROOT / "UnityProject" / "Assets" / "Editor" / "CattleVerticalSliceBatchValidator.cs"
LOOKDEV_BUILDER = ROOT / "UnityProject" / "Assets" / "Editor" / "CattleUrpLookDevSceneBuilder.cs"
BLENDER_WORKFLOW = ROOT / ".github" / "workflows" / "cattle-asset-build.yml"
PUBLISH_WORKFLOW = ROOT / ".github" / "workflows" / "publish-cattle-assets.yml"

source = SCRIPT.read_text(encoding="utf-8")
ast.parse(source, filename=str(SCRIPT))
manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
readme = README.read_text(encoding="utf-8")
prefab_builder = PREFAB_BUILDER.read_text(encoding="utf-8")
batch_validator = BATCH_VALIDATOR.read_text(encoding="utf-8")
lookdev_builder = LOOKDEV_BUILDER.read_text(encoding="utf-8")
workflow = BLENDER_WORKFLOW.read_text(encoding="utf-8")
publish_workflow = PUBLISH_WORKFLOW.read_text(encoding="utf-8")

assert manifest["source"]["license"] == "CC0-1.0"
assert manifest["source"]["version"] == "v2"
assert manifest["breed_id"] is None
assert manifest["integration_status"] == "source_registered_not_yet_imported_or_unity_validated"
assert set(manifest["source"]["downloads"]) == {"lod0", "lod1", "lod2"}
assert all("tevy.dev/models/dairy-cow/v2/" in url
           for url in manifest["source"]["downloads"].values())
assert "requires matching 29-bone skeletons across all LODs" in readme
assert "Blender 5.3.0 export is complete" in readme
assert "all_lods_have_matching_skeleton" in source
assert "lod0_has_required_animation_actions" in source
assert "required_clips = (\"idle\", \"graze\", \"trot\", \"walk\")" in source
assert "sha256" in source
assert "export_path.relative_to(root)" in source
assert "normalize_root_to_ground" in source
assert "calculate_evaluated_world_bounds" in source
assert "mesh_transform_diagnostics" in source
assert "material_names" in source
assert "def optimize_textures_for_fbx(meshes, texture_dir):" in source
assert "converted.file_format = \"PNG\"" in source
assert "converted.pack()" in source
assert "texture_optimization" in source
assert "packed_for_fbx" in source
assert "if converted.file_format != \"PNG\"" in source
assert "bpy.data.images.new(" in source
assert 'max_fbx_bytes = {"LOD0": 10_000_000, "LOD1": 3_000_000, "LOD2": 1_000_000}' in workflow
assert "def inspect_materials(meshes):" in source
assert "def render_studio_preview(source_path, preview_path):" in source
assert "import_ktx_texture=True" in source
assert "def prepare_glb_for_ktx_import(path):" in source
assert "0x004E4942" in source
assert "embedded_buffer_index" in source
assert "read_buffer(buffer_index)" in source
assert "GLB bufferView references an invalid buffer index" in source
assert "image/ktx2" in source
assert "Externalized" in source
assert "import_pack_images=True" in source
assert "CYCLES" in source
assert 'scene.cycles.device = "CPU"' in source
assert "scene.cycles.samples = 32" in source
assert "LD_Cattle_Studio_Camera" in source
assert "LD_Key_Light" in source
assert "cattle_lod0_studio_preview.png" in source
assert "def upstream_image_details(socket):" in source
assert "principled_bsdf" in source
assert "base_color_texture_images" in source
assert "upstream_image_details(socket)" in source
assert "image.has_data" in source
assert "and packed" in source
assert "base_color_texture_loaded_count" in source
assert "normal_texture_loaded_count" in source
assert "normal_texture_images" in source
assert "metallic_texture_images" in source
assert "roughness_texture_images" in source
assert '"all_lods_have_principled_bsdf"' in source
assert '"lod0_has_base_color_textures"' in source
assert '"all_lods_have_base_color_textures"' in source
assert '"lod0_has_normal_textures"' in source
assert "vertex_group_names" in source
assert "modifiers" in source
assert "normalized_bounds_min" in source
assert "evaluated_vertex_count" in source
assert "is_unbound_icosphere_helper" in source
assert "bpy.data.objects.remove(obj, do_unlink=True)" in source
assert "all_lods_match_lod0_bounds" in source
assert "all_lods_match_published_triangle_counts" in source
assert "bounds_delta_from_lod0_m" in source
assert "ground_plane_y_after_offset" in source
assert "all_lods_centered_on_ground_origin" in source
assert "breed_id\": None" in source
assert "RuntimeError" in source
assert "Blender 5.3 or newer" in source
assert "workflow_dispatch" in workflow
assert "push:" in workflow
assert "workflow_run:" in publish_workflow
assert "actions/download-artifact@v4" in publish_workflow
assert "git push origin HEAD:main" in publish_workflow
assert "docs/assets/generated/cattle_asset_manifest.json" in publish_workflow
assert "Blender 5.3.0" in workflow
assert "https://mirror.blender.org/release/Blender5.3" in workflow
assert workflow.count("--retry-all-errors") == 2
assert "sha256sum --check --status" in workflow
assert "import_cc0_cattle_vertical_slice.py" in workflow
assert "cattle-vertical-slice-blender-build" in workflow
assert "all_lods_have_matching_skeleton" in workflow
assert "all_lods_have_materials" in workflow
assert "all_lods_have_principled_bsdf" in workflow
assert "all_lods_have_base_color_textures" in workflow
assert "lod0_has_normal_textures" in workflow
assert "PBR materials:" in workflow
assert "cattle_lod0_studio_preview.png" in workflow
assert "preview_path.stat().st_size < 10000" in workflow
assert "Studio preview SHA-256 does not match the manifest." in workflow
assert "preview.get(\"sha256\")" in workflow
assert "cattle_lod0_studio_preview.png" in publish_workflow
assert "all_lods_centered_on_ground_origin" in workflow
assert "all_lods_have_principled_bsdf" in publish_workflow
assert "all_lods_have_base_color_textures" in publish_workflow
assert "lod0_has_normal_textures" in publish_workflow
assert 'record.get("material_diagnostics", {})' in publish_workflow
assert 'materials.get("base_color_texture_loaded_count", 0) > 0' in publish_workflow
assert "preview_file.read_bytes()" in publish_workflow
assert "preview.get(\"sha256\")" in publish_workflow
assert "values.get(\"pivot\", {})" in workflow
assert "if: always()" in workflow
assert "pivot_validation_passed" in source
assert "Build Cattle Vertical Slice Prefab" in prefab_builder
assert "BuildForBatchMode()" in prefab_builder
assert "LIVESTOCK_DYNASTY_CATTLE_BATCH_VALIDATION:PASS" in prefab_builder
assert "LIVESTOCK_DYNASTY_CATTLE_BATCH_VALIDATION:FAIL" in prefab_builder
assert "EditorApplication.Exit(0)" in prefab_builder
assert "EditorApplication.Exit(1)" in prefab_builder
unity_readme = (ROOT / "UnityProject" / "README.md").read_text(encoding="utf-8")
assert "-executeMethod LivestockDynasty.UnityPrototype.Editor.CattleVerticalSlicePrefabBuilder.BuildForBatchMode" in unity_readme
assert "-executeMethod LivestockDynasty.UnityPrototype.Editor.CattleVerticalSliceBatchValidator.BuildAndValidateForBatchMode" in unity_readme
assert "LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS" in unity_readme
assert "not a substitute for visually inspecting the scene in Play Mode" in unity_readme
assert "BuildAndValidateForBatchMode()" in batch_validator
assert "BuildAndValidate();" in batch_validator
assert "CattleUrpLookDevSceneBuilder.Build();" in batch_validator
assert "ValidateGeneratedAssets();" in batch_validator
assert "LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS" in batch_validator
assert "LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:FAIL" in batch_validator
assert "new[] { \"Idle\", \"Graze\", \"Walk\", \"Trot\" }" in batch_validator
assert "all cattle LODs" not in batch_validator
assert "Assets/Scenes/CattleURPLookDev.unity" in batch_validator
assert "BuildForBatchMode()" in lookdev_builder
assert "LD_LookDev_ReflectionProbe" in lookdev_builder
assert "new LOD(0.60f" in prefab_builder
assert "renderer.bones = rebound" in prefab_builder
assert "ValidateSavedPrefab" in prefab_builder
assert "PrefabUtility.LoadPrefabContents(PrefabPath)" in prefab_builder
assert "sharedMaterials.Any(material => material == null)" in prefab_builder
assert "duplicateNames.Length > 0" in prefab_builder
assert "Every cattle LOD renderer must have a valid skinned mesh" in prefab_builder
assert "exactly one configured hero Animator" in prefab_builder
assert "ValidateHeroAnimations" in prefab_builder
assert "ModelImporterAnimationType.Generic" in prefab_builder
assert "ModelImporterAvatarSetup.CreateFromThisModel" in prefab_builder
assert "LoadModel(Lod0Path, true)" in prefab_builder
assert "Assets/Resources/Animals/Cattle/LD_cattle_dairy_unassigned.prefab" in prefab_builder
assert "root.AddComponent<PrototypeAnimalActor>()" in prefab_builder
assert "prefab.GetComponent<PrototypeAnimalActor>()" in batch_validator
bootstrap = (ROOT / "UnityProject" / "Assets" / "Scripts" / "Prototype" / "LivestockDynastyPrototypeBootstrap.cs").read_text(encoding="utf-8")
assert 'AnimalPlaceholderFactory.Create("cattle", new Vector3(-6, 0, 6),' in bootstrap
assert "initialSex: AnimalSex.Female" in bootstrap

factory = (ROOT / "UnityProject" / "Assets" / "Scripts" / "Prototype" / "AnimalPlaceholderFactory.cs").read_text(encoding="utf-8")
assert "Resources.Load<GameObject>" in factory
assert "Animals/Cattle/LD_cattle_dairy_unassigned" in factory
assert "Object.Instantiate(productionCattle" in factory
assert "if (species == \"cattle\" && initialSex == AnimalSex.Female)" in factory
assert "initialSex ?? AnimalSex.Female" not in factory
assert "productionActor.SetPersistentAnimalId" in factory
actor = (ROOT / "UnityProject" / "Assets" / "Scripts" / "Prototype" / "PrototypeAnimalActor.cs").read_text(encoding="utf-8")
assert "SetPresentationActivity" in actor
assert "Animator.StringToHash(\"Activity\")" in actor
assert "AnimalPresentationActivity" in actor
assert "BuildAnimatorController" in prefab_builder
assert "AnimatorController.CreateAnimatorControllerAtPath" in prefab_builder
assert "stateMachine.AddAnyStateTransition(state)" in prefab_builder
assert "settings.loopTime = true" in prefab_builder
assert "LoadRequiredClip(modelPath, activity.Token)" in prefab_builder

editor_validation_doc = (ROOT / "docs" / "UNITY_EDITOR_VALIDATION.md").read_text(encoding="utf-8")
assert "BuildAndValidateForBatchMode" in editor_validation_doc
assert "LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:PASS" in editor_validation_doc
assert "LIVESTOCK_DYNASTY_CATTLE_VERTICAL_SLICE_VALIDATION:FAIL" in editor_validation_doc
assert "recalculated bind poses" in editor_validation_doc
assert "looping Idle, Graze, Walk and Trot clips" in editor_validation_doc
assert "does **not** establish that the animal looks realistic" in editor_validation_doc
assert "Unity Profiler" in editor_validation_doc

print("Cattle asset pipeline static validation passed.")

assert "preview_conversions = optimize_textures_for_fbx(" in source
assert '"texture_representation": "packed 8-bit PNG"' in source
assert '"output_bit_depth": 8' in source

assert 'preview.get("texture_representation")' in workflow
assert 'preview.get("texture_conversion_count", 0) <= 0' in workflow
assert 'preview.get("texture_representation") == "packed 8-bit PNG"' in publish_workflow


# Farm environment visual slice: scene builder, modular set dressing and production cattle hero.
farm_visual = (ROOT / "UnityProject" / "Assets" / "Editor" / "FarmEnvironmentLookDevSceneBuilder.cs").read_text(encoding="utf-8")
assert "FarmEnvironmentLookDevSceneBuilder" in farm_visual
assert "BuildForBatchMode()" in farm_visual
assert "FarmEnvironmentLookDev.unity" in farm_visual
assert "BuildBarn(" in farm_visual
assert "BuildPaddock(" in farm_visual
assert "BuildSilo(" in farm_visual
assert "BuildFeedAndWater(" in farm_visual
assert "Farm_Cattle_Hero" in farm_visual
assert "LD_Farm_Grass" in farm_visual
assert "Farm_Reflection_Probe" in farm_visual

# Farmyard detail pass adds authored facade details and practical set dressing.
assert "BuildBarnWindow(" in farm_visual
assert "Barn_Door_Left" in farm_visual
assert "Barn_Roof_Rib" in farm_visual
assert "Barn_Window_Glass" in farm_visual
assert "BuildFarmProps(" in farm_visual
assert "Hay_Bale" in farm_visual
assert "Farm_Tree_Foliage_Cluster" in farm_visual

# Farm environment materials include deterministic, seamless editor-generated surface maps.
assert "ApplySurfaceTexture(grass" in farm_visual
assert "ApplySurfaceTexture(timber" in farm_visual
assert "ApplySurfaceTexture(roof" in farm_visual
assert "TextureFolder" in farm_visual
assert "TextureWrapMode.Repeat" in farm_visual
assert "texture.Apply(true, false)" in farm_visual
assert "material.mainTextureScale = tiling" in farm_visual
assert "Integer-frequency waves make the generated tile seamless" in farm_visual
