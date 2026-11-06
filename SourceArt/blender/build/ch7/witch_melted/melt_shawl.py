"""SM_WitchMelted, stage 1b: her shawl comes down last, on top of the heap her dress made, round where her collar fell, its two
ends sliding off onto the floor (in one simulation the shawl's weight at her back pulled it off behind the heap each time).

  blender -b --factory-startup --python melt_shawl.py -- --dress <stage 1 --no-shawl sim.blend> --out <folder> [--frames 90]

Writes <folder>/sim.blend with ClothesSettled = the dress and the shawl, the shawl's vertices last, as stage 2 (melt_build.py)
reads it: UV map 'Garment', attribute 'part' (3 for the shawl), the dress's vertex groups.
"""
import math
import os
import sys

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
DRESS = args[args.index("--dress") + 1]
OUT = args[args.index("--out") + 1]
FRAMES = int(args[args.index("--frames") + 1]) if "--frames" in args else 90
os.makedirs(OUT, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=DRESS)
sc = bpy.context.scene
sc.frame_start, sc.frame_end = 1, FRAMES
dress = sc.objects["ClothesSettled"]
for ob in list(sc.objects):
    if ob is not dress:
        bpy.data.objects.remove(ob)
me = dress.data
col_idx = dress.vertex_groups["collar"].index
collar = [v.co for v in me.vertices if any(g.group == col_idx and g.weight > 0.5 for g in v.groups)]
neck = sum(collar, Vector()) / len(collar)
top = max(v.co.z for v in me.vertices)
print("collar at", tuple(round(c, 3) for c in neck), "heap top", round(top, 3))

# The shawl as it was cut in stage 1 (the same rows, the same UVs), round her shoulders, open in front.
N_SHAWL, R_SHAWL = 96, 11
bm = bmesh.new()
uv_layer = bm.loops.layers.uv.new("Garment")
part_layer = bm.verts.layers.int.new("part")
rows = []
for i in range(R_SHAWL + 1):
    t = i / R_SHAWL
    row = []
    for j in range(N_SHAWL + 1):
        a = 0.32 + (math.tau - 0.64) * j / N_SHAWL
        r = 0.08 + 0.18 * t
        z = 1.205 - 0.37 * max(0.0, r - 0.09) - 2.1 * max(0.0, r - 0.185)
        front = max(0.0, math.cos(a)) ** 2
        z -= 0.2 * front * t
        v = bm.verts.new((r * 1.04 * math.sin(a), -r * 0.86 * math.cos(a), z))
        v[part_layer] = 3
        row.append((v, (0.29 * a, 0.21 * t)))
    rows.append(row)
for i in range(R_SHAWL):
    for j in range(N_SHAWL):
        quad = [rows[i][j], rows[i][j + 1], rows[i + 1][j + 1], rows[i + 1][j]]
        f = bm.faces.new([q[0] for q in quad])
        for loop, q in zip(f.loops, quad):
            loop[uv_layer].uv = q[1]
# Lowered onto the heap: flattened (her shoulders are gone), its neck over where her collar fell, turned with her slump,
# then lifted until it clears the cloth everywhere by a centimetre.
for v in bm.verts:
    v.co.z = (v.co.z - 1.205) * 0.32
yaw = math.atan2(neck.y, neck.x) - math.atan2(-1.0, 0.0) if neck.xy.length > 0.02 else 0.0
yaw *= 0.5
c, s = math.cos(yaw), math.sin(yaw)
for v in bm.verts:
    x, y = v.co.x, v.co.y
    v.co.x, v.co.y = c * x - s * y + neck.x, s * x + c * y + neck.y
tree = BVHTree.FromObject(dress, bpy.context.evaluated_depsgraph_get())
lift = 0.0
for v in bm.verts:
    hit = tree.ray_cast(Vector((v.co.x, v.co.y, 2.0)), Vector((0, 0, -1)))
    below = hit[0].z if hit[0] is not None else 0.0
    lift = max(lift, below + 0.012 - v.co.z)
for v in bm.verts:
    v.co.z += lift
print("shawl lifted to", round(lift, 3))
sme = bpy.data.meshes.new("Shawl")
bm.to_mesh(sme)
bm.free()
shawl = bpy.data.objects.new("Shawl", sme)
sc.collection.objects.link(shawl)

# Fall: the shawl a cloth, the heap and the floor solid.
bpy.ops.mesh.primitive_plane_add(size=6.0)
floor = bpy.context.object
floor.modifiers.new("Collision", "COLLISION")
floor.collision.thickness_outer = 0.004
floor.collision.cloth_friction = 12.0
dress.modifiers.new("Collision", "COLLISION")
dress.collision.thickness_outer = 0.004
dress.collision.cloth_friction = 14.0
cl = shawl.modifiers.new("Cloth", "CLOTH")
st = cl.settings
st.quality = 10
st.mass = 0.12
st.tension_stiffness = 10.0
st.compression_stiffness = 10.0
st.shear_stiffness = 5.0
st.bending_stiffness = 0.9
st.air_damping = 2.0
cc = cl.collision_settings
cc.use_collision = True
cc.distance_min = 0.004
cc.use_self_collision = True
cc.self_distance_min = 0.003
cc.self_friction = 10.0
cc.collision_quality = 4
cl.point_cache.frame_start, cl.point_cache.frame_end = 1, FRAMES
for f in range(1, FRAMES + 1):
    sc.frame_set(f)
    if f % 15 == 0:
        e = shawl.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
        print(f"frame {f}: shawl z {min(v.co.z for v in e.vertices):.3f}..{max(v.co.z for v in e.vertices):.3f}", flush=True)
        shawl.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()

dg = bpy.context.evaluated_depsgraph_get()
settled = bpy.data.meshes.new_from_object(shawl.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
bpy.data.objects.remove(shawl)
bpy.data.objects.remove(floor)
dress.modifiers.clear()
done = bpy.data.objects.new("ShawlSettled", settled)
sc.collection.objects.link(done)
bpy.ops.object.select_all(action="DESELECT")
dress.select_set(True)
done.select_set(True)
bpy.context.view_layer.objects.active = dress
bpy.ops.object.join()
print("clothes", len(dress.data.vertices), "verts")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "sim.blend"))
print("saved", os.path.join(OUT, "sim.blend"))
