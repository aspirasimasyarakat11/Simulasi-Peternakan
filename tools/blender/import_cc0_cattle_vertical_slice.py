#!/usr/bin/env python3
"""Download the pinned CC0 dairy-cattle source, validate its rig/LODs, and export Unity FBX files.

Run with Blender 5.3 or newer (meshopt and KTX2/BasisU glTF support required):
  blender --background --python tools/blender/import_cc0_cattle_vertical_slice.py -- --output-root .

The source is intentionally marked breed-unassigned. This script does not infer a breed.
"""
import bpy
import base64
import hashlib
import json
import os
import struct
import sys
import urllib.parse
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
    # Select/delete can leave hidden imported objects behind between LODs.
    # Remove every datablock object explicitly so LODs never accumulate geometry.
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for datablocks in (bpy.data.meshes, bpy.data.armatures, bpy.data.actions, bpy.data.materials):
        for datablock in list(datablocks):
            if datablock.users == 0:
                datablocks.remove(datablock)



def prepare_glb_for_ktx_import(path):
    """Externalize GLB bufferView images so Blender's KTX decoder receives real image files."""
    gltf_path = path.with_suffix(".gltf")
    if gltf_path.is_file():
        return gltf_path

    data = path.read_bytes()
    if len(data) < 20:
        raise RuntimeError("GLB is too small to contain a valid header: " + str(path))
    magic, version, total_length = struct.unpack_from("<4sII", data, 0)
    if magic != b"glTF" or version != 2 or total_length > len(data):
        raise RuntimeError("Unsupported or invalid GLB header: " + str(path))

    document = None
    binary_chunk = None
    offset = 12
    while offset + 8 <= total_length:
        chunk_length, chunk_type = struct.unpack_from("<II", data, offset)
        chunk_start = offset + 8
        chunk_end = chunk_start + chunk_length
        if chunk_end > total_length:
            raise RuntimeError("GLB chunk exceeds declared file length: " + str(path))
        chunk = data[chunk_start:chunk_end]
        if chunk_type == 0x4E4F534A:
            document = json.loads(chunk.decode("utf-8").rstrip(" \t\r\n\x00"))
        elif chunk_type == 0x004E4942:
            binary_chunk = chunk
        offset = chunk_end

    if document is None:
        raise RuntimeError("GLB JSON chunk is missing: " + str(path))

    buffers = document.setdefault("buffers", [])
    embedded_buffer_index = next(
        (index for index, buffer in enumerate(buffers) if "uri" not in buffer), None
    )
    bin_path = path.with_suffix(".bin")
    if embedded_buffer_index is not None:
        if binary_chunk is None:
            raise RuntimeError("GLB declares an embedded buffer but has no BIN chunk: " + str(path))
        bin_path.write_bytes(binary_chunk)
        buffers[embedded_buffer_index]["uri"] = bin_path.name
    elif binary_chunk is not None:
        print("GLB contains an unused BIN chunk:", path.name, len(binary_chunk), "bytes")

    buffer_cache = {}
    if embedded_buffer_index is not None:
        buffer_cache[embedded_buffer_index] = binary_chunk

    def read_buffer(buffer_index):
        if buffer_index in buffer_cache:
            return buffer_cache[buffer_index]
        if buffer_index < 0 or buffer_index >= len(buffers):
            raise RuntimeError("GLB bufferView references an invalid buffer index.")
        uri = buffers[buffer_index].get("uri")
        if not uri:
            raise RuntimeError("GLB buffer has neither embedded data nor a URI.")
        if uri.startswith("data:"):
            header, encoded = uri.split(",", 1)
            if ";base64" in header:
                payload = base64.b64decode(encoded)
            else:
                payload = urllib.parse.unquote_to_bytes(encoded)
        else:
            external_path = (path.parent / uri).resolve()
            source_root = path.parent.resolve()
            if external_path != source_root and source_root not in external_path.parents:
                raise RuntimeError("GLB buffer URI escapes the source directory.")
            payload = external_path.read_bytes()
        buffer_cache[buffer_index] = payload
        return payload

    mime_extensions = {
        "image/ktx2": ".ktx2",
        "image/png": ".png",
        "image/jpeg": ".jpg",
        "image/webp": ".webp",
    }
    extracted = []
    for index, image in enumerate(document.get("images", [])):
        if "bufferView" not in image:
            continue
        mime_type = image.get("mimeType")
        extension = mime_extensions.get(mime_type)
        if extension is None:
            raise RuntimeError("Unsupported embedded GLB image MIME type: " + str(mime_type))
        view_index = int(image["bufferView"])
        views = document.get("bufferViews", [])
        if view_index < 0 or view_index >= len(views):
            raise RuntimeError("GLB image references an invalid bufferView.")
        view = views[view_index]
        buffer_index = int(view.get("buffer", 0))
        source_bytes = read_buffer(buffer_index)
        start_offset = int(view.get("byteOffset", 0))
        length = int(view["byteLength"])
        end_offset = start_offset + length
        if start_offset < 0 or length <= 0 or end_offset > len(source_bytes):
            raise RuntimeError("GLB image bufferView range is invalid.")
        image_path = path.parent / (path.stem + "_image_" + str(index) + extension)
        image_bytes = source_bytes[start_offset:end_offset]
        image_path.write_bytes(image_bytes)
        image["uri"] = image_path.name
        image.pop("bufferView", None)
        extracted.append({
            "name": image.get("name", image_path.name),
            "mime_type": mime_type,
            "path": image_path.name,
            "bytes": len(image_bytes),
            "sha256": hashlib.sha256(image_bytes).hexdigest(),
        })

    gltf_path.write_text(json.dumps(document, separators=(",", ":")), encoding="utf-8")
    print("Externalized", len(extracted), "embedded GLB images for", path.name,
          json.dumps(extracted, sort_keys=True))
    return gltf_path


