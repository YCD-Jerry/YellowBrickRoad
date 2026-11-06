"""Close-ups of the textured shoe: toe cap and band, topline, back seam, heel, sole underside, inside.
blender -b <low.blend> --factory-startup --python closeups.py -- <object> <tex dir> <out dir>"""
import math
import os
import sys

import bpy
from mathutils import Vector

name, texdir, out = sys.argv[sys.argv.index("--") + 1:][:3]
sys.argv = [sys.argv[0], "--", name, "tex", os.path.join(out, "_c.png"), "900", texdir]
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "render_views.py"), encoding="utf-8").read()
src = src[:src.index("views = (")]                      # scene, material and camera set-up only
exec(src)
sc = bpy.context.scene
cam = sc.camera
cam.data.lens = 100
mm = 0.001
SHOTS = (
    ("toe_band", (60, -150, 95), (0, -75, 35)),
    ("topline_side", (110, 10, 90), (25, 20, 45)),
    ("back_seam", (25, 200, 70), (0, 120, 40)),
    ("heel", (95, 120, 20), (20, 75, 10)),
    ("sole_under", (60, -60, -120), (0, -30, 2)),
    ("inside", (5, 160, 170), (0, 10, 15)),
)
for vn, eye, look in SHOTS:
    e = Vector(eye) * mm
    l = Vector(look) * mm
    cam.location = e
    cam.rotation_euler = (l - e).to_track_quat("-Z", "Y").to_euler()
    pl.hide_render = vn == "sole_under"
    sc.render.filepath = os.path.join(out, f"close_{vn}.png")
    bpy.ops.render.render(write_still=True)
print("done")
