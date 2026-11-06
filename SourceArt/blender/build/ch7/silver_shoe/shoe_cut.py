"""Dorothy's left shoe on SK_Dorothy: faces of the left foot sorted by colour into sole (brown), upper (neutral grey), sock (warm)
and skin; the upper's top edge (where it meets the sock) and the sole's outline; its atlas footprint; close renders of the shoe
alone (backfaces red) and of the foot as it is.
blender -b --factory-startup --python shoe_cut.py -- <dorothy fbx> <dorothy tex> <out>"""
import colorsys
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

dfbx, dtex, out = sys.argv[sys.argv.index("--") + 1:][:3]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=dfbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
img = bpy.data.images.load(dtex)
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
bm = bmesh.new()
bm.from_mesh(body.data)
bm.normal_update()
bm.faces.ensure_lookup_table()
uvl = bm.loops.layers.uv.active
mw = body.matrix_world
cen = {f.index: mw @ f.calc_center_median() for f in bm.faces}


def colour(f):
    uvs = [l[uvl].uv for l in f.loops]
    mid = sum(uvs, Vector((0.0, 0.0))) / len(uvs)
    cs = [px[min(H - 1, max(0, int(u[1] * H))), min(W - 1, max(0, int(u[0] * W))), :3] for u in [mid] + [mid.lerp(u, 0.6) for u in uvs]]
    return np.mean(cs, axis=0)


foot = [f for f in bm.faces if cen[f.index].x > 0.03 and cen[f.index].z < 0.17]
kind = {}
for f in foot:
    r, g, b = colour(f)
    h, s, v = colorsys.rgb_to_hsv(r, g, b)
    if s > 0.22 and v < 0.6 and (h * 360 < 45):
        k = "sole"
    elif s > 0.25:
        k = "skin"
    elif b / max(r, 1e-4) > 0.95:
        k = "upper"
    else:
        k = "sock"
    kind[f.index] = k
for k in ("sole", "upper", "sock", "skin"):
    sel = [cen[i] for i, kk in kind.items() if kk == k]
    if sel:
        print(k, len(sel), "z", round(min(c.z for c in sel), 4), round(max(c.z for c in sel), 4), "y", round(min(c.y for c in sel), 4), round(max(c.y for c in sel), 4),
              "x", round(min(c.x for c in sel), 4), round(max(c.x for c in sel), 4))
# Grow the shoe from the lowest face through sole/upper faces only (drops stray grey bits up the sock).
start = min(foot, key=lambda f: cen[f.index].z)
shoe = {start.index}
todo = [start]
while todo:
    f = todo.pop()
    for e in f.edges:
        for g in e.link_faces:
            if g.index in kind and g.index not in shoe and kind[g.index] in ("sole", "upper"):
                shoe.add(g.index)
                todo.append(g)
print("shoe faces grown", len(shoe), "of sole+upper", sum(1 for k in kind.values() if k in ("sole", "upper")))
# Atlas footprint.
area = 0.0
for i in shoe:
    uv = [l[uvl].uv for l in bm.faces[i].loops]
    for j in range(1, len(uv) - 1):
        a, b, c = uv[0], uv[j], uv[j + 1]
        area += abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) / 2
wa = sum(bm.faces[i].calc_area() for i in shoe) * (mw.to_scale()[0] ** 2)
print("shoe uv area", round(area, 5), "=", round(area * W * H), "px; world area", round(wa, 5), "m2 ->", round(math.sqrt(area * W * H / wa) / 1000, 2), "px per mm")
# Its boundary (the top edge where the sock goes in) heights by position round the foot.
edges = {e for i in shoe for e in bm.faces[i].edges}
bnd = [e for e in edges if sum(1 for f in e.link_faces if f.index in shoe) == 1]
pts = [mw @ ((e.verts[0].co + e.verts[1].co) / 2) for e in bnd]
print("boundary edges", len(bnd))
lf = arm.matrix_world @ arm.pose.bones["mixamorig:LeftFoot"].head
cx = sum(p.x for p in pts) / len(pts)
cy = sum(p.y for p in pts) / len(pts)
for a in range(0, 360, 30):
    an = math.radians(a)
    best = [p for p in pts if abs(((math.degrees(math.atan2(p.x - cx, -(p.y - cy))) - a + 180) % 360) - 180) < 15]
    if best:
        print(f"top edge at {a:3d} deg (0 = toe, 90 = outside): z {min(p.z for p in best):.4f}-{max(p.z for p in best):.4f}, n {len(best)}")
print("top edge centre", round(cx, 4), round(cy, 4), "foot bone", tuple(round(x, 4) for x in lf))
# Sole outline at the ground and the heel.
sv = [mw @ v.co for i in shoe for v in bm.faces[i].verts]
g = [p for p in sv if p.z < 0.004]
print("ground verts", len(g), "x", round(min(p.x for p in g), 4), round(max(p.x for p in g), 4), "y", round(min(p.y for p in g), 4), round(max(p.y for p in g), 4))
for y0 in np.arange(-0.17, 0.09, 0.02):
    band = [p for p in sv if y0 <= p.y < y0 + 0.02]
    if band:
        lowb = [p for p in band if p.z < 0.006]
        print(f"y {y0:+.2f}: x {min(p.x for p in band):.4f}-{max(p.x for p in band):.4f} (width {max(p.x for p in band) - min(p.x for p in band):.4f}) z {min(p.z for p in band):.4f}-{max(p.z for p in band):.4f}"
              + (f" ground x {min(p.x for p in lowb):.4f}-{max(p.x for p in lowb):.4f}" if lowb else " (off the ground)"))
sole = [cen[i] for i in shoe if kind[i] == "sole"]
for y0 in np.arange(-0.17, 0.09, 0.02):
    band = [c for c in sole if y0 <= c.y < y0 + 0.02]
    if band:
        print(f"sole y {y0:+.2f}: brown up to z {max(c.z for c in band):.4f}")
np.save(os.path.join(out, "shoe_faces.npy"), np.array(sorted(shoe)))
# Renders: the shoe alone, backfaces red.
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in shoe], context="FACES")
bm.to_mesh(body.data)
bm.free()
for o in list(bpy.data.objects):
    if o.type == "MESH" and o != body:
        bpy.data.objects.remove(o)
mat = body.data.materials[0]
mat.use_nodes = True
nt = mat.node_tree
b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
t = nt.nodes.new("ShaderNodeTexImage")
t.image = img
geo = nt.nodes.new("ShaderNodeNewGeometry")
mix = nt.nodes.new("ShaderNodeMix")
mix.data_type = "RGBA"
nt.links.new(geo.outputs["Backfacing"], mix.inputs["Factor"])
nt.links.new(t.outputs["Color"], mix.inputs[6])
mix.inputs[7].default_value = (1, 0, 0, 1)
nt.links.new(mix.outputs[2], b.inputs["Base Color"])
b.inputs["Roughness"].default_value = 0.6
w = bpy.data.worlds.new("W")
bpy.context.scene.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.8, 0.8, 0.82, 1)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
bpy.context.scene.collection.objects.link(sun)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 32
sc.render.resolution_x = sc.render.resolution_y = 900
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.005
c = Vector((cx, cy - 0.04, 0.035))
for name, ang, up in (("front", 0, 0.3), ("q", 40, 0.45), ("out", 90, 0.12), ("back", 180, 0.3), ("top", 0, 4.0), ("in", -90, 0.12), ("qin", -40, 0.45), ("under", 30, -0.6)):
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 0.62
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"cut_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
