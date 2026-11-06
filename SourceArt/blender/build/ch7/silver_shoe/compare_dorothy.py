"""SM_SilverShoe against the silver shoe on Dorothy's model: her left shoe cut from SK_Dorothy (shoe_faces.npy), turned so it
points along -y like the prop and set on the ground at the same centre; the same cameras for both; silhouettes from the side,
top and front overlaid (hers red, the prop cyan) with their overlap.
blender -b --factory-startup --python compare_dorothy.py -- <dorothy fbx> <dorothy tex> <shoe_faces.npy> <prop blend> <prop object> <out> [prop textures dir]"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector

args = sys.argv[sys.argv.index("--") + 1:]
dfbx, dtex, faces_npy, pblend, pname, out = args[:6]
ptex = args[6] if len(args) > 6 else ""
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=dfbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
keep = set(np.load(faces_npy).tolist())
bm = bmesh.new()
bm.from_mesh(body.data)
bm.faces.ensure_lookup_table()
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in keep], context="FACES")
bm.to_mesh(body.data)
bm.free()
for m in list(body.modifiers):
    body.modifiers.remove(m)
body.parent = None
body.matrix_world = body.matrix_world.copy()
for o in list(bpy.data.objects):
    if o != body:
        bpy.data.objects.remove(o)
# Bake the world transform into the mesh, then align.
body.data.transform(body.matrix_world)
body.matrix_world = Matrix.Identity(4)
co = np.array([v.co[:] for v in body.data.vertices])
xy = co[:, :2] - co[:, :2].mean(0)
_, _, vt = np.linalg.svd(xy, full_matrices=False)
ax = vt[0]
proj = xy @ ax
if co[np.argmax(proj), 1] > co[np.argmin(proj), 1]:     # make +ax point to the toe (her toe is at -y)
    pass
toe_dir = ax if co[np.argmax(proj), 1] < co[np.argmin(proj), 1] else -ax
ang = math.atan2(toe_dir[0], -toe_dir[1])                # angle from -y
R = Matrix.Rotation(-ang, 4, "Z")
body.data.transform(R)
co = np.array([v.co[:] for v in body.data.vertices])
off = Vector((-(co[:, 0].min() + co[:, 0].max()) / 2, -(co[:, 1].min() + co[:, 1].max()) / 2, -co[:, 2].min()))
body.data.transform(Matrix.Translation(off))
co = np.array([v.co[:] for v in body.data.vertices])
print("her shoe turned", round(math.degrees(ang), 2), "deg; size mm", np.round((co.max(0) - co.min(0)) * 1000, 1))
m = body.data.materials[0]
nt = m.node_tree
b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
for l in list(nt.links):
    if l.to_socket == b.inputs["Base Color"]:
        nt.links.remove(l)
t = nt.nodes.new("ShaderNodeTexImage")
t.image = bpy.data.images.load(dtex)
nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
b.inputs["Roughness"].default_value = 0.6
her = body
her.name = "Hers"
with bpy.data.libraries.load(pblend) as (src, dst):
    dst.objects = [pname]
prop = dst.objects[0]
bpy.context.scene.collection.objects.link(prop)
pc = np.array([prop.matrix_world @ v.co for v in prop.data.vertices])
print("prop size mm", np.round((pc.max(0) - pc.min(0)) * 1000, 1))
if not ptex:
    pm = bpy.data.materials.new("silver")
    pb = next(n for n in pm.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    pb.inputs["Base Color"].default_value = (0.82, 0.83, 0.86, 1)
    pb.inputs["Metallic"].default_value = 0.9
    pb.inputs["Roughness"].default_value = 0.32
    prop.data.materials.clear()
    prop.data.materials.append(pm)
else:
    # As URP Lit shows it: base colour, metallic from R, smoothness from A, normal map.
    pm = bpy.data.materials.new("tex")
    nt2 = pm.node_tree
    pb = next(n for n in nt2.nodes if n.type == "BSDF_PRINCIPLED")

    def img(name, data):
        t = nt2.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(ptex, name))
        t.image.colorspace_settings.is_data = data
        return t

    tb, tm, tn = img("T_SilverShoe_BaseColor.png", False), img("T_SilverShoe_MetallicSmoothness.png", True), img("T_SilverShoe_Normal.png", True)
    tm.image.alpha_mode = "CHANNEL_PACKED"
    sep = nt2.nodes.new("ShaderNodeSeparateColor")
    inv = nt2.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    nm = nt2.nodes.new("ShaderNodeNormalMap")
    nt2.links.new(tb.outputs["Color"], pb.inputs["Base Color"])
    nt2.links.new(tm.outputs["Color"], sep.inputs["Color"])
    nt2.links.new(sep.outputs[0], pb.inputs["Metallic"])
    nt2.links.new(tm.outputs["Alpha"], inv.inputs[1])
    nt2.links.new(inv.outputs[0], pb.inputs["Roughness"])
    nt2.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt2.links.new(nm.outputs["Normal"], pb.inputs["Normal"])
    prop.data.materials.clear()
    prop.data.materials.append(pm)
sc = bpy.context.scene
w = bpy.data.worlds.new("W")
sc.world = w
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.8, 0.8, 0.82, 1)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
sc.collection.objects.link(sun)
sc.render.engine = "CYCLES"
sc.cycles.samples = 32
sc.render.resolution_x = sc.render.resolution_y = 520
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.005
c = Vector((0, 0, 0.035))
views = (("front", 0, 0.25), ("q", 40, 0.45), ("out", 90, 0.12), ("back", 180, 0.25), ("in", -90, 0.12), ("top", 0, 5.0))
for who, ob in (("hers", her), ("prop", prop)):
    her.hide_render = ob != her
    prop.hide_render = ob != prop
    for vn, ang, up in views:
        an = math.radians(ang)
        eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 0.75
        cam.location = eye
        cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(out, f"{who}_{vn}.png")
        bpy.ops.render.render(write_still=True)
# Silhouettes: orthographic, flat white on black.
cam.data.type = "ORTHO"
cam.data.ortho_scale = 0.28
sc.render.engine = "BLENDER_WORKBENCH"
sc.display.shading.light = "FLAT"
sc.display.shading.color_type = "SINGLE"
sc.display.shading.single_color = (1, 1, 1)
sc.display.shading.background_type = "VIEWPORT"
sc.display.shading.background_color = (0, 0, 0)
sc.world.color = (0, 0, 0)
for who, ob in (("hers", her), ("prop", prop)):
    her.hide_render = ob != her
    prop.hide_render = ob != prop
    for vn, eye in (("side", Vector((1, 0, 0))), ("top", Vector((0, 0, 1))), ("front", Vector((0, -1, 0))), ("backv", Vector((0, 1, 0)))):
        cam.location = c + eye
        cam.rotation_euler = (-eye).to_track_quat("-Z", "Y" if vn != "top" else "Y").to_euler()
        if vn == "top":
            cam.rotation_euler = (0, 0, 0)
        sc.render.filepath = os.path.join(out, f"sil_{who}_{vn}.png")
        bpy.ops.render.render(write_still=True)
print("done")
