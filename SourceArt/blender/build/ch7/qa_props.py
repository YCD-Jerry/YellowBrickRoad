"""The asset gate on Chapter 7's props as exported: blender -b --factory-startup --python qa_props.py -- <fbx folder>"""
import glob
import json
import os
import sys
import bpy

folder = sys.argv[sys.argv.index("--") + 1]
sys.path.insert(0, "D:/GameDev/YellowBrickRoad/.claude/skills/blender-asset-qa/scripts")
sys.argv = [sys.argv[0]]
import qa_check

SMALL = ("SM_SilverWhistle", "SM_GiftBracelet", "SM_GiftCollarToto", "SM_LionCageLock", "SM_GoldenCap", "SM_GiftOilCan", "SM_GiftAxe", "SM_GiftStick", "SM_MonkeyKingChain")
for path in sorted(glob.glob(folder + "/*.fbx")):
    part = os.path.splitext(os.path.basename(path))[0]
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob)
    for me in list(bpy.data.meshes):
        bpy.data.meshes.remove(me)
    bpy.ops.import_scene.fbx(filepath=path)
    names = [ob.name for ob in bpy.context.selected_objects if ob.type == "MESH"]
    for n in names:
        ob = bpy.data.objects[n]
        small = part in SMALL
        r = qa_check.run(objects=[n], profile="game", eps=0.0002 if small else 0.0003, tol=0.002 if small else 0.006)
        print(f"QA {part}/{n} pass {r['pass']} dims {[round(d, 3) for d in ob.dimensions]}")
        print("   floating", len(r.get("floating", [])), "z", r.get("zfighting"))
        for e in [x for x in r["errors"] if "floating" not in x][:6]:
            print("   ERROR", str(e)[:200])
        for w in r["warnings"][:6]:
            print("   warn", str(w)[:200])
        m = r["objects"].get(n, {})
        print("   ", json.dumps({k: m[k] for k in m if k in ("tris", "islands", "inside_out_islands", "inconsistent_normals_edges", "degenerate_faces", "zero_length_edges", "nonmanifold_edges", "boundary_edges", "uv_maps", "materials", "scale")})[:320])
