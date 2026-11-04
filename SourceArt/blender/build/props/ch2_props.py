"""Chapter 2's two lowest-scored things (docs/reviews/audit-ch2-20261105): the signpost blown down at the fork, and the Scarecrow's pole and crossbar. Weathered wood, hand-cut, tied with rope;
modelled in code on wood_props.py's meshes. Book III: "the road forked... there was no one to ask". The boards keep no readable word: they carry only the stain of one.
Axes on import to Unity: (x, y, z) in Blender becomes (-x, z, -y).
SM_FallenSignpost: origin on the ground where the post lies, its top end to Blender -y (Unity +z), the stump it broke from behind it at Blender +y.
SM_ScarecrowPole: origin on the ground at the pole's foot; 3.15 m above it, crossbar along x at 2.45 m (OzProps' k_FeetUp + 1.2), as the boxes it replaces.
Run: blender -b --factory-startup --python ch2_props.py -- <texture folder> --render <folder> | --export <folder>"""
import json
import os
import random
import sys
from math import cos, sin, pi, tau
import numpy as np
import bpy

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from wood_props import Mesh, tube, cap_fan, splinters, to_object, material, stage, shoot, clean, frame_along

FEET_UP = 1.25
POLE_TOP = FEET_UP + 1.9
BAR_AT = FEET_UP + 1.2
BAR_HALF = 0.85


def squared(r0, p=5.0, wobble=0.012, seed=1.0):
    """A hewn post's section: a square with its corners eased, and the adze's unevenness along it."""
    def radius(s, th):
        c = np.abs(np.cos(th)) ** p + np.abs(np.sin(th)) ** p
        return r0 / c ** (1.0 / p) * (1.0 + wobble * np.sin(s * 19.0 + seed) + wobble * np.sin(3 * th + s * 7.0 + seed))
    return radius


def round_log(r0, r1, seed=1.0):
    """A hand-cut pole: peeled, not quite round, not quite straight."""
    def radius(s, th):
        base = r0 + (r1 - r0) * s
        return base * (1.0 + 0.05 * np.sin(2 * th + seed) + 0.025 * np.sin(5 * th + s * 13.0) + 0.018 * np.sin(s * 37.0 + seed))
    return radius


def strip(region, y_frac0, y_frac1):
    x, y, w, h = region
    return (x, int(y + h * y_frac0), w, int(h * (y_frac1 - y_frac0)))


def rope_round(m, reg, height, path, r=0.0085):
    tube(m, path, lambda s, th: r * np.ones_like(th), reg, height, 0.0, 6)


