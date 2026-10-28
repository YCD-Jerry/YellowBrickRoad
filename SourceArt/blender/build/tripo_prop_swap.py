"""Tripo props (HD Model H3.1, textured, no skeleton) made to replace the hand-built Chapter 1 props in place.

Each entry names the hand-built FBX it replaces; the Tripo mesh is scaled to the old model's height, its
origin put where the old one's was (base centre of the main body), and it is turned so that its "front"
(the side that sticks out most: stepping stones, flower head) points the way the old model's did. Exported
with the project's FBX settings (-Z forward, Y up) so the builders swap it in on the next rebuild; the
base-colour texture is copied beside it as T_<Name>_BaseColor.<ext>.

Headless:
  blender -b --factory-startup --python SourceArt/blender/build/tripo_prop_swap.py -- --root D:/GameDev/YellowBrickRoad --only MunchkinHouse --out <folder>
"""
import math
import os
import shutil
import sys

import bpy
from mathutils import Vector

PROPS = {
    # name: (Tripo folder, file stem, old FBX (relative to Assets/_Project/Art), front-marking material of the old model)
    # v2 (2026-10-28 evening): ART-186 multiview, HD H3.1, 4K, 40000 tris; replaces the v1 from ART-125 (user: "too cartoony").
    "MunchkinHouse": ("munchkin_house_v2", "munchkin_house_tripo_h31_v2", "Environment/Ch1/SM_MunchkinHouse.fbx", "M_MunchkinDoor"),
    "FenceSection": ("fence", "fence_tripo_h31_v1", "Environment/Ch1/SM_FenceSection.fbx", None),
    "Sunflower": ("sunflower", "sunflower_tripo_h31_v1", "Environment/Ch1/SM_Sunflower.fbx", "M_SunflowerPetal"),
}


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
    return body


def bounds(body):
    cs = [body.matrix_world @ v.co for v in body.data.vertices]
    lo = Vector((min(c.x for c in cs), min(c.y for c in cs), min(c.z for c in cs)))
    hi = Vector((max(c.x for c in cs), max(c.y for c in cs), max(c.z for c in cs)))
    return lo, hi


def front_of(body, material=None):
    """Direction (xy, unit) of the model's front: the given material's faces, else the side that sticks out most."""
    lo, hi = bounds(body)
    centre = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, 0))
    if material is not None:
        idx = [i for i, m in enumerate(body.data.materials) if m and m.name == material]
        if idx:
            pts = [body.data.polygons[p].center for p in range(len(body.data.polygons)) if body.data.polygons[p].material_index in idx]
            c = sum((Vector((p.x, p.y, 0)) for p in pts), Vector()) / len(pts) - centre
            return c.normalized()
    # Body centre from the middle slice, then the farthest low vertex from it.
    h = hi.z - lo.z
    mid = [v.co for v in body.data.vertices if lo.z + 0.3 * h < v.co.z < lo.z + 0.6 * h]
    mc = sum((Vector((p.x, p.y, 0)) for p in mid), Vector()) / max(len(mid), 1)
    low = [v.co for v in body.data.vertices if v.co.z < lo.z + 0.08 * h]
    far = max(low, key=lambda p: (Vector((p.x, p.y, 0)) - mc).length)
    return (Vector((far.x, far.y, 0)) - mc).normalized()


# The hand-built models' bounds (Blender axes after import: x, y, z up) and front, measured before each was
# replaced; once the Tripo model sits at the old path there is nothing left to measure. (lo, hi, front)
RECORDED = {
    "MunchkinHouse": ((-2.56, -2.56, 0.0), (2.56, 4.52, 5.08), (0.0, 1.0, 0.0)),
    "FenceSection": ((-2.08, -0.12, 0.0), (0.08, 0.08, 1.15), (1.0, 0.0, 0.0)),
    "Sunflower": ((-0.25, -0.2, 0.0), (0.24, 0.17, 1.96), (0.02, 1.0, 0.0)),   # front = where the petals face
}


