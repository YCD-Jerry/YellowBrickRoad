"""Build Dorothy in Blender: a low-poly, riggable storybook character.

    blender -b --factory-startup --python dorothy_build.py -- --root D:/GameDev/YellowBrickRoad

Or in a live Blender session: exec this file and call build(root, stage) ("block" keeps modifiers live).

Reference: the approved turnaround ART-010 v3 and sheet ART-011: wavy auburn hair in a low knotted
ponytail tied with a cloth strip (no bow, no pigtails: the book, not the film), a faded rose calico dress
with puffed short sleeves and a round collar, a cream pinafore apron with a pocket and a bow at the back,
cream socks, scuffed brown lace-up boots. 1.22 m tall, modelled in a relaxed A-pose for rigging.

Same space as toto_build.py: she faces -Y, up is +Z, metres, origin on the ground between her feet.
"""
import argparse
import math
import os
import random
import sys

import bmesh
import bpy
from mathutils import Matrix, Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from toto_build import P, link, material, sphere_object, lock  # noqa: E402

COLL = "Dorothy"
HEIGHT = 1.22
REF_PX = HEIGHT / 442.0          # ART-010 v3 split views: she is 442 px tall, feet on row 468


def collection():
    coll = bpy.data.collections.get(COLL)
    if coll is None:
        coll = bpy.data.collections.new(COLL)
        bpy.context.scene.collection.children.link(coll)
    for o in list(coll.objects):
        bpy.data.objects.remove(o, do_unlink=True)
    return coll


MATS = {}


def mats():
    spec = {
        "M_DorSkin": ((0.93, 0.72, 0.62), 0.55),
        "M_DorHair": ((0.42, 0.2, 0.09), 0.45),
        "M_DorDress": ((0.68, 0.42, 0.40), 0.75),
        "M_DorApron": ((0.86, 0.80, 0.67), 0.8),
        "M_DorSocks": ((0.90, 0.86, 0.78), 0.85),
        "M_DorBoots": ((0.33, 0.20, 0.12), 0.55),
        "M_DorRibbon": ((0.84, 0.77, 0.63), 0.8),
        "M_DorEyeWhite": ((0.95, 0.94, 0.92), 0.25),
        "M_DorIris": ((0.36, 0.20, 0.09), 0.15),
        "M_DorPupil": ((0.03, 0.02, 0.02), 0.1),
        "M_DorLips": ((0.80, 0.45, 0.42), 0.5),
        "M_DorCheek": ((0.95, 0.62, 0.56), 0.6),
    }
    for name, (color, rough) in spec.items():
        MATS[name] = material(name, color, rough)


def mesh_object(name, coll, bm, mat_names):
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    mesh = bpy.data.meshes.new(name)
    bm.to_mesh(mesh)
    bm.free()
    for m in mat_names:
        mesh.materials.append(MATS[m])
    for p in mesh.polygons:
        p.use_smooth = True
    return link(bpy.data.objects.new(name, mesh), coll)


# ---------------------------------------------------------------- body: skin-modifier core

ARM_DOWN = math.radians(48)          # A-pose: arms 48 degrees below horizontal
SHOULDER = (0.0, 0.845, 0.11)


def arm_point(length):
    f, u, s = SHOULDER
    return (0.0, u - length * math.sin(ARM_DOWN), s + length * math.cos(ARM_DOWN))


# (name, fwd, up, side, radius_side, radius_up)
BODY = [
    ("pelvis", 0.0, 0.64, 0.0, 0.085, 0.07),
    ("spine", 0.0, 0.73, 0.0, 0.074, 0.062),
    ("chest", 0.0, 0.81, 0.0, 0.09, 0.07),
    ("neck", 0.0, 0.9, 0.0, 0.032, 0.032),
    ("headbase", 0.0, 0.95, 0.0, 0.03, 0.03),
]
for _s, _t in ((1, "L"), (-1, "R")):
    BODY += [
        (f"shoulder.{_t}", 0.0, SHOULDER[1], _s * SHOULDER[2], 0.04, 0.04),
        (f"elbow.{_t}", 0.0, arm_point(0.17)[1], _s * arm_point(0.17)[2], 0.029, 0.029),
        (f"wrist.{_t}", 0.015, arm_point(0.32)[1], _s * arm_point(0.32)[2], 0.024, 0.024),
        (f"hand.{_t}", 0.025, arm_point(0.38)[1], _s * arm_point(0.38)[2], 0.034, 0.03),
        (f"hip.{_t}", 0.0, 0.62, _s * 0.066, 0.05, 0.05),
        (f"knee.{_t}", 0.005, 0.36, _s * 0.072, 0.038, 0.038),
        (f"ankle.{_t}", 0.0, 0.1, _s * 0.075, 0.03, 0.03),
    ]
