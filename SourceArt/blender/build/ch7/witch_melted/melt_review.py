"""Review renders of the finished SM_WitchMelted (melted.blend from melt_build.py): its baked textures as URP Lit reads them,
Chapter 7's slot colours for the umbrella, belt, buckle and buttons, on a plain oak floor, from a few views.

  blender -b <out>/melted.blend --factory-startup --python melt_review.py -- --tex <out> --dir <folder> [--res 900]
"""
import math
import os
import sys

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
TEX = args[args.index("--tex") + 1]
DIR = args[args.index("--dir") + 1]
RES = int(args[args.index("--res") + 1]) if "--res" in args else 900
os.makedirs(DIR, exist_ok=True)
sc = bpy.context.scene
ob = sc.objects["SM_WitchMelted"]
for o in list(sc.objects):
    if o is not ob:
        bpy.data.objects.remove(o)


def bsdf(m):
    return next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")


def lin(c):
    return tuple(x ** 2.2 for x in c)


# Ch7PropArt.k_Slots: (colour as the inspector shows it, metallic, smoothness).
SLOTS = {"C7_Iron": ((0.075, 0.072, 0.075), 0.75, 0.48), "C7_Steel": ((0.6, 0.6, 0.62), 0.8, 0.68),
         "C7_Brass": ((0.78, 0.55, 0.2), 0.75, 0.62), "C7_Oak": ((0.36, 0.24, 0.15), 0.0, 0.3),
         "C7_Ebony": ((0.025, 0.02, 0.018), 0.0, 0.78), "C7_Cloth": ((0.035, 0.035, 0.04), 0.0, 0.2),
         "C7_Leather": ((0.15, 0.08, 0.04), 0.0, 0.42)}
for i, m in enumerate(ob.data.materials):
    nm = bpy.data.materials.new(m.name + "_review")
    b = bsdf(nm)
    if m.name == "M_WitchMelted":
        nt = nm.node_tree
        tb = nt.nodes.new("ShaderNodeTexImage")
        tb.image = bpy.data.images.load(os.path.join(TEX, "T_WitchMelted_BaseColor.png"))
        tm = nt.nodes.new("ShaderNodeTexImage")
        tm.image = bpy.data.images.load(os.path.join(TEX, "T_WitchMelted_MetallicSmoothness.png"))
        tm.image.colorspace_settings.is_data = True
        tm.image.alpha_mode = "CHANNEL_PACKED"
        tn = nt.nodes.new("ShaderNodeTexImage")
        tn.image = bpy.data.images.load(os.path.join(TEX, "T_WitchMelted_Normal.png"))
        tn.image.colorspace_settings.is_data = True
        nmap = nt.nodes.new("ShaderNodeNormalMap")
        inv = nt.nodes.new("ShaderNodeMath")
        inv.operation = "SUBTRACT"
        inv.inputs[0].default_value = 1.0
        nt.links.new(tb.outputs["Color"], b.inputs["Base Color"])
        nt.links.new(tm.outputs["Alpha"], inv.inputs[1])
        nt.links.new(inv.outputs[0], b.inputs["Roughness"])
        nt.links.new(tn.outputs["Color"], nmap.inputs["Color"])
        nt.links.new(nmap.outputs["Normal"], b.inputs["Normal"])
    else:
        c, met, smooth = SLOTS.get(m.name, ((0.5, 0.5, 0.5), 0.0, 0.5))
        b.inputs["Base Color"].default_value = (*lin(c), 1)
        b.inputs["Metallic"].default_value = met
        b.inputs["Roughness"].default_value = 1 - smooth
    ob.data.materials[i] = nm

# The kitchen's clean floor: oak boards 14 cm wide, a dark line between them.
bpy.ops.mesh.primitive_plane_add(size=6, location=(0, 0, 0))
fl = bpy.context.object
fm = bpy.data.materials.new("Floor")
nt = fm.node_tree
fb = bsdf(fm)
tc = nt.nodes.new("ShaderNodeTexCoord")
sep = nt.nodes.new("ShaderNodeSeparateXYZ")
wave = nt.nodes.new("ShaderNodeTexWave")
wave.wave_type = "BANDS"
wave.bands_direction = "X"
wave.wave_profile = "SAW"
wave.inputs["Scale"].default_value = 6 / 0.14 / 6
ramp = nt.nodes.new("ShaderNodeValToRGB")
ramp.color_ramp.elements[0].position = 0.0
ramp.color_ramp.elements[0].color = (*lin((0.42, 0.29, 0.18)), 1)
ramp.color_ramp.elements[1].position = 0.97
ramp.color_ramp.elements[1].color = (*lin((0.5, 0.36, 0.23)), 1)
e = ramp.color_ramp.elements.new(0.985)
e.color = (*lin((0.16, 0.1, 0.06)), 1)
nt.links.new(tc.outputs["Object"], wave.inputs["Vector"])
nt.links.new(wave.outputs["Fac"], ramp.inputs["Fac"])
nt.links.new(ramp.outputs["Color"], fb.inputs["Base Color"])
fb.inputs["Roughness"].default_value = 0.7
fl.data.materials.append(fm)

w = bpy.data.worlds.new("W")
sc.world = w
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs["Color"].default_value = (0.55, 0.58, 0.62, 1)
bg.inputs["Strength"].default_value = 0.6
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.2
sun.data.angle = math.radians(10)
sun.rotation_euler = (math.radians(48), 0, math.radians(35))
sc.collection.objects.link(sun)

sc.render.engine = "CYCLES"
sc.cycles.device = "CPU"
sc.cycles.samples = 64
sc.render.resolution_x, sc.render.resolution_y = RES * 16 // 9, RES
sc.view_settings.view_transform = "AgX"
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.clip_start = 0.01
bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
mid = sum(bb, Vector()) / 8
mid.z = 0.05
print("bounds", [round(min(v[i] for v in bb), 3) for i in range(3)], [round(max(v[i] for v in bb), 3) for i in range(3)])
# (name, heading from +y toward +x, height, distance, lens, aim offset)
VIEWS = (("q", 35, 1.25, 2.4, 50, (0, 0)), ("front", 0, 1.0, 2.4, 50, (0, 0)), ("side", 95, 0.9, 2.4, 50, (0, 0)),
         ("back", 200, 1.1, 2.4, 50, (0, 0)), ("top", 0, 3.0, 0.05, 45, (0, 0)), ("low", 60, 0.22, 1.6, 50, (0, 0)),
         ("close_shawl", 20, 0.55, 0.9, 50, (0.0, 0.05)), ("close_edge", 150, 0.3, 0.8, 60, (0.25, -0.2)))
for name, head, up, dist, lens, off in VIEWS:
    a = math.radians(head)
    aim = mid + Vector((off[0], off[1], 0))
    eye = aim + Vector((math.sin(a) * dist, -math.cos(a) * dist, up))
    cam.location = eye
    cam.data.lens = lens
    cam.rotation_euler = (aim - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(DIR, f"r_{name}.png")
    bpy.ops.render.render(write_still=True)
    print("rendered", name, flush=True)
