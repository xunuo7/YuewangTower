"""Conservative static-model reduction, tested with Blender 4.5 LTS.

Run with ordinary Python (auto-launches Blender), or with Blender --background
--factory-startup --python Tools/blender_reduce.py -- <arguments>.
Outputs are review copies; Unity assets and .meta files are never replaced.
"""

from __future__ import annotations

import argparse
import copy
import hashlib
import json
import math
import os
from pathlib import Path
import re
import shutil
import subprocess
import struct
import sys
from datetime import datetime


def arguments(argv=None):
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("--input", required=True, type=Path, help="Static .glb/.gltf/.fbx/.obj")
    p.add_argument("--output-dir", type=Path, help="Default: project Logs/BlenderReduction/<name_timestamp>")
    p.add_argument("--blender", type=Path, help="Blender executable; otherwise PATH, BLENDER_PATH or Windows registry")
    p.add_argument("--ratios", type=float, nargs="+", default=[0.75, 0.5], help="Requested remaining triangle fractions")
    p.add_argument("--min-triangles", type=int, default=20000, help="Leave smaller mesh datablocks unchanged")
    p.add_argument("--include", help="Only reduce meshes with a matching object name (regular expression)")
    p.add_argument("--exclude", help="Object-name regular expression to leave unchanged")
    p.add_argument("--feature-angle", type=float, default=35.0, help="Protect edges sharper than this many degrees")
    p.add_argument("--protect", nargs="+", choices=["boundary", "sharp", "uv", "material", "none"],
                   default=["boundary", "sharp", "uv", "material"])
    p.add_argument("--max-error", type=float, default=0.002, help="Sampled surface distance / local bounding-box diagonal")
    p.add_argument("--samples", type=int, default=1000, help="Surface samples in each direction, per reduced mesh")
    p.add_argument("--retries", type=int, default=3, help="Retry at progressively higher remaining fractions")
    p.add_argument("--format", choices=["same", "glb", "fbx"], default="same")
    p.add_argument("--save-blend", action="store_true", help="Also save an editable, texture-packed reduced .blend")
    p.add_argument("--dry-run", action="store_true", help="Import and report only; do not decimate or export")
    p.add_argument("--allow-single-frame", action="store_true", help="Freeze constant single-frame object actions; still reject rigs, drivers, NLA and multi-frame actions")
    p.add_argument("--texture-remap", action="append", default=[], metavar="OLD_FILENAME=EXISTING_PATH",
                   help="Explicit verified image-path replacement, repeatable; does not modify the input file")
    p.add_argument("--drop-missing-texture", action="append", default=[], metavar="FILENAME",
                   help="Explicitly remove an unavailable image node after verifying the current material already has no such texture")
    a = p.parse_args(argv)
    if not a.input.is_file() or a.input.suffix.lower() not in {".glb", ".gltf", ".fbx", ".obj"}:
        p.error("--input must be an existing GLB, glTF, FBX or OBJ")
    if any(not 0 < r < 1 for r in a.ratios) or len(set(a.ratios)) != len(a.ratios):
        p.error("--ratios must be distinct numbers strictly between 0 and 1")
    if (a.min_triangles < 0 or not 0 < a.feature_angle <= 180
            or not math.isfinite(a.max_error) or a.max_error <= 0 or a.samples < 100 or a.retries < 0):
        p.error("Invalid threshold, angle, error, samples or retries")
    if "none" in a.protect and len(a.protect) != 1:
        p.error("--protect none cannot be combined with other protection types")
    for pattern in (a.include, a.exclude):
        if pattern:
            try:
                re.compile(pattern)
            except re.error as exc:
                p.error(str(exc))
    a.input = a.input.resolve()
    a.texture_remaps = {}
    for entry in a.texture_remap:
        old, separator, new = entry.partition("=")
        if not separator or not old or old in a.texture_remaps or not Path(new).is_file():
            p.error("Each --texture-remap needs a unique old filename and an existing replacement path")
        a.texture_remaps[old] = str(Path(new).resolve())
    if a.output_dir is None:
        tag = datetime.now().strftime("%Y%m%d-%H%M%S-%f")
        a.output_dir = Path(__file__).resolve().parent.parent / "Logs" / "BlenderReduction" / f"{a.input.stem}_{tag}"
    a.output_dir = a.output_dir.resolve()
    return a


