"""Where are the faint lines on the toe? Rays from the diagnostic toe camera through given pixels (700 px frame) onto ShoeHigh,
the hit points in mm, then the stage-1 quantities there.
blender -b <s2>/low.blend --factory-startup --python locate_lines.py -- <s1 dir> x1,y1 x2,y2 ..."""
import math
import os
import sys

import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

args = sys.argv[sys.argv.index("--") + 1:]
s1 = args[0]
pix = [tuple(float(v) for v in a.split(",")) for a in args[1:]]
high = bpy.data.objects["ShoeHigh"]
dg = bpy.context.evaluated_depsgraph_get()
bvh = BVHTree.FromObject(high, dg)
eye = Vector((0.06, -0.15, 0.095))
look = Vector((0.0, -0.075, 0.035))
rot = (look - eye).to_track_quat("-Z", "Y")
lens, sensor = 100.0, 36.0
F = np.load(os.path.join(s1, "fields.npz"))
ys = F["ys"]
for px, py in pix:
    # Pixel to camera ray (square frame, sensor fit auto = 36 mm wide).
    u = (px / 700.0 - 0.5) * sensor / lens
    v = (0.5 - py / 700.0) * sensor / lens
    d = rot @ Vector((u, v, -1.0)).normalized()
    hit, nrm, _, _ = bvh.ray_cast(eye, d, 1.0)
    if hit is None:
        print(px, py, "no hit")
        continue
    x, y, z = (c * 1000 for c in hit)
    zb = float(np.interp(y, ys, F["zb_y"]))
    w = float(np.interp(y, ys, F["w_y"]))
    H = float(np.interp(y, ys, F["H_y"]))
    c = float(np.interp(y, ys, F["c_y"]))
    print(f"pixel ({px:.0f},{py:.0f}) -> mm ({x:.1f}, {y:.1f}, {z:.1f}); z-zb {z - zb:.1f}; w {w:.1f} H {H:.1f}; s {(abs(x - c) / max(w, 1e-3)):.3f}; "
          f"u {((z - zb) / max(H, 1e-3)):.3f}; normal ({nrm.x:.2f}, {nrm.y:.2f}, {nrm.z:.2f})")
