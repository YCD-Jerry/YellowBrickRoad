"""Fifth try: the whole Kansas hairdo on the Oz head, rather than a cap mixed with what is left of the Oz curls.
Kansas graft: every hair-coloured face of the Kansas head (grown from the crown, plus the strands and curls that come within 6 mm of it),
less the bun and its ribbon at the nape (behind the head, below `bun_z` over her head bone), plus Kansas skin at her temples and
hairline where the Oz head has nothing.
Oz head kept: her face (grown from the nose over what lies on a head and is not hair; in the middle of her face, brows and the like
whatever, but not bangs standing off it), the knot and tail at the nape (behind, below `nape_z` over her head bone), skin under the
hair, everything below her head bone. The rest of her head goes: the bonnet, her curls and bangs.
Writes oz_drop.npy, graft_faces.npy, patch_faces.npy; renders five sides; prints the white pieces about her neck (the bonnet's ties).
blender -b --factory-startup --python graft5.py -- <oz fbx> <oz tex> <kansas fbx> <kansas tex> <icp .npy> <out> tol bun_z nape_z"""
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
oz_fbx, oz_tex, ks_fbx, ks_tex, icp_npy, out = a[:6]
tol, bun_z, nape_z = float(a[6]), float(a[7]), float(a[8])
PATCH_GAP = float(os.environ.get("PATCH_GAP", "0.003"))
PATCH_REACH = float(os.environ.get("PATCH_REACH", "0.03"))
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def load(fbx, tag):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == "ARMATURE")
    body = max((o for o in new if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    arm.name, body.name = tag + "_arm", tag
    return arm, body


def pixels(path):
    img = bpy.data.images.load(path)
    W, H = img.size
    return img, np.array(img.pixels[:], dtype=np.float32).reshape(H, W, 4)


def face_colours(bm, px):
    H, W = px.shape[:2]
    uvl = bm.loops.layers.uv.active
    out = {}
    for f in bm.faces:
        uvs = [l[uvl].uv for l in f.loops]
        mid = sum(uvs, Vector((0.0, 0.0))) / len(uvs)
        s = [px[min(H - 1, max(0, int(u[1] * H))), min(W - 1, max(0, int(u[0] * W))), :3] for u in [mid] + [mid.lerp(x, 0.6) for x in uvs]]
        out[f.index] = np.mean(s, axis=0)
    return out


def hsv(c):
    h, s, v = colorsys.rgb_to_hsv(*[float(x) for x in c])
    return h * 360, s, v


def is_skin(c):
    h, s, v = hsv(c)
    return 5 <= h <= 38 and 0.1 <= s <= 0.55 and v >= 0.55


def is_hair(c):
    h, s, v = hsv(c)
    return (h <= 32 or h >= 350) and s >= 0.42 and 0.12 <= v <= 0.75


def is_pink(c):
    h, s, v = hsv(c)
    return (h >= 300 or h <= 12) and 0.08 <= s <= 0.55 and v >= 0.35


def is_white(c):
    h, s, v = hsv(c)
    return s < 0.18 and v > 0.6


def islands(faces, allowed):
    """Connected pieces of `allowed` face indices (a bmesh's faces list)."""
    seen, out = set(), []
    for i in allowed:
        if i in seen:
            continue
        piece, todo = [i], [faces[i]]
        seen.add(i)
        while todo:
            g = todo.pop()
            for e in g.edges:
                for h in e.link_faces:
                    if h.index in allowed and h.index not in seen:
                        seen.add(h.index)
                        piece.append(h.index)
                        todo.append(h)
        out.append(piece)
    return out


def poly_bvh(faces):
    vs = list({v for f in faces for v in f.verts})
    vi = {v: i for i, v in enumerate(vs)}
    return BVHTree.FromPolygons([v.co.copy() for v in vs], [[vi[v] for v in f.verts] for f in faces])


oz_arm, oz = load(oz_fbx, "Oz")
ks_arm, ks = load(ks_fbx, "Kansas")
bpy.context.view_layer.update()
oz_img, oz_px = pixels(oz_tex)
ks_img, ks_px = pixels(ks_tex)
oz_head = oz_arm.matrix_world @ oz_arm.pose.bones["mixamorig:Head"].head
T = Matrix(np.load(icp_npy).tolist())
eye_z = oz_head.z + 0.115

# The Kansas figure, whole, in the Oz figure's place.
kb = bmesh.new()
kb.from_mesh(ks.data)
kb.faces.ensure_lookup_table()
ks_cols = face_colours(kb, ks_px)
kb.transform(T @ ks.matrix_world)
kb.normal_update()
kb.faces.ensure_lookup_table()
head_bvh = BVHTree.FromBMesh(kb)
kcen = {f.index: f.calc_center_median() for f in kb.faces}
khead = {i for i, c in kcen.items() if c.z > oz_head.z - 0.04 and (c - oz_head).length < 0.3}
khair = {i for i in khead if is_hair(ks_cols[i])}
top = max(kb.faces, key=lambda f: kcen[f.index].z)
main = {top.index}
todo = [top]
while todo:
    f = todo.pop()
    for e in f.edges:
        for g in e.link_faces:
            if g.index in khair and g.index not in main:
                main.add(g.index)
                todo.append(g)
main_bvh = poly_bvh([kb.faces[i] for i in main])
hair = set(main)
for p in islands(kb.faces, khair - main):
    if any(main_bvh.find_nearest(kcen[i], 0.006)[0] is not None for i in p):
        hair.update(p)
BUN_X = float(os.environ.get("BUN_X", "1"))
BUN_Y = float(os.environ.get("BUN_Y", "0.02"))
old_bun = {i for i in hair if kcen[i].y > oz_head.y + 0.02 and kcen[i].z < oz_head.z + 0.015}
if old_bun:
    print("bun box of old", [round(min(kcen[i][k] for i in old_bun) - oz_head[k], 3) for k in range(3)],
          [round(max(kcen[i][k] for i in old_bun) - oz_head[k], 3) for k in range(3)])
bun = {i for i in hair if kcen[i].y > oz_head.y + BUN_Y and kcen[i].z < oz_head.z + bun_z and abs(kcen[i].x - oz_head.x) < BUN_X}
hair -= bun
# Bits the bun box cut loose.
for p in islands(kb.faces, hair):
    if len(p) < 12:
        hair.difference_update(p)
hairf = [kb.faces[i] for i in hair]
hair_bvh = poly_bvh(hairf)
hair_verts = {v for f in hairf for v in f.verts}
hair_edge = {v for v in hair_verts if any(f.index not in hair for f in v.link_faces) or v.is_boundary}
print("kansas hair", len(hair), "main", len(main), "bun left out", len(bun))


def hair_near(c):
    loc, nrm, ci, dist = hair_bvh.find_nearest(c)
    if loc is None:
        return 1.0, 1.0
    return (c - loc).dot(nrm), dist


def head_d(c):
    hl, hn, hi, hd = head_bvh.find_nearest(c)
    return (c - hl).dot(hn) if hl is not None else 1.0


# The Oz head.
bm = bmesh.new()
bm.from_mesh(oz.data)
bm.normal_update()
bm.faces.ensure_lookup_table()
omw = oz.matrix_world
cols = face_colours(bm, oz_px)
cen = {f.index: omw @ f.calc_center_median() for f in bm.faces}
region = {f.index for f in bm.faces if cen[f.index].z > oz_head.z - 0.005 and (cen[f.index] - oz_head).length < 0.3}


def in_face(c):
    """The middle of her face: brows, eyes, nose, mouth, chin."""
    return abs(c.x - oz_head.x) < 0.058 and c.y < oz_head.y - 0.04 and c.z < eye_z + 0.04


BROW_TOP = float(os.environ.get("BROW_TOP", "0.104"))
brow_top = oz_head.z + BROW_TOP


def nape(c):
    return c.y > oz_head.y + 0.02 and c.z < oz_head.z + nape_z


def face_ok(i):
    c, col = cen[i], cols[i]
    if is_pink(col) and not is_skin(col):
        return False
    hd = head_d(c)
    if in_face(c):
        if c.z > brow_top:
            return is_skin(col) and not is_hair(col)     # above her brows: her forehead, not the bangs lying on it
        return not (is_hair(col) and hd > 0.003 and c.z > eye_z + 0.012)
    if is_skin(col) and not is_hair(col) and abs(c.x - oz_head.x) > 0.045 and abs(c.y - oz_head.y) < 0.05 and oz_head.z < c.z < eye_z + 0.03:
        return True                        # her ears
    return c.z < eye_z + 0.06 and abs(hd) < tol and is_skin(col) and not is_hair(col)


sclera = [cen[i].z - oz_head.z for i in region if in_face(cen[i]) and is_white(cols[i])]
brows = [cen[i].z - oz_head.z for i in region if in_face(cen[i]) and is_hair(cols[i]) and abs(head_d(cen[i])) < 0.003 and abs(cen[i].x - oz_head.x) > 0.01]
print("eye whites z", round(min(sclera), 3), round(float(np.median(sclera)), 3), round(max(sclera), 3),
      "flat hair in the face z", np.round(np.percentile(brows, [5, 25, 50, 75, 95]), 3) if brows else None)
nose = min((f for f in bm.faces if f.index in region and abs(cen[f.index].x - oz_head.x) < 0.01 and cen[f.index].z < oz_head.z + 0.12),
           key=lambda f: cen[f.index].y)
face = {nose.index}
todo = [nose]
while todo:
    f = todo.pop()
    for e in f.edges:
        for g in e.link_faces:
            i = g.index
            if i not in face and i in region and face_ok(i):
                face.add(i)
                todo.append(g)
keep = set(face) | {i for i in region if in_face(cen[i]) and face_ok(i)}     # her eyes are pieces of their own
rule = {i: "mid" for i in keep - face}
for i in region:
    if i in keep:
        continue
    c = cen[i]
    if nape(c):
        if is_pink(cols[i]) and not is_skin(cols[i]):
            continue                       # the bonnet's back flap
        out_dir = (c - (oz_head + Vector((0, 0, 0.06))))
        if (omw.to_3x3() @ bm.faces[i].normal).normalized().dot(out_dir.normalized()) < -0.2:
            continue                       # facing in: the inside of the bonnet's rim
        d, dist = hair_near(c)
        if not (-0.001 < d < 0.004 and dist < 0.02):
            keep.add(i)                    # under the Kansas hair it fills where the bun was cut off
            rule[i] = "nape"
    elif is_skin(cols[i]) and not is_hair(cols[i]):
        d, dist = hair_near(c)
        if d < 0 and dist < 0.05:
            keep.add(i)                    # skin under the hair
            rule[i] = "under"
drop = region - keep
for p in islands(bm.faces, {f.index for f in bm.faces if f.index not in drop}):
    if len(p) < 80 and all(i in region for i in p) and not any(in_face(cen[i]) for i in p):
        drop.update(p)
# The ends of her curls below the head region, cut loose from the rest of them: loose hair pieces about her head, not the tail.
tips = 0
for p in islands(bm.faces, {f.index for f in bm.faces if f.index not in drop}):
    if len(p) >= 150:
        continue
    mid = sum((cen[i] for i in p), Vector()) / len(p)
    if (mid - oz_head).length > 0.25 or nape(mid) or (len(p) > 3 and sum(1 for i in p if is_hair(cols[i])) < 0.5 * len(p)):
        continue
    drop.update(p)
    tips += 1
print("loose curl ends dropped", tips)
# Anything dropped that is skin lying on her head where the hair does not cover it would show as a hole: it stays.
back = 0
for i in list(drop):
    c = cen[i]
    hl, hn, hi, hd = head_bvh.find_nearest(c)
    if hl is None or abs((c - hl).dot(hn)) > 0.012 or not is_skin(cols[i]) or is_hair(cols[i]) or is_pink(cols[i]):
        continue
    if hair_bvh.ray_cast(c + hn * 0.0005, hn, 0.03)[0] is None:
        drop.discard(i)
        rule[i] = "again"
        back += 1
print("face", len(face), "kept again", back, "region", len(region), "drop", len(drop))
kept_bvh = BVHTree.FromPolygons([omw @ v.co for v in bm.verts], [[v.index for v in f.verts] for f in bm.faces if f.index not in drop])

# Kansas skin at her temples and hairline, where the Oz head has nothing.
edge_pts = [v.co.copy() for v in hair_edge]
from mathutils import kdtree
kd = kdtree.KDTree(len(edge_pts))
for n, p in enumerate(edge_pts):
    kd.insert(p, n)
kd.balance()
PATCH_SINK = float(os.environ.get("PATCH_SINK", "0.001"))
core = set()
why = {}
for i in khead - hair - bun:
    c = kcen[i]
    col = ks_cols[i]
    tb = abs(c.x - oz_head.x) > 0.04 and abs(c.z - eye_z) < 0.04 and oz_head.y - 0.07 < c.y < oz_head.y
    def no(r):
        if tb:
            why[r] = why.get(r, 0) + 1
    if c.z < oz_head.z + 0.03 or c.y > oz_head.y - 0.015:
        no("box"); continue
    if abs(c.x - oz_head.x) < 0.058 and c.z < oz_head.z + float(os.environ.get("MID_LOW", "0.075")):
        no("middle"); continue             # her own eyes and brows only
    if kd.find(c)[2] > PATCH_REACH:
        no("reach"); continue
    n = kb.faces[i].normal
    if hair_bvh.ray_cast(c + n * 0.0005, n, 0.015)[0] is not None:
        no("under hair"); continue
    hit = kept_bvh.ray_cast(c - n * 0.008, n, 0.016)
    if hit[0] is not None and hit[1].dot(n) > 0.3:
        no("oz over"); continue
    no("taken")
    core.add(i)
print("temple box", why)
# One ring more, so that the patch runs under the edge of her face, and sunk a little so that her face lies over it.
patch = set(core)
for i in core:
    for v in kb.faces[i].verts:
        for g in v.link_faces:
            if g.index in khead and g.index not in hair and g.index not in bun:
                patch.add(g.index)
patch_kept = set()
for p in islands(kb.faces, patch):
    if len(p) >= 3:
        patch_kept.update(p)
sunk = {v for i in patch_kept for v in kb.faces[i].verts}
conformed = 0
for v in sunk:
    if any(f.index in hair for f in v.link_faces):
        continue
    n = v.normal
    hit = kept_bvh.ray_cast(v.co - n * 0.008, n, 0.016)
    if hit[0] is not None and hit[1].dot(n) > 0.3:
        v.co = hit[0] - n * (PATCH_SINK + 0.0002)        # slipped under her face where the two overlap
        conformed += 1
    else:
        v.co -= n * PATCH_SINK
print("patch verts slipped under her face", conformed, "of", len(sunk))
print("temple patch core", len(core), "with its ring", len(patch), "kept", len(patch_kept))

# White pieces about her neck: the bonnet's ties, and the knot.
white = {f.index for f in bm.faces if f.index not in drop and is_white(cols[f.index])
         and cen[f.index].z > oz_head.z - 0.16 and (cen[f.index] - oz_head).length < 0.25}
for p in sorted(islands(bm.faces, white), key=len, reverse=True)[:14]:
    pts = [cen[i] for i in p]
    lo = [round(min(q[k] for q in pts) - oz_head[k], 3) for k in range(3)]
    hi = [round(max(q[k] for q in pts) - oz_head[k], 3) for k in range(3)]
    print("white piece", len(p), "from", lo, "to", hi)

ties = set()
for p in islands(bm.faces, white):
    ys = [cen[i].y - oz_head.y for i in p]
    zs = [cen[i].z - oz_head.z for i in p]
    if max(ys) - min(ys) < 0.05 and max(ys) < -0.02 and min(zs) > -0.125 and max(zs) < 0.02:
        ties.update(p)
print("ties", len(ties))
np.save(os.path.join(out, "tie_faces.npy"), np.array(sorted(ties)))
graft = hair | patch_kept
# Strands touching nothing (no other piece of the graft and nothing of hers within 2 mm) are wisps left in the air: they go.
gpieces = islands(kb.faces, graft)
floating = 0
for n, p in enumerate(gpieces):
    others = [kb.faces[i] for q in gpieces[:n] + gpieces[n + 1:] for i in q]
    if not others:
        continue
    pset = set(p)
    ov = list({v for f in others for v in f.verts})
    oi = {v: k for k, v in enumerate(ov)}
    obvh = BVHTree.FromPolygons([v.co.copy() for v in ov], [[oi[v] for v in f.verts] for f in others])
    touch = False
    for v in {v for i in p for v in kb.faces[i].verts}:
        if obvh.find_nearest(v.co, 0.002)[0] is not None or kept_bvh.find_nearest(v.co, 0.002)[0] is not None:
            touch = True
            break
    if not touch:
        graft -= pset
        floating += 1
print("graft pieces", len(gpieces), "floating ones dropped", floating)
import json


def uv_polys(b, ids):
    uvl = b.loops.layers.uv.active
    return [[list(l[uvl].uv) for l in b.faces[i].loops] for i in ids]


oz_hair_ids = [i for i in region if is_hair(cols[i])]
json.dump({"oz_face": uv_polys(bm, [i for i in face if is_skin(cols[i])]), "oz_hair": uv_polys(bm, oz_hair_ids),
           "ks_hair": uv_polys(kb, sorted(hair)), "ks_patch": uv_polys(kb, sorted(patch_kept))},
          open(os.path.join(out, "uv_sets.json"), "w"))
np.save(os.path.join(out, "oz_drop.npy"), np.array(sorted(drop)))
np.save(os.path.join(out, "graft_faces.npy"), np.array(sorted(graft)))
np.save(os.path.join(out, "patch_faces.npy"), np.array(sorted(patch_kept)))
# For figure_barehead.py: the graft as it stands (Oz figure's world space, metres), its UVs on the Kansas atlas.
kb.verts.ensure_lookup_table()
gf = sorted(graft)
gv = sorted({v.index for i in gf for v in kb.faces[i].verts})
gi = {v: n for n, v in enumerate(gv)}
uvl_k = kb.loops.layers.uv.active
np.savez(os.path.join(out, "graft.npz"), pos=np.array([list(kb.verts[v].co) for v in gv]),
         counts=np.array([len(kb.faces[i].verts) for i in gf]),
         idx=np.array([gi[v.index] for i in gf for v in kb.faces[i].verts]),
         uv=np.array([list(l[uvl_k].uv) for i in gf for l in kb.faces[i].loops]),
         patch=np.array([i in patch_kept for i in gf]))
bmesh.ops.delete(kb, geom=[f for f in kb.faces if f.index not in graft], context="FACES")
kb.to_mesh(ks.data)
kb.free()
ks.parent = None
ks.modifiers.clear()
ks.matrix_world = Matrix.Identity(4)
if os.environ.get("TIES_DROP"):
    drop |= ties
np.save(os.path.join(out, "drop_centres.npy"), np.array([list(cen[i]) for i in sorted(drop)]))
bmesh.ops.delete(bm, geom=[bm.faces[i] for i in drop], context="FACES")
bm.to_mesh(oz.data)
bm.free()


def textured(ob, img):
    for m in ob.data.materials:
        m.use_nodes = True
        nt = m.node_tree
        b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = img
        nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
        b.inputs["Roughness"].default_value = 0.8
        if os.environ.get("DIAG_BACK"):
            geo = nt.nodes.new("ShaderNodeNewGeometry")
            mix = nt.nodes.new("ShaderNodeMix")
            mix.data_type = "RGBA"
            nt.links.new(geo.outputs["Backfacing"], mix.inputs["Factor"])
            nt.links.new(t.outputs["Color"], mix.inputs[6])
            mix.inputs[7].default_value = (1, 0, 0, 1)
            nt.links.new(mix.outputs[2], b.inputs["Base Color"])


textured(oz, oz_img)
if os.environ.get("DIAG_RULES"):
    kept_ids = [i for i in range(len(cen)) if i not in drop]
    tint = {"mid": (0.1, 0.2, 1), "nape": (1, 0.9, 0.1), "under": (0.1, 0.9, 0.9), "again": (0.9, 0.1, 0.8)}
    slot = {}
    for k, col in tint.items():
        m = bpy.data.materials.new("R_" + k)
        m.use_nodes = True
        next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (*col, 1)
        oz.data.materials.append(m)
        slot[k] = len(oz.data.materials) - 1
    for poly, fi in zip(oz.data.polygons, kept_ids):
        if fi in rule:
            poly.material_index = slot[rule[fi]]
if os.environ.get("TIES_SHOW") and not os.environ.get("TIES_DROP"):
    mg = bpy.data.materials.new("Magenta")
    mg.use_nodes = True
    next(n for n in mg.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.9, 0.05, 0.8, 1)
    oz.data.materials.append(mg)
    mi = len(oz.data.materials) - 1
    kept_ids = [i for i in range(len(cen)) if i not in drop]
    for poly, fi in zip(oz.data.polygons, kept_ids):
        if fi in ties:
            poly.material_index = mi
render_ks = os.environ.get("RENDER_KS_TEX")
textured(ks, bpy.data.images.load(render_ks) if render_ks else ks_img)
if os.environ.get("PATCH_GREEN"):
    g = bpy.data.materials.new("Green")
    g.use_nodes = True
    next(n for n in g.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.1, 0.9, 0.1, 1)
    ks.data.materials.append(g)
    gi = len(ks.data.materials) - 1
    for poly, fi in zip(ks.data.polygons, sorted(graft)):
        if fi in patch_kept:
            poly.material_index = gi
for o in list(bpy.data.objects):
    if o.type == "MESH" and o not in (oz, ks):
        bpy.data.objects.remove(o)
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
c = Vector((oz_head.x, oz_head.y, oz_head.z + 0.08))
for name, ang, up in (("front", 0, 0.1), ("side", 90, 0.1), ("side2", -90, 0.1), ("q", 35, 0.25), ("bq", 140, 0.3), ("back", 180, 0.1)):
    an = math.radians(ang)
    eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 1.1
    cam.location = eye
    cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"g_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
