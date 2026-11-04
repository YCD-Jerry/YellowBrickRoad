"""SM_Rock_Mossy: the road's and the forest's boulder, from Poly Haven's rock_moss_set_01 (CC0, polyhaven.com). One rock of the set on its own: about 1 m across, its origin on its base, its moss
made greener to sit in this world's turf (rock_mossy_grade.py does the texture). Run:
blender -b --factory-startup --python rock_mossy.py -- <folder with the set's fbx and graded maps> <out folder> [--list] [--pick <object name>]"""
import os
import sys
import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = argv[0], argv[1]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=os.path.join(src, "rock_moss_set_01_2k.fbx"))
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in meshes:
    print("ROCK", o.name, "dims", tuple(round(d, 2) for d in o.dimensions), "tris", sum(len(p.vertices) - 2 for p in o.data.polygons), "at", tuple(round(c, 2) for c in o.matrix_world.translation))
if "--list" in argv:
    sys.exit(0)
pick = argv[argv.index("--pick") + 1]
ob = bpy.data.objects[pick]
for o in meshes:
    if o is not ob:
        bpy.data.objects.remove(o)
for o in list(bpy.context.scene.objects):
    if o.type != "MESH":
        bpy.data.objects.remove(o)
bpy.context.view_layer.objects.active = ob
ob.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
# There are many of them in the forests: 16 000 triangles each would be millions, and the normal map keeps what the decimation takes.
d = ob.modifiers.new("Less", "DECIMATE")
d.ratio = 0.2
bpy.ops.object.modifier_apply(modifier=d.name)
me = ob.data
cos = [v.co for v in me.vertices]
low = Vector((min(c.x for c in cos), min(c.y for c in cos), min(c.z for c in cos)))
high = Vector((max(c.x for c in cos), max(c.y for c in cos), max(c.z for c in cos)))
across = max(high.x - low.x, high.y - low.y)
k = 1.0 / across
centre = (low + high) * 0.5
for v in me.vertices:
    # Its origin on the ground under its middle; the lowest of it a little under, as a stone lies.
    v.co = Vector((v.co.x - centre.x, v.co.y - centre.y, v.co.z - low.z - (high.z - low.z) * 0.06)) * k
me.update()
mat = bpy.data.materials.new("M_Rock_Mossy")
me.materials.clear()
me.materials.append(mat)
ob.name = "SM_Rock_Mossy"
print("size", tuple(round(d, 3) for d in ob.dimensions), "tris", sum(len(p.vertices) - 2 for p in me.polygons))
bpy.ops.export_scene.fbx(filepath=os.path.join(out, "SM_Rock_Mossy.fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
if "--render" in argv:
    r = argv[argv.index("--render") + 1]
    os.makedirs(r, exist_ok=True)
    mat.use_nodes = True
    b = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    t = mat.node_tree.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(os.path.join(out, "T_Rock_Mossy_BaseColor.png"))
    mat.node_tree.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.85
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import wood_props as W
    W.stage()
    W.shoot(r + "/rock_a.png", (1.2, -1.8, 1.0), (0, 0, 0.2), 45, 800, 620)
    W.shoot(r + "/rock_b.png", (-1.6, 1.3, 0.9), (0, 0, 0.2), 45, 800, 620)
