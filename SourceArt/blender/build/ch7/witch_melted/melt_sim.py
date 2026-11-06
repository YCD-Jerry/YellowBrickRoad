"""SM_WitchMelted, stage 1: her clothes fall in a heap as she melts (book XII: 'she fell down in a brown, melted, shapeless mass').
Her dress (bodice, gathered skirt with its dark band at the hem), its two sleeves sewn to the armholes and her fringed yellow shawl,
cut to the Witch as she is in the game (SK_WickedWitch, 1.45 m; ART-267), hang on a body that shrinks and sinks into the floor;
Blender's cloth lets them come down on themselves. The settled cloth is saved for stage 2.

  blender -b --factory-startup --python melt_sim.py -- --out D:/GameDev/_wip/melt [--frames 140] [--seed 3]

Blender world: z up, she faces -y (Unity +z). Each vertex keeps where it was on the garment: the UV map 'Garment' in metres
(u round, v up from the hem), the attribute 'part' (0 dress, 1 left sleeve, 2 right sleeve, 3 shawl), vertex groups waist, front, hem.
"""
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Vector

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = args[args.index("--out") + 1] if "--out" in args else "D:/GameDev/_wip/melt"
FRAMES = int(args[args.index("--frames") + 1]) if "--frames" in args else 140
SEED = int(args[args.index("--seed") + 1]) if "--seed" in args else 3
SLUMP = [float(x) for x in args[args.index("--slump") + 1].split(",")] if "--slump" in args else [-32.0, -12.0, 20.0]
FRICTION = float(args[args.index("--friction") + 1]) if "--friction" in args else 8.0
os.makedirs(OUT, exist_ok=True)
rng = random.Random(SEED)

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.frame_start, scene.frame_end = 1, FRAMES
scene.render.fps = 24

# ---------------------------------------------------------------- the dress
# Profile up from the hem: (z, half width, half depth, gathers). Measured off ART-267 at 1.45 m (1 px = 1.2 mm on the front view).
PROF = [(0.13, 0.29, 0.28, 1.0), (0.3, 0.265, 0.255, 0.9), (0.45, 0.235, 0.22, 0.75), (0.6, 0.2, 0.185, 0.5), (0.72, 0.165, 0.15, 0.25),
        (0.8, 0.118, 0.092, 0.0), (0.84, 0.11, 0.086, 0.0), (0.92, 0.126, 0.1, 0.0), (1.02, 0.142, 0.108, 0.0), (1.09, 0.15, 0.1, 0.0),
        (1.125, 0.14, 0.085, 0.0), (1.15, 0.1, 0.07, 0.0), (1.165, 0.062, 0.056, 0.0)]
N_AROUND = 96
GATHERS = 30


def prof_at(z):
    for (z0, w0, d0, g0), (z1, w1, d1, g1) in zip(PROF, PROF[1:]):
        if z <= z1:
            t = (z - z0) / (z1 - z0)
            t = t * t * (3 - 2 * t)
            return w0 + (w1 - w0) * t, d0 + (d1 - d0) * t, g0 + (g1 - g0) * t
    return PROF[-1][1:]


def body_point(th, z):
    w, d, g = prof_at(z)
    r = 1.0 + 0.075 * g * math.sin(GATHERS * th)
    return Vector((w * r * math.sin(th), -d * r * math.cos(th), z))   # th = 0 at her front (-y), round by her left


# Rows: evenly spaced along the profile's length, about 1.3 cm apart.
zs = [PROF[0][0]]
while zs[-1] < PROF[-1][0] - 1e-6:
    z = zs[-1]
    w, d, _ = prof_at(z)
    w2, d2, _ = prof_at(min(z + 0.005, PROF[-1][0]))
    slope = max(abs(w2 - w), abs(d2 - d)) / 0.005
    zs.append(min(PROF[-1][0], z + 0.013 / math.sqrt(1 + slope * slope)))

bm = bmesh.new()
uv_layer = bm.loops.layers.uv.new("Garment")
part_layer = bm.verts.layers.int.new("part")
deform = bm.verts.layers.deform.verify()
GROUPS = ["waist", "front", "hem", "shoulder_L", "shoulder_R", "cuff", "collar"]
uvs = {}


def add_grid(rows, part, closed_u=True):
    """rows: list of rows of (point, (u, v)); quads between rows; closed_u joins each row's ends (the closing quads' first column
    takes the u one step past the row's last)."""
    vs = []
    for row in rows:
        r = []
        for p, uv in row:
            v = bm.verts.new(p)
            v[part_layer] = part
            uvs[v] = uv
            r.append(v)
        vs.append(r)
    for i in range(len(vs) - 1):
        n = len(vs[i])
        for j in range(n if closed_u else n - 1):
            j1 = (j + 1) % n
            f = bm.faces.new((vs[i][j], vs[i][j1], vs[i + 1][j1], vs[i + 1][j]))
            for loop in f.loops:
                u, v = uvs[loop.vert]
                if closed_u and j1 == 0:
                    for row in (vs[i], vs[i + 1]):
                        if loop.vert is row[0]:
                            u = 2 * uvs[row[-1]][0] - uvs[row[-2]][0]
                loop[uv_layer].uv = (u, v)
    return vs


