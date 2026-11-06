"""SM_Sunbonnet: Dorothy's sunbonnet cut off the dorothy14_oz Tripo model (SK_Dorothy.fbx) as a hat of its own (N-175, the commander:
hats become props on a bare head).
- The bonnet: the pink faces grown from the crown (as bonnet_cut.py), less the spikes where it met her hair knot at the nape.
- One sheet: the brim's underside layer goes (its faces have the brim's top within `max_slab` behind them and face her head), so
  crown and brim are one surface; small holes are filled.
- Thickness: solidified inwards, `brim_t` on the brim and `crown_t` on the crown, rim closed; the inner layer keeps the outer
  cloth's UVs, so the lining is the same pink cloth.
- Its own texture: new UVs packed into 2048 x 2048, the colour baked from the Tripo atlas.
- Origin at her Head bone, axes as her model's, so in Unity it sits where it was with a mount at the bone's place in her root's frame.
Writes <out>/SM_Sunbonnet.fbx and T_Sunbonnet_BaseColor.png, and renders it alone and on her head.
blender -b --factory-startup --python sunbonnet_build.py -- <SK_Dorothy.fbx> <T_Dorothy_BaseColor.png> <out> [brim_t crown_t]"""
import colorsys
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

a = sys.argv[sys.argv.index("--") + 1:]
fbx, tex, out = a[:3]
brim_t = float(a[3]) if len(a) > 3 else 0.004
crown_t = float(a[4]) if len(a) > 4 else 0.0025
STAGE = os.environ.get("STAGE", "all")          # "sheet": stop after the one-sheet step and render it
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
img = bpy.data.images.load(tex)
W, H = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)
head = arm.matrix_world @ arm.pose.bones["mixamorig:Head"].head
mw = body.matrix_world


def colour(uv):
    return px[min(H - 1, max(0, int(uv[1] * H))), min(W - 1, max(0, int(uv[0] * W))), :3]


def hsv(c):
    h, s, v = colorsys.rgb_to_hsv(*[float(x) for x in c])
    return h * 360, s, v


def is_pink(c):
    h, s, v = hsv(c)
    return (h >= 320 or h <= 6) and 0.06 <= s <= 0.5 and v >= 0.42


# ---- The bonnet's faces, in her world space (metres).
src = bmesh.new()
src.from_mesh(body.data)
src.transform(mw)
src.normal_update()
src.faces.ensure_lookup_table()
uvl = src.loops.layers.uv.active
cols, cen = {}, {}
for f in src.faces:
    uvs = [l[uvl].uv for l in f.loops]
    mid = sum(uvs, Vector((0.0, 0.0))) / len(uvs)
    cols[f.index] = np.mean([colour(mid)] + [colour(mid.lerp(u, 0.6)) for u in uvs], axis=0)
    cen[f.index] = f.calc_center_median()
top = max(src.faces, key=lambda f: cen[f.index].z)
bonnet = {top.index}
todo = [top]
while todo:
    f = todo.pop()
    for e in f.edges:
        for g in e.link_faces:
            if g.index not in bonnet and cen[g.index].z >= head.z - 0.03 and is_pink(cols[g.index]):
                bonnet.add(g.index)
                todo.append(g)
# The spikes at the nape: bonnet faces low at the back, where it met the knot.
SPIKE_Z = float(os.environ.get("SPIKE_Z", "0.03"))
spikes = {i for i in bonnet if cen[i].z < head.z + SPIKE_Z and cen[i].y > head.y + 0.08}
bonnet -= spikes
# The brim's underside: another bonnet face (its top) within max_slab behind it, and facing her head.
blist = sorted(bonnet)
bvs = list({v for i in blist for v in src.faces[i].verts})
vi = {v: k for k, v in enumerate(bvs)}
bvh = BVHTree.FromPolygons([v.co.copy() for v in bvs], [[vi[v] for v in src.faces[i].verts] for i in blist])
centre = head + Vector((0, 0, 0.1))
MAX_SLAB = float(os.environ.get("MAX_SLAB", "0.02"))
under, slab = set(), []
for i in blist:
    f = src.faces[i]
    n = f.normal
    hit = bvh.ray_cast(cen[i] - n * 0.0003, -n, MAX_SLAB)
    if hit[0] is not None and n.dot(cen[i] - centre) < 0:
        under.add(i)
        slab.append(hit[3])
print("bonnet", len(bonnet), "spikes cut", len(spikes), "underside", len(under), "brim slab mm median", round(float(np.median(slab)) * 1000, 2) if slab else None)
keep = bonnet - under
# Strays the cut left: pieces of fewer than 20 faces.
seen, pieces = set(), []
for i in sorted(keep):
    if i in seen:
        continue
    p, st = [i], [src.faces[i]]
    seen.add(i)
    while st:
        g = st.pop()
        for e in g.edges:
            for h in e.link_faces:
                if h.index in keep and h.index not in seen:
                    seen.add(h.index)
                    p.append(h.index)
                    st.append(h)
    pieces.append(p)