def import_glb(path):
    clear_scene()
    import_path = prepare_glb_for_ktx_import(path) if path.suffix.lower() == ".glb" else path
    bpy.ops.import_scene.gltf(filepath=str(import_path), import_ktx_texture=True, import_pack_images=True)
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    excluded_helpers = []
    for mesh in list(meshes):
        is_unbound_icosphere_helper = (
            mesh.name.lower().startswith("icosphere")
            and mesh.parent is None
            and not mesh.material_slots
            and not mesh.vertex_groups
            and not mesh.modifiers
        )
        if is_unbound_icosphere_helper:
            excluded_helpers.append({
                "name": mesh.name,
                "vertex_count": len(mesh.data.vertices),
                "reason": "unparented, unmaterialed, unskinned source helper mesh",
            })
            bpy.data.objects.remove(mesh, do_unlink=True)
    meshes = [obj for obj in bpy.context.scene.objects if obj.type == "MESH"]
    if len(excluded_helpers) != 1:
        raise RuntimeError("Expected exactly one unbound Icosphere helper per pinned LOD; found " + str(len(excluded_helpers)))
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
    return meshes, armature, bone_names, actions, triangle_count, excluded_helpers


def calculate_evaluated_world_bounds(meshes):
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    minimum = Vector((float("inf"), float("inf"), float("inf")))
    maximum = Vector((float("-inf"), float("-inf"), float("-inf")))
    vertex_count = 0
    for mesh in meshes:
        evaluated = mesh.evaluated_get(depsgraph)
        evaluated_mesh = evaluated.to_mesh()
        try:
            for vertex in evaluated_mesh.vertices:
                world = evaluated.matrix_world @ vertex.co
                minimum.x = min(minimum.x, world.x)
                minimum.y = min(minimum.y, world.y)
                minimum.z = min(minimum.z, world.z)
                maximum.x = max(maximum.x, world.x)
                maximum.y = max(maximum.y, world.y)
                maximum.z = max(maximum.z, world.z)
                vertex_count += 1
        finally:
            evaluated.to_mesh_clear()
    if vertex_count == 0:
        raise RuntimeError("Cattle LOD contains no evaluated mesh vertices.")
    return minimum, maximum, vertex_count


