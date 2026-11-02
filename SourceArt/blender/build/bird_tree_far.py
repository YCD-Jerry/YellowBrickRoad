# Usage: blender -b --factory-startup --python SourceArt/blender/build/bird_tree_far.py -- <project root>
# Blender headless: opaque far LODs for Chapter 1's birds' tree (Quaternius Textured LowPoly Tree_6, CC0), so its alpha leaf
# cards never flicker in the distance (the user, 2026-10-31: "don't let those trees flicker any more"). As tree_far_lods.py
# (Chapter 3): closed voxel shells of the whole tree, about 600 and 110 triangles, with textures baked from it. The bark bakes
# from its picture; the leaves bake as one flat green, the average of the opaque pixels of their cards, because under a card's
# transparent pixels the picture has no colour to bake.
# Writes Assets/_Project/Art/Environment/Ch1/SM_BirdTreeFar.fbx (SM_BirdTreeFar_LOD1, _LOD2) and T_BirdTreeFar_Far1/2.png.
import bpy, sys, os

root = sys.argv[sys.argv.index("--") + 1]
pack = os.path.join(root, "Assets/_Project/Art/ThirdParty/Quaternius_TexturedTrees")
out = os.environ.get("BIRD_FAR_OUT", os.path.join(root, "Assets/_Project/Art/Environment/Ch1"))
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(pack, "Models/Tree_6.fbx"))
tree = next(o for o in bpy.data.objects if o.type == "MESH")
print("materials", [m.name for m in tree.data.materials])


def only(o):
    for s in bpy.context.selected_objects:
        s.select_set(False)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o


def tris(o):
    return sum(len(p.vertices) - 2 for p in o.data.polygons)


only(tree)
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
height = tree.dimensions.z
print("height", height, "tris", tris(tree))

# What the bake reads: the bark's picture, the leaves' average green.
leaves = bpy.data.images.load(os.path.join(pack, "Textures/Tree_Leaves.png"))
pixels = list(leaves.pixels)
r = g = b = n = 0.0
for i in range(0, len(pixels), 4 * 7):
    if pixels[i + 3] > 0.5:
        r += pixels[i]; g += pixels[i + 1]; b += pixels[i + 2]; n += 1


def to_linear(c):
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


# image.pixels of this picture are its sRGB values, and a material colour is linear: unconverted, the shell's crown baked nearly
# white (commander, 2026-11-03). The tint is Ch1Builder.k_BirdLeafTint, which brings the pack's pale leaves to the forest's green.
TINT = (0.73, 0.68, 0.44)
green = tuple(to_linear(v) * t for v, t in zip((r / n, g / n, b / n), TINT)) + (1.0,)
print("leaf green", green)
for m in tree.data.materials:
    m.use_nodes = True
    bsdf = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    for link in list(bsdf.inputs["Base Color"].links):
        m.node_tree.links.remove(link)
    # The FBX's materials come in metallic, and a metal has no diffuse colour to bake.
    print("slot", m.name, "metallic", bsdf.inputs["Metallic"].default_value)
    bsdf.inputs["Metallic"].default_value = 0.0
    if "bark" in m.name.lower():
        tex = m.node_tree.nodes.new("ShaderNodeTexImage")
        tex.image = bpy.data.images.load(os.path.join(pack, "Textures/Tree_Bark.jpg"))
        m.node_tree.links.new(tex.outputs[0], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = green

s = bpy.context.scene
s.render.engine = "CYCLES"
s.cycles.samples = 8
s.cycles.device = "CPU"
s.render.bake.use_selected_to_active = True
s.render.bake.use_pass_direct = False
s.render.bake.use_pass_indirect = False
s.render.bake.use_pass_color = True
s.render.bake.margin = 8


def shell(level, cell, target, size):
    name = f"SM_BirdTreeFar_LOD{level}"
    o = tree.copy()
    o.data = tree.data.copy()
    o.name = name
    o.data.name = name
    for col in tree.users_collection:
        col.objects.link(o)
    only(o)
    remesh = o.modifiers.new("Remesh", "REMESH")
    remesh.mode = "VOXEL"
    remesh.voxel_size = cell
    remesh.adaptivity = 0.0
    bpy.ops.object.modifier_apply(modifier=remesh.name)
    dec = o.modifiers.new("Decimate", "DECIMATE")
    dec.decimate_type = "COLLAPSE"
    dec.ratio = min(1.0, target / max(1, tris(o)))
    dec.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=dec.name)
    while o.data.uv_layers:
        o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name="UVMap")
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=1.15, island_margin=0.02)
    bpy.ops.object.mode_set(mode="OBJECT")
    img = bpy.data.images.new(f"T_BirdTreeFar_Far{level}", size, size)
    img.generated_color = green
    mat = bpy.data.materials.new(f"M_BirdTreeFar_{level}")
    mat.use_nodes = True
    t = mat.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = img
    mat.node_tree.links.new(t.outputs[0], next(x for x in mat.node_tree.nodes if x.type == "BSDF_PRINCIPLED").inputs["Base Color"])
    mat.node_tree.nodes.active = t
    o.data.materials.clear()
    o.data.materials.append(mat)
    s.render.bake.cage_extrusion = cell * 1.2
    s.render.bake.max_ray_distance = cell * 4
    for x in bpy.context.selected_objects:
        x.select_set(False)
    tree.select_set(True)
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.bake(type="DIFFUSE")
    img.filepath_raw = os.path.join(out, f"T_BirdTreeFar_Far{level}.png")
    img.file_format = "PNG"
    img.save()
    px = list(img.pixels)
    print("baked mean", [round(sum(px[c::4]) / (len(px) / 4), 3) for c in range(3)])
    print("LOD", name, tris(o), "dims", tuple(round(d, 2) for d in o.dimensions))
    return o


near = shell(1, height * 0.022, 600, 512)
far = shell(2, height * 0.06, 110, 256)
for x in bpy.context.selected_objects:
    x.select_set(False)
near.select_set(True)
far.select_set(True)
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "SM_BirdTreeFar.fbx"), use_selection=True, apply_unit_scale=True, path_mode="STRIP", mesh_smooth_type="FACE")
print("EXPORTED")
