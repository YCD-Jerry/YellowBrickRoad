"""Chapter 1's corner beam with the Wicked Witch of the East's feet under it (ART-193, Tripo HD Model H3.1 from the
GPT three-quarter view, lighting removed, PBR): SM_WitchFeetBeam.fbx with three child meshes, so the story can make
the legs vanish and leave the shoes (book, chapter 2):
  - Beam:  the weathered sill beam, 1.3 m long, lying on the ground along x;
  - Legs:  the two stockinged legs coming out from under it;
  - Shoes: the silver shoes.
Faces are sorted by place and colour: whatever sticks out past the beam's top footprint on the feet side is leg
(dark stocking) or shoe (lighter); the rest is beam. Origin at the centre of the beam's
underside, the feet towards Unity -z (Blender +Y). Exported with the project's FBX settings next to
T_WitchFeetBeam_BaseColor.png and _Normal.png (one material, one texture for all three).

  blender -b --factory-startup --python SourceArt/blender/build/tripo_witch_feet.py -- --root D:/GameDev/YellowBrickRoad
"""
import colorsys
import math
import os
import shutil
import sys

import bmesh
import bpy
from mathutils import Vector

FOLDER, STEM = "witch_feet_beam", "witch_feet_beam_tripo_h31_v1"
OUT = os.path.join("Assets", "_Project", "Art", "Environment", "Ch1")
BEAM_LENGTH = 1.3


def load(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    if len(meshes) > 1:
        bpy.ops.object.join()
    body = bpy.context.view_layer.objects.active
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for o in [o for o in bpy.data.objects if o.type != "MESH"]:
        bpy.data.objects.remove(o)
    return body


def base_image(body):
    mat = body.data.materials[0]
    for node in mat.node_tree.nodes:
        if node.type == "TEX_IMAGE" and node.image and "normal" not in node.image.name.lower():
            return node.image
    raise RuntimeError("no base colour image")


def classify(body):
    """Per face: 'shoe', 'leg' or 'beam'. The shoes' pale silver and the wood's pale grain overlap in colour, so the
    beam is told apart by place: its footprint is where its top faces are (the legs come out lower down); a face
    beyond the footprint on the side the legs come out is leg (dark stocking) or shoe (anything lighter)."""
    img = base_image(body)
    w, h = img.size
    px = img.pixels[:]
    uv = body.data.uv_layers.active.data
    cs = [v.co for v in body.data.vertices]
    top = max(c.z for c in cs)
    upper = [c for c in cs if c.z > 0.75 * top]
    # The beam's long axis is the longer side of its top; the legs come out across it.
    ax = 0 if (max(c.x for c in upper) - min(c.x for c in upper)) >= (max(c.y for c in upper) - min(c.y for c in upper)) else 1
    across = 1 - ax
    lo = min(c[across] for c in upper)
    hi = max(c[across] for c in upper)
    out_hi = sum(1 for c in cs if c[across] > hi + 0.02)
    out_lo = sum(1 for c in cs if c[across] < lo - 0.02)
    kinds = []
    for poly in body.data.polygons:
        c = poly.center[across]
        outside = c > hi + 0.01 if out_hi >= out_lo else c < lo - 0.01
        u = sum(uv[i].uv.x for i in poly.loop_indices) / poly.loop_total
        v = sum(uv[i].uv.y for i in poly.loop_indices) / poly.loop_total
        x = min(w - 1, max(0, int((u % 1.0) * w)))
        y = min(h - 1, max(0, int((v % 1.0) * h)))
        k = (y * w + x) * 4
        val = max(px[k], px[k + 1], px[k + 2])
        if not outside:
            # Under the beam's overhang the stockings run on in; dark there and low down is leg, not wood.
            kinds.append("leg" if val < 0.3 and poly.center.z < 0.45 * top else "beam")
            continue
        kinds.append("leg" if val < 0.38 else "shoe")
    return kinds


def clean(kinds, body):
    """Shoe and leg are below/out from the beam: a face is only shoe or leg if most of its neighbours agree, which
    keeps a grey knot in the wood or a pale scuff on a stocking where it belongs."""
    bm = bmesh.new()
    bm.from_mesh(body.data)
    bm.faces.ensure_lookup_table()
    out = list(kinds)
    for _ in range(2):
        new = list(out)
        for f in bm.faces:
            votes = {}
            for e in f.edges:
                for g in e.link_faces:
                    if g.index != f.index:
                        votes[out[g.index]] = votes.get(out[g.index], 0) + 1
            if votes:
                best = max(votes, key=votes.get)
                if votes[best] > sum(votes.values()) * 0.6:
                    new[f.index] = best
        out = new
    bm.free()
    return out


def split(body, kinds):
    parts = {}
    for name in ("Beam", "Legs", "Shoes"):
        key = {"Beam": "beam", "Legs": "leg", "Shoes": "shoe"}[name]
        obj = body.copy()
        obj.data = body.data.copy()
        bpy.context.collection.objects.link(obj)
        bm = bmesh.new()
        bm.from_mesh(obj.data)
        bm.faces.ensure_lookup_table()
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if kinds[f.index] != key], context="FACES")
        bm.to_mesh(obj.data)
        bm.free()
        obj.name = obj.data.name = f"SM_WitchFeetBeam_{name}"
        parts[name] = obj
    bpy.data.objects.remove(body)
    return parts