def board(m, reg, centre, along, up, length, wide, thick, rng):
    """An arrow board: a plank with a pointed end, its face up. along: towards the point. Painted on the top face; bare edges and underside."""
    c, a, u = np.array(centre, dtype=float), np.array(along, dtype=float), np.array(up, dtype=float)
    a /= np.linalg.norm(a)
    side = np.cross(u, a)
    side /= np.linalg.norm(side)
    u = np.cross(a, side)
    b_reg, e_reg = reg["board"], reg["edge"]
    # The outline, from the blunt end round the point. A chewed corner or two: it has had a hard life.
    half, tail = wide / 2, length / 2
    neck = tail - wide * 0.62
    outline = [(-tail, -half), (-tail + 0.02, -half * 0.9), (neck, -half), (neck, -half * 1.28), (tail, 0.0), (neck, half * 1.28), (neck, half), (-tail + rng.uniform(0.02, 0.05), half), (-tail, half * rng.uniform(0.5, 0.8))]

    def at(p, level):
        return c + a * p[0] + side * p[1] + u * level

    def face_uv(p):
        fx = (p[0] + tail) / length
        fy = (p[1] + half * 1.3) / (wide * 1.3)
        return m.uv(b_reg[0] + (0.08 + 0.84 * fx) * b_reg[2], b_reg[1] + (0.04 + 0.92 * fy) * b_reg[3])

    # Fan from the middle, so the outline's concave neck stays clean: it is drawn as two parts.
    def fan(pts, level, flip):
        cen = (sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts))
        ci = m.v(at(cen, level))
        rim = [m.v(at(p, level)) for p in pts]
        n = len(pts)
        for k in range(n):
            k1 = (k + 1) % n
            if flip:
                m.face([ci, rim[k1], rim[k]], [face_uv(cen), face_uv(pts[k1]), face_uv(pts[k])], smooth=False)
            else:
                m.face([ci, rim[k], rim[k1]], [face_uv(cen), face_uv(pts[k]), face_uv(pts[k1])], smooth=False)

    shaft = [(-tail, -half), (-tail + 0.02, -half * 0.9), (neck, -half), (neck, half), (-tail + 0.04, half), (-tail, half * 0.7)]
    head = [(neck, -half * 1.28), (tail, 0.0), (neck, half * 1.28)]
    # side x along = u? The face looks along u when (along, side) turn anticlockwise from above.
    flip_top = np.dot(np.cross(a, side), u) < 0
    for part in (shaft, head):
        fan(part, thick / 2, flip_top)
        fan(part, -thick / 2, not flip_top)
    # The edges.
    x0, y0, w_, h_ = e_reg
    for i in range(len(outline)):
        p, q = outline[i], outline[(i + 1) % len(outline)]
        f = [m.v(at(p, -thick / 2)), m.v(at(q, -thick / 2)), m.v(at(q, thick / 2)), m.v(at(p, thick / 2))]
        s0, s1 = i * 0.07, (i + 1) * 0.07
        uv = [m.uv(x0 + s0 * w_, y0 + 0.2 * h_), m.uv(x0 + s1 * w_, y0 + 0.2 * h_), m.uv(x0 + s1 * w_, y0 + 0.5 * h_), m.uv(x0 + s0 * w_, y0 + 0.5 * h_)]
        mid = np.array(m.vx[f[0]]) * 0.5 + np.array(m.vx[f[1]]) * 0.5
        cen_ = c + a * (sum(pt[0] for pt in outline) / len(outline))
        d = mid - cen_
        n_ = np.cross(np.array(m.vx[f[1]]) - np.array(m.vx[f[0]]), np.array(m.vx[f[3]]) - np.array(m.vx[f[0]]))
        if np.dot(n_, d) < 0:
            f, uv = list(reversed(f)), list(reversed(uv))
        m.face(f, uv, smooth=False)


def nail(m, reg, at, up):
    x0, y0, w_, h_ = reg["split"]
    c = np.array(at, dtype=float)
    u = np.array(up, dtype=float)
    a = np.cross(u, np.array((0.13, 0.91, 0.39)))
    a /= np.linalg.norm(a)
    b = np.cross(u, a)
    rim = [m.v(c + a * (0.011 * cos(tau * k / 7)) + b * (0.011 * sin(tau * k / 7))) for k in range(7)]
    cen = m.v(c + u * 0.006)
    tex = m.uv(x0 + 30, y0 + 20)
    for k in range(7):
        m.face([cen, rim[k], rim[(k + 1) % 7]], [tex, tex, tex], smooth=False)


