"""SM_Sunbonnet against the bonnet it came from: SK_Dorothy as she is (top row) and SK_DorothyBareHead wearing the prop at her Head
bone (bottom row), from the same four cameras; counts the hair points that come out through the bonnet.
blender -b --factory-startup --python bonnet_compare.py -- <dorothy dir> <hat fbx> <hat tex> <out>"""
import math
import os
import sys

import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

ddir, hat_fbx, hat_tex, out = sys.argv[sys.argv.index("--") + 1:][:4]
os.makedirs(out, exist_ok=True)


def scene_base():
    bpy.ops.wm.read_factory_settings(use_empty=True)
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
    sc.cycles.samples = 32
    sc.render.resolution_x = sc.render.resolution_y = 640
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.lens = 85
    cam.data.clip_start = 0.01
    return cam


def load(fbx):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=fbx)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next((o for o in new if o.type == "ARMATURE"), None)
    mesh = max((o for o in new if o.type == "MESH"), key=lambda o: len(o.data.vertices))
    return arm, mesh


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


def shoot(cam, head, tag):
    c = Vector((head.x, head.y, head.z + 0.1))
    for name, ang, up in (("front", 0, 0.1), ("q", 35, 0.25), ("side", 90, 0.1), ("back", 180, 0.12)):
        an = math.radians(ang)
        eye = c + Vector((math.sin(an), -math.cos(an), up)).normalized() * 1.3
        cam.location = eye
        cam.rotation_euler = (c - eye).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.render.filepath = os.path.join(out, f"{tag}_{name}.png")
        bpy.ops.render.render(write_still=True)


cam = scene_base()
arm, body = load(os.path.join(ddir, "SK_Dorothy.fbx"))
tex_mat(body.data.materials[0], os.path.join(ddir, "Textures", "T_Dorothy_BaseColor.png"))
head = arm.matrix_world @ arm.pose.bones["mixamorig:Head"].head
shoot(cam, head, "orig")

cam = scene_base()
arm, body = load(os.path.join(ddir, "SK_DorothyBareHead.fbx"))
tex_mat(body.data.materials[0], os.path.join(ddir, "Textures", "T_Dorothy_BaseColor.png"))
tex_mat(body.data.materials[1], os.path.join(ddir, "Textures", "T_DorothyHairCap_BaseColor.jpg"))
head = arm.matrix_world @ arm.pose.bones["mixamorig:Head"].head
_, hat = load(hat_fbx)
hat.location += head
bpy.context.view_layer.update()
tex_mat(hat.data.materials[0], hat_tex)
print("hat bounds z", round(min((hat.matrix_world @ v.co).z for v in hat.data.vertices), 4), round(max((hat.matrix_world @ v.co).z for v in hat.data.vertices), 4))
# Hair coming out through the bonnet: hair points under the crown's footprint with no bonnet above them along +z.
hm = hat.matrix_world
shell = BVHTree.FromPolygons([hm @ v.co for v in hat.data.vertices], [list(p.vertices) for p in hat.data.polygons])
bw = body.matrix_world
hair = {i for p in body.data.polygons if p.material_index == 1 for i in p.vertices}
pts = [bw @ body.data.vertices[i].co for i in hair]
lo = min((hm @ v.co).z for v in hat.data.vertices)
out_n = 0
for p in pts:
    if p.z < head.z + 0.06:
        continue
    up = shell.ray_cast(p + Vector((0, 0, 0.0005)), Vector((0, 0, 1)), 0.5)
    down_inside = shell.ray_cast(p, Vector((0, -1, 0)), 0.5)[0] is not None and shell.ray_cast(p, Vector((0, 1, 0)), 0.5)[0] is not None
    if up[0] is None and down_inside:
        out_n += 1
print("hair points above head.z+6cm", sum(1 for p in pts if p.z >= head.z + 0.06), "coming out through the bonnet", out_n)
shoot(cam, head, "prop")
print("done")