def mesh_transform_diagnostics(meshes):
    bpy.context.view_layer.update()
    result = []
    for mesh in meshes:
        result.append({
            "name": mesh.name,
            "parent": mesh.parent.name if mesh.parent else None,
            "vertex_count": len(mesh.data.vertices),
            "location": list(mesh.location),
            "scale": list(mesh.scale),
            "dimensions": list(mesh.dimensions),
            "material_names": [slot.material.name if slot.material else None for slot in mesh.material_slots],
            "vertex_group_names": [group.name for group in mesh.vertex_groups],
            "modifiers": [{"name": modifier.name, "type": modifier.type} for modifier in mesh.modifiers],
            "hide_render": mesh.hide_render,
            "hide_viewport": mesh.hide_viewport,
            "display_type": mesh.display_type,
            "matrix_world": [list(row) for row in mesh.matrix_world],
        })
    return result



def upstream_image_details(socket):
    """Trace a material input and report whether each source image decoded successfully."""
    pending = [link.from_node for link in socket.links]
    visited = set()
    images = {}
    while pending:
        node = pending.pop()
        pointer = node.as_pointer()
        if pointer in visited:
            continue
        visited.add(pointer)
        if node.type == "TEX_IMAGE" and node.image is not None:
            image = node.image
            width = int(image.size[0])
            height = int(image.size[1])
            has_data = bool(image.has_data)
            packed = getattr(image, "packed_file", None) is not None
            images[image.name] = {
                "name": image.name,
                "source": image.source,
                "file_format": image.file_format,
                "width": width,
                "height": height,
                "has_data": has_data,
                "packed": packed,
                "loaded": has_data and width > 0 and height > 0 and packed,
                "filepath": image.filepath,
            }
        for input_socket in node.inputs:
            pending.extend(link.from_node for link in input_socket.links)
    return [images[name] for name in sorted(images)]


def optimize_textures_for_fbx(meshes, texture_dir):
    """Create compact 8-bit PNG copies of high-bit-depth PBR maps for FBX embedding.

    PNG compression is lossless after conversion, but mapping high-precision EXR pixels
    to standard 8-bit channels can quantize source values. This is a deliberate runtime
    size tradeoff; the original GLB files and their hashes remain untouched.
    """
    texture_dir.mkdir(parents=True, exist_ok=True)
    converted_by_source = {}
    conversions = []

    for mesh in meshes:
        for slot in mesh.material_slots:
            material = slot.material
            if material is None or not material.use_nodes or material.node_tree is None:
                continue
            for node in material.node_tree.nodes:
                if node.type != "TEX_IMAGE" or node.image is None:
                    continue
                source = node.image
                key = source.as_pointer()
                if key not in converted_by_source:
                    safe_name = "".join(
                        character if character.isalnum() or character in "_-" else "_"
                        for character in source.name
                    ).strip("_") or "texture"
                    output_path = texture_dir / (safe_name + "_" + str(len(conversions)) + ".png")
                    converted = bpy.data.images.new(
                        source.name + "_LD_PNG",
                        width=int(source.size[0]),
                        height=int(source.size[1]),
                        alpha=(source.channels == 4),
                        float_buffer=False,
                    )
                    converted.colorspace_settings.name = source.colorspace_settings.name
                    converted.pixels.foreach_set(source.pixels[:])
                    converted.file_format = "PNG"
                    converted.filepath_raw = str(output_path)
                    converted.save()
                    if not output_path.is_file() or output_path.stat().st_size <= 0:
                        raise RuntimeError("PNG texture conversion did not produce a file: " + str(output_path))
                    if converted.file_format != "PNG":
                        raise RuntimeError("Blender did not configure the generated texture as PNG: " + source.name)
                    converted.pack()
                    if not converted.packed_file:
                        raise RuntimeError("PNG texture could not be packed for FBX embedding: " + source.name)
                    converted_by_source[key] = converted
                    conversions.append({
                        "source_name": source.name,
                        "source_format": source.file_format,
                        "output_name": output_path.name,
                        "output_format": converted.file_format,
                        "output_bit_depth": 8,
                        "width": int(converted.size[0]),
                        "height": int(converted.size[1]),
                        "bytes": output_path.stat().st_size,
                        "sha256": sha256(output_path),
                        "packed_for_fbx": bool(converted.packed_file),
                        "colorspace": converted.colorspace_settings.name,
                    })
                node.image = converted_by_source[key]

    if not conversions:
        raise RuntimeError("No source PBR images were found to optimize for FBX embedding.")
    if any(not item["packed_for_fbx"] for item in conversions):
        raise RuntimeError("One or more optimized PBR textures could not be packed for FBX embedding.")
    return conversions