def fallen_signpost(tex):
    reg = json.load(open(os.path.join(tex, "ch2wood_regions.json"), encoding="utf-8"))
    height = np.load(os.path.join(tex, "ch2wood_height.npy"))
    m = Mesh(reg["w"], reg["h"])
    rng = random.Random(25)
    r0 = 0.078
    # The post, lying: broken end at +y, top end at -y, sagging into the turf at the top, 2.4 m.
    rows = 80
    path = [np.array((0.012 * sin(i * 0.11), 1.2 - 2.4 * i / rows, r0 + 0.012 + 0.03 * (i / rows) * (1 - i / rows) * 4 - 0.03 * (i / rows))) for i in range(rows + 1)]
    # tube() tears its far end, so the path runs from the top to the break.
    return_path = list(reversed(path))
    ends, pts, frames = tube(m, return_path, squared(r0), strip(reg["post"], 0.0, 0.34), height, 0.012, 32, torn=0.13, seed=3)
    cap_fan(m, ends[0], pts[0], (0, reg["post"][1] + 40, 300, 300), flip=True)      # the top end, sawn long ago
    split = reg["split"]
    cap_fan(m, ends[1], pts[-1] - frames[-1][0] * 0.1, split, flip=False)
    splinters(m, pts[-1] - frames[-1][0] * 0.09, frames[-1], r0, split, rng, 11, 0.2)
    # The stump it broke from, still in the ground, at +y past the break: leaning, its top all splinters.
    sy = 1.58
    lean = np.array((0.05, -0.12, 1.0))
    lean /= np.linalg.norm(lean)
    base = np.array((-0.03, sy, -0.25))
    rows2 = 24
    stump_path = [base + lean * (0.72 * i / rows2) for i in range(rows2 + 1)]
    e2, p2, f2 = tube(m, stump_path, squared(r0 * 1.02, seed=2.0), strip(reg["post"], 0.34, 0.68), height, 0.012, 32, torn=0.12, seed=8)
    cap_fan(m, e2[1], p2[-1] - f2[-1][0] * 0.1, split, flip=False)
    splinters(m, p2[-1] - f2[-1][0] * 0.1, f2[-1], r0 * 0.8, split, rng, 8, 0.15)
    # The arrow boards, still nailed near the top: one square across the post, one knocked askew when it fell. Both lie face up, tipped to the sky, so the arrow shows from the fork.
    y1, y2 = -0.82, -0.46
    z_top = r0 * 2 + 0.03
    up1 = np.array((0.1, 0.04, 1.0))
    board(m, reg, (0.17, y1, z_top + 0.012 - 0.015), (1.0, 0.02, -0.08), up1, 0.95, 0.2, 0.028, rng)
    up2 = np.array((-0.16, 0.02, 1.0))
    board(m, reg, (-0.13, y2, z_top + 0.012 - 0.02), (-0.92, 0.34, -0.1), up2, 0.86, 0.19, 0.028, rng)
    for at_, up_ in (((0.02, y1 + 0.05, z_top + 0.022), up1), ((0.02, y1 - 0.05, z_top + 0.022), up1), ((-0.02, y2 + 0.04, z_top + 0.024), up2), ((0.02, y2 - 0.05, z_top + 0.024), up2)):
        nail(m, reg, at_, up_ / np.linalg.norm(up_))
    return m


