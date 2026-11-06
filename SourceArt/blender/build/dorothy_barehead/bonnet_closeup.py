"""Close-ups of SM_Sunbonnet on the bare-head Dorothy: the brim's edge, the lining seen from below and in front, the back edge.
blender -b --factory-startup --python bonnet_closeup.py -- <dorothy dir> <hat fbx> <hat tex> <out>"""
import math
import os
import sys

import bpy
from mathutils import Vector

ddir, hat_fbx, hat_tex, out = sys.argv[sys.argv.index("--") + 1:][:4]
os.makedirs(out, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)


def load(fbx):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    new = [o for o in bpy.data.objects if o not in before]
    return next((o for o in new if o.type == "ARMATURE"), None), max((o for o in new if o.type == "MESH"), key=lambda o: len(o.data.vertices))


def tex_mat(m, path):
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    for l in list(nt.links):
        if l.to_socket == b.inputs["Base Color"]:
            nt.links.remove(l)
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = bpy.data.images.load(path)
    nt.links.new(t.outputs["Color"], b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.85


arm, body = load(os.path.join(ddir, "SK_DorothyBareHead.fbx"))
tex_mat(body.data.materials[0], os.path.join(ddir, "Textures", "T_Dorothy_BaseColor.png"))
tex_mat(body.data.materials[1], os.path.join(ddir, "Textures", "T_DorothyHairCap_BaseColor.jpg"))
head = arm.matrix_world @ arm.pose.bones["mixamorig:Head"].head
_, hat = load(hat_fbx)
hat.location += head
tex_mat(hat.data.materials[0], hat_tex)
w = bpy.data.worlds.new("W")
bpy.context.scene.world = w
w.use_nodes = True
w.node_tree.nodes["Background"].inputs["Color"].default_value = (0.8, 0.8, 0.82, 1)
sun = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", "SUN"))
sun.data.energy = 3.0
sun.rotation_euler = (math.radians(50), 0, math.radians(30))
bpy.context.scene.collection.objects.link(sun)
sc = bpy.context.scene
sc.render.engine = "CYCLES"
sc.cycles.samples = 48
sc.render.resolution_x = sc.render.resolution_y = 800
cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
sc.collection.objects.link(cam)
sc.camera = cam
cam.data.lens = 85
cam.data.clip_start = 0.01
h = Vector((head.x, head.y, head.z))
for name, eye, look in (
        ("brim_edge", h + Vector((0.16, -0.38, 0.22)), h + Vector((0.08, -0.12, 0.2))),
        ("lining_front", h + Vector((0.0, -0.45, 0.02)), h + Vector((0.0, 0.0, 0.17))),
        ("lining_below", h + Vector((0.12, -0.32, -0.12)), h + Vector((0.0, -0.05, 0.16))),
        ("back_edge", h + Vector((-0.14, 0.42, 0.05)), h + Vector((0.0, 0.1, 0.08))),
        ("top", h + Vector((0.1, -0.15, 0.6)), h + Vector((0.0, 0.0, 0.2)))):
    cam.location = eye
    cam.rotation_euler = (look - eye).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(out, f"close_{name}.png")
    bpy.ops.render.render(write_still=True)
print("done")