pieces.sort(key=len, reverse=True)
print("pieces", [len(p) for p in pieces[:6]])
for p in pieces[1:]:
    if len(p) < 20:
        keep -= set(p)

# ---- A mesh of its own: the kept faces, origin at her Head bone.
bm = bmesh.new()
uvn = bm.loops.layers.uv.new("orig")
vmap = {}
for i in sorted(keep):
    f = src.faces[i]
    vs = []
    for v in f.verts:
        if v not in vmap:
            vmap[v] = bm.verts.new(v.co - head)
        vs.append(vmap[v])
    nf = bm.faces.new(vs)
    for l, ol in zip(nf.loops, f.loops):
        l[uvn].uv = ol[uvl].uv
src.free()
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
bm.normal_update()
# Holes: boundary loops other than the biggest one.
bnd = [e for e in bm.edges if e.is_boundary]
left, loops = set(bnd), []
while left:
    e = left.pop()
    loop, frontier = {e}, [e]
    while frontier:
        x = frontier.pop()
        for v in x.verts:
            for y in v.link_edges:
                if y in left:
                    left.discard(y)
                    loop.add(y)
                    frontier.append(y)
    loops.append(loop)
loops.sort(key=len, reverse=True)
print("boundary loops", [len(l) for l in loops[:8]])
HOLE_MAX = int(os.environ.get("HOLE_MAX", "30"))
filled = 0
for l in loops[1:]:
    if len(l) <= HOLE_MAX:
        r = bmesh.ops.holes_fill(bm, edges=list(l), sides=0)
        for f in r["faces"]:
            # A filled hole takes the UV of its nearest corner's face.
            for lp in f.loops:
                other = next((x for x in lp.vert.link_loops if x.face is not f), None)
                if other is not None:
                    lp[uvn].uv = other[uvn].uv
        filled += len(r["faces"])
print("holes filled with", filled, "faces")
# The sawtooth along its lower edge (where the colour growth stopped at her hair): teeth (faces with two or more edges on the
# border) eroded away, then the border smoothed along itself and put back on the cloth.
surface = BVHTree.FromBMesh(bm)
eroded = 0
for _ in range(int(os.environ.get("ERODE", "4"))):
    teeth = [f for f in bm.faces if sum(1 for e in f.edges if e.is_boundary) >= 2]
    if not teeth:
        break
    eroded += len(teeth)
    bmesh.ops.delete(bm, geom=teeth, context="FACES")
loose = [v for v in bm.verts if not v.link_faces]
bmesh.ops.delete(bm, geom=loose, context="VERTS")
for _ in range(int(os.environ.get("RELAX", "12"))):
    moves = {}
    for v in bm.verts:
        if not v.is_boundary:
            continue
        nb = [e.other_vert(v) for e in v.link_edges if e.is_boundary]
        if len(nb) == 2:
            moves[v] = v.co + 0.5 * ((nb[0].co + nb[1].co) / 2 - v.co)
    for v, co in moves.items():
        loc = surface.find_nearest(co)[0]
        v.co = loc if loc is not None else co
print("teeth eroded", eroded)
bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
me = bpy.data.meshes.new("SM_Sunbonnet")
bm.to_mesh(me)
bm.free()
hat = bpy.data.objects.new("SM_Sunbonnet", me)
bpy.context.scene.collection.objects.link(hat)
mat = bpy.data.materials.new("M_Sunbonnet")
me.materials.append(mat)
mat.use_nodes = True
nt = mat.node_tree
bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
bsdf.inputs["Roughness"].default_value = 0.85
src_tex = nt.nodes.new("ShaderNodeTexImage")
src_tex.image = img
src_uv = nt.nodes.new("ShaderNodeUVMap")
src_uv.uv_map = "orig"
nt.links.new(src_uv.outputs["UV"], src_tex.inputs["Vector"])
nt.links.new(src_tex.outputs["Color"], bsdf.inputs["Base Color"])
# Outward normals: most faces should face away from her head.
outward = sum(1 for p in me.polygons if p.normal.dot(p.center - Vector((0, 0, 0.1))) > 0)
print("faces facing out", outward, "of", len(me.polygons))
if outward < len(me.polygons) / 2:
    me.flip_normals()

