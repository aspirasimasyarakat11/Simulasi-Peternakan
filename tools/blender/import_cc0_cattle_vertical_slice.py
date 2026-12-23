#!/usr/bin/env python3
"""Download the pinned CC0 dairy-cattle source, validate its rig/LODs, and export Unity FBX files.

Run with Blender 5.3 or newer (meshopt and KTX2/BasisU glTF support required):
  blender --background --python tools/blender/import_cc0_cattle_vertical_slice.py -- --output-root .

The source is intentionally marked breed-unassigned. This script does not infer a breed.
"""
import bpy
import hashlib
import json
import os
import sys
import urllib.request
from pathlib import Path
from mathutils import Vector

ASSET_PAGE = "https://tevy.dev/models/dairy-cow"
SOURCE_VERSION = "v2"
LICENSE = "CC0-1.0"
DOWNLOADS = {
    "LOD0": "https://tevy.dev/models/dairy-cow/v2/lod0.glb",
    "LOD1": "https://tevy.dev/models/dairy-cow/v2/lod1.glb",
    "LOD2": "https://tevy.dev/models/dairy-cow/v2/lod2.glb",
}
EXPECTED_TRIANGLES = {"LOD0": 24480, "LOD1": 7000, "LOD2": 900}
OUTPUT_NAMES = {
    "LOD0": "LD_cattle_dairy_unassigned_LOD0.fbx",
    "LOD1": "LD_cattle_dairy_unassigned_LOD1.fbx",
    "LOD2": "LD_cattle_dairy_unassigned_LOD2.fbx",
}


def arguments():
    if "--" not in sys.argv:
        return Path.cwd()
    args = sys.argv[sys.argv.index("--") + 1:]
    if "--output-root" in args:
        return Path(args[args.index("--output-root") + 1]).resolve()
    return Path.cwd()


def sha256(path):
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest()


def download(url, destination):
    destination.parent.mkdir(parents=True, exist_ok=True)
    request = urllib.request.Request(url, headers={"User-Agent": "LivestockDynasty-AssetPipeline/1.0"})
    with urllib.request.urlopen(request, timeout=60) as response, destination.open("wb") as output:
        output.write(response.read())
    with destination.open("rb") as stream:
        header = stream.read(4)
    if header != b"glTF":
        raise RuntimeError("Downloaded file is not a binary glTF/GLB: " + str(destination))
    return {"url": url, "sha256": sha256(destination), "bytes": destination.stat().st_size}


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.meshes, bpy.data.armatures, bpy.data.actions, bpy.data.materials):
        for datablock in list(datablocks):
            if datablock.users == 0:
                datablocks.remove(datablock)


def import_glb(path):
    clear_scene()
    bpy.ops.import_scene.gltf(filepath=str(path))
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    armatures = [obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE"]
    if not meshes:
        raise RuntimeError("GLB contains no mesh objects: " + str(path))
    if len(armatures) != 1:
        raise RuntimeError("Each cattle LOD must contain exactly one armature; found " + str(len(armatures)))
    armature = armatures[0]
    bone_names = sorted(bone.name for bone in armature.data.bones)
    if not bone_names:
        raise RuntimeError("Cattle armature has no bones: " + str(path))
    triangle_count = 0
    for mesh in meshes:
        mesh.data.calc_loop_triangles()
        triangle_count += len(mesh.data.loop_triangles)
    actions = sorted(action.name for action in bpy.data.actions)
    return meshes, armature, bone_names, actions, triangle_count


def normalize_root_to_ground(meshes):
    """Center the asset on X/Z and place the lowest mesh point at local Y=0."""
    minimum = Vector((float("inf"), float("inf"), float("inf")))
    maximum = Vector((float("-inf"), float("-inf"), float("-inf")))
    for mesh in meshes:
        for corner in mesh.bound_box:
            world = mesh.matrix_world @ Vector(corner)
            minimum.x = min(minimum.x, world.x)
            minimum.y = min(minimum.y, world.y)
            minimum.z = min(minimum.z, world.z)
            maximum.x = max(maximum.x, world.x)
            maximum.y = max(maximum.y, world.y)
            maximum.z = max(maximum.z, world.z)

    offset = Vector((
        -((minimum.x + maximum.x) * 0.5),
        -minimum.y,
        -((minimum.z + maximum.z) * 0.5),
    ))
    # Move only top-level objects; child meshes/bones retain their relative transforms.
    for obj in bpy.context.scene.objects:
        if obj.parent is None:
            obj.location += offset

    return {
        "dimensions_m": [maximum.x - minimum.x, maximum.y - minimum.y, maximum.z - minimum.z],
        "source_bounds_min": [minimum.x, minimum.y, minimum.z],
        "root_offset_m": [offset.x, offset.y, offset.z],
        "ground_plane_y_after_offset": 0.0,
    }


def export_fbx(path, meshes, armature, include_animations):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes + [armature]:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = armature
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        object_types={"ARMATURE", "MESH"},
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        bake_anim=include_animations,
        bake_anim_use_all_actions=include_animations,
        bake_anim_simplify_factor=0.0,
        use_mesh_modifiers=True,
        path_mode="COPY",
        embed_textures=True,
    )


