"""SM_SilverShoe, stage 2: the game mesh and the bakes. ShoeHigh (stage 1) decimated to about 50k triangles (ShoeLow), unwrapped,
then baked at <res>: the high mesh's normals into ShoeLow's tangent space, ambient occlusion off the high mesh, and ShoeLow's own
object-space position and normal (what stage 3 paints the textures from).
blender -b --factory-startup --python shoe_low.py -- <s1 dir> <out dir> [res]"""
import math
import os
import sys
import time

import bpy
import numpy as np

args = sys.argv[sys.argv.index("--") + 1:]
s1, out = args[:2]
RES = int(args[2]) if len(args) > 2 else 4096
os.makedirs(out, exist_ok=True)
t0 = time.time()
bpy.ops.wm.open_mainfile(filepath=os.path.join(s1, "high.blend"))
high = bpy.data.objects["ShoeHigh"]
tris_high = sum(len(p.vertices) - 2 for p in high.data.polygons)
low = high.copy()
low.data = high.data.copy()
low.name = low.data.name = "ShoeLow"
bpy.context.scene.collection.objects.link(low)
mod = low.modifiers.new("dec", "DECIMATE")
mod.decimate_type = "COLLAPSE"
mod.ratio = 50000 / tris_high
mod.use_collapse_triangulate = True
bpy.ops.object.select_all(action="DESELECT")
bpy.context.view_layer.objects.active = low
low.select_set(True)
bpy.ops.object.modifier_apply(modifier="dec")
low.data.shade_smooth()
print("low tris", len(low.data.polygons), round(time.time() - t0, 1), "s")
# Unwrap: smart projection, islands packed with margin for 4k mips.
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.0, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
bpy.ops.uv.pack_islands(rotate=True, margin=0.004, shape_method="CONCAVE")
bpy.ops.object.mode_set(mode="OBJECT")
print("uv done", round(time.time() - t0, 1), "s")


def new_img(name, float_=False, alpha_zero=False):
    img = bpy.data.images.new(name, RES, RES, alpha=True, float_buffer=float_)
    img.colorspace_settings.is_data = True
    if alpha_zero:
        img.pixels.foreach_set(np.zeros(RES * RES * 4, np.float32))
    return img


def bake_node(obj, img):
    """An Image node holding img, made active in every material of obj (the bake target)."""
    for m in obj.data.materials:
        nt = m.node_tree
        for n in [n for n in nt.nodes if n.type == "TEX_IMAGE" and n.label == "bake"]:
            nt.nodes.remove(n)
        t = nt.nodes.new("ShaderNodeTexImage")
        t.label = "bake"
        t.image = img
        nt.nodes.active = t


sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
mat_low = bpy.data.materials.new("M_ShoeLow")
low.data.materials.clear()
low.data.materials.append(mat_low)
mat_high = bpy.data.materials.new("M_ShoeHigh")
high.data.materials.clear()
high.data.materials.append(mat_high)
bake = sc.render.bake
bake.margin = 24
bake.margin_type = "EXTEND"

# 1. Normals of the high mesh, tangent space of the low.
img_n = new_img("geo_normal")
bake_node(low, img_n)
bpy.ops.object.select_all(action="DESELECT")
high.select_set(True)
low.select_set(True)
bpy.context.view_layer.objects.active = low
sc.cycles.samples = 4
bake.use_selected_to_active = True
bake.cage_extrusion = 0.0012
bake.max_ray_distance = 0.003
bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", use_selected_to_active=True, cage_extrusion=0.0012, max_ray_distance=0.003, margin=24)
img_n.filepath_raw = os.path.join(out, "geo_normal.png")
img_n.file_format = "PNG"
img_n.save()
print("normal baked", round(time.time() - t0, 1), "s")

# 2. Ambient occlusion off the high mesh.
img_ao = new_img("ao")
bake_node(low, img_ao)
sc.cycles.samples = 64
sc.world = bpy.data.worlds.new("W") if sc.world is None else sc.world
bpy.ops.object.bake(type="AO", use_selected_to_active=True, cage_extrusion=0.0012, max_ray_distance=0.003, margin=24)
img_ao.filepath_raw = os.path.join(out, "ao.png")
img_ao.file_format = "PNG"
img_ao.save()
print("ao baked", round(time.time() - t0, 1), "s")

# 3. The low mesh's own position and normal (object space), as emission, float.
nt = mat_low.node_tree
for n in list(nt.nodes):
    nt.nodes.remove(n)
o = nt.nodes.new("ShaderNodeOutputMaterial")
em = nt.nodes.new("ShaderNodeEmission")
geo = nt.nodes.new("ShaderNodeNewGeometry")
nt.links.new(em.outputs["Emission"], o.inputs["Surface"])
sc.cycles.samples = 1
bake.use_selected_to_active = False
for key, sock in (("position", "Position"), ("normal_os", "Normal")):
    for l in list(nt.links):
        if l.to_socket == em.inputs["Color"]:
            nt.links.remove(l)
    nt.links.new(geo.outputs[sock], em.inputs["Color"])
    img = new_img(key, float_=True, alpha_zero=True)
    bake_node(low, img)
    bpy.ops.object.select_all(action="DESELECT")
    low.select_set(True)
    bpy.ops.object.bake(type="EMIT", use_selected_to_active=False, margin=24)
    arr = np.empty(RES * RES * 4, np.float32)
    img.pixels.foreach_get(arr)
    np.save(os.path.join(out, f"{key}.npy"), arr.reshape(RES, RES, 4)[:, :, :3].astype(np.float32))
    print(key, "baked", round(time.time() - t0, 1), "s")
# Coverage (no margin): which texels the mesh really covers.
nt.links.new(geo.outputs["Position"], em.inputs["Color"])
img = new_img("cover", float_=False, alpha_zero=True)
bake_node(low, img)
bpy.ops.object.bake(type="EMIT", use_selected_to_active=False, margin=0)
arr = np.empty(RES * RES * 4, np.float32)
img.pixels.foreach_get(arr)
np.save(os.path.join(out, "cover.npy"), arr.reshape(RES, RES, 4)[:, :, 3] > 0.5)
for n in [n for n in nt.nodes if n.type == "TEX_IMAGE"]:
    nt.nodes.remove(n)
for m in (mat_low,):
    pass
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "low.blend"))
print("saved", round(time.time() - t0, 1), "s; cover", float(np.load(os.path.join(out, "cover.npy")).mean()))