def inspect_materials(meshes):
    """Record imported PBR shader inputs and image-texture provenance per LOD."""
    records = {}
    for mesh in meshes:
        if not mesh.material_slots:
            raise RuntimeError("Cattle mesh has no material slots: " + mesh.name)
        for slot in mesh.material_slots:
            material = slot.material
            if material is None:
                raise RuntimeError("Cattle mesh has an empty material slot: " + mesh.name)
            if material.name in records:
                continue

            record = {
                "name": material.name,
                "uses_nodes": bool(material.use_nodes),
                "principled_bsdf": False,
                "base_color_texture_images": [],
                "normal_texture_images": [],
                "metallic_texture_images": [],
                "roughness_texture_images": [],
                "base_color_texture_details": [],
                "normal_texture_details": [],
                "metallic_texture_details": [],
                "roughness_texture_details": [],
                "base_color_texture_loaded_count": 0,
                "normal_texture_loaded_count": 0,
                "metallic_texture_loaded_count": 0,
                "roughness_texture_loaded_count": 0,
                "base_color_factor": None,
                "metallic_factor": None,
                "roughness_factor": None,
            }
            if material.use_nodes and material.node_tree is not None:
                principled = next((node for node in material.node_tree.nodes
                                   if node.type == "BSDF_PRINCIPLED"), None)
                if principled is not None:
                    record["principled_bsdf"] = True
                    for socket_name, key in (
                        ("Base Color", "base_color_texture_images"),
                        ("Normal", "normal_texture_images"),
                        ("Metallic", "metallic_texture_images"),
                        ("Roughness", "roughness_texture_images"),
                    ):
                        socket = principled.inputs.get(socket_name)
                        if socket is not None:
                            details = upstream_image_details(socket)
                            record[key] = [item["name"] for item in details]
                            detail_key = key.replace("_images", "_details")
                            loaded_key = key.replace("_images", "_loaded_count")
                            record[detail_key] = details
                            record[loaded_key] = sum(1 for item in details if item["loaded"])
                            if socket_name == "Base Color":
                                record["base_color_factor"] = list(socket.default_value)
                            elif socket_name == "Metallic":
                                record["metallic_factor"] = float(socket.default_value)
                            elif socket_name == "Roughness":
                                record["roughness_factor"] = float(socket.default_value)
            records[material.name] = record

    material_records = [records[name] for name in sorted(records)]
    return {
        "material_count": len(material_records),
        "all_have_principled_bsdf": bool(material_records) and
            all(item["principled_bsdf"] for item in material_records),
        "base_color_texture_count": sum(bool(item["base_color_texture_images"])
                                          for item in material_records),
        "base_color_texture_loaded_count": sum(item["base_color_texture_loaded_count"] > 0
                                                 for item in material_records),
        "normal_texture_count": sum(bool(item["normal_texture_images"])
                                      for item in material_records),
        "normal_texture_loaded_count": sum(item["normal_texture_loaded_count"] > 0
                                             for item in material_records),
        "metallic_texture_count": sum(bool(item["metallic_texture_images"])
                                        for item in material_records),
        "metallic_texture_loaded_count": sum(item["metallic_texture_loaded_count"] > 0
                                               for item in material_records),
        "roughness_texture_count": sum(bool(item["roughness_texture_images"])
                                         for item in material_records),
        "roughness_texture_loaded_count": sum(item["roughness_texture_loaded_count"] > 0
                                                for item in material_records),
        "materials": material_records,
    }



def aim_at(obj, target):
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()


