"""The sunbonnet on the Tripo mesh: its faces (pink grown from the crown, as bonnet_cut.py), the ties, its boundary loops and
layers, and renders of it alone (textured; backfaces red) from six sides including from below.
blender -b --factory-startup --python bonnet_probe.py -- <fbx> <texture> <out>"""
import colorsys
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Vector

fbx, tex, out = sys.argv[sys.argv.index("--") + 1:][:3]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
img = bpy.data.images.load(tex)
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)


def colour(uv):
    return px[min(H - 1, max(0, int(uv[1] * H))), min(W - 1, max(0, int(uv[0] * W))), :3]


def hsv(c):
    h, s, v = colorsys.rgb_to_hsv(*[float(x) for x in c])
    return h * 360, s, v


def is_pink(c):
    h, s, v = hsv(c)
    return (h >= 320 or h <= 6) and 0.06 <= s <= 0.5 and v >= 0.42


bm = bmesh.new()
bm.from_mesh(body.data)
bm.normal_update()
bm.faces.ensure_lookup_table()
uvl = bm.loops.layers.uv.active
mw = body.matrix_world
head = arm.matrix_world @ arm.pose.bones["mixamorig:Head"].head
cols, cen = {}, {}
for f in bm.faces:
    uvs = [l[uvl].uv for l in f.loops]
    mid = sum(uvs, Vector((0.0, 0.0))) / len(uvs)
    cols[f.index] = np.mean([colour(mid)] + [colour(mid.lerp(u, 0.6)) for u in uvs], axis=0)
    cen[f.index] = mw @ f.calc_center_median()
top = max(bm.faces, key=lambda f: cen[f.index].z)
bonnet = {top.index}
todo = [top]
while todo:
    f = todo.pop()
    for e in f.edges:
        for g in e.link_faces:
            if g.index not in bonnet and cen[g.index].z >= head.z - 0.03 and is_pink(cols[g.index]):
                bonnet.add(g.index)
                todo.append(g)
print("bonnet faces", len(bonnet))
# Its island(s) and edges.
edges = {e for i in bonnet for e in bm.faces[i].edges}
bnd = [e for e in edges if sum(1 for f in e.link_faces if f.index in bonnet) == 1]
nonman = [e for e in edges if sum(1 for f in e.link_faces if f.index in bonnet) > 2]
print("boundary edges", len(bnd), "non-manifold", len(nonman))
# Boundary loops.
left = set(bnd)
loops = []
while left:
    e = left.pop()
    loop = [e]
    ends = list(e.verts)
    grown = True
    while grown:
        grown = False
        for v in list(ends):
            for e2 in v.link_edges:
                if e2 in left:
                    left.discard(e2)
                    loop.append(e2)
                    ends.remove(v)
                    ends.append(e2.other_vert(v))
                    grown = True
                    break
    zs = [(mw @ v.co).z - head.z for e in loop for v in e.verts]
    ys = [(mw @ v.co).y - head.y for e in loop for v in e.verts]
    loops.append(len(loop))
    print("loop", len(loop), "edges, z rel", round(min(zs), 3), round(max(zs), 3), "y rel", round(min(ys), 3), round(max(ys), 3))
# Layers: a ray from each bonnet face inward along -normal: does it meet another bonnet face within 2 cm (a double-sided brim)?
from mathutils.bvhtree import BVHTree
bvs = list({v for i in bonnet for v in bm.faces[i].verts})
vi = {v: k for k, v in enumerate(bvs)}
blist = sorted(bonnet)
bvh = BVHTree.FromPolygons([mw @ v.co for v in bvs], [[vi[v] for v in bm.faces[i].verts] for i in blist])
nrm = mw.to_3x3()
double = 0
for i in blist:
    n = (nrm @ bm.faces[i].normal).normalized()
    hit = bvh.ray_cast(cen[i] - n * 0.0005, -n, 0.02)
    if hit[0] is not None:
        double += 1
print("faces with another bonnet face behind them within 2 cm", double, "of", len(blist))
xs = [cen[i] for i in blist]
print("bonnet extent rel head: x", round(min(c.x for c in xs) - head.x, 3), round(max(c.x for c in xs) - head.x, 3),
      "y", round(min(c.y for c in xs) - head.y, 3), round(max(c.y for c in xs) - head.y, 3),
      "z", round(min(c.z for c in xs) - head.z, 3), round(max(c.z for c in xs) - head.z, 3))
np.save(os.path.join(out, "bonnet_faces.npy"), np.array(blist))
# Render it alone.
bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.index not in bonnet], context="FACES")
bm.to_mesh(body.data)
bm.free()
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
sc.cycles.samples = 24
sc.render.resolution_x = sc.render.resolution_y = 640
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.01
c = Vector((head.x, head.y, head.z + 0.12))
for name, ang, up in (("front", 0, 0.1), ("side", 90, 0.1), ("back", 180, 0.1), ("q", 35, 0.3), ("below", 20, -0.9), ("belowback", 160, -0.7)):
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 1.3
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"b_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
