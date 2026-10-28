"""Chapter 5's lighter poppies, cut down from the Tripo poppy (ART-184, 662 triangles) for the field
away from the road and the story spots (the commander, 2026-10-28: the field was 1.42 M vertices,
too heavy for the web): SM_Poppy_LOD1, about 200 triangles (7-20 m: the petals' outline kept), and
SM_Poppy_LOD2, about 64 (past 20 m). Same UVs, so they share T_Poppy_BaseColor.png; same origin
(its base's centre), size and axes as SM_Poppy.fbx, which they are read from and written next to.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/poppy_lod.py -- --root D:/GameDev/YellowBrickRoad
"""
import os
import sys

import bpy

LEVELS = {"SM_Poppy_LOD1": 200, "SM_Poppy_LOD2": 64}


def build(root):
    for name, target in LEVELS.items():
        build_level(root, name, target)


def build_level(root, name, target_tris):
    folder = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Ch5")
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, "SM_Poppy.fbx"))
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    plant = bpy.context.view_layer.objects.active
    plant.name = name
    plant.data.name = name

    def tris(o):
        return sum(len(p.vertices) - 2 for p in o.data.polygons)

    # Bake the import's axis turn into the mesh, so the export below turns it back exactly once.
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    print(f"[poppy_lod] imported {plant.dimensions.x:.2f} x {plant.dimensions.y:.2f} x {plant.dimensions.z:.2f} m, rot {tuple(plant.rotation_euler)}")
    height = plant.dimensions.z
    before = tris(plant)
    # Collapse keeps the UVs; triangulate first so the ratio counts triangles.
    tri = plant.modifiers.new("Tri", "TRIANGULATE")
    bpy.ops.object.modifier_apply(modifier=tri.name)
    dec = plant.modifiers.new("Decimate", "DECIMATE")
    dec.decimate_type = "COLLAPSE"
    dec.use_collapse_triangulate = True
    dec.ratio = min(1.0, target_tris / max(1, tris(plant)))
    bpy.ops.object.modifier_apply(modifier=dec.name)
    after = tris(plant)
    # Collapse eats the thin stem's foot and the petal tips: stand it back on its origin at its old height.
    zs = [v.co.z for v in plant.data.vertices]
    lo, hi = min(zs), max(zs)
    k = height / (hi - lo)
    for v in plant.data.vertices:
        v.co.x *= k
        v.co.y *= k
        v.co.z = (v.co.z - lo) * k

    # The import's own axis and unit conversion is undone by the same export settings as SM_Poppy.
    out = os.path.join(folder, f"{name}.fbx")
    bpy.ops.export_scene.fbx(
        filepath=out, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    dims = plant.dimensions
    print(f"[poppy_lod] {before} -> {after} tris, {dims.x:.2f} x {dims.y:.2f} x {dims.z:.2f} m, uv layers {len(plant.data.uv_layers)} -> {out}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
