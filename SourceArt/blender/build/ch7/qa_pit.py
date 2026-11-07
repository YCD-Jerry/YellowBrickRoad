"""blender-asset-qa on SM_TreePit as exported, both objects together (so the rim against the soil is checked too).
blender -b --factory-startup --python qa_pit.py -- <fbx>"""
import sys

import bpy

sys.path.insert(0, "D:/GameDev/YellowBrickRoad/.claude/skills/blender-asset-qa/scripts")
path = sys.argv[sys.argv.index("--") + 1]
sys.argv = [sys.argv[0]]
import qa_check  # noqa: E402

for ob in list(bpy.data.objects):
    bpy.data.objects.remove(ob)
bpy.ops.import_scene.fbx(filepath=path)
names = [o.name for o in bpy.context.scene.objects if o.type == "MESH"]
r = qa_check.run(objects=names, profile="game", eps=0.0003, tol=0.006)
print("QA pass", r["pass"], "objects", names)
for o in names:
    ob = bpy.data.objects[o]
    m = r["objects"].get(o, {})
    print("QA", o, "dims", [round(d, 3) for d in ob.dimensions], {k: m.get(k) for k in ("tris", "islands", "inside_out_islands", "nonmanifold_edges", "degenerate_faces", "uv_maps", "materials")})
for e in r["errors"]:
    print("QA ERROR", str(e)[:220])
for w in r["warnings"]:
    print("QA warn", str(w)[:220])
print("QA zfighting", r.get("zfighting"), "floating", len(r.get("floating", [])))
for f in r.get("floating", [])[:10]:
    print("QA FLOAT", f)
zs = [(ob.matrix_world @ v.co).z for o in names for ob in [bpy.data.objects[o]] for v in ob.data.vertices]
print("QA z range", round(min(zs), 3), round(max(zs), 3))