def find_blender(explicit):
    candidates = [explicit, os.environ.get("BLENDER_PATH"), shutil.which("blender")]
    if sys.platform == "win32":
        import winreg
        for hive in (winreg.HKEY_LOCAL_MACHINE, winreg.HKEY_CURRENT_USER):
            for branch in (r"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                           r"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"):
                try:
                    with winreg.OpenKey(hive, branch) as parent:
                        for i in range(winreg.QueryInfoKey(parent)[0]):
                            try:
                                with winreg.OpenKey(parent, winreg.EnumKey(parent, i)) as key:
                                    name = winreg.QueryValueEx(key, "DisplayName")[0]
                                    if name.lower() == "blender":
                                        candidates.append(Path(winreg.QueryValueEx(key, "InstallLocation")[0]) / "blender.exe")
                            except OSError:
                                continue
                except OSError:
                    continue
    for candidate in candidates:
        if candidate and Path(candidate).is_file():
            return str(Path(candidate).resolve())
    raise RuntimeError("Blender not found. Supply --blender <path to blender.exe>.")


def launch(a):
    argv = sys.argv[1:]
    command = [find_blender(a.blender), "--background", "--factory-startup", "--disable-autoexec",
               "--python-exit-code", "1", "--python", str(Path(__file__).resolve()), "--", *argv]
    # Pass the already chosen directory so parent and child use the same run folder.
    if "--output-dir" not in argv:
        command += ["--output-dir", str(a.output_dir)]
    # Keep Chinese filenames readable in the child pipe; tolerate native Blender
    # messages that use a different encoding from embedded Python on Windows.
    environment = dict(os.environ, PYTHONIOENCODING="utf-8", PYTHONUTF8="1")
    options = {"env": environment}
    if sys.platform == "win32":
        options["creationflags"] = subprocess.CREATE_NO_WINDOW
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(errors="replace")
    with subprocess.Popen(command, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
                          text=True, encoding="utf-8", errors="replace", **options) as process:
        for line in process.stdout:
            print(line, end="", flush=True)
        return process.wait()


def triangle_count(mesh):
    import numpy as np
    sizes = np.empty(len(mesh.polygons), dtype=np.int32)
    mesh.polygons.foreach_get("loop_total", sizes)
    return int(np.maximum(sizes - 2, 0).sum())


def protected_vertices(mesh, protect, angle):
    """Lock seam/feature endpoints; collapse-mode 'delimit' alone does NOT do this."""
    import numpy as np
    locked = np.zeros(len(mesh.vertices), dtype=bool)
    if "none" in protect or not mesh.polygons:
        return locked
    edge_count, loop_count = len(mesh.edges), len(mesh.loops)
    edge_ids = np.empty(loop_count, dtype=np.int32)
    mesh.loops.foreach_get("edge_index", edge_ids)
    counts = np.bincount(edge_ids, minlength=edge_count)
    edge_lock = np.zeros(edge_count, dtype=bool)
    if "boundary" in protect:
        edge_lock |= counts != 2  # Includes open, loose and non-manifold edges.
    pairs = np.flatnonzero(counts == 2)
    order = np.argsort(edge_ids, kind="stable")
    starts = np.cumsum(counts) - counts
    left, right = order[starts[pairs]], order[starts[pairs] + 1]
    sizes = np.empty(len(mesh.polygons), dtype=np.int32)
    mesh.polygons.foreach_get("loop_total", sizes)
    faces = np.repeat(np.arange(len(sizes), dtype=np.int32), sizes)
    if "material" in protect:
        materials = np.empty(len(sizes), dtype=np.int32)
        mesh.polygons.foreach_get("material_index", materials)
        edge_lock[pairs] |= materials[faces[left]] != materials[faces[right]]
    if "sharp" in protect:
        normals = np.empty(len(sizes) * 3, dtype=np.float32)
        mesh.polygons.foreach_get("normal", normals)
        normals = normals.reshape(-1, 3)
        dots = np.einsum("ij,ij->i", normals[faces[left]], normals[faces[right]])
        edge_lock[pairs] |= dots < math.cos(math.radians(angle))
        sharp = mesh.attributes.get("sharp_edge")
        if sharp:
            marked = np.empty(edge_count, dtype=bool)
            sharp.data.foreach_get("value", marked)
            edge_lock |= marked
    if "uv" in protect and mesh.uv_layers:
        vertex_ids = np.empty(loop_count, dtype=np.int32)
        mesh.loops.foreach_get("vertex_index", vertex_ids)
        next_loop = np.arange(loop_count, dtype=np.int32) + 1
        ends = np.cumsum(sizes) - 1
        next_loop[ends] = np.cumsum(sizes) - sizes
        aligned = vertex_ids[left] == vertex_ids[right]
        other_start = np.where(aligned, right, next_loop[right])
        other_end = np.where(aligned, next_loop[right], right)
        for layer in mesh.uv_layers:
            uv = np.empty(loop_count * 2, dtype=np.float32)
            layer.data.foreach_get("uv", uv)
            uv = uv.reshape(-1, 2)
            different = (np.abs(uv[left] - uv[other_start]).max(axis=1) > 1e-5)
            different |= (np.abs(uv[next_loop[left]] - uv[other_end]).max(axis=1) > 1e-5)
            edge_lock[pairs] |= different
    endpoints = np.empty(edge_count * 2, dtype=np.int32)
    mesh.edges.foreach_get("vertices", endpoints)
    locked[endpoints.reshape(-1, 2)[edge_lock].reshape(-1)] = True
    return locked


def sample_points(mesh, count):
    from mathutils import Vector
    points = []
    for collection, field in ((mesh.vertices, "co"), (mesh.polygons, "center")):
        n = min(len(collection), max(1, count // 2))
        for i in range(n):
            points.append(Vector(getattr(collection[min(i * len(collection) // n, len(collection) - 1)], field)))
    return points


def sampled_error(work, original, candidate, samples):
    """Bidirectional sampled point-to-surface distance, not a Hausdorff guarantee."""
    from mathutils.bvhtree import BVHTree
    import bpy
    original_points = sample_points(original, samples)
    candidate_points = sample_points(candidate, samples)
    distances = []
    for target, points in ((original, candidate_points), (candidate, original_points)):
        work.data = target
        bpy.context.view_layer.update()
        tree = BVHTree.FromObject(work, bpy.context.evaluated_depsgraph_get(), deform=False)
        for point in points:
            hit = tree.find_nearest(point)
            if hit[0] is None:
                raise RuntimeError("Could not sample mesh surface")
            distances.append(hit[3])
        del tree
    work.data = candidate
    return max(distances, default=0.0)


def reduce_mesh(original, users, ratio, a):
    import bpy
    import numpy as np
    before = triangle_count(original)
    row = {"objects": [o.name for o in users], "mesh": original.name, "before": before, "after": before,
           "requested_ratio": ratio, "uv_layers": [uv.name for uv in original.uv_layers],
           "materials": [m.name if m else None for m in original.materials]}
    matches = any((not a.include or re.search(a.include, o.name)) for o in users)
    excluded = any(a.exclude and re.search(a.exclude, o.name) for o in users)
    if before < a.min_triangles or not matches or excluded:
        row["status"] = "unchanged_small_or_filtered"
        return row
    if original.shape_keys or any(o.modifiers or o.vertex_groups for o in users):
        row["status"] = "unchanged_rig_shape_keys_or_modifiers"
        return row
    locked = protected_vertices(original, set(a.protect), a.feature_angle)
    row["protected_vertices"] = int(locked.sum())
    if locked.all():
        row["status"] = "unchanged_all_vertices_protected"
        return row
    coordinates = np.empty(len(original.vertices) * 3, dtype=np.float32)
    original.vertices.foreach_get("co", coordinates)
    coordinates = coordinates.reshape(-1, 3)
    diagonal = float(np.linalg.norm(coordinates.max(axis=0) - coordinates.min(axis=0)))
    del coordinates
    row["attempts"] = []
    trial_ratio = ratio
    for _ in range(a.retries + 1):
        work = bpy.data.objects.new("__reduction_work__", original.copy())
        bpy.context.scene.collection.objects.link(work)
        candidate = work.data
        try:
            group = work.vertex_groups.new(name="__eligible_for_reduction__")
            group.add(list(range(len(candidate.vertices))), 1.0, "REPLACE")
            protected = locked.nonzero()[0].tolist()
            if protected:
                # Blender's collapse implementation will not collapse edges touching zero-weight vertices.
                group.add(protected, 0.0, "REPLACE")
            mod = work.modifiers.new("Conservative reduction", "DECIMATE")
            mod.decimate_type = "COLLAPSE"
            mod.ratio = trial_ratio
            mod.use_collapse_triangulate = True
            mod.vertex_group = group.name
            mod.vertex_group_factor = 1.0
            group_name = group.name
            bpy.context.view_layer.update()
            graph = bpy.context.evaluated_depsgraph_get()
            evaluated = work.evaluated_get(graph)
            reduced = bpy.data.meshes.new_from_object(evaluated, preserve_all_data_layers=True, depsgraph=graph)
            work.modifiers.clear()
            work.data = reduced
            bpy.data.meshes.remove(candidate)
            candidate = reduced
            helper_group = work.vertex_groups.get(group_name)
            if helper_group is not None:
                work.vertex_groups.remove(helper_group)
            after = triangle_count(candidate)
            same_uv = [uv.name for uv in candidate.uv_layers] == row["uv_layers"]
            same_materials = [m.name if m else None for m in candidate.materials] == row["materials"]
            error = sampled_error(work, original, candidate, a.samples) / max(diagonal, 1e-12)
            accepted = same_uv and same_materials and 0 < after < before and error <= a.max_error
            row["attempts"].append({"ratio": trial_ratio, "triangles": after, "sampled_error_relative": error,
                                    "uv_layers_match": same_uv, "material_slots_match": same_materials, "accepted": accepted})
            if accepted:
                mesh_name = original.name
                for obj in users:
                    obj.data = candidate
                row.update(status="reduced", after=after, achieved_ratio=after / before,
                           sampled_error_relative=error, accepted_modifier_ratio=trial_ratio)
                bpy.data.objects.remove(work, do_unlink=True)
                work = None
                if original.users == 0:
                    bpy.data.meshes.remove(original)
                candidate.name = mesh_name
                return row
        finally:
            if work is not None and work.name in bpy.data.objects:
                bpy.data.objects.remove(work, do_unlink=True)
            if candidate.users == 0:
                bpy.data.meshes.remove(candidate)
        trial_ratio = math.sqrt(trial_ratio)
    row["status"] = "unchanged_no_acceptable_reduction"
    return row


def import_model(path, allow_single_frame=False, texture_remaps=None, drop_missing_textures=()):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if path.suffix.lower() in {".glb", ".gltf"}:
        bpy.ops.import_scene.gltf(filepath=str(path), import_pack_images=True, merge_vertices=False,
                                  import_shading="NORMALS", import_merge_material_slots=False)
    elif path.suffix.lower() == ".fbx":
        bpy.ops.import_scene.fbx(filepath=str(path), use_custom_normals=True, use_image_search=True)
    else:
        bpy.ops.wm.obj_import(filepath=str(path))
    for obj in bpy.context.scene.objects:
        if obj.type == "ARMATURE":
            raise RuntimeError("Armatures require a separate workflow: " + obj.name)
        animation = obj.animation_data
        if not animation:
            continue
        action = animation.action
        if animation.drivers or animation.nla_tracks:
            raise RuntimeError("Drivers/NLA require a separate workflow: " + obj.name)
        if action:
            if not allow_single_frame or abs(action.frame_range[1] - action.frame_range[0]) > 1e-6:
                raise RuntimeError("Object action requires --allow-single-frame (constant actions only): " + obj.name)
            # FBX can contain a single pose key on an otherwise static prop.
            # Refuse procedural modifiers that could animate even a one-frame action.
            if any(curve.modifiers for curve in action.fcurves):
                raise RuntimeError("Action modifiers require a separate workflow: " + obj.name)
            bpy.context.scene.frame_set(int(action.frame_range[0]))
    remapped = set()
    for image in bpy.data.images:
        old = Path(bpy.path.abspath(image.filepath)).name
        if old in (texture_remaps or {}):
            image.filepath = texture_remaps[old]
            image.reload()
            remapped.add(old)
    if remapped != set(texture_remaps or {}):
        raise RuntimeError("Texture remap did not match an imported image: " + repr(set(texture_remaps or {}) - remapped))
    dropped = set()
    for image in list(bpy.data.images):
        old = Path(bpy.path.abspath(image.filepath)).name
        if old not in drop_missing_textures:
            continue
        if image.packed_file or Path(bpy.path.abspath(image.filepath)).is_file():
            raise RuntimeError("Refusing to drop an existing image: " + old)
        for material in bpy.data.materials:
            if material.use_nodes:
                for node in list(material.node_tree.nodes):
                    if node.type == "TEX_IMAGE" and node.image == image:
                        material.node_tree.nodes.remove(node)
        if image.users:
            raise RuntimeError("Missing image has non-material users: " + old)
        bpy.data.images.remove(image)
        dropped.add(old)
    if dropped != set(drop_missing_textures):
        raise RuntimeError("Requested missing-image removal did not match: " + repr(set(drop_missing_textures) - dropped))
    missing = []
    for image in bpy.data.images:
        if image.source == "FILE" and not image.packed_file and image.filepath:
            if not Path(bpy.path.abspath(image.filepath)).is_file():
                missing.append(image.filepath)
    if missing:
        raise RuntimeError("Missing textures; resolve paths before reducing: " + repr(missing))


def preserve_glb_materials(source, output):
    """Restore source GLB material names/settings after verifying visual identity.

    Blender requires unique material names; glTF does not. Match by PBR content,
    not names, so duplicate names and image-name suffixes remain valid in Unity.
    The model's geometry buffer is left byte-for-byte as exported by Blender.
    """
    def read(path):
        with path.open("rb") as stream:
            header = stream.read(20)
            if len(header) != 20 or header[:4] != b"glTF" or header[16:20] != b"JSON":
                raise RuntimeError("Expected GLB 2 JSON chunk")
            length = struct.unpack_from("<I", header, 12)[0]
            document = json.loads(stream.read(length))
            binary_header = stream.read(8)
            if len(binary_header) != 8 or binary_header[4:] != b"BIN\0":
                raise RuntimeError("Expected embedded GLB binary chunk")
            base = stream.tell()
            hashes = []
            for image in document.get("images", []):
                if "bufferView" not in image:
                    raise RuntimeError("Material preservation requires embedded images")
                view = document["bufferViews"][image["bufferView"]]
                stream.seek(base + view.get("byteOffset", 0))
                hashes.append(hashlib.sha256(stream.read(view["byteLength"])).hexdigest())
            return document, hashes, 20 + length

    original, source_hashes, _ = read(source)
    exported, output_hashes, tail_start = read(output)
    if sorted(source_hashes) != sorted(output_hashes):
        raise RuntimeError("Embedded image content/count changed; exported GLB needs manual review")

    def signature(material, document, hashes):
        value = copy.deepcopy(material)
        value.pop("name", None)
        value.pop("extras", None)
        pbr = value.setdefault("pbrMetallicRoughness", {})
        for key, default in {"baseColorFactor": [1, 1, 1, 1], "metallicFactor": 1, "roughnessFactor": 1}.items():
            pbr.setdefault(key, default)
        for key, default in {"doubleSided": False, "alphaMode": "OPAQUE", "emissiveFactor": [0, 0, 0]}.items():
            value.setdefault(key, default)
        def normalize(item):
            if isinstance(item, dict):
                for key, child in item.items():
                    if "texture" in key.lower() and isinstance(child, dict) and "index" in child:
                        texture = document["textures"][child.pop("index")]
                        child["image_sha256"] = hashes[texture["source"]]
                        child.setdefault("texCoord", 0)
                        if key == "normalTexture": child.setdefault("scale", 1)
                        if key == "occlusionTexture": child.setdefault("strength", 1)
                return {key: normalize(child) for key, child in item.items()}
            if isinstance(item, list): return [normalize(child) for child in item]
            if isinstance(item, (int, float)) and not isinstance(item, bool): return round(item, 6)
            return item
        return normalize(value)

    unused = list(range(len(original.get("materials", []))))
    material_map = {}
    signatures = [signature(m, original, source_hashes) for m in original.get("materials", [])]
    for index, material in enumerate(exported.get("materials", [])):
        target = signature(material, exported, output_hashes)
        match = next((i for i in unused if signatures[i] == target), None)
        if match is None:
            raise RuntimeError("Material changed during GLB roundtrip: " + material.get("name", str(index)))
        material_map[index] = match
        unused.remove(match)
    if unused:
        raise RuntimeError("Source material slots were lost during export")
    for mesh in exported.get("meshes", []):
        for primitive in mesh["primitives"]:
            if "material" in primitive: primitive["material"] = material_map[primitive["material"]]
    available = list(range(len(output_hashes)))
    images = []
    for image, digest in zip(original.get("images", []), source_hashes):
        index = next(i for i in available if output_hashes[i] == digest)
        available.remove(index)
        restored = copy.deepcopy(image)
        restored["bufferView"] = exported["images"][index]["bufferView"]
        images.append(restored)
    exported["images"] = images
    for key in ("materials", "textures", "samplers"):
        if key in original: exported[key] = original[key]
        else: exported.pop(key, None)
    # Keep extension declarations needed by restored material/texture descriptors.
    for key in ("extensionsUsed", "extensionsRequired"):
        if key in original:
            exported[key] = sorted(set(exported.get(key, [])) | set(original[key]))
    encoded = json.dumps(exported, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    encoded += b" " * (-len(encoded) % 4)
    with output.open("rb") as stream:
        stream.seek(tail_start)
        binary_tail = stream.read()
    with output.open("wb") as stream:
        stream.write(struct.pack("<4sII", b"glTF", 2, 20 + len(encoded) + len(binary_tail)))
        stream.write(struct.pack("<I4s", len(encoded), b"JSON"))
        stream.write(encoded)
        stream.write(binary_tail)
    return {"source_material_count": len(signatures), "source_image_count": len(images),
            "embedded_image_bytes_unchanged": True, "source_names_materials_samplers_restored": True}


def export_model(path):
    import bpy
    if path.suffix == ".glb":
        bpy.ops.export_scene.gltf(filepath=str(path), check_existing=False, export_format="GLB",
            export_texcoords=True, export_normals=True, export_tangents=True, export_materials="EXPORT",
            export_animations=False, export_skins=False, export_morph=False, export_apply=False,
            export_cameras=True, export_lights=True, export_extras=True, export_yup=True,
            export_hierarchy_flatten_objs=False, export_draco_mesh_compression_enable=False)
    else:
        bpy.ops.export_scene.fbx(filepath=str(path), check_existing=False,
            use_mesh_modifiers=False, use_triangles=True, mesh_smooth_type="OFF",
            add_leaf_bones=False, bake_anim=False, path_mode="COPY", embed_textures=True,
            axis_forward="-Z", axis_up="Y", apply_unit_scale=True, bake_space_transform=False)


def process(a):
    import bpy
    if not bpy.app.background:
        raise RuntimeError("Use background/factory-startup mode; this script imports into a fresh scene.")
    if bpy.app.version < (4, 5, 0):
        raise RuntimeError("Blender 4.5 or later is required; verified version: 4.5.2 LTS.")
    extension = ".fbx" if a.format == "fbx" or (a.format == "same" and a.input.suffix.lower() == ".fbx") else ".glb"
    jobs = [(ratio, a.output_dir / f"{a.input.stem}_keep{ratio!r}".replace(".", "p")) for ratio in a.ratios]
    # Verify every output name before importing or exporting; no overwrite option by design.
    for _, stem in jobs:
        for suffix in (extension, ".json", ".blend"):
            target = Path(str(stem) + suffix)
            if target == a.input or target.exists():
                raise FileExistsError(f"Output already exists or matches source: {target}")
    a.output_dir.mkdir(parents=True, exist_ok=True)
    for ratio, stem in jobs:
        import_model(a.input, a.allow_single_frame, a.texture_remaps, a.drop_missing_texture)
        objects = list(bpy.context.scene.objects)
        layout = {o.name: (o.parent.name if o.parent else None, tuple(v for row in o.matrix_world for v in row)) for o in objects}
        groups = {}
        for obj in objects:
            if obj.type == "MESH":
                groups.setdefault(obj.data, []).append(obj)
        before_unique = sum(triangle_count(mesh) for mesh in groups)
        before_instances = sum(triangle_count(mesh) * len(users) for mesh, users in groups.items())
        report = {"input": str(a.input), "blender": bpy.app.version_string, "dry_run": a.dry_run,
                  "requested_ratio": ratio, "protect": a.protect, "max_error_relative": a.max_error,
                  "feature_angle": a.feature_angle, "min_triangles": a.min_triangles,
                  "include": a.include, "exclude": a.exclude, "retries": a.retries,
                  "allow_single_frame": a.allow_single_frame, "texture_remaps": a.texture_remaps,
                  "explicitly_dropped_missing_images": a.drop_missing_texture,
                  "samples_per_direction": a.samples, "before_unique_triangles": before_unique,
                  "before_instance_triangles": before_instances, "meshes": [],
                  "limitations": ["Sampled distance is not a silhouette, texture-distortion or pixel-identity guarantee.",
                                   "Local mesh-space error; inspect non-uniformly scaled instances separately.",
                                   "Unity subasset fileIDs/material overrides can change after model re-export."]}
        for mesh, users in groups.items():
            if a.dry_run:
                row = {"mesh": mesh.name, "objects": [o.name for o in users], "before": triangle_count(mesh), "status": "audit_only"}
            else:
                row = reduce_mesh(mesh, users, ratio, a)
            report["meshes"].append(row)
            print("REDUCTION", json.dumps(row, ensure_ascii=False), flush=True)
        current_layout = {o.name: (o.parent.name if o.parent else None, tuple(v for row in o.matrix_world for v in row)) for o in bpy.context.scene.objects}
        if current_layout != layout:
            raise RuntimeError("Unexpected object-name, parent or transform change; export cancelled.")
        meshes = {o.data for o in objects if o.type == "MESH"}
        report["after_unique_triangles"] = sum(triangle_count(m) for m in meshes)
        report["after_instance_triangles"] = sum(triangle_count(o.data) for o in objects if o.type == "MESH")
        if not a.dry_run:
            output = Path(str(stem) + extension)
            export_model(output)
            if a.input.suffix.lower() == ".glb" and output.suffix == ".glb":
                report["glb_material_preservation"] = preserve_glb_materials(a.input, output)
            report["output"] = str(output)
            if a.save_blend:
                bpy.ops.file.pack_all()
                bpy.ops.wm.save_as_mainfile(filepath=str(stem) + ".blend", check_existing=False)
        with Path(str(stem) + ".json").open("x", encoding="utf-8") as stream:
            json.dump(report, stream, ensure_ascii=False, indent=2)
        print("COMPLETE", str(stem), flush=True)


def main():
    try:
        import bpy  # noqa: F401
    except ImportError:
        return launch(arguments())
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    process(arguments(argv))
    return 0


if __name__ == "__main__":
    exit_code = main()
    # Blender treats even SystemExit(0) as a Python error with --python-exit-code.
    if exit_code:
        raise SystemExit(exit_code)