BODY_EDGES = [("pelvis", "spine"), ("spine", "chest"), ("chest", "neck"), ("neck", "headbase")]
for _t in ("L", "R"):
    BODY_EDGES += [("chest", f"shoulder.{_t}"), (f"shoulder.{_t}", f"elbow.{_t}"), (f"elbow.{_t}", f"wrist.{_t}"),
                   (f"wrist.{_t}", f"hand.{_t}"), ("pelvis", f"hip.{_t}"), (f"hip.{_t}", f"knee.{_t}"),
                   (f"knee.{_t}", f"ankle.{_t}")]


def body(coll):
    names = [b[0] for b in BODY]
    mesh = bpy.data.meshes.new("Dorothy_Body")
    mesh.from_pydata([P(f, u, s) for _, f, u, s, _, _ in BODY],
                     [(names.index(a), names.index(b)) for a, b in BODY_EDGES], [])
    obj = link(bpy.data.objects.new("Dorothy_Body", mesh), coll)
    skin = obj.modifiers.new("Skin", "SKIN")
    skin.use_smooth_shade = True
    skin.branch_smoothing = 0.5
    layer = mesh.skin_vertices[0].data
    for i, (*_, rs, ru) in enumerate(BODY):
        layer[i].radius = (rs, ru)
    layer[0].use_root = True
    sub = obj.modifiers.new("Subdivision", "SUBSURF")
    sub.levels = sub.render_levels = 1
    for m in ("M_DorSkin", "M_DorDress", "M_DorSocks"):
        mesh.materials.append(MATS[m])
    return obj


def paint_body(obj):
    """After the modifiers are applied: dress on the torso and upper arms, socks on the shins, skin elsewhere."""
    mesh = obj.data
    for p in mesh.polygons:
        c = p.center
        side, up = abs(c.x), c.z
        on_arm = side > 0.12 and up > 0.5
        if on_arm:
            p.material_index = 1 if (SHOULDER[1] - up) < 0.07 else 0     # puffed sleeve covers the top of the arm
        elif up > 0.6:
            p.material_index = 1 if up < 0.905 else 0
        elif up < 0.27:
            p.material_index = 2
        else:
            p.material_index = 0


# ---------------------------------------------------------------- head and face

HEAD = (0.0, 1.03)                   # fwd, up of the head's centre
HEAD_R = (0.122, 0.112, 0.128)       # side, fwd, up


