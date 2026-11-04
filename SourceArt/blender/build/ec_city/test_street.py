"""Houses and shops in a row, seen from the street. Run: blender -b --factory-startup --python test_street.py -- <out folder>"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import ec_blend as B
from ec_street import house, shop

out = sys.argv[sys.argv.index("--") + 1]
B.clean_scene()
mats = B.look_materials()
B.sky_world(strength=0.6)
B.sun(azimuth_deg=150, elevation_deg=42, energy=3.2)
row = [(house("A0", 8, 8, 9, 2, 0), -13), (shop("Sw", "sweets"), -6), (house("B1", 8, 8, 12, 3, 1), 1), (shop("Cl", "clothes"), 8), (house("A2", 8, 8, 9, 2, 2), 15)]
for mb, x in row:
    print(mb.name, mb.tris)
    ob = B.to_object(mb, mats)
    ob.location = (x, 0, 0)
me = bpy.data.meshes.new("Ground")
me.from_pydata([(-500, -500, 0), (500, -500, 0), (500, 500, 0), (-500, 500, 0)], [], [(0, 1, 2, 3)])
g = bpy.data.objects.new("Ground", me)
me.materials.append(mats[0])
bpy.context.scene.collection.objects.link(g)
B.camera((1, -22, 2), (1, 0, 5), lens=26)
B.render(out + "/row.png", 1280, 640, 24)
B.camera((-3, -7.5, 1.6), (-6, -2.5, 2.3), lens=26)
B.render(out + "/shop_near.png", 900, 640, 24)
B.camera((10, -7, 1.6), (8, -2.5, 2.3), lens=26)
B.render(out + "/shop2_near.png", 900, 640, 24)
