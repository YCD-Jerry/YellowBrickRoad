"""Quick look at a stage's .blend: renders the named objects from a few angles with plain colours per part.
  blender -b <file.blend> --python melt_look.py -- --out <folder> --tag <name> [--objects A,B]"""
import math
import os
import sys

import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[args.index("--out") + 1]
TAG = args[args.index("--tag") + 1]
os.makedirs(OUT, exist_ok=True)
sc = bpy.context.scene
for ob in list(sc.objects):
    if ob.type in ("CAMERA", "LIGHT"):
        bpy.data.objects.remove(ob)

COL = {0: (0.069, 0.032, 0.018), 1: (0.069, 0.032, 0.018), 2: (0.069, 0.032, 0.018), 3: (0.565, 0.305, 0.025)}
for ob in sc.objects:
    if ob.type != "MESH" or ob.name == "Floor":
        continue
    me = ob.data
    if "part" in me.attributes and not me.materials:
        mats = {}
        for p, c in COL.items():
            m = bpy.data.materials.new(f"part{p}")
            m.use_nodes = True
            b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
            b.inputs["Base Color"].default_value = (*c, 1)
            b.inputs["Roughness"].default_value = 0.85
            me.materials.append(m)
            mats[p] = len(me.materials) - 1
        part = me.attributes["part"].data
        for poly in me.polygons:
            poly.material_index = mats[part[poly.vertices[0]].value]
    for p in me.polygons:
        p.use_smooth = True

if not any(o.name == "Floor" for o in sc.objects):
    bpy.ops.mesh.primitive_plane_add(size=8.0)
    bpy.context.object.name = "Floor"
fl = sc.objects["Floor"]
fm = bpy.data.materials.new("floor")
fm.use_nodes = True
next(n for n in fm.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.42, 0.3, 0.17, 1)
fl.data.materials.clear()
fl.data.materials.append(fm)

world = bpy.data.worlds.new("w") if not sc.world else sc.world
sc.world = world
world.use_nodes = True
bg = next(n for n in world.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs["Color"].default_value = (0.75, 0.8, 0.9, 1)
bg.inputs["Strength"].default_value = 0.8
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.5
sun.data.angle = math.radians(8)
sun.rotation_euler = (math.radians(50), 0.0, math.radians(35))
sc.collection.objects.link(sun)
try:
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 32
    sc.cycles.device = "CPU"
except Exception:
    pass
sc.render.resolution_x, sc.render.resolution_y = 900, 640
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 40
pts = [ob.matrix_world @ v.co for ob in sc.objects if ob.type == "MESH" and ob.name != "Floor" for v in ob.data.vertices]
c = sum(pts, Vector()) / len(pts)
c.z = 0.12
for name, az, el, dist in (("q", 35, 35, 2.2), ("front", 0, 20, 2.0), ("back", 180, 30, 2.0), ("top", 10, 80, 1.9), ("low", 120, 10, 1.6)):
    a, e = math.radians(az), math.radians(el)
    cam.location = c + Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))) * dist
    cam.rotation_euler = (c - cam.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUT, f"{TAG}_{name}.png")
    bpy.ops.render.render(write_still=True)
