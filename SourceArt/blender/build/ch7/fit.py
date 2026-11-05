"""Do they fit? Each worn prop on its character, rest pose: blender -b --factory-startup --python fit.py -- <out folder> [names]"""
import os
import sys
import bpy
from math import radians
from mathutils import Euler, Vector

sys.path.insert(0, "D:/GameDev/YellowBrickRoad/SourceArt/blender/build/ch7")
import ch7_shapes
import ec_blend as B
from ch7_props import materials
from ch7_treasure import gift_bracelet, gift_collar_lion, gift_collar_toto, gift_stick, golden_cap

A = "D:/GameDev/YellowBrickRoad/Assets/_Project/Art/Characters/"
argv = sys.argv[sys.argv.index("--") + 1:]
out = argv[0]
only = argv[1].split(",") if len(argv) > 1 else None
os.makedirs(out, exist_ok=True)

# name: character, prop, place, rotation in degrees (the prop's z along the neck), views as (eye offset, target), lens
FITS = {
    "cap": ("Dorothy/SK_DorothyOz.fbx", golden_cap, (0.003, 0.03, 1.335), (-20, 0, 0), [((0.7, -1.1, 0.2), (0, -0.02, 1.3)), ((-1.2, -0.1, 0.1), (0, -0.02, 1.3)), ((-0.5, 1.2, 0.4), (0, -0.02, 1.3))], 60),
    "bracelet": ("Dorothy/SK_DorothyOz.fbx", gift_bracelet, (0.27, 0.01, 0.738), (0, -29, 0), [((0.5, -0.5, 0.1), (0.27, 0.01, 0.72)), ((0.1, -0.6, -0.2), (0.27, 0.01, 0.72))], 70),
    "toto": ("Toto/SK_Toto.fbx", gift_collar_toto, (0.0, -0.131, 0.257), (0, 0, 0), [((0.5, -0.9, 0.15), (0, -0.14, 0.26)), ((-0.9, -0.14, 0.15), (0, -0.14, 0.26)), ((0.4, 0.8, 0.5), (0, -0.14, 0.26))], 60),
    "lion": ("CowardlyLion/SK_CowardlyLion.fbx", gift_collar_lion, (0.005, -0.17, 1.07), (0, 0, 0), [((0.9, -2.6, 0.2), (0, -0.25, 0.95)), ((-2.6, -0.25, 0.3), (0, -0.25, 0.95)), ((1.8, 2.0, 1.0), (0, -0.25, 0.95))], 60),
    "stick": ("Scarecrow/SK_Scarecrow.fbx", gift_stick, (-0.46, 0.0, 0.0), (0, 0, 0), [((1.2, -2.4, 0.2), (-0.2, 0, 0.85)), ((-2.6, -0.5, 0.2), (-0.2, 0, 0.85))], 50),
}
for name, (char, fn, at, rot, views, lens) in FITS.items():
    if only and name not in only:
        continue
    B.clean_scene()
    bpy.ops.import_scene.fbx(filepath=A + char)
    grey = bpy.data.materials.new("Clay")
    grey.use_nodes = True
    next(n for n in grey.node_tree.nodes if n.type == "BSDF_PRINCIPLED").inputs["Base Color"].default_value = (0.62, 0.6, 0.56, 1)
    for ob in bpy.context.selected_objects:
        if ob.type == "MESH":
            ob.data.materials.clear()
            ob.data.materials.append(grey)
    mats = materials()
    prop = B.to_object(fn(name), mats)
    prop.location = at
    prop.rotation_euler = Euler([radians(a) for a in rot])
    B.sky_world(top=(0.3, 0.33, 0.38), horizon=(0.62, 0.56, 0.46), strength=0.8)
    B.sun(azimuth_deg=215, elevation_deg=42, energy=3.0)
    for i, (eye, target) in enumerate(views):
        t = Vector(target)
        B.camera(tuple(t + Vector(eye)), tuple(t), lens)
        bpy.context.scene.camera.data.clip_start = 0.01
        B.render(f"{out}/{name}_{'abc'[i]}.png", 560, 560, 20)
