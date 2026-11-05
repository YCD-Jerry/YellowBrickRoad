import bpy, sys, json, os
sys.path.insert(0, r"D:\GameDev\YellowBrickRoad\.claude\skills\blender-asset-qa\scripts")
import qa_check
args = sys.argv[sys.argv.index("--")+1:]
out = args[0]; files = args[1:]
res = {}
for f in files:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f)
    obs = [o.name for o in bpy.data.objects if o.type == 'MESH']
    try:
        r = qa_check.run(objects=obs, profile="game")
    except Exception as e:
        r = {"exception": str(e)}
    r["_meshes"] = len(obs)
    res[os.path.basename(f)] = r
json.dump(res, open(out, "w"), ensure_ascii=False, default=str)