def build(root):
    body = load(os.path.join(root, "SourceArt", "tripo", FOLDER, f"{STEM}.fbx"))
    kinds = clean(classify(body), body)
    counts = {k: kinds.count(k) for k in ("beam", "leg", "shoe")}
    # Orientation and size from the beam faces: its long axis along x, the feet towards +Y.
    beam_cs = [body.data.vertices[i].co for f, k in zip(body.data.polygons, kinds) if k == "beam" for i in f.vertices]
    feet_cs = [body.data.vertices[i].co for f, k in zip(body.data.polygons, kinds) if k != "beam" for i in f.vertices]
    xs = [c.x for c in beam_cs]
    ys = [c.y for c in beam_cs]
    if max(ys) - min(ys) > max(xs) - min(xs):
        body.rotation_euler = (0, 0, math.pi / 2)
        bpy.ops.object.select_all(action="DESELECT")
        body.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.transform_apply(rotation=True)
        beam_cs = [body.data.vertices[i].co for f, k in zip(body.data.polygons, kinds) if k == "beam" for i in f.vertices]
        feet_cs = [body.data.vertices[i].co for f, k in zip(body.data.polygons, kinds) if k != "beam" for i in f.vertices]
    cx = (min(c.x for c in beam_cs) + max(c.x for c in beam_cs)) / 2
    cy = (min(c.y for c in beam_cs) + max(c.y for c in beam_cs)) / 2
    if feet_cs and sum(c.y for c in feet_cs) / len(feet_cs) < cy:
        body.rotation_euler = (0, 0, math.pi)
        bpy.ops.object.select_all(action="DESELECT")
        body.select_set(True)
        bpy.context.view_layer.objects.active = body
        bpy.ops.object.transform_apply(rotation=True)
        beam_cs = [body.data.vertices[i].co for f, k in zip(body.data.polygons, kinds) if k == "beam" for i in f.vertices]
        cx = (min(c.x for c in beam_cs) + max(c.x for c in beam_cs)) / 2
        cy = (min(c.y for c in beam_cs) + max(c.y for c in beam_cs)) / 2
    scale = BEAM_LENGTH / (max(c.x for c in beam_cs) - min(c.x for c in beam_cs))
    lo_z = min(v.co.z for v in body.data.vertices)
    base = Vector((cx, cy, lo_z))
    for v in body.data.vertices:
        v.co = (v.co - base) * scale
    bpy.ops.object.shade_smooth()
    for m in body.data.materials:
        m.name = "M_WitchFeetBeam"
    parts = split(body, kinds)
    root_obj = bpy.data.objects.new("SM_WitchFeetBeam", None)
    bpy.context.collection.objects.link(root_obj)
    for p in parts.values():
        p.parent = root_obj
    dest = os.path.join(root, OUT)
    os.makedirs(dest, exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    root_obj.select_set(True)
    for p in parts.values():
        p.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(dest, "SM_WitchFeetBeam.fbx"), use_selection=True, object_types={"MESH", "EMPTY"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
        bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
    textures = os.path.join(root, "SourceArt", "tripo", FOLDER, f"{STEM}.fbm")
    for f in os.listdir(textures):
        low = f.lower()
        for key, suffix in (("basecolor", "BaseColor"), ("normal", "Normal")):
            if key in low:
                shutil.copyfile(os.path.join(textures, f), os.path.join(dest, f"T_WitchFeetBeam_{suffix}" + os.path.splitext(f)[1].lower()))
    tris = {n: sum(len(p.vertices) - 2 for p in o.data.polygons) for n, o in parts.items()}
    size = [max(v.co[a] for o in parts.values() for v in o.data.vertices) - min(v.co[a] for o in parts.values() for v in o.data.vertices) for a in range(3)]
    print(f"[feet] faces by colour {counts}; tris {tris}; size {size[0]:.2f} x {size[1]:.2f} x {size[2]:.2f} m -> {dest}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    build(args[args.index("--root") + 1])
