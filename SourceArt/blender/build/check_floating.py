"""List parts that float: mesh islands that neither rest on the ground nor touch another island.
blender -b <file.blend> --python float_check.py -- [tolerance_m]
Two islands touch when their bounding boxes, grown by the tolerance, overlap (exact for axis-aligned
boxes; tilted parts can hide a small gap)."""
import sys

import bmesh
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
tol = float(argv[0]) if argv else 0.004

for obj in bpy.data.objects:
    if obj.type != "MESH":
        continue
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.verts.ensure_lookup_table()
    seen, islands = set(), []
    for v in bm.verts:
        if v.index in seen:
            continue
        stack, island = [v], []
        seen.add(v.index)
        while stack:
            cur = stack.pop()
            island.append(cur.co.copy())
            for e in cur.link_edges:
                o = e.other_vert(cur)
                if o.index not in seen:
                    seen.add(o.index)
                    stack.append(o)
        islands.append(island)
    boxes = []
    for pts in islands:
        lo = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
        hi = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
        boxes.append((lo, hi))

    def inside(p, box):
        lo, hi = box
        return all(lo[i] - tol <= p[i] <= hi[i] + tol for i in range(3))

    floating = []
    ground = min(b[0].z for b in boxes)
    for i, pts in enumerate(islands):
        if boxes[i][0].z <= ground + tol:
            continue                                  # rests on the floor
        touch = False
        for j, box in enumerate(boxes):
            if i == j:
                continue
            a, b = boxes[i], box
            if all(a[0][k] <= b[1][k] + tol and b[0][k] <= a[1][k] + tol for k in range(3)):
                touch = True
                break
        if not touch:
            lo, hi = boxes[i]
            c = (lo + hi) / 2
            # Report in Unity coordinates (x, y, z) = (-bx, bz, -by).
            floating.append(f"center=({-c.x:.3f},{c.z:.3f},{-c.y:.3f}) size=({hi.x - lo.x:.3f},{hi.z - lo.z:.3f},{hi.y - lo.y:.3f})")
    print(f"[float] {obj.name}: islands={len(islands)} floating={len(floating)}")
    for f in floating:
        print("    ", f)
    bm.free()