arc = [0.0]
for a, b in zip(zs, zs[1:]):
    arc.append(arc[-1] + (body_point(0.0, b) - body_point(0.0, a)).length)
dress_rows = []
for z, s in zip(zs, arc):
    w, d, _ = prof_at(z)
    circ = math.pi * (3 * (w + d) - math.sqrt((3 * w + d) * (w + 3 * d)))
    dress_rows.append([(body_point(math.tau * j / N_AROUND, z), (circ * j / N_AROUND, s)) for j in range(N_AROUND)])
dress = add_grid(dress_rows, 0, True)

# Vertex groups on the dress: the waist row, the front line (buttons), the hem row, the armholes, the collar.
bm.verts.ensure_lookup_table()
idx = {}
for name in GROUPS:
    idx[name] = len(idx)


def tag(v, name, w=1.0):
    v[deform][idx[name]] = w


waist_row = min(range(len(zs)), key=lambda i: abs(zs[i] - 0.83))
for v in dress[waist_row]:
    tag(v, "waist")
for v in dress[0]:
    tag(v, "hem")
for v in dress[-1]:
    tag(v, "collar")
for i, z in enumerate(zs):
    if 0.86 < z < 1.14:
        tag(dress[i][0], "front")

# ---------------------------------------------------------------- the sleeves, hanging a little out from her shoulders
SLEEVE_L, N_SLEEVE = 0.36, 24
shoulder_z = 1.075
sleeves = []
for side, part, grp in ((1, 1, "shoulder_L"), (-1, 2, "shoulder_R")):
    top = Vector((side * 0.172, 0.0, shoulder_z))
    axis = Vector((side * 0.28, 0.04, -1.0)).normalized()
    x = Vector((0.0, 1.0, 0.0)).cross(axis).normalized()
    y = axis.cross(x).normalized()
    rows = []
    n_rows = 28
    for i in range(n_rows + 1):
        t = i / n_rows
        r = 0.052 - 0.012 * t
        c = top + axis * (SLEEVE_L * t)
        rows.append([(c + (x * math.cos(math.tau * j / N_SLEEVE) + y * math.sin(math.tau * j / N_SLEEVE)) * r,
                      (2 * math.pi * r * j / N_SLEEVE, SLEEVE_L * t)) for j in range(N_SLEEVE)])
    vs = add_grid(rows, part, True)
    for v in vs[0]:
        tag(v, grp)
    for v in vs[-1]:
        tag(v, "cuff")
    sleeves.append((side, vs))

# Sewing: loose edges from each sleeve's top ring to the nearest dress vertices round its armhole.
dress_verts = [v for row in dress for v in row]
for side, vs in sleeves:
    for v in vs[0]:
        best = min(dress_verts, key=lambda d: (d.co - v.co).length)
        bm.edges.new((v, best))

# ---------------------------------------------------------------- the shawl: a cape of yellow wool round her shoulders, open in front
N_SHAWL, R_SHAWL = 96, 11
shawl_rows = []
for i in range(R_SHAWL + 1):
    t = i / R_SHAWL
    row = []
    for j in range(N_SHAWL + 1):
        a = 0.32 + (math.tau - 0.64) * j / N_SHAWL        # from her front left round the back to her front right
        r = 0.08 + 0.18 * t
        z = 1.205 - 0.37 * max(0.0, r - 0.09) - 2.1 * max(0.0, r - 0.185)
        # In front the two ends hang lower, as in ART-267, crossing to her waist.
        front = max(0.0, math.cos(a)) ** 2
        z -= 0.2 * front * t
        p = Vector((r * 1.04 * math.sin(a), -r * 0.86 * math.cos(a), z))
        row.append((p, (0.29 * a, 0.21 * t)))
    shawl_rows.append(row)
# --no-shawl: the dress alone; melt_shawl.py then lets the shawl fall onto the settled heap.
shawl = add_grid(shawl_rows, 3, False) if "--no-shawl" not in args else None

me = bpy.data.meshes.new("Clothes")
bm.to_mesh(me)
bm.free()
ob = bpy.data.objects.new("Clothes", me)
scene.collection.objects.link(ob)
for name in GROUPS:
    ob.vertex_groups.new(name=name)
# The wool of the dress folds in broad soft folds; the shawl's finer wool more readily.
stiff = ob.vertex_groups.new(name="stiff")
parts = me.attributes["part"].data
stiff.add([i for i in range(len(me.vertices)) if parts[i].value != 3], 1.0, "REPLACE")
stiff.add([i for i in range(len(me.vertices)) if parts[i].value == 3], 0.25, "REPLACE")
print("cloth verts", len(me.vertices), "faces", len(me.polygons), "sewing edges", sum(1 for e in me.edges if not e.link_faces) if hasattr(me.edges[0], "link_faces") else "?")

