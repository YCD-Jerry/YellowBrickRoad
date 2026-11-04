"""One tower, near and far, to judge the kit. Run: blender -b --factory-startup --python test_tower.py -- <out folder>"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import ec_blend as B
from ec_towers import tower

out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
B.clean_scene()
mats = B.look_materials()
B.sky_world()
B.sun()
mb = tower("T", 5.0, 60.0, q=2, n=16, cap="egg")
print("tris q2", mb.tris, "verts", len(mb.vx))
B.to_object(mb, mats)
print("tris q1", tower("T", 5.0, 60.0, q=1).tris, "q0", tower("T", 5.0, 60.0, q=0).tris)
B.camera((30, -70, 32), (0, 0, 31), lens=50)
B.render(out + "/tower_full.png", 540, 960, 32)
B.camera((10, -18, 42), (0, 0, 49), lens=50)
B.render(out + "/tower_top.png", 800, 800, 32)
B.camera((6, -10, 6), (0, 0, 8), lens=40)
B.render(out + "/tower_base.png", 800, 800, 32)