def add_studio_area_light(name, location, target, energy, size):
    bpy.ops.object.light_add(type="AREA", location=location)
    light = bpy.context.object
    light.name = name
    light.data.name = name + "_Data"
    light.data.energy = energy
    light.data.shape = "DISK"
    light.data.size = size
    aim_at(light, target)
    return light


def render_studio_preview(source_path, preview_path):
    """Render a reproducible, neutral studio preview of the textured hero LOD."""
    meshes, armature, bones, actions, triangles, excluded = import_glb(source_path)
    normalize_root_to_ground(meshes)
    preview_conversions = optimize_textures_for_fbx(
        meshes, preview_path.parent / "preview_texture_conversions"
    )

    idle_action = next((action for action in bpy.data.actions
                        if "idle" in action.name.lower()), None)
    if idle_action is None:
        raise RuntimeError("Studio preview requires the validated LOD0 idle action.")
    armature.animation_data_create()
    armature.animation_data.action = idle_action

    scene = bpy.context.scene
    scene.frame_set(int((idle_action.frame_range[0] + idle_action.frame_range[1]) * 0.5))

    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, -0.025, 0))
    ground = bpy.context.object
    ground.name = "LD_Studio_Ground"
    ground.rotation_euler[0] = -1.5707963267948966
    ground_material = bpy.data.materials.new("LD_Studio_Ground_Material")
    ground_material.use_nodes = True
    ground_bsdf = next(node for node in ground_material.node_tree.nodes
                       if node.type == "BSDF_PRINCIPLED")
    ground_bsdf.inputs["Base Color"].default_value = (0.055, 0.068, 0.085, 1.0)
    ground_bsdf.inputs["Roughness"].default_value = 0.88
    ground.data.materials.append(ground_material)

    target = (0.0, 1.20, 0.0)
    bpy.ops.object.camera_add(location=(4.8, 3.0, 4.6))
    camera = bpy.context.object
    camera.name = "LD_Cattle_Studio_Camera"
    camera.data.lens = 45
    aim_at(camera, target)
    scene.camera = camera

    add_studio_area_light("LD_Key_Light", (4.5, 5.5, 3.5), target, 1800, 4.0)
    add_studio_area_light("LD_Fill_Light", (-4.0, 3.2, 2.0), target, 950, 5.0)
    add_studio_area_light("LD_Rim_Light", (0.5, 4.0, -4.5), target, 1500, 3.0)

    world = scene.world
    if world is None:
        world = bpy.data.worlds.new("LD_Studio_World")
        scene.world = world
    world.use_nodes = True
    background = next(node for node in world.node_tree.nodes
                      if node.type == "BACKGROUND")
    background.inputs["Color"].default_value = (0.11, 0.13, 0.16, 1.0)
    background.inputs["Strength"].default_value = 0.42

    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.render.film_transparent = False
    scene.view_settings.view_transform = "AgX"
    scene.camera.data.dof.use_dof = False
    scene.render.filepath = str(preview_path)
    preview_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.render.render(write_still=True)

    return {
        "path": str(preview_path),
        "sha256": sha256(preview_path),
        "bytes": preview_path.stat().st_size,
        "resolution": [scene.render.resolution_x, scene.render.resolution_y],
        "render_engine": scene.render.engine,
        "animation_pose": idle_action.name,
        "source_lod": "LOD0",
        "texture_representation": "packed 8-bit PNG",
        "texture_conversion_count": len(preview_conversions),
    }