def head(coll):
    sphere_object("Dorothy_Head", coll, MATS["M_DorSkin"], P(*HEAD), (HEAD_R[0] / 0.12, HEAD_R[1] / 0.12, HEAD_R[2] / 0.12), 0.12, 16, 12)
    bm = bmesh.new()
    eye_up, eye_side, eye_fwd = 1.03, 0.046, 0.094
    for side in (1, -1):
        for radius, fwd, scale, mat in ((0.026, eye_fwd, (1.0, 0.55, 1.15), 0), (0.017, eye_fwd + 0.011, (1.0, 0.4, 1.1), 1),
                                        (0.009, eye_fwd + 0.016, (1.0, 0.4, 1.0), 2), (0.0045, eye_fwd + 0.02, (1, 0.5, 1), 0)):
            off = (0.006, 0.008) if mat == 0 and radius < 0.01 else (0.0, 0.0)
            m = Matrix.Translation(P(fwd, eye_up + off[1], side * (eye_side + off[0]))) @ Matrix.Diagonal((*scale, 1.0))
            geom = bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=radius, matrix=m)
            for f in {f for v in geom["verts"] for f in v.link_faces}:
                f.material_index = mat
    mesh_object("Dorothy_Eyes", coll, bm, ["M_DorEyeWhite", "M_DorIris", "M_DorPupil"])
    # A small round nose, cheeks and a little smile.
    sphere_object("Dorothy_Nose", coll, MATS["M_DorCheek"], P(0.117, 0.995, 0.0), (1.1, 0.8, 0.9), 0.016, 10, 8)
    for side in (1, -1):
        sphere_object("Dorothy_Cheek", coll, MATS["M_DorCheek"], P(0.088, 0.985, side * 0.064), (1.0, 0.35, 0.8), 0.022, 10, 6)
        sphere_object("Dorothy_Ear", coll, MATS["M_DorSkin"], P(0.0, 1.02, side * 0.121), (0.45, 1.0, 1.3), 0.022, 8, 6)
    bm = bmesh.new()
    for i in range(7):
        a = (i / 6 - 0.5) * 1.6
        c = P(0.108 - 0.004 * abs(math.sin(a)), 0.962 - 0.012 * math.cos(a), math.sin(a) * 0.022)
        bmesh.ops.create_uvsphere(bm, u_segments=6, v_segments=4, radius=0.0042, matrix=Matrix.Translation(c))
    mesh_object("Dorothy_Smile", coll, bm, ["M_DorLips"])


# ---------------------------------------------------------------- hair

def hair(coll):
    """A cap of wavy auburn hair, a soft fringe, side locks, and the low knotted ponytail with its cloth tie."""
    rng = random.Random(10)
    bm = bmesh.new()
    cap = bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=1.0)["verts"]
    cx, cz = HEAD[0] - 0.012, HEAD[1] + 0.02
    for v in cap:
        x, y, z = v.co.x * 0.138, v.co.y * 0.13, v.co.z * 0.14
        v.co = Vector((x, y, z)) + P(cx, cz)
    # Open the face: remove the cap where the face shows (in front, below the hairline).
    face_verts = [v for v in cap if (-v.co.y) > 0.045 and v.co.z < HEAD[1] + 0.06 - 0.25 * abs(v.co.x)]
    bmesh.ops.delete(bm, geom=face_verts, context="VERTS")
    # Soft waves: push the cap in and out a little.
    for v in bm.verts:
        d = v.co - P(cx, cz)
        wave = 1 + 0.035 * math.sin(d.z * 70 + math.atan2(d.y, d.x) * 3)
        v.co = P(cx, cz) + d * wave
    # Fringe falling from the parting over the forehead, swept to both sides.
    for k in range(7):
        a = (k / 6 - 0.5) * 2.0
        root = P(0.06, HEAD[1] + 0.12, math.sin(a) * 0.06)
        lock(bm, root, P(0.75, -0.55, math.sin(a) * 0.9), P(0.6, 0.6, math.sin(a)), length=0.085, width=0.028,
             thickness=0.012, droop=0.5, mat_index=0)
    # Side locks framing the cheeks down to the jaw, a little curl at their ends.
    for side in (1, -1):
        for k in range(3):
            root = P(0.035 - k * 0.035, HEAD[1] + 0.06, side * (0.118 + k * 0.004))
            lock(bm, root, P(0.15, -1, side * 0.35), P(0.1, 0, side), length=0.12 + 0.02 * rng.random(), width=0.03,
                 thickness=0.014, droop=0.2, mat_index=0)
    # Back of the head: locks gathered down toward the nape.
    for k in range(7):
        a = (k / 6 - 0.5) * 2.4
        root = P(-0.09 - 0.03 * math.cos(a), HEAD[1] + 0.07, math.sin(a) * 0.1)
        lock(bm, root, P(-0.35, -1, -math.sin(a) * 0.6), P(-1, 0, math.sin(a)), length=0.13, width=0.034,
             thickness=0.014, droop=0.1, mat_index=0)
    # Low ponytail: a soft bun of hair at the nape, and a tail of curls below it.
    bun = Matrix.Translation(P(-0.12, 0.93, 0.0)) @ Matrix.Diagonal((1.0, 0.85, 0.9, 1.0))
    geom = bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.052, matrix=bun)
    for k in range(5):
        a = (k / 4 - 0.5) * 1.6
        lock(bm, P(-0.15, 0.92, math.sin(a) * 0.025), P(-0.4, -1, math.sin(a) * 0.5), P(-1, 0, 0), length=0.12,
             width=0.026, thickness=0.013, droop=0.25, mat_index=0)
    hair_obj = mesh_object("Dorothy_Hair", coll, bm, ["M_DorHair"])

    # The cloth tie: a knot wrapped round the ponytail and two flat tails hanging down her back.
    bm = bmesh.new()
    knot = Matrix.Translation(P(-0.135, 0.965, 0.0)) @ Matrix.Diagonal((0.9, 0.65, 1.15, 1.0))
    bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.03, matrix=knot)
    for side in (1, -1):
        lock(bm, P(-0.15, 0.955, side * 0.012), P(-0.25, -1, side * 0.25), P(-1, 0, side * 0.2), length=0.15,
             width=0.018, thickness=0.004, droop=0.05, mat_index=0)
    mesh_object("Dorothy_Ribbon", coll, bm, ["M_DorRibbon"])
    return hair_obj


