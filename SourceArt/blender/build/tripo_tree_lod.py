"""Chapter 1's four trees from Tripo (ART-188, HD Model H3.1 from the GPT front view, lighting removed, PBR):
one FBX per tree with three LODs, which Unity's importer groups into a LODGroup by their _LOD0/1/2 names.

- Sized to a height in metres; origin at the centre of the trunk's base (the trunk's lowest 5 % of height,
  so a spreading crown doesn't pull the pivot off the trunk), foot on the ground.
- LOD0 <= 8000, LOD1 <= 1500, LOD2 <= 300 triangles, by Decimate (collapse) from Tripo's ~38k; UVs kept, so all
  three share the one material and texture.
- Exported with the project's FBX settings (-Z forward, Y up) next to T_Tree_<Name>_BaseColor.png and
  _Normal.png (Tripo's maps, converted from JPEG with --to-png outside Blender).

  blender -b --factory-startup --python SourceArt/blender/build/tripo_tree_lod.py -- --root D:/GameDev/YellowBrickRoad
  uv run --no-project --with pillow python SourceArt/blender/build/tripo_tree_lod.py --to-png D:/GameDev/YellowBrickRoad
"""
import os
import shutil
import sys

try:
    import bpy
    from mathutils import Vector
except ImportError:   # --to-png runs outside Blender
    bpy = None

TREES = {
    # name: (Tripo folder, height in metres)
    "Fruit": ("tree_fruit", 5.5),    # the big apple tree the birds sit in (ART-136 top left)
    "Round": ("tree_round", 8.0),    # Oz's ordinary broadleaf
    "Birch": ("tree_birch", 9.0),
    "Pine": ("tree_pine", 10.0),
}
LODS = (8000, 1500, 300)
OUT = os.path.join("Assets", "_Project", "Art", "Environment", "Ch1")


def tris(obj):
    return sum(len(p.vertices) - 2 for p in obj.data.polygons)


def collapse(obj, limit):
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.decimate_type = "COLLAPSE"
    mod.ratio = min(1.0, limit / tris(obj) * 0.95)
    mod.use_collapse_triangulate = True
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def reduce(lod, body, limit, height):
    """Collapse passes down to `limit`; Tripo's leaves are hundreds of separate islands that collapse can't merge,
    so a far LOD that stays over is voxel-remeshed into one closed crown and trunk first (the texture comes back
    by copying UVs from the full mesh, nearest face)."""
    for _ in range(6):
        if tris(lod) <= limit:
            return
        collapse(lod, limit)
    if tris(lod) <= limit:
        return
    mod = lod.modifiers.new("Remesh", "REMESH")
    mod.mode = "VOXEL"
    mod.voxel_size = height / (25 if limit < 1000 else 60)
    bpy.context.view_layer.objects.active = lod
    bpy.ops.object.modifier_apply(modifier=mod.name)
    for _ in range(6):
        if tris(lod) <= limit:
            break
        collapse(lod, limit)
    if not lod.data.uv_layers:
        lod.data.uv_layers.new(name=body.data.uv_layers[0].name)
    tr = lod.modifiers.new("UV", "DATA_TRANSFER")
    tr.object = body
    tr.use_loop_data = True
    tr.data_types_loops = {"UV"}
    tr.loop_mapping = "POLYINTERP_NEAREST"
    bpy.context.view_layer.objects.active = lod
    bpy.ops.object.modifier_apply(modifier=tr.name)
    bpy.ops.object.shade_smooth()


def build(root, only=None):
    for name, (folder, height) in TREES.items():
        if only and name not in only:
            continue
        stem = f"{folder}_tripo_h31_v1"
        src = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbx")
        if not os.path.isfile(src):
            print(f"[tree] {name}: no {src}, skipped")
            continue
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=src)
        meshes = [o for o in bpy.data.objects if o.type == "MESH"]
        bpy.ops.object.select_all(action="DESELECT")
        for o in meshes:
            o.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
        if len(meshes) > 1:
            bpy.ops.object.join()
        body = bpy.context.view_layer.objects.active
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        for o in [o for o in bpy.data.objects if o.type != "MESH"]:
            bpy.data.objects.remove(o)
        cs = [v.co for v in body.data.vertices]
        lo_z = min(c.z for c in cs)
        hi_z = max(c.z for c in cs)
        scale = height / (hi_z - lo_z)
        foot = [c for c in cs if c.z < lo_z + 0.05 * (hi_z - lo_z)]
        base = Vector(((min(c.x for c in foot) + max(c.x for c in foot)) / 2,
                       (min(c.y for c in foot) + max(c.y for c in foot)) / 2, lo_z))
        for v in body.data.vertices:
            v.co = (v.co - base) * scale
        bpy.ops.object.shade_smooth()
        for m in body.data.materials:
            m.name = f"M_Tree_{name}"

        lods = []
        for i, limit in enumerate(LODS):
            lod = body.copy()
            lod.data = body.data.copy()
            bpy.context.collection.objects.link(lod)
            lod.name = lod.data.name = f"SM_Tree_{name}_LOD{i}"
            reduce(lod, body, limit, height)
            lods.append(lod)
        bpy.data.objects.remove(body)

        out = os.path.join(root, OUT)
        os.makedirs(out, exist_ok=True)
        bpy.ops.object.select_all(action="DESELECT")
        for lod in lods:
            lod.select_set(True)
        bpy.context.view_layer.objects.active = lods[0]
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(out, f"SM_Tree_{name}.fbx"), use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
        textures = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbm")
        for f in os.listdir(textures):
            low = f.lower()
            for key, suffix in (("basecolor", "BaseColor"), ("normal", "Normal")):
                if key in low:
                    shutil.copyfile(os.path.join(textures, f), os.path.join(out, f"T_Tree_{name}_{suffix}" + os.path.splitext(f)[1].lower()))
        top = max(v.co.z for v in lods[0].data.vertices)
        print(f"[tree] {name}: {' / '.join(str(tris(l)) for l in lods)} tris, {top:.2f} m -> {out}")


def to_png(root):
    """Outside Blender: the trees' JPEG maps become the PNGs the builders look for."""
    from PIL import Image
    folder = os.path.join(root, OUT)
    for f in os.listdir(folder):
        low = f.lower()
        if low.startswith("t_tree_") and low.endswith((".jpeg", ".jpg")):
            src = os.path.join(folder, f)
            Image.open(src).convert("RGB").save(os.path.join(folder, os.path.splitext(f)[0] + ".png"))
            os.remove(src)
            print(f"[tree] {f} -> .png")


if __name__ == "__main__" and "--to-png" in sys.argv:
    to_png(sys.argv[sys.argv.index("--to-png") + 1])
elif __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    only = args[args.index("--only") + 1].split(",") if "--only" in args else None
    build(args[args.index("--root") + 1], only)