def build(root, only=None, out=None):
    art = os.path.join(root, "Assets", "_Project", "Art")
    for name, (folder, stem, old_rel, front_mat) in PROPS.items():
        if only and name != only:
            continue
        if name in RECORDED:
            olo, ohi, ofront = (Vector(v) for v in RECORDED[name])
        else:
            old = load(os.path.join(art, old_rel))
            olo, ohi = bounds(old)
            ofront = front_of(old, front_mat)
            print(f"[swap] record {name}: {tuple(round(v, 2) for v in olo)}, {tuple(round(v, 2) for v in ohi)}, {tuple(round(v, 2) for v in ofront)}")
        # The old origin sits at the base centre of the body: its mid-slice centre.
        h = ohi.z - olo.z
        print(f"[swap] old {name}: {ohi.x-olo.x:.2f} x {ohi.y-olo.y:.2f} x {h:.2f} m, front {tuple(round(v,2) for v in ofront)}")

        body = load(os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbx"))
        if name == "FenceSection":
            # A bay runs along x from the post at the origin (the builder's box collider is centred at +1 m
            # in Unity, which is this -x after the export's axis swap), 2 m post to post, its height the old one's.
            lo, hi = bounds(body)
            if hi.y - lo.y > hi.x - lo.x:
                body.rotation_euler = (0, 0, math.pi / 2)
                bpy.ops.object.transform_apply(rotation=True)
                lo, hi = bounds(body)
            # Sized by length (the bays are placed every 2 m), not height: Tripo's proportions are longer than ours.
            scale = (ohi.x - olo.x) / (hi.x - lo.x)
            base = Vector((hi.x - ohi.x / scale, (lo.y + hi.y) / 2, lo.z))
        elif name == "Sunflower":
            # The head faces forward: from the stem's foot to the centre of the top of the plant.
            lo, hi = bounds(body)
            hgt = hi.z - lo.z
            top = [v.co for v in body.data.vertices if v.co.z > lo.z + 0.8 * hgt]
            foot = [v.co for v in body.data.vertices if v.co.z < lo.z + 0.1 * hgt]
            tc = sum((Vector((q.x, q.y, 0)) for q in top), Vector()) / len(top)
            fc = sum((Vector((q.x, q.y, 0)) for q in foot), Vector()) / len(foot)
            nfront = (tc - fc).normalized()
            turn = math.atan2(ofront.y, ofront.x) - math.atan2(nfront.y, nfront.x)
            body.rotation_euler = (0, 0, turn)
            bpy.ops.object.transform_apply(rotation=True)
            lo, hi = bounds(body)
            scale = h / (hi.z - lo.z)
            foot = [v.co for v in body.data.vertices if v.co.z < lo.z + 0.1 * (hi.z - lo.z)]
            fc = sum((Vector((q.x, q.y, 0)) for q in foot), Vector()) / len(foot)
            base = Vector((fc.x, fc.y, lo.z))
        else:
            nfront = front_of(body)
            if name == "MunchkinHouse":
                # v2 (ART-186): a clump of flowers at the back of the wall's foot reaches farther than the stepping
                # stones, so "farthest low vertex" turned the door to the back (2026-10-28). The stepping stones are
                # the lowest thing on the model: their direction from the body's centre is the front.
                lo, hi = bounds(body)
                hh = hi.z - lo.z
                mid = [v.co for v in body.data.vertices if lo.z + 0.3 * hh < v.co.z < lo.z + 0.6 * hh]
                mc = sum((Vector((q.x, q.y, 0)) for q in mid), Vector()) / max(len(mid), 1)
                ground = [v.co for v in body.data.vertices if v.co.z < lo.z + 0.03 * hh]
                gc = sum((Vector((q.x, q.y, 0)) for q in ground), Vector()) / max(len(ground), 1)
                nfront = (gc - mc).normalized()
            turn = math.atan2(ofront.y, ofront.x) - math.atan2(nfront.y, nfront.x)
            body.rotation_euler = (0, 0, turn)
            bpy.ops.object.transform_apply(rotation=True)
            lo, hi = bounds(body)
            scale = h / (hi.z - lo.z)
            mid = [v.co for v in body.data.vertices if lo.z + 0.3 * (hi.z - lo.z) < v.co.z < lo.z + 0.6 * (hi.z - lo.z)]
            mc = sum((Vector((p.x, p.y, 0)) for p in mid), Vector()) / max(len(mid), 1)
            base = Vector((mc.x, mc.y, lo.z))
        for v in body.data.vertices:
            v.co = (v.co - base) * scale
        bpy.ops.object.shade_smooth()
        body.name = body.data.name = f"SM_{name}"
        for i, m in enumerate(body.data.materials):
            m.name = f"M_{name}"
        lo, hi = bounds(body)
        tris = sum(len(p.vertices) - 2 for p in body.data.polygons)
        dest = out or os.path.dirname(os.path.join(art, old_rel))
        os.makedirs(dest, exist_ok=True)
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(dest, f"SM_{name}.fbx"), use_selection=True, object_types={"MESH"},
            apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
            bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")
        textures = os.path.join(root, "SourceArt", "tripo", folder, f"{stem}.fbm")
        for f in os.listdir(textures):
            low = f.lower()
            if "basecolor" in low or "base_color" in low:
                shutil.copyfile(os.path.join(textures, f), os.path.join(dest, f"T_{name}_BaseColor" + os.path.splitext(f)[1].lower()))
            elif "normal" in low:
                shutil.copyfile(os.path.join(textures, f), os.path.join(dest, f"T_{name}_Normal" + os.path.splitext(f)[1].lower()))
        print(f"[swap] new {name}: {tris} tris, {hi.x-lo.x:.2f} x {hi.y-lo.y:.2f} x {hi.z-lo.z:.2f} m, front {tuple(round(v,2) for v in front_of(body))}, "
              f"origin at base centre, bbox x[{lo.x:.2f},{hi.x:.2f}] y[{lo.y:.2f},{hi.y:.2f}] -> {dest}")


if __name__ == "__main__" and "--" in sys.argv:
    args = sys.argv[sys.argv.index("--") + 1:]
    root = args[args.index("--root") + 1]
    only = args[args.index("--only") + 1] if "--only" in args else None
    out = args[args.index("--out") + 1] if "--out" in args else None
    build(root, only, out)
