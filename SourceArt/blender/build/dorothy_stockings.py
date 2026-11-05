"""Chapter 8's Dorothy who has lost the silver shoes in the desert: the same model, the shoes painted as grey-white wool stockings.

The model SK_DorothyStockings.fbx comes from figure_build --only DorothyStockings (slim_feet). This writes the UV triangles of the
shoes (vertices most weighted to the foot and toe bones) to a JSON, and the socks' colour above them, for dorothy_stockings_paint.py.

  blender -b --factory-startup --python SourceArt/blender/build/dorothy_stockings.py -- --root D:/GameDev/YellowBrickRoad
"""
import json
import os
import sys

import bpy

root = sys.argv[sys.argv.index("--root") + 1]
folder = os.path.join(root, "Assets", "_Project", "Art", "Characters", "Dorothy")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(folder, "SK_DorothyStockings.fbx"))
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
mesh = body.data
names = {g.index: g.name for g in body.vertex_groups}


def is_shoe(v):
    feet = sum(g.weight for g in v.groups if "Foot" in names[g.group] or "Toe" in names[g.group])
    return feet > 0.5


shoe = [is_shoe(v) for v in mesh.vertices]
uv = mesh.uv_layers.active.data
tris = []
for p in mesh.polygons:
    if sum(shoe[i] for i in p.vertices) * 2 < len(p.vertices):
        continue
    loops = [uv[i].uv[:] for i in p.loop_indices]
    for k in range(1, len(loops) - 1):
        tris.append([loops[0], loops[k], loops[k + 1]])
print(f"[stockings] {sum(shoe)} of {len(shoe)} vertices, {len(tris)} UV triangles")
json.dump(tris, open(os.path.join(os.environ.get("STOCKINGS_OUT", folder), "stockings_uv.json"), "w"))
