"""Faces wound the wrong way. Blender draws both sides, Unity only the front, so a reversed face looks fine in every preview and is a hole in the game (the street arch's soffit was
one, for a day). From each face, look along its normal: if the first thing met more than a little way off is the back of something, the face is looking into a solid.
    blender -b --factory-startup --python ec_winding.py -- [part,part|all] [min_distance]
Prints each part's suspect area, largest first, and where the biggest patches are. Panels laid on a wall aren't counted: what's under them only sees their insides from close by."""
import sys
sys.path.insert(0, __file__.rsplit("\\", 1)[0] if "\\" in __file__ else __file__.rsplit("/", 1)[0])
from collections import defaultdict
from math import cos, sin
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import ec_city as C
from ec_kit import MATERIALS

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
which = args[0] if args else "all"
near = float(args[1]) if len(args) > 1 else 0.6


def build(part):
    if part in C.EXTRA:
        fn, kw, _ = C.EXTRA[part]
        return fn(part, q=2, **kw)
    return C.build(part, 2)


names = list(C.PARTS) + list(C.EXTRA) if which == "all" else which.split(",")
report = []
for part in names:
    mb = build(part)
    verts = [Vector(v) for v in mb.vx]
    faces = [list(f) for f in mb.faces]
    bvh = BVHTree.FromPolygons(verts, faces, all_triangles=False)
    total = bad = 0.0
    patches = defaultdict(float)
    mats = defaultdict(float)
    normals = []
    areas = []
    centres = []
    for f in faces:
        n = Vector((0.0, 0.0, 0.0))
        c = Vector((0.0, 0.0, 0.0))
        p0 = verts[f[0]]
        for a, b in zip(f, f[1:] + f[:1]):
            n += verts[a].cross(verts[b])
            c += verts[a]
        area = n.length / 2
        normals.append(n.normalized() if area > 0 else n)
        areas.append(area)
        centres.append(c / len(f))
    # Where it can be seen from: all round it, and from the ground wherever isn't inside something.
    lo = Vector((min(v.x for v in verts), min(v.y for v in verts), min(v.z for v in verts)))
    hi = Vector((max(v.x for v in verts), max(v.y for v in verts), max(v.z for v in verts)))
    mid = (lo + hi) / 2
    radius = (hi - lo).length * 0.75 + 3.0
    views = []
    for k in range(24):
        a_ = 6.2832 * k / 24
        for el in (0.04, 0.3, 0.8):
            views.append(Vector((mid.x + radius * cos(a_) * cos(el), mid.y + radius * sin(a_) * cos(el), lo.z + 1.6 + radius * sin(el))))
    grid = 14
    probes = [Vector(t) for t in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1))]
    for gx in range(grid):
        for gy in range(grid):
            for z in (1.6, (lo.z + hi.z) / 2):
                v = Vector((lo.x + (hi.x - lo.x) * (gx + 0.5) / grid, lo.y + (hi.y - lo.y) * (gy + 0.5) / grid, z))
                inside = 0
                for d in probes:
                    hit, hn, idx, dist = bvh.ray_cast(v, d, 500.0)
                    if hit is not None and normals[idx].dot(d) > 0.05:
                        inside += 1
                if inside < 2:
                    views.append(v)
    for i, f in enumerate(faces):
        area = areas[i]
        if area < 1e-3:
            continue
        total += area
        d = normals[i]
        hit, hn, idx, dist = bvh.ray_cast(centres[i] + d * 0.002, d, 500.0)
        if hit is None or dist < near or normals[idx].dot(d) <= 0.05:
            continue
        # It looks into a solid. Is its back ever in plain sight?
        seen = False
        for v in views:
            to = centres[i] - v
            if to.dot(d) <= 0.0 or to.length < 0.3:
                continue
            ln = to.length
            hit, hn, idx, dist = bvh.ray_cast(v, to / ln, ln + 0.01)
            if hit is not None and (idx == i or (hit - centres[i]).length < 0.02):
                seen = True
                break
        if seen:
            bad += area
            key = tuple(round(x / 2.0) * 2.0 for x in centres[i])
            patches[key] += area
            m_ = mb.mats[i]
            mats[MATERIALS[m_] if isinstance(m_, int) else m_] += area
    report.append((bad, total, part, sorted(patches.items(), key=lambda kv: -kv[1])[:6], dict(mats)))
report.sort(key=lambda r: -r[0])
for bad, total, part, patches, mats in report:
    print("%-22s suspect %8.2f m2 of %9.1f  %s" % (part, bad, total, " ".join("%s:%.1f" % kv for kv in sorted(mats.items(), key=lambda kv: -kv[1])[:4])))
    for key, a in patches:
        print("      near %s  %.2f m2" % (key, a))