# ---------------------------------------------------------------- the body, and the floor
bpy.ops.mesh.primitive_plane_add(size=6.0, location=(0.0, 0.0, 0.0))
floor = bpy.context.object
floor.name = "Floor"
floor.modifiers.new("Collision", "COLLISION")
floor.collision.thickness_outer = 0.004
floor.collision.cloth_friction = 12.0

BODY = [(0.0, 0.08, 0.07), (0.4, 0.1, 0.08), (0.72, 0.14, 0.12), (0.83, 0.095, 0.072), (1.0, 0.128, 0.094), (1.09, 0.138, 0.085),
        (1.13, 0.12, 0.07), (1.16, 0.06, 0.05), (1.2, 0.045, 0.045), (1.33, 0.06, 0.07), (1.43, 0.0, 0.0)]
bb = bmesh.new()
rings = []
for z, w, d in BODY:
    if w == 0.0:
        rings.append([bb.verts.new((0.0, 0.0, z))])
        continue
    rings.append([bb.verts.new((w * math.sin(math.tau * j / 32), -d * math.cos(math.tau * j / 32), z)) for j in range(32)])
for a, b in zip(rings, rings[1:]):
    if len(b) == 1:
        for j in range(32):
            bb.faces.new((a[j], a[(j + 1) % 32], b[0]))
    else:
        for j in range(32):
            bb.faces.new((a[j], a[(j + 1) % 32], b[(j + 1) % 32], b[j]))
bb.faces.new(list(reversed(rings[0])))
# Her arms, inside the sleeves, so they hang until she goes.
for side, vs in sleeves:
    top = Vector((side * 0.172, 0.0, shoulder_z))
    axis = Vector((side * 0.28, 0.04, -1.0)).normalized()
    ret = bmesh.ops.create_cone(bb, cap_ends=True, segments=12, radius1=0.032, radius2=0.026, depth=SLEEVE_L)
    for v in ret["verts"]:
        local = v.co.copy()
        v.co = top + axis * (SLEEVE_L / 2) + axis.to_track_quat("Z", "Y") @ local
mb = bpy.data.meshes.new("Body")
bb.to_mesh(mb)
bb.free()
body = bpy.data.objects.new("Body", mb)
scene.collection.objects.link(body)
body.modifiers.new("Collision", "COLLISION")
body.collision.thickness_outer = 0.006
body.collision.cloth_friction = 2.0
# She melts: smaller and down into the floor over two seconds, from a short wait.
body.scale = (1.0, 1.0, 1.0)
for path in ("scale", "location", "rotation_euler"):
    body.keyframe_insert(path, frame=8)
# She sinks, and slumps forward and a little to her left as she goes, so the heap is not a ring.
body.scale = (0.35, 0.35, 0.03)
body.location = (0.0, 0.0, -0.06)
body.rotation_euler = tuple(math.radians(a) for a in SLUMP)
for path in ("scale", "location", "rotation_euler"):
    body.keyframe_insert(path, frame=60)
for fc in body.animation_data.action.fcurves if hasattr(body.animation_data.action, "fcurves") else []:
    for k in fc.keyframe_points:
        k.interpolation = "SINE"

# ---------------------------------------------------------------- cloth
cl = ob.modifiers.new("Cloth", "CLOTH")
s = cl.settings
s.quality = 10
s.mass = 0.2
s.tension_stiffness = 12.0
s.compression_stiffness = 12.0
s.shear_stiffness = 6.0
s.bending_stiffness = 0.7
s.bending_stiffness_max = 3.5
s.vertex_group_bending = "stiff"
s.air_damping = 1.5
s.use_sewing_springs = True
s.sewing_force_max = 0.0
c = cl.collision_settings
c.use_collision = True
c.distance_min = 0.004
c.use_self_collision = True
c.self_distance_min = 0.003
c.self_friction = FRICTION
c.collision_quality = 4
cl.point_cache.frame_start, cl.point_cache.frame_end = 1, FRAMES

for f in range(1, FRAMES + 1):
    scene.frame_set(f)
    if f % 20 == 0:
        dg = bpy.context.evaluated_depsgraph_get()
        e = ob.evaluated_get(dg).to_mesh()
        zmax = max(v.co.z for v in e.vertices)
        zmin = min(v.co.z for v in e.vertices)
        print(f"frame {f}: cloth z {zmin:.3f}..{zmax:.3f}", flush=True)
        ob.evaluated_get(dg).to_mesh_clear()

# The settled cloth, as a plain mesh with its UVs, parts and groups.
dg = bpy.context.evaluated_depsgraph_get()
settled = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
res = bpy.data.objects.new("ClothesSettled", settled)
scene.collection.objects.link(res)
for g in ob.vertex_groups:
    res.vertex_groups.new(name=g.name)
for v in me.vertices:
    for gg in v.groups:
        res.vertex_groups[gg.group].add([v.index], gg.weight, "REPLACE")
bpy.data.objects.remove(ob)
bpy.data.objects.remove(body)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "sim.blend"))
print("saved", os.path.join(OUT, "sim.blend"))
