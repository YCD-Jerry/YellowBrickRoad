"""Renders of the shoe from a .blend: clay (grey), silver (metal) or textured, from eight views, into one sheet.
blender -b <blend> --factory-startup --python render_views.py -- <object> <mode clay|silver|tex> <out png> [res] [tex dir]"""
import math
import os
import sys

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
name, mode, outp = args[:3]
res = int(args[3]) if len(args) > 3 else 600
texdir = args[4] if len(args) > 4 else ""
ob = bpy.data.objects[name]
for o in list(bpy.data.objects):
    if o != ob:
        o.hide_render = True
sc = bpy.context.scene
w = bpy.data.worlds.new("W")
sc.world = w
nt = w.node_tree
bg = next(n for n in nt.nodes if n.type == "BACKGROUND")
# A soft sky with a brighter top, so metal has something to reflect.
tc = nt.nodes.new("ShaderNodeTexCoord")
sep = nt.nodes.new("ShaderNodeSeparateXYZ")
ramp = nt.nodes.new("ShaderNodeValToRGB")
nt.links.new(tc.outputs["Generated"], sep.inputs[0])
nt.links.new(sep.outputs["Z"], ramp.inputs["Fac"])
ramp.color_ramp.elements[0].position = 0.45
ramp.color_ramp.elements[0].color = (0.32, 0.30, 0.28, 1)
ramp.color_ramp.elements[1].position = 0.75
ramp.color_ramp.elements[1].color = (1.0, 1.0, 1.02, 1)
nt.links.new(ramp.outputs["Color"], bg.inputs["Color"])
bg.inputs["Strength"].default_value = 1.0
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.0
sun.data.angle = math.radians(8)
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
sc.collection.objects.link(sun)
# Ground plane, catches the shadow.
bpy.ops.mesh.primitive_plane_add(size=3, location=(0, 0, 0))
pl = bpy.context.active_object
pm = bpy.data.materials.new("Ground")
pb = next(n for n in pm.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
pb.inputs["Base Color"].default_value = (0.55, 0.55, 0.56, 1)
pb.inputs["Roughness"].default_value = 0.9
pl.data.materials.append(pm)
if mode in ("clay", "silver"):
    m = bpy.data.materials.new(mode)
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    if mode == "clay":
        b.inputs["Base Color"].default_value = (0.6, 0.6, 0.6, 1)
        b.inputs["Roughness"].default_value = 0.55
    else:
        b.inputs["Base Color"].default_value = (0.82, 0.83, 0.86, 1)
        b.inputs["Metallic"].default_value = 0.9
        b.inputs["Roughness"].default_value = 0.32
    ob.data.materials.clear()
    ob.data.materials.append(m)
elif mode == "tex":
    # As URP Lit will show it: base colour, metallic from R, smoothness from A (roughness = 1 - smoothness), normal map.
    m = bpy.data.materials.new("tex")
    nt2 = m.node_tree
    b = next(n for n in nt2.nodes if n.type == "BSDF_PRINCIPLED")
    tb = nt2.nodes.new("ShaderNodeTexImage")
    tb.image = bpy.data.images.load(os.path.join(texdir, "T_SilverShoe_BaseColor.png"))
    tm = nt2.nodes.new("ShaderNodeTexImage")
    tm.image = bpy.data.images.load(os.path.join(texdir, "T_SilverShoe_MetallicSmoothness.png"))
    tm.image.colorspace_settings.is_data = True
    tm.image.alpha_mode = "CHANNEL_PACKED"
    tn = nt2.nodes.new("ShaderNodeTexImage")
    tn.image = bpy.data.images.load(os.path.join(texdir, "T_SilverShoe_Normal.png"))
    tn.image.colorspace_settings.is_data = True
    nm = nt2.nodes.new("ShaderNodeNormalMap")
    inv = nt2.nodes.new("ShaderNodeMath")
    inv.operation = "SUBTRACT"
    inv.inputs[0].default_value = 1.0
    sep = nt2.nodes.new("ShaderNodeSeparateColor")
    nt2.links.new(tb.outputs["Color"], b.inputs["Base Color"])
    nt2.links.new(tm.outputs["Color"], sep.inputs["Color"])
    nt2.links.new(sep.outputs[0], b.inputs["Metallic"])
    nt2.links.new(tm.outputs["Alpha"], inv.inputs[1])
    nt2.links.new(inv.outputs[0], b.inputs["Roughness"])
    nt2.links.new(tn.outputs["Color"], nm.inputs["Color"])
    nt2.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    ob.data.materials.clear()
    ob.data.materials.append(m)
sc.render.engine = "CYCLES"
sc.cycles.samples = 48
sc.render.resolution_x = sc.render.resolution_y = res
sc.render.film_transparent = False
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.005
bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
c = sum(bb, Vector()) / 8
c.z = 0.03
views = (("front", 0, 0.25), ("q", 40, 0.45), ("out", 90, 0.12), ("backq", 145, 0.4), ("back", 180, 0.25), ("in", -90, 0.12), ("top", 0, 5.0), ("under", 30, -0.7))
outdir = os.path.dirname(outp)
files = []
for vn, ang, up in views:
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 0.75
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    pl.hide_render = vn == "under"
    f = os.path.join(outdir, f"_v_{vn}.png")
    sc.render.filepath = f
    bpy.ops.render.render(write_still=True)
    files.append(f)
print("views", ";".join(files))
