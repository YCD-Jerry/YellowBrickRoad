"""Where the gate's complaints are, in kit coordinates: blender -b --factory-startup --python where.py -- NAME,NAME [eps]"""
import os
import sys
from collections import Counter, defaultdict

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

sys.path.insert(0, "D:/GameDev/YellowBrickRoad/SourceArt/blender/build/ch7")
import ch7_shapes
import ch7_props

args = sys.argv[sys.argv.index("--") + 1:]
names = args[0].split(",")
eps = float(args[1]) if len(args) > 1 else 0.0003


def point_in_tri(p, a, b, c, n):
    for u, v in ((a, b), (b, c), (c, a)):
        if (v - u).cross(p - u).dot(n) < 0:
            return False
    return True


for part in names:
    for ob in ch7_props.build(part):
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.verts.ensure_lookup_table()
        bm.faces.ensure_lookup_table()
        verts = [v.co.copy() for v in bm.verts]
        tris = [tuple(v.index for v in f.verts) for f in bm.faces]
        mats = [f.material_index for f in bm.faces]
        normals = [f.normal.copy() for f in bm.faces]
        slot = [m.name for m in ob.data.materials]
        bvh = BVHTree.FromPolygons(verts, tris, epsilon=0.0)
        sets = [set(t) for t in tris]
        found = Counter()
        for ti, t in enumerate(tris):
            a, b, c = (verts[i] for i in t)
            n = normals[ti]
            if n.length < 0.5:
                continue
            cen = (a + b + c) / 3
            for p in (cen, cen.lerp(a, 0.6), cen.lerp(b, 0.6), cen.lerp(c, 0.6)):
                for _, _, tj, _ in bvh.find_nearest_range(p, eps):
                    if tj is None or tj == ti or sets[ti] & sets[tj]:
                        continue
                    n2 = normals[tj]
                    if n.dot(n2) < 0.999:
                        continue
                    a2, b2, c2 = (verts[i] for i in tris[tj])
                    q = p - n2 * n2.dot(p - a2)
                    if point_in_tri(q, a2, b2, c2, n2):
                        key = (slot[mats[ti]], slot[mats[tj]], tuple(round(x * 25) / 25 for x in cen))
                        found[key] += 1
        print(f"WHERE {part}/{ob.name} z-fight clusters {len(found)}")
        for k, v in found.most_common(14):
            print("   z", v, k)
        # Edges whose two faces run them the same way.
        by = defaultdict(list)
        for f in bm.faces:
            vs = f.verts
            for i in range(3):
                u, w = vs[i].index, vs[(i + 1) % 3].index
                by[(min(u, w), max(u, w))].append(1 if u < w else -1)
        wrong = [e for e, d in by.items() if len(d) == 2 and d[0] == d[1]]
        spots = Counter(tuple(round(x * 12.5) / 12.5 for x in verts[e[0]]) for e in wrong)
        print(f"   inconsistent edges {len(wrong)}", spots.most_common(10))
        # Islands, and how far each is from all the others.
        parent = list(range(len(verts)))

        def find(i):
            while parent[i] != i:
                parent[i] = parent[parent[i]]
                i = parent[i]
            return i

        for t in tris:
            parent[find(t[0])] = find(t[1])
            parent[find(t[1])] = find(t[2])
        groups = defaultdict(list)
        for i in range(len(verts)):
            groups[find(i)].append(i)
        print(f"   islands {len(groups)}")
        bm.free()