# ---------------------------------------------------------------- clothes

SKIRT = [(0.725, 0.098, 0.083), (0.64, 0.14, 0.115), (0.5, 0.185, 0.145), (0.38, 0.215, 0.162), (0.265, 0.232, 0.172)]


def ring_surface(bm, rings, segments, fold_count, fold_depth, mat_index, angle_range=None, offset=0.0, thickness=0.0):
    """A tube through elliptical rings (up, radius_side, radius_fwd) with soft vertical folds. With
    `angle_range` (radians around from the front) it is an open panel, like the apron's skirt."""
    rows = []
    a0, a1 = angle_range if angle_range else (0.0, 2 * math.pi)
    closed = angle_range is None
    count = segments if closed else segments + 1
    for up, rs, rf in rings:
        row = []
        for i in range(count):
            a = a0 + (a1 - a0) * i / segments
            fold = 1 + fold_depth * math.sin(a * fold_count) * min(1.0, (rings[0][0] - up) * 6)
            rr_s, rr_f = (rs + offset) * fold, (rf + offset) * fold
            row.append(bm.verts.new(P(math.cos(a) * rr_f, up, math.sin(a) * rr_s)))
        rows.append(row)
    faces = []
    for r0, r1 in zip(rows, rows[1:]):
        for i in range(count if closed else count - 1):
            j = (i + 1) % count
            faces.append(bm.faces.new((r0[i], r0[j], r1[j], r1[i])))
    for f in faces:
        f.material_index = mat_index
    if thickness:
        geom = bmesh.ops.solidify(bm, geom=faces, thickness=thickness)
        for f in geom["geom"]:
            if isinstance(f, bmesh.types.BMFace):
                f.material_index = mat_index
    return rows


def dress(coll):
    bm = bmesh.new()
    # Skirt with soft folds and a slightly uneven hem, closed at the waist by the bodice.
    rings = list(SKIRT)
    ring_surface(bm, rings, 32, 9, 0.05, 0, thickness=0.006)
    # Puffed short sleeves with rolled cuffs, and a round collar.
    for side in (1, -1):
        c = arm_point(0.035)
        m = Matrix.Translation(P(0.0, c[1], side * c[2])) @ Matrix.Diagonal((1.0, 1.0, 1.05, 1.0))
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.05, matrix=m)
        cuff = arm_point(0.085)
        geom = bmesh.ops.create_cone(bm, cap_ends=False, segments=12, radius1=0.036, radius2=0.036, depth=0.022,
                                     matrix=Matrix.Translation(P(0.0, cuff[1], side * cuff[2])) @ Matrix.Rotation(side * (math.pi / 2 - ARM_DOWN), 4, "Y"))
        for f in {f for v in geom["verts"] for f in v.link_faces}:
            f.material_index = 1
    collar = bmesh.ops.create_cone(bm, cap_ends=False, segments=16, radius1=0.05, radius2=0.038, depth=0.018,
                                   matrix=Matrix.Translation(P(0.004, 0.895, 0.0)))
    for f in {f for v in collar["verts"] for f in v.link_faces}:
        f.material_index = 1
    return mesh_object("Dorothy_Dress", coll, bm, ["M_DorDress", "M_DorApron"])


