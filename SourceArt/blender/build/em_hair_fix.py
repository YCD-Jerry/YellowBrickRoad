"""Aunt Em (ART-192 v3, Tripo P2.0): Tripo's texture painted a second face over the back of her head (twice). This
repaints it: every head face that points backwards gets her own hair colour (sampled from the top of her head),
shaded from the white model's normals (light from above and in front, a little hair streaking), feathered into the
sides, so the bun's shape reads from the geometry. Writes the fixed texture over the .fbm one (the original is kept
next to it as *_basecolor_original.jpg) and renders front / side / back / three-quarter for review.

  blender -b --factory-startup --python SourceArt/blender/build/em_hair_fix.py -- --root D:/GameDev/YellowBrickRoad
"""
import math
import os
import shutil
import sys

import bpy
import numpy as np
from mathutils import Vector

FOLDER = "em"
STEM = "em_tripo_p2_v1_rigged"


def main(root):
    folder = os.path.join(root, "SourceArt", "tripo", FOLDER)
    fbm = os.path.join(folder, f"{STEM}.fbm")
    tex_path = os.path.join(fbm, next(f for f in os.listdir(fbm) if f.lower().endswith((".jpg", ".jpeg", ".png"))))
    original = os.path.join(folder, f"{STEM}_basecolor_original.jpg")
    if not os.path.isfile(original):
        shutil.copyfile(tex_path, original)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, f"{STEM}.fbx"))
    arm = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    body = next(o for o in bpy.data.objects if o.type == "MESH")
    mw = body.matrix_world
    head_z = (arm.matrix_world @ arm.data.bones["mixamorig:Head"].head_local).z
    top_z = max((mw @ v.co).z for v in body.data.vertices)
    names = {g.index: g.name for g in body.vertex_groups}

    img = bpy.data.images.load(original)
    w, h = img.size
    px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)
    uv = body.data.uv_layers.active.data
    nmat = mw.to_3x3().inverted().transposed()

    def head_face(poly):
        c = mw @ poly.center
        if c.z < head_z - 0.005:
            return False
        dom = {}
        for i in poly.vertices:
            for g in body.data.vertices[i].groups:
                dom[names[g.group]] = dom.get(names[g.group], 0) + g.weight
        best = max(dom, key=dom.get) if dom else ""
        return "Head" in best or "Neck" in best

    # Hair colour: the top of her head (normals up), median of the texture there.
    samples = []
    faces = []
    for poly in body.data.polygons:
        if not head_face(poly):
            continue
        n = (nmat @ poly.normal).normalized()
        faces.append((poly, n))
        if n.z > 0.75 and (mw @ poly.center).z > top_z - 0.05:
            u = sum(uv[i].uv.x for i in poly.loop_indices) / poly.loop_total
            v = sum(uv[i].uv.y for i in poly.loop_indices) / poly.loop_total
            samples.append(px[min(h - 1, int(v * h)), min(w - 1, int(u * w)), :3])
    hair = np.median(np.array(samples), axis=0)
    print(f"[em] hair colour {np.round(hair, 3)} from {len(samples)} faces; head faces {len(faces)}")

    light = Vector((0.0, -0.35, 1.0)).normalized()     # from above, a little in front (she faces -Y)
    rng = np.random.default_rng(7)
    streak = rng.normal(0.0, 0.06, size=w)              # vertical hair streaks along U
    painted = 0
    for poly, n in faces:
        back = n.y                                       # +1 straight back, -1 straight forward
        if back < 0.15:
            continue
        alpha = min(1.0, (back - 0.15) / 0.25)           # feathered into the sides
        shade = 0.55 + 0.5 * max(0.0, n.dot(light))
        uvs = [Vector((uv[i].uv.x * w, uv[i].uv.y * h)) for i in poly.loop_indices]
        for k in range(1, len(uvs) - 1):
            a, b, c = uvs[0], uvs[k], uvs[k + 1]
            x0, x1 = int(max(0, min(a.x, b.x, c.x))), int(min(w - 1, max(a.x, b.x, c.x) + 1))
            y0, y1 = int(max(0, min(a.y, b.y, c.y))), int(min(h - 1, max(a.y, b.y, c.y) + 1))
            if x1 <= x0 or y1 <= y0:
                continue
            xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y)
            if abs(d) < 1e-9:
                continue
            l1 = ((b.y - c.y) * (xs - c.x) + (c.x - b.x) * (ys - c.y)) / d
            l2 = ((c.y - a.y) * (xs - c.x) + (a.x - c.x) * (ys - c.y)) / d
            l3 = 1 - l1 - l2
            pad = -0.02                                  # a little over the edge so no seam shows
            inside = (l1 >= pad) & (l2 >= pad) & (l3 >= pad)
            if not inside.any():
                continue
            col = np.broadcast_to(hair[None, None, :] * (shade + streak[x0:x1 + 1][None, :, None]), (y1 - y0 + 1, x1 - x0 + 1, 3))
            region = px[y0:y1 + 1, x0:x1 + 1, :3]
            region[inside] = region[inside] * (1 - alpha) + np.clip(col, 0, 1)[inside] * alpha
            painted += int(inside.sum())
    print(f"[em] painted {painted} texels")
    img.pixels = px.ravel()
    img.filepath_raw = tex_path
    img.file_format = "JPEG"
    img.save()

    # Review renders: Workbench, texture colour, studio light, from four sides.
    mat = body.data.materials[0]
    for node in mat.node_tree.nodes:
        if node.type == "TEX_IMAGE":
            node.image = img
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.light = "STUDIO"
    scene.render.resolution_x, scene.render.resolution_y = 600, 800
    scene.view_settings.view_transform = "Standard"
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    bpy.context.collection.objects.link(cam)
    scene.camera = cam
    cam.data.type = "ORTHO"
    cam.data.ortho_scale = top_z * 1.1
    review = os.path.join(folder, "review")
    os.makedirs(review, exist_ok=True)
    for name, ang in (("front", 0), ("side", 90), ("back", 180), ("threequarter", 135)):
        a = math.radians(ang)
        cam.location = (3 * math.sin(a), -3 * math.cos(a), top_z / 2)
        cam.rotation_euler = (math.pi / 2, 0, a)
        scene.render.filepath = os.path.join(review, f"v3_fixed_{name}.png")
        bpy.ops.render.render(write_still=True)
    print("[em] renders in", review)


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    main(args[args.index("--root") + 1])
