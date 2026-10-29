"""Chapter 1's four trees from Tripo (ART-188, HD Model H3.1 from the GPT front view, lighting removed, PBR):
one FBX per tree with three LODs, which Unity's importer groups into a LODGroup by their _LOD0/1/2 names.

- Sized to a height in metres; origin at the centre of the trunk's base (the trunk's lowest 5 % of height,
  so a spreading crown doesn't pull the pivot off the trunk), foot on the ground.
- LOD0 <= 8000 triangles, by Decimate (collapse) from Tripo's ~38k, on the Tripo texture.
- LOD1 and LOD2 are billboards (2026-10-28, Chapter 1: decimated crowns fell apart into loose leaf chips and
  melted blobs): the tree rendered flat-lit (its albedo, no shading) from the front and from the side into
  T_Tree_<Name>_Billboard.png (two halves side by side, transparent background), on three crossed quads (LOD1,
  12 triangles both sides) or two (LOD2, 8). Material M_Tree_<Name>_Billboard: alpha cutout at 0.5, both sides.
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

FOREST = os.path.join("Assets", "_Project", "Art", "Environment", "Forest")
TREES = {
    # name: (Tripo folder, height in metres)
    "Fruit": ("tree_fruit", 5.5),    # the big apple tree the birds sit in (ART-136 top left)
    "Round": ("tree_round", 8.0),    # Oz's ordinary broadleaf
    "Birch": ("tree_birch", 9.0),
    "Pine": ("tree_pine", 10.0),
    # The shared forest's own two (ART-195/196, 2026-10-30), in Environment/Forest where ForestPlanting looks for them.
    "Ancient": ("tree_ancient", 12.0, FOREST),     # the old giant: twisted trunk, burls, moss, roots over the ground
    "Tall": ("tree_tall", 14.0, FOREST),           # straight pale trunk, bare below, crown high and narrowing
}
LODS = (8000,)
BILLBOARD_PX = 1024     # each view's square in the billboard texture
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


def billboard_texture(body, name, out):
    """Renders the tree flat-lit (Workbench, texture colour, flat lighting, transparent film) from the front (-Y)
    and from the side (+X), orthographic, into one image of two squares side by side; returns the square's size
    in metres (the larger of height and widest horizontal extent; the tree stands on its bottom edge, centred)."""
    import math
    cs = [v.co for v in body.data.vertices]
    half = max(max(abs(c.x) for c in cs), max(abs(c.y) for c in cs))
    size = max(2 * half, max(c.z for c in cs)) * 1.02
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "FLAT"
    scene.display.shading.color_type = "TEXTURE"
    scene.render.film_transparent = True
    scene.render.resolution_x = scene.render.resolution_y = BILLBOARD_PX
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    cam_data = bpy.data.cameras.new("BillboardCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = size
    cam = bpy.data.objects.new("BillboardCam", cam_data)
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    for o in bpy.data.objects:
        if o.type == "MESH":
            o.hide_render = o is not body
    halves = []
    for k, (pos, rot) in enumerate((((0, -50, size / 2), (math.pi / 2, 0, 0)), ((50, 0, size / 2), (math.pi / 2, 0, math.pi / 2)))):
        cam.location, cam.rotation_euler = pos, rot
        path = os.path.join(out, f"_billboard_{name}_{k}.png")
        scene.render.filepath = path
        bpy.ops.render.render(write_still=True)
        halves.append(path)
    img = bpy.data.images.new(f"T_Tree_{name}_Billboard", 2 * BILLBOARD_PX, BILLBOARD_PX, alpha=True)
    px = [0.0] * (2 * BILLBOARD_PX * BILLBOARD_PX * 4)
    for k, path in enumerate(halves):
        src = bpy.data.images.load(path)
        sp = list(src.pixels)
        for row in range(BILLBOARD_PX):
            a = row * BILLBOARD_PX * 4
            b = (row * 2 * BILLBOARD_PX + k * BILLBOARD_PX) * 4
            px[b:b + BILLBOARD_PX * 4] = sp[a:a + BILLBOARD_PX * 4]
        bpy.data.images.remove(src)
        os.remove(path)
    img.pixels = px
    img.filepath_raw = os.path.join(out, f"T_Tree_{name}_Billboard.png")
    img.file_format = "PNG"
    img.save()
    bpy.data.objects.remove(cam)
    for o in bpy.data.objects:
        o.hide_render = False
    return size


def billboard_mesh(obj_name, name, size, planes):
    """`planes` vertical quads crossed round the trunk (0, 60, 120 degrees, or 0 and 90), each with its back face,
    the first showing the front view (left half of the texture), the others the side view (right half)."""
    import math
    import bmesh
    mesh = bpy.data.meshes.new(obj_name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    for k in range(planes):
        ang = math.pi * k / planes
        ux, uy = math.cos(ang), math.sin(ang)
        u0 = 0.0 if k == 0 else 0.5
        corners = [(-size / 2, 0.0), (size / 2, 0.0), (size / 2, size), (-size / 2, size)]
        uvs = [(u0, 0.0), (u0 + 0.5, 0.0), (u0 + 0.5, 1.0), (u0, 1.0)]
        for order in ((0, 1, 2, 3), (1, 0, 3, 2)):
            verts = [bm.verts.new((ux * h, uy * h, z)) for h, z in corners]   # the back face has its own vertices
            face = bm.faces.new([verts[i] for i in order])
            for loop, i in zip(face.loops, order):
                loop[uv].uv = uvs[i]
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(obj_name, mesh)
    bpy.context.collection.objects.link(obj)
    mat = bpy.data.materials.get(f"M_Tree_{name}_Billboard") or bpy.data.materials.new(f"M_Tree_{name}_Billboard")
    mesh.materials.append(mat)
    return obj


def build(root, only=None):
    for name, (folder, height, *where) in TREES.items():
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

        out = os.path.join(root, where[0] if where else OUT)
        os.makedirs(out, exist_ok=True)
        lods = []
        for i, limit in enumerate(LODS):
            lod = body.copy()
            lod.data = body.data.copy()
            bpy.context.collection.objects.link(lod)
            lod.name = lod.data.name = f"SM_Tree_{name}_LOD{i}"
            reduce(lod, body, limit, height)
            lods.append(lod)
        size = billboard_texture(body, name, out)
        lods.append(billboard_mesh(f"SM_Tree_{name}_LOD1", name, size, 3))
        lods.append(billboard_mesh(f"SM_Tree_{name}_LOD2", name, size, 2))
        bpy.data.objects.remove(body)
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
    for folder in (os.path.join(root, OUT), os.path.join(root, FOREST)):
      for f in os.listdir(folder) if os.path.isdir(folder) else []:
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