def main():
    root = arguments()
    source_dir = root / "art" / "source" / "cattle" / "tevy-dairy-cow-v2"
    export_dir = root / "UnityProject" / "Assets" / "Art" / "Cattle" / "Imported"
    report_dir = root / "tools" / "blender" / "generated"
    report_dir.mkdir(parents=True, exist_ok=True)

    bpy.context.scene.unit_settings.system = "METRIC"
    bpy.context.scene.unit_settings.scale_length = 1.0

    downloads = {}
    for lod, url in DOWNLOADS.items():
        source_path = source_dir / (lod.lower() + ".glb")
        if not source_path.exists():
            downloads[lod] = download(url, source_path)
        else:
            with source_path.open("rb") as stream:
                if stream.read(4) != b"glTF":
                    raise RuntimeError("Cached source file is not a GLB: " + str(source_path))
            downloads[lod] = {"url": url, "sha256": sha256(source_path),
                              "bytes": source_path.stat().st_size, "cached": True}

    lod_reports = {}
    canonical_bones = None
    canonical_actions = None
    for lod in ("LOD0", "LOD1", "LOD2"):
        source_path = source_dir / (lod.lower() + ".glb")
        meshes, armature, bones, actions, triangles = import_glb(source_path)
        pivot_report = normalize_root_to_ground(meshes)
        if canonical_bones is None:
            canonical_bones = bones
            canonical_actions = actions
            required_clips = ("idle", "graze", "trot", "walk")
            missing_clips = [clip for clip in required_clips
                             if not any(clip in action.lower() for action in actions)]
            if missing_clips:
                raise RuntimeError("LOD0 is missing required animation clips: " + ", ".join(missing_clips))
        elif bones != canonical_bones:
            raise RuntimeError(lod + " skeleton differs from LOD0; cannot safely build one Unity LODGroup.")
        export_path = export_dir / OUTPUT_NAMES[lod]
        export_fbx(export_path, meshes, armature, include_animations=(lod == "LOD0"))
        lod_reports[lod] = {
            "triangle_count_imported": triangles,
            "pivot": pivot_report,
            "published_triangle_count": EXPECTED_TRIANGLES[lod],
            "triangle_count_matches_published": triangles == EXPECTED_TRIANGLES[lod],
            "armature_name": armature.name,
            "bone_count": len(bones),
            "action_names": actions,
            "export_path": str(export_path.relative_to(root)),
            "export_sha256": sha256(export_path),
            "export_bytes": export_path.stat().st_size,
        }

    report = {
        "asset_id": "cattle-dairy-source-unassigned-v2",
        "source_page": ASSET_PAGE,
        "source_version": SOURCE_VERSION,
        "license": LICENSE,
        "breed_id": None,
        "blender_version": bpy.app.version_string,
        "downloads": downloads,
        "lods": lod_reports,
        "animation_actions": canonical_actions,
        "skeleton_bones": canonical_bones,
        "validation": {
            "all_lods_have_matching_skeleton": True,
            "all_lods_centered_on_ground_origin": True,
            "lod0_has_required_animation_actions": all(clip in " ".join(canonical_actions).lower() for clip in ("idle", "graze", "trot", "walk")),
            "unity_editor_import_verified": False,
            "visual_review_verified": False,
        },
        "note": "A successful Blender export is not Unity Editor or visual-review acceptance.",
    }
    report_path = report_dir / "cattle_asset_manifest.json"
    report_path.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print("Cattle source import/export completed. Review report: " + str(report_path))


if __name__ == "__main__":
    main()
