"""The forest floor's own pieces (2026-10-29, commander): ferns, fallen logs with moss, a mossy stump, shrubs,
mushrooms and a mossy rock, all CC0 Quaternius (SourceArt/free_assets_forest_undergrowth, README there). Each is
joined into one mesh, sized to a given height, origin at the base centre, its materials renamed UG_<name> so they
never clash with the trees' or the prairie's, and exported with the project's FBX settings (-Z forward, Y up) to
Art/Environment/Forest/Undergrowth/SM_UG_<Name>.fbx. Unity's YBR/Setup/8. Import Forest Undergrowth (ForestUndergrowthArt.cs)
builds the UG_ materials and remaps them.

  blender -b --factory-startup --python SourceArt/blender/build/forest_undergrowth.py -- --root D:/GameDev/YellowBrickRoad
"""
import os
import shutil
import sys

import bpy
from mathutils import Vector

PIECES = {
    # name: (source file, height in metres, triangle cap or None)
    "Fern": ("Fern_1.fbx", 0.7, None),                    # a broad clump, about 2.3 m across
    "GroundLeaves": ("Plant_7_Big.fbx", 0.25, None),      # low broad leaves between the ferns
    "BroadPlant": ("Plant_1_Big.fbx", 0.9, None),         # a leafy knee-high plant
    "Shrub": ("Bush_Common.fbx", 1.1, None),
    "Log_Moss": ("WoodLog_Moss.glb", 0.6, None),          # a fallen trunk with moss and little mushrooms, about 2.3 m long
    "Log": ("WoodLog.glb", 0.7, None),                    # a bare fallen trunk, about 2.4 m long
    "Stump_Moss": ("TreeStump_Moss.glb", 0.55, None),     # a cut stump with roots and a moss cap
    "Mushroom": ("Mushroom_Common.fbx", 0.2, None),
    "Mushroom_Shelf": ("Mushroom_Laetiporus.fbx", 0.35, 1200),   # bracket fungus for logs and trunks, decimated from 3.2k
    "Rock_Moss": ("Rock_Moss.glb", 0.6, None),
}


def build(root):
    src_dir = os.path.join(root, "SourceArt", "free_assets_forest_undergrowth")
    out = os.path.join(root, "Assets", "_Project", "Art", "Environment", "Forest", "Undergrowth")
    os.makedirs(os.path.join(out, "Textures"), exist_ok=True)
    for f in os.listdir(os.path.join(src_dir, "textures")):
        shutil.copyfile(os.path.join(src_dir, "textures", f), os.path.join(out, "Textures", f))
    for name, (source, height, cap) in PIECES.items():
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path = os.path.join(src_dir, "source", source)
        if path.endswith(".glb"):
            bpy.ops.import_scene.gltf(filepath=path)
        else:
            bpy.ops.import_scene.fbx(filepath=path)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        for o in [o for o in bpy.data.objects if o.type != "MESH"]:
            bpy.data.objects.remove(o)
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        if len(meshes) > 1:
            bpy.ops.object.join()
        body = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if cap:
            tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
            if tris > cap:
                mod = body.modifiers.new("decimate", "DECIMATE")
                mod.ratio = cap / tris
                bpy.ops.object.modifier_apply(modifier=mod.name)
        cs = [v.co for v in body.data.vertices]
        lo = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
        hi = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
        scale = height / (hi.z - lo.z)
        base = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
        for v in body.data.vertices:
            v.co = (v.co - base) * scale
        body.name = body.data.name = f"SM_UG_{name}"
        for m in body.data.materials:
            if m and not m.name.startswith("UG_"):
                m.name = "UG_" + m.name.split(".")[0]
        # Plant_7's leaves sit on the atlas's purple swatch; it gets the green copy (Leaves_Green.png).
        if name == "GroundLeaves":
            body.data.materials[0].name = "UG_GroundLeaves"
        tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(out, f"SM_UG_{name}.fbx"), use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
        size = (hi - lo) * scale
        print(f"[undergrowth] {name}: {tris} tris, {size.x:.2f} x {size.y:.2f} x {size.z:.2f} m, "
              f"materials {[m.name for m in body.data.materials if m]}")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
