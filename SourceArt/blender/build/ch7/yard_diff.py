"""Compares two SM_CastleYard FBX: every object's vertices away from the tree pit must be the same (the rng sequence unchanged).
blender -b --factory-startup --python yard_diff.py -- <old.fbx> <new.fbx>"""
import sys
from math import sqrt

import bpy

old, new = sys.argv[sys.argv.index("--") + 1:][:2]


def load(path):
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob)
    bpy.ops.import_scene.fbx(filepath=path)
    out = {}
    for ob in bpy.context.scene.objects:
        if ob.type != "MESH":
            continue
        vs = [ob.matrix_world @ v.co for v in ob.data.vertices]
        out[ob.name.split(".")[0]] = (vs, len(ob.data.polygons))
    return out


a, b = load(old), load(new)
# The pit's centre in Blender's frame: find it from the new paving's hole, i.e. report the bounding box of vertices that differ.
for name in sorted(set(a) | set(b)):
    va, fa = a.get(name, ([], 0))
    vb, fb = b.get(name, ([], 0))
    sa = {(round(v.x, 4), round(v.y, 4), round(v.z, 4)) for v in va}
    sb = {(round(v.x, 4), round(v.y, 4), round(v.z, 4)) for v in vb}
    only_a, only_b = sa - sb, sb - sa
    print("DIFF", name, "verts", len(va), len(vb), "faces", fa, fb, "only old", len(only_a), "only new", len(only_b))
    for tag, s in (("old", only_a), ("new", only_b)):
        if s:
            xs, ys, zs = [p[0] for p in s], [p[1] for p in s], [p[2] for p in s]
            cx, cy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
            r = max(sqrt((p[0] - cx) ** 2 + (p[1] - cy) ** 2) for p in s)
            print("DIFF", name, tag, "x", round(min(xs), 3), round(max(xs), 3), "y", round(min(ys), 3), round(max(ys), 3), "z", round(min(zs), 3),
                  round(max(zs), 3), "centre", round(cx, 3), round(cy, 3), "radius", round(r, 3))
