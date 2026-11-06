"""Dorothy without her sunbonnet (N-175, 2026-11-06): the bonnet is fused to the head of the dorothy14_oz Tripo model, so the
Golden Cap could only go on over it. figure_build builds DorothyBareHead and DorothyStockingsBareHead exactly as Dorothy and
DorothyStockings (same armature, bind pose and weights) and then calls bare_head(), which
- removes the faces of her head listed in drop_centres.npy (by their centres, metres, in the sized figure's world space): the
  bonnet, its ties and whatever of her hair it hid;
- adds the hair in graft.npz (positions in the same space, faces, UVs on the hair texture) as a second material slot,
  M_DorothyHairCap, its weights taken from the faces of her head it lies nearest (at most four bones, as Unity skins).
The original vertices keep their weights untouched, so Unity can swap sharedMesh on her renderer and set sharedMaterials to
{her body's, the hair's}. The data comes from the graft scripts in D:/GameDev/_wip/dorothy_hat (see docs/reviews/dorothy-barehead)."""
import os

import bmesh
import bpy
import numpy as np
from mathutils import Vector, kdtree
from mathutils.bvhtree import BVHTree

HAIR_MATERIAL = "M_DorothyHairCap"
MATCH_TOL = 0.0005     # a face to drop must lie within this of its recorded centre (m)


def bare_head(armature, body, data):
    mw = body.matrix_world
    inv = mw.inverted()
    head = armature.matrix_world @ armature.pose.bones["mixamorig:Head"].head
    drop_c = np.load(os.path.join(data, "drop_centres.npy"))
    g = np.load(os.path.join(data, "graft.npz"))
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.faces.ensure_lookup_table()
    bm.verts.ensure_lookup_table()
    dl = bm.verts.layers.deform.verify()
    uvl = bm.loops.layers.uv.active

    # The faces to drop, found by their centres.
    centres = [mw @ f.calc_center_median() for f in bm.faces]
    kd = kdtree.KDTree(len(centres))
    for i, c in enumerate(centres):
        kd.insert(c, i)
    kd.balance()
    drop = set()
    worst = 0.0
    for c in drop_c:
        co, i, d = kd.find(Vector(c))
        worst = max(worst, d)
        if d > MATCH_TOL:
            raise RuntimeError(f"bare_head: no face of hers at {tuple(round(x, 4) for x in c)} (nearest {d * 1000:.2f} mm)")
        drop.add(i)
    print(f"[figure_barehead] {len(drop)} faces of her head to drop, matched within {worst * 1000:.3f} mm")

    # Weights for the hair, from her head as it was (the faces above her chin and round her neck).
    src_faces = [f for f in bm.faces if centres[f.index].z > head.z - 0.08]
    sv = list({v for f in src_faces for v in f.verts})
    si = {v: n for n, v in enumerate(sv)}
    bvh = BVHTree.FromPolygons([mw @ v.co for v in sv], [[si[v] for v in f.verts] for f in src_faces])
    pos = [Vector(p) for p in g["pos"]]
    weights = []
    for p in pos:
        loc, nrm, fi, dist = bvh.find_nearest(p)
        acc = {}
        for v in src_faces[fi].verts:
            w_v = 1.0 / max((mw @ v.co - loc).length, 1e-5)
            for gidx, w in v[dl].items():
                acc[gidx] = acc.get(gidx, 0.0) + w * w_v
        top = sorted(acc.items(), key=lambda kv: -kv[1])[:4]
        total = sum(w for _, w in top)
        weights.append([(gidx, w / total) for gidx, w in top if w / total > 1e-3])

    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in drop], context="FACES")
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context="VERTS")

    # The hair, in the body's own space.
    mat = bpy.data.materials.get(HAIR_MATERIAL) or bpy.data.materials.new(HAIR_MATERIAL)
    if HAIR_MATERIAL not in [m.name for m in body.data.materials if m]:
        body.data.materials.append(mat)
    slot = [m.name if m else "" for m in body.data.materials].index(HAIR_MATERIAL)
    new_v = []
    for p, ws in zip(pos, weights):
        v = bm.verts.new(inv @ p)
        for gidx, w in ws:
            v[dl][gidx] = w
        new_v.append(v)
    bm.verts.index_update()
    counts, idx, uv = g["counts"], g["idx"], g["uv"]
    k = 0
    made = 0
    for n in counts:
        vs = [new_v[j] for j in idx[k:k + n]]
        try:
            f = bm.faces.new(vs)
        except ValueError:
            k += n
            continue
        f.material_index = slot
        for l, u in zip(f.loops, uv[k:k + n]):
            l[uvl].uv = (float(u[0]), float(u[1]))
        made += 1
        k += n
    bm.normal_update()
    bm.to_mesh(body.data)
    bm.free()
    body.data.update()
    print(f"[figure_barehead] {len(loose)} loose vertices gone; hair added: {len(new_v)} vertices, {made} of {len(counts)} faces, slot {slot} ({HAIR_MATERIAL})")