if STAGE != "sheet":
    bpy.ops.object.select_all(action="DESELECT")
    hat.select_set(True)
    bpy.context.view_layer.objects.active = hat
    # ---- One level of subdivision: the Tripo bonnet is ~700 faces, its brim edge polygonal close up.
    SUBDIV = int(os.environ.get("SUBDIV", "1"))
    if SUBDIV:
        sub = hat.modifiers.new("Subsurf", "SUBSURF")
        sub.levels = sub.render_levels = SUBDIV
        sub.uv_smooth = "PRESERVE_CORNERS"
        sub.boundary_smooth = "PRESERVE_CORNERS"
        bpy.ops.object.modifier_apply(modifier="Subsurf")
        print("subdivided:", len(me.polygons), "faces")
    # ---- Thickness: brim thicker than the crown (a vertex group by how far a vertex is from her head's middle).
    vg = hat.vertex_groups.new(name="thick")
    for v in me.vertices:
        d = (v.co - Vector((0, 0, 0.1))).length
        r = (v.co.xy - Vector((0, 0.03))).length
        w = min(1.0, max(0.0, (r - 0.11) / 0.04))          # 0 over her crown, 1 out on the brim
        vg.add([v.index], crown_t / brim_t + (1 - crown_t / brim_t) * w, "REPLACE")
    sol = hat.modifiers.new("Solidify", "SOLIDIFY")
    sol.thickness = brim_t
    sol.offset = -1.0
    sol.use_rim = True
    sol.use_even_offset = True
    sol.use_quality_normals = True
    sol.vertex_group = "thick"
    sol.thickness_vertex_group = crown_t / brim_t
    bpy.context.view_layer.objects.active = hat
    hat.select_set(True)
    bpy.ops.object.modifier_apply(modifier="Solidify")
    print("solidified:", len(me.polygons), "faces")
    # Smooth, with the rim's edges kept sharp.
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(float(os.environ.get("SMOOTH_DEG", "50"))))
    # ---- Its own UVs and texture.
    packed = me.uv_layers.new(name="UVMap")
    me.uv_layers.active = packed
    bpy.ops.object.select_all(action="DESELECT")
    hat.select_set(True)
    bpy.context.view_layer.objects.active = hat
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(55), island_margin=0.004, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.pack_islands(margin=0.004)
    bpy.ops.object.mode_set(mode="OBJECT")
    baked = bpy.data.images.new("T_Sunbonnet_BaseColor", 2048, 2048, alpha=False)
    target = nt.nodes.new("ShaderNodeTexImage")
    target.image = baked
    nt.nodes.active = target
    emit = nt.nodes.new("ShaderNodeEmission")
    outn = next(n for n in nt.nodes if n.type == "OUTPUT_MATERIAL")
    nt.links.new(src_tex.outputs["Color"], emit.inputs["Color"])
    nt.links.new(emit.outputs["Emission"], outn.inputs["Surface"])
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.samples = 4
    sc.render.bake.margin = 8
    bpy.ops.object.bake(type="EMIT")
    baked.filepath_raw = os.path.join(out, "T_Sunbonnet_BaseColor.png")
    baked.file_format = "PNG"
    baked.save()
    # The final material: the baked map on the new UVs; the Tripo atlas and its UVs go.
    nt.links.new(bsdf.outputs["BSDF"], outn.inputs["Surface"])
    for n in (emit, src_tex, src_uv):
        nt.nodes.remove(n)
    nt.links.new(target.outputs["Color"], bsdf.inputs["Base Color"])
    me.uv_layers.remove(me.uv_layers["orig"])
    hat.vertex_groups.clear()
    print("texture baked")
    # ---- Export: kit space (Z up, she faces -y), as the other props.
    bpy.ops.object.select_all(action="DESELECT")
    hat.select_set(True)
    bpy.context.view_layer.objects.active = hat
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, "SM_Sunbonnet.fbx"), use_selection=True, object_types={"MESH"},
                             apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False)
    print("exported", len(me.polygons), "faces", sum(len(p.vertices) - 2 for p in me.polygons), "tris")

# ---- Renders: alone (six sides, backfaces red when DIAG_BACK), and on her head (bonnet faces of the body hidden).
for o in list(bpy.data.objects):
    if o.type == "MESH" and o not in (hat, body):
        bpy.data.objects.remove(o)
if os.environ.get("DIAG_BACK"):
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type = "RGBA"
    link = next(l for l in nt.links if l.to_socket == bsdf.inputs["Base Color"])
    col_src = link.from_socket
    nt.links.remove(link)
    nt.links.new(geo.outputs["Backfacing"], mix.inputs["Factor"])
    nt.links.new(col_src, mix.inputs[6])
    mix.inputs[7].default_value = (1, 0, 0, 1)
    nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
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
sc.render.resolution_x = sc.render.resolution_y = 640
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.01
hat.location = head
body.hide_render = True
c = Vector((head.x, head.y, head.z + 0.12))
views = (("front", 0, 0.1), ("side", 90, 0.1), ("back", 180, 0.1), ("q", 35, 0.3), ("below", 20, -0.9), ("belowback", 160, -0.7))
for name, ang, up in views:
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 1.3
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"hat_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
