"""Where the chevrons on the heel back come from: the same close-up of (a) ShoeHigh glossy, (b) ShoeLow glossy without maps,
(c) ShoeLow with only the baked normal map, (d) ShoeLow showing the AO map.
blender -b <s2>/low.blend --factory-startup --python diag_back.py -- <s2 dir> <s3 dir> <out dir>"""
import math
import os
import sys

import bpy
from mathutils import Vector

s2, s3, out = sys.argv[sys.argv.index("--") + 1:][:3]
sc = bpy.context.scene
high, low = bpy.data.objects["ShoeHigh"], bpy.data.objects["ShoeLow"]
sys.argv = [sys.argv[0], "--", "ShoeLow", "none", os.path.join(out, "_d.png"), "700"]
src = open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "render_views.py"), encoding="utf-8").read()
exec(src[:src.index("views = (")])
pl.hide_render = True
cam = sc.camera
sc.render.resolution_x = sc.render.resolution_y = 700
cam.data.lens = 100
cam.data.clip_start = 0.005
e = Vector(tuple(float(v) for v in os.environ.get("DIAG_EYE", "0.025,0.2,0.07").split(",")))
l = Vector(tuple(float(v) for v in os.environ.get("DIAG_LOOK", "0.0,0.12,0.04").split(",")))
cam.location = e
cam.rotation_euler = (l - e).to_track_quat("-Z", "Y").to_euler()


def glossy(name, normal_img=None, show=None):
    m = bpy.data.materials.new(name)
    t = m.node_tree
    b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (0.8, 0.8, 0.82, 1)
    b.inputs["Metallic"].default_value = 0.9
    b.inputs["Roughness"].default_value = 0.3
    if normal_img:
        tn = t.nodes.new("ShaderNodeTexImage")
        tn.image = bpy.data.images.load(normal_img)
        tn.image.colorspace_settings.is_data = True
        nm = t.nodes.new("ShaderNodeNormalMap")
        t.links.new(tn.outputs["Color"], nm.inputs["Color"])
        t.links.new(nm.outputs["Normal"], b.inputs["Normal"])
    if show:
        tn = t.nodes.new("ShaderNodeTexImage")
        tn.image = bpy.data.images.load(show)
        tn.image.colorspace_settings.is_data = True
        em = t.nodes.new("ShaderNodeEmission")
        t.links.new(tn.outputs["Color"], em.inputs["Color"])
        o = next(n for n in t.nodes if n.type == "OUTPUT_MATERIAL")
        t.links.new(em.outputs["Emission"], o.inputs["Surface"])
    return m


for tag, ob, m in (("a_high", high, glossy("g")), ("b_low_plain", low, glossy("g2")), ("c_low_geo", low, glossy("g3", os.path.join(s2, "geo_normal.png"))),
                   ("d_low_ao", low, glossy("g4", show=os.path.join(s2, "ao.png"))), ("e_low_final_n", low, glossy("g5", os.path.join(s3, "T_SilverShoe_Normal.png")))):
    high.hide_render = ob != high
    low.hide_render = ob != low
    ob.data.materials.clear()
    ob.data.materials.append(m)
    sc.render.filepath = os.path.join(out, f"diag_{tag}.png")
    bpy.ops.render.render(write_still=True)
print("done")
