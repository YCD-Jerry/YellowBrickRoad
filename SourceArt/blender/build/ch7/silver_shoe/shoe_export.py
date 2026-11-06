"""SM_SilverShoe, stage 4: ShoeLow as the game prop. One material slot (M_SilverShoe), origin on the ground under the middle of
the sole, toes to -y in Blender = +z in Unity. Writes <out>/SM_SilverShoe.fbx and <out>/SM_SilverShoe_qa.blend (for qa_check).
blender -b <s2>/low.blend --factory-startup --python shoe_export.py -- <out dir>"""
import os
import sys

import bpy

out = sys.argv[sys.argv.index("--") + 1]
os.makedirs(out, exist_ok=True)
for o in list(bpy.data.objects):
    if o.name != "ShoeLow":
        bpy.data.objects.remove(o)
ob = bpy.data.objects["ShoeLow"]
ob.name = "SM_SilverShoe"
ob.data.name = "SM_SilverShoe"
mat = bpy.data.materials.get("M_SilverShoe") or bpy.data.materials.new("M_SilverShoe")
ob.data.materials.clear()
ob.data.materials.append(mat)
ob.data.uv_layers[0].name = "UVMap"
bpy.ops.object.select_all(action="DESELECT")
ob.select_set(True)
bpy.context.view_layer.objects.active = ob
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
co = [v.co for v in ob.data.vertices]
print("bounds mm x", round(min(c.x for c in co) * 1000, 2), round(max(c.x for c in co) * 1000, 2), "y", round(min(c.y for c in co) * 1000, 2),
      round(max(c.y for c in co) * 1000, 2), "z", round(min(c.z for c in co) * 1000, 3), round(max(c.z for c in co) * 1000, 2))
print("tris", sum(len(p.vertices) - 2 for p in ob.data.polygons), "verts", len(ob.data.vertices))
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "SM_SilverShoe.fbx"), use_selection=True, object_types={"MESH"},
                         apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                         bake_space_transform=True, mesh_smooth_type="FACE", use_tspace=True, bake_anim=False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, "SM_SilverShoe_qa.blend"))
print("exported", os.path.getsize(os.path.join(out, "SM_SilverShoe.fbx")) // 1024, "KB")
