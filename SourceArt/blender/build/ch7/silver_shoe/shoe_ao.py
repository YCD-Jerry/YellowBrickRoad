"""Ambient occlusion on ShoeLow itself (the high mesh sits on it, so a selected-to-active AO bake only sees the low mesh).
blender -b <s2>/low.blend --factory-startup --python shoe_ao.py -- <s2 dir>"""
import os
import sys

import bpy
import numpy as np

s2 = sys.argv[sys.argv.index("--") + 1]
sc = bpy.context.scene
low = bpy.data.objects["ShoeLow"]
high = bpy.data.objects["ShoeHigh"]
high.hide_render = True
if sc.world is None:
    sc.world = bpy.data.worlds.new("W")
sc.world.light_settings.distance = 0.025
sc.render.engine = "CYCLES"
sc.cycles.samples = 128
RES = 4096
img = bpy.data.images.new("ao", RES, RES, alpha=True)
img.colorspace_settings.is_data = True
m = low.data.materials[0]
t = m.node_tree.nodes.new("ShaderNodeTexImage")
t.image = img
m.node_tree.nodes.active = t
bpy.ops.object.select_all(action="DESELECT")
low.select_set(True)
bpy.context.view_layer.objects.active = low
bpy.ops.object.bake(type="AO", use_selected_to_active=False, margin=24, margin_type="EXTEND")
img.filepath_raw = os.path.join(s2, "ao.png")
img.file_format = "PNG"
img.save()
a = np.empty(RES * RES * 4, np.float32)
img.pixels.foreach_get(a)
print("ao mean", round(float(a[0::4].mean()), 3), "min", round(float(a[0::4].min()), 3))