def apron(coll):
    bm = bmesh.new()
    # Skirt of the apron: an open panel over the front of the dress, a little shorter than it.
    rings = [(u, rs, rf) for u, rs, rf in SKIRT[:-1]] + [(0.33, 0.222, 0.166)]
    ring_surface(bm, rings, 16, 5, 0.03, 0, angle_range=(-1.25, 1.25), offset=0.009, thickness=0.004)
    # Bib over the chest, the waistband all round, and the straps over the shoulders.
    for (u0, u1, w, f) in ((0.735, 0.865, 0.07, 0.083),):
        for k in range(4):
            u = u0 + (u1 - u0) * k / 3
            pass
    bib = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(P(0.079, 0.8, 0.0)) @ Matrix.Diagonal((0.13, 0.012, 0.13, 1.0)))
    band = ring_surface(bm, [(0.74, 0.088, 0.078), (0.712, 0.1, 0.086)], 24, 0, 0.0, 0, offset=0.008, thickness=0.004)
    for side in (1, -1):
        bm_strap = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(P(0.0, 0.85, side * 0.06)) @ Matrix.Rotation(-side * 0.05, 4, "Y")
                                         @ Matrix.Diagonal((0.026, 0.17, 0.012, 1.0)))
    # The pocket, and the bow tied at the back of the waist.
    bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(P(0.178, 0.5, 0.06)) @ Matrix.Diagonal((0.07, 0.008, 0.07, 1.0)) @ Matrix.Rotation(0.3, 4, "Z"))
    for side in (1, -1):
        loop = Matrix.Translation(P(-0.1, 0.725, side * 0.035)) @ Matrix.Diagonal((0.5, 1.0, 1.4, 1.0))
        bmesh.ops.create_uvsphere(bm, u_segments=8, v_segments=6, radius=0.025, matrix=loop)
        lock(bm, P(-0.1, 0.715, side * 0.012), P(-0.2, -1, side * 0.2), P(-1, 0, 0), length=0.2, width=0.02,
             thickness=0.004, droop=0.05, mat_index=0)
    return mesh_object("Dorothy_Apron", coll, bm, ["M_DorApron"])


def boots(coll):
    bm = bmesh.new()
    for side in (1, -1):
        x = side * 0.075
        # A chunky lace-up boot: shaft, foot and a slightly wider sole.
        geom = bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=0.042, radius2=0.04, depth=0.13,
                                     matrix=Matrix.Translation(P(0.0, 0.135, x)))
        foot = Matrix.Translation(P(0.035, 0.045, x)) @ Matrix.Diagonal((0.8, 1.6, 0.75, 1.0))
        bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=0.05, matrix=foot)
        sole = bmesh.ops.create_cube(bm, size=1.0, matrix=Matrix.Translation(P(0.03, 0.009, x)) @ Matrix.Diagonal((0.085, 0.165, 0.018, 1.0)))
    return mesh_object("Dorothy_Boots", coll, bm, ["M_DorBoots"])


def apply_modifiers(obj):
    with bpy.context.temp_override(object=obj, active_object=obj, selected_objects=[obj], selected_editable_objects=[obj]):
        for m in list(obj.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)


def build(root, stage="all"):
    coll = collection()
    mats()
    b = body(coll)
    head(coll)
    hair(coll)
    dress(coll)
    apron(coll)
    boots(coll)
    if stage == "block":
        return coll
    apply_modifiers(b)
    paint_body(b)
    return coll


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--root", required=True)
    a = parser.parse_args(argv)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    build(a.root)


if __name__ == "__main__":
    main()