def normalize_root_to_ground(meshes):
    """Center evaluated geometry on X/Z and place its lowest point at local Y=0."""
    source_minimum, source_maximum, source_vertices = calculate_evaluated_world_bounds(meshes)
    diagnostics = mesh_transform_diagnostics(meshes)
    offset = Vector((
        -((source_minimum.x + source_maximum.x) * 0.5),
        -source_minimum.y,
        -((source_minimum.z + source_maximum.z) * 0.5),
    ))
    for obj in bpy.context.scene.objects:
        if obj.parent is None:
            obj.location += offset
    bpy.context.view_layer.update()
    final_minimum, final_maximum, final_vertices = calculate_evaluated_world_bounds(meshes)
    center_x = (final_minimum.x + final_maximum.x) * 0.5
    center_z = (final_minimum.z + final_maximum.z) * 0.5
    pivot_validation_passed = abs(final_minimum.y) <= 0.001 and abs(center_x) <= 0.001 and abs(center_z) <= 0.001
    return {
        "dimensions_m": [final_maximum.x - final_minimum.x, final_maximum.y - final_minimum.y, final_maximum.z - final_minimum.z],
        "source_bounds_min": list(source_minimum),
        "source_bounds_max": list(source_maximum),
        "root_offset_m": list(offset),
        "normalized_bounds_min": list(final_minimum),
        "normalized_bounds_max": list(final_maximum),
        "evaluated_vertex_count": final_vertices,
        "source_evaluated_vertex_count": source_vertices,
        "mesh_transforms_before_normalization": diagnostics,
        "ground_plane_y_after_offset": final_minimum.y,
        "center_x_after_offset": center_x,
        "center_z_after_offset": center_z,
        "pivot_validation_passed": pivot_validation_passed,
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
    canonical_dimensions = None
    for lod in ("LOD0", "LOD1", "LOD2"):
        source_path = source_dir / (lod.lower() + ".glb")
        meshes, armature, bones, actions, triangles, excluded_helpers = import_glb(source_path)
        pivot_report = normalize_root_to_ground(meshes)
        texture_report = optimize_textures_for_fbx(meshes, report_dir / "textures" / lod.lower())
        material_report = inspect_materials(meshes)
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
        dimensions = pivot_report["dimensions_m"]
        if canonical_dimensions is None:
            canonical_dimensions = dimensions
        bounds_delta = [abs(dimensions[index] - canonical_dimensions[index]) for index in range(3)]
        bounds_match_lod0 = max(bounds_delta) <= 0.05
        export_path = export_dir / OUTPUT_NAMES[lod]
        export_fbx(export_path, meshes, armature, include_animations=(lod == "LOD0"))
        lod_reports[lod] = {
            "triangle_count_imported": triangles,
            "pivot": pivot_report,
            "material_diagnostics": material_report,
            "texture_optimization": texture_report,
            "published_triangle_count": EXPECTED_TRIANGLES[lod],
            "triangle_count_matches_published": triangles == EXPECTED_TRIANGLES[lod],
            "bounds_delta_from_lod0_m": bounds_delta,
            "bounds_match_lod0": bounds_match_lod0,
            "excluded_helper_meshes": excluded_helpers,
            "armature_name": armature.name,
            "bone_count": len(bones),
            "action_names": actions,
            "export_path": str(export_path.relative_to(root)),
            "export_sha256": sha256(export_path),
            "export_bytes": export_path.stat().st_size,
        }

    preview_path = report_dir / "cattle_lod0_studio_preview.png"
    preview_report = render_studio_preview(source_dir / "lod0.glb", preview_path)
    preview_report["path"] = str(preview_path.relative_to(root))

    report = {
        "asset_id": "cattle-dairy-source-unassigned-v2",
        "preview": preview_report,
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
            "all_lods_have_materials": all(record["material_diagnostics"]["material_count"] > 0 for record in lod_reports.values()),
            "all_lods_have_principled_bsdf": all(record["material_diagnostics"]["all_have_principled_bsdf"] for record in lod_reports.values()),
            "all_lods_have_base_color_textures": all(record["material_diagnostics"]["base_color_texture_loaded_count"] > 0 for record in lod_reports.values()),
            "lod0_has_base_color_textures": lod_reports["LOD0"]["material_diagnostics"]["base_color_texture_count"] > 0,
            "lod0_has_normal_textures": lod_reports["LOD0"]["material_diagnostics"]["normal_texture_loaded_count"] > 0,
            "all_lods_centered_on_ground_origin": all(record["pivot"]["pivot_validation_passed"] for record in lod_reports.values()),
            "all_lods_match_lod0_bounds": all(record["bounds_match_lod0"] for record in lod_reports.values()),
            "all_lods_match_published_triangle_counts": all(record["triangle_count_matches_published"] for record in lod_reports.values()),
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