def scarecrow_pole(tex):
    reg = json.load(open(os.path.join(tex, "ch2wood_regions.json"), encoding="utf-8"))
    height = np.load(os.path.join(tex, "ch2wood_height.npy"))
    m = Mesh(reg["w"], reg["h"])
    rng = random.Random(4)
    # The pole: 12 cm at the foot, a little less at the top, a hand-cut bend. Starts under the ground.
    rows = 90
    foot = -0.3
    path = [np.array((0.014 * sin(i * 0.06 + 0.4), 0.012 * sin(i * 0.045), foot + (POLE_TOP - foot) * i / rows)) for i in range(rows + 1)]
    ends, pts, frames = tube(m, path, round_log(0.066, 0.052, 1.0), strip(reg["post"], 0.0, 0.5), height, 0.008, 28, torn=0.03, seed=5)
    cap_fan(m, ends[1], pts[-1] - frames[-1][0] * 0.01, (0, reg["post"][1] + 400, 260, 260), flip=False)
    # Its axe-cut point at the top is not needed: the top was sawn, then the weather rounded it.
    # The crossbar, thinner, a little bowed, resting in a notch on the pole's front.
    z = BAR_AT
    y_bar = -0.062
    rows2 = 70
    bar = [np.array((-BAR_HALF + 2 * BAR_HALF * i / rows2, y_bar + 0.008 * sin(i * 0.09), z + 0.018 * sin(pi * i / rows2) - 0.01 + 0.004 * sin(i * 0.3))) for i in range(rows2 + 1)]
    e2, p2, f2 = tube(m, bar, round_log(0.043, 0.038, 2.0), strip(reg["post"], 0.5, 0.8), height, 0.006, 22, torn=0.012, seed=6)
    cap_fan(m, e2[0], p2[0], (300, reg["post"][1] + 400, 240, 240), flip=True)
    cap_fan(m, e2[1], p2[-1], (300, reg["post"][1] + 400, 240, 240), flip=False)
    # The lashing: a figure of eight over the joint, turned many times, then a few round the pole, ending in a knot and a loose tail. Rope, 17 mm.
    rope_reg = reg["rope"]
    r_p, r_b = 0.075, 0.056
    def strand(path_):
        rope_round(m, (rope_reg[0], rope_reg[1], rope_reg[2], rope_reg[3]), height, path_)
    # Two bundles crossing in an X over the joint: each turn across the bar's front on the diagonal, round behind the pole, and back.
    d = 0.098
    front, back = y_bar - 0.05, 0.072
    for sign in (1, -1):
        for t in range(5):
            shift = (t - 2) * 0.0175
            # Across the diagonal, perpendicular to it: the turns lie side by side.
            sx, sz = -sign * shift * 0.707, shift * 0.707
            corners = [(-d * sign, front, -d), (d * sign, front, d), (d * sign, back, d), (-d * sign, back, -d)]
            loop = []
            for k in range(4):
                a_ = np.array(corners[k])
                b_ = np.array(corners[(k + 1) % 4])
                for i in range(6):
                    loop.append(a_ + (b_ - a_) * (i / 6))
            loop.append(np.array(corners[0]) + (np.array(corners[1]) - np.array(corners[0])) * 0.01)
            # Eased round the corners, so a rope and not a wire.
            pts_ = np.array(loop)
            for _ in range(3):
                pts_[1:-1] = 0.25 * pts_[:-2] + 0.5 * pts_[1:-1] + 0.25 * pts_[2:]
            strand([p_ + np.array((sx, 0.0, z + sz)) for p_ in pts_])
    # Round the pole, under the joint and over it.
    for z0, n in ((z - 0.1, 4), (z + 0.1, 4)):
        coil = []
        for i in range(n * 16 + 1):
            a = tau * i / 16
            coil.append(np.array((r_p * 0.98 * cos(a), r_p * 0.98 * sin(a), z0 + 0.0125 * i / 16)))
        strand(coil)
    # The knot and its tail.
    tail = [np.array((0.03 + 0.012 * i, -0.09 - 0.006 * i, z - 0.05 - 0.028 * i + 0.003 * i * i)) for i in range(9)]
    rope_round(m, rope_reg, height, tail, r=0.007)
    return m


def to_export(name, builder, tex, folder):
    clean()
    m = builder(tex)
    ob = to_object(m, name, material(tex, "Ch2Wood"))
    print(f"{name}: {m.tris()} tris")
    ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(folder, name + ".fbx"), use_selection=True, object_types={"MESH"}, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, path_mode="STRIP")


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:]
    tex = argv[0]
    if "--render" in argv:
        folder = argv[argv.index("--render") + 1]
        os.makedirs(folder, exist_ok=True)
        clean()
        stage()
        s = to_object(fallen_signpost(tex), "Sign", material(tex, "Ch2Wood"))
        shoot(folder + "/sign_three.png", (2.6, -3.0, 1.7), (0, 0.0, 0.1), 36)
        shoot(folder + "/sign_break.png", (1.0, 2.8, 0.9), (0, 1.3, 0.2), 40)
        shoot(folder + "/sign_top.png", (0.5, -1.0, 1.9), (0, -0.65, 0.1), 40)
        clean()
        stage()
        p = to_object(scarecrow_pole(tex), "Pole", material(tex, "Ch2Wood"))
        shoot(folder + "/pole.png", (0.8, -4.5, 1.8), (0, 0, 1.6), 34, 700, 1000)
        shoot(folder + "/pole_tie.png", (0.5, -1.2, BAR_AT + 0.25), (0, 0, BAR_AT), 50)
    if "--export" in argv:
        folder = argv[argv.index("--export") + 1]
        os.makedirs(folder, exist_ok=True)
        to_export("SM_FallenSignpost", fallen_signpost, tex, folder)
        to_export("SM_ScarecrowPole", scarecrow_pole, tex, folder)
